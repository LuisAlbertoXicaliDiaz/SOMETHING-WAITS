using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Rastreador: ronda → investiga ruidos → sigue rastros → acecha o avisa → persigue y salta → golpea → se retira.
    /// Registra los escondites cercanos a donde perdió a su presa y viaja por los conductos.
    /// Aprende durante la partida (acecha más, registra más y descansa menos); nada pasa a la siguiente (D-10).
    /// </summary>
    public sealed class TrackerBrain : CreatureBrain
    {
        private readonly TrackerDefinition d;
        private readonly IReadOnlyList<Vector3> territory;
        private readonly System.Random random;
        private readonly float[] lastVisit;

        private float clock, pause, unseenFor, sinceTrail, noiseLoudness;
        private int roamIndex = -1;
        private Vector3 searchCenter;
        private readonly IReadOnlyList<Vector3> hideouts, ducts;
        private readonly IReadOnlyList<(Vector3 a, Vector3 b)> crawlways;
        private bool watchedMouth;
        /// <summary>Cerca de una boca de conducto agachado, va a esperar a la otra.</summary>
        private const float MouthReach = 9f, MouthWatchSeconds = 14f;
        private readonly List<Vector3> toInspect = new();
        private float nextPounce, nextDuct, nextSmother, ductLeft, inspected;
        private bool leaping, pounced, inDuct, ductWarned, sniffing;
        private Vector3 lastSeenAt, lastHeading;
        private Vector3? rumor; // última zona con actividad: un ruido, una presa
        private int escapes;
        private float ambushLeft; // espera callada donde más pasan

        /// <summary>0 al empezar; sube con el tiempo y con cada presa que se le escapa.</summary>
        public int Level => Mathf.Min(d.MaxLevel, Mathf.FloorToInt(clock / d.SecondsPerLevel) + escapes);
        /// <summary>Veces que le han dado esquinazo.</summary>
        public int Escapes => escapes;

        /// <summary>Pesadilla: acecha, registra y descansa como al final de una partida larga.</summary>
        public override void StartAtFullStrength() => escapes = d.MaxLevel;

        public TrackerBrain(TrackerDefinition definition, CreatureHabitat habitat, int seed)
        {
            d = definition;
            territory = habitat.Rounds;
            hideouts = habitat.Hideouts;
            ducts = habitat.Ducts;
            crawlways = habitat.Crawlways;
            nextDuct = d.DuctCooldown * 0.5f;
            nextSmother = d.SmotherCooldown * 0.4f;
            random = new System.Random(seed);
            lastVisit = new float[territory.Count];
            for (int i = 0; i < lastVisit.Length; i++) lastVisit[i] = -100f - (float)random.NextDouble() * 50f;
            InitAdaptation(d, habitat, seed);
        }

        protected override void Think(float dt, in Percepts p)
        {
            clock += dt;
            if (roamIndex < 0) Roam(p, "empieza a rondar");
            if (p.Heard) rumor = p.NoisePosition;
            if (p.SeesPrey) rumor = p.PreyPosition;

            switch (State)
            {
                case CreatureState.Roam: ThinkRoam(dt, p); break;
                case CreatureState.Investigate: ThinkInvestigate(p); break;
                case CreatureState.Track: ThinkTrack(dt, p); break;
                case CreatureState.Search: ThinkSearch(dt, p); break;
                case CreatureState.Alert: ThinkAlert(p); break;
                case CreatureState.Chase: ThinkChase(dt, p); break;
                case CreatureState.Attack: ThinkAttack(p); break;
                case CreatureState.Stalk: ThinkStalk(dt, p); break;
                case CreatureState.Pounce: ThinkPounce(p); break;
                case CreatureState.Inspect: ThinkInspect(dt, p); break;
                case CreatureState.Duct: ThinkDuct(dt, p); break;
                case CreatureState.Recover:
                    if (SecondsInState < (pounced ? d.PounceRecoverSeconds : d.RecoverSeconds)) break;
                    if (p.SeesPrey) Chase(p, "falló y aún la ve");
                    else Search(p.Self, "falló y la perdió");
                    break;
                case CreatureState.Retreat:
                    if (SecondsInState >= d.RetreatSeconds * (1f - 0.12f * Level)) Roam(p, "termina la retirada");
                    else if (p.Arrived) Speed = 0f;
                    break;
            }
        }

        // ---------------- Estados ----------------

        protected override bool MarksHideouts => true;

        private void ThinkRoam(float dt, in Percepts p)
        {
            if (Notices(p)) return;
            if (!p.Arrived && Speed > 0f) return;
            Speed = 0f;
            pause -= dt;
            if (pause <= 0f) Roam(p, "siguiente punto");
        }

        private void ThinkInvestigate(in Percepts p)
        {
            if (p.Certain) Notice(p);
            else if (p.Heard && (p.NoiseLoudness >= noiseLoudness * 0.5f || SecondsInState > 2f)) Investigate(p);
            else if (p.SeesPrey) Glimpse(p);
            else if (p.Arrived) Search(p.Self, "no hay nada en el origen del ruido");
        }

        private void ThinkTrack(float dt, in Percepts p)
        {
            if (p.Certain)
            {
                Notice(p);
                return;
            }
            sinceTrail += dt;
            if (p.SmellsTrail && TrailScent == p.TrailScent && p.TrailTime > TrailCursor)
            {
                Goal = p.TrailPosition;
                Speed = d.TrackSpeed;
                Vector3 to = p.TrailPosition - p.Self;
                to.y = 0f;
                if (to.magnitude < 1.1f || p.Arrived) TrailCursor = p.TrailTime;
                sinceTrail = 0f;
                return;
            }
            if (p.Heard && p.NoiseLoudness > 6f) Investigate(p);
            else if (sinceTrail >= d.TrackGiveUpSeconds)
            {
                AfterLosing(p, "el rastro se acaba");
            }
        }

        /// <summary>Ha perdido a su presa: hace lo que mejor le está funcionando con esta gente.</summary>
        private void AfterLosing(in Percepts p, string reason)
        {
            watchedMouth = false;
            PlanInspection(p.Self);
            switch (Patterns.Choose(p.Self, d.InspectRadius * 1.5f, out var where))
            {
                case HuntTactic.CutOff:
                    toInspect.Clear();
                    Enter(CreatureState.Investigate, "se adelanta: siempre salen por ahí");
                    noiseLoudness = 0f;
                    Facing = null;
                    Goal = where;
                    Speed = d.InvestigateSpeed * 1.15f;
                    break;
                case HuntTactic.Hideouts:
                    if (Adaptation != null && Adaptation.IsHideoutOnCooldown(where))
                    {
                        Search(p.Self, reason);
                        break;
                    }
                    toInspect.Remove(where);
                    toInspect.Insert(0, where);
                    while (toInspect.Count > Difficulty.HideoutsPerSearch) toInspect.RemoveAt(toInspect.Count - 1);
                    Search(p.Self, "recuerda dónde se esconden");
                    break;
                case HuntTactic.Ambush:
                    toInspect.Clear();
                    Search(where, "les espera donde más pasan");
                    Speed = d.InvestigateSpeed;
                    ambushLeft = Patterns.AmbushSeconds();
                    break;
                default:
                    Search(p.Self, reason);
                    break;
            }
        }

        private void ThinkSearch(float dt, in Percepts p)
        {
            if (Notices(p)) return;
            if (ambushLeft > 0f)
            {
                if (!p.Arrived && Speed > 0f && SecondsInState < 20f) return;
                Speed = 0f;
                ambushLeft -= dt;
                if (ambushLeft <= 0f) Roam(p, "no ha venido nadie");
                return;
            }
            if (toInspect.Count > 0)
            {
                Inspect();
                return;
            }
            if (SecondsInState >= d.SearchSeconds)
            {
                if (WatchOtherMouth()) return;
                if (!TakeDuct(p)) Roam(p, "no encuentra nada");
                return;
            }
            // Da vueltas cortas alrededor, deteniéndose a escuchar.
            if (!p.Arrived && Speed > 0f) return;
            Speed = 0f;
            pause -= dt;
            if (pause > 0f) return;
            pause = 0.8f + (float)random.NextDouble();
            float a = (float)random.NextDouble() * Mathf.PI * 2f;
            Goal = searchCenter + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (1.5f + 2f * (float)random.NextDouble());
            Speed = d.RoamSpeed;
        }

        private void ThinkAlert(in Percepts p)
        {
            if (p.SeesPrey)
            {
                Goal = p.PreyPosition;
                Facing = p.PreyPosition;
            }
            if (SecondsInState >= d.AlertSeconds) Chase(p, "se lanza");
        }

        private void ThinkChase(float dt, in Percepts p)
        {
            if (p.SeesPrey)
            {
                TargetId = p.PreyId;
                unseenFor = 0f;
                Vector3 moved = p.PreyPosition - lastSeenAt;
                if (moved.sqrMagnitude < 4f) lastHeading = Vector3.Lerp(lastHeading, moved / Mathf.Max(dt, 0.01f), 0.4f);
                lastSeenAt = p.PreyPosition;
                Vector3 cutGoal = default;
                bool intercept = p.PreyDistance > d.AttackDistance && Adaptation != null && Adaptation.TryGetInterceptGoal(p.Self, p.PreyPosition, out cutGoal);
                Goal = intercept ? cutGoal : p.PreyPosition;
                if (!intercept && SecondsInState > 1.2f && clock >= nextPounce && p.PreyDistance >= d.PounceRange.x && p.PreyDistance <= d.PounceRange.y)
                {
                    Coil(p);
                    return;
                }
                if (p.PreyDistance > d.AttackDistance) return;
                pounced = false;
                Enter(CreatureState.Attack, "a su alcance");
                Speed = 0f;
                Facing = p.PreyPosition;
                Do(CreatureAction.WindUp);
                return;
            }
            if (Adaptation != null && Adaptation.TryContinueIntercept(p.Self, out var activeCut))
            {
                Goal = activeCut;
                return;
            }
            unseenFor += dt;
            if (p.Heard) Goal = p.NoisePosition;
            else if (unseenFor <= dt * 1.5f) Goal = lastSeenAt + Vector3.ClampMagnitude(lastHeading, 5f) * 0.7f; // dobla la esquina por donde iba
            if (unseenFor < d.LoseSightSeconds && !p.Arrived) return;
            // Perdida de vista: lo suyo es el rastro.
            TrailCursor = double.NegativeInfinity;
            TrailScent = null;
            if (p.SmellsTrail) Track(p, "la pierde de vista y sigue su rastro");
            else if (p.Arrived)
            {
                escapes++;
                AfterLosing(p, "la pierde de vista");
            }
        }

        private void ThinkAttack(in Percepts p)
        {
            if (!PrepareStrike(p, d, d.WindUpSeconds)) return;
            Enter(CreatureState.Recover, "golpea");
            Facing = null;
            Do(CreatureAction.Strike);
        }

        public override void OnStunned()
        {
            pounced = false;
            base.OnStunned();
        }

        protected override void HandleStrikeResolved(bool hit)
        {
            Unmasked = null;
            if (!hit) return;
            toInspect.Clear();
            // D-08: derriba y se aleja; no remata.
            Enter(CreatureState.Retreat, "ha derribado a una presa");
            Goal = Farthest(Goal);
            Speed = d.RetreatSpeed;
            ForgetTrail();
        }

        // ---------------- Habilidades ----------------

        /// <summary>Usuario, 2026-12-23: a quien va sin luz no lo deja marchar. Mirar e irse, solo con quien lleva luz.</summary>
        protected override bool LetsGo(in Percepts p) => !p.PreyInDark;

        /// <summary>Está segura de ver a alguien: si está lejos y no la han alumbrado, se lo calla y se acerca.</summary>
        private void Notice(in Percepts p)
        {
            if (ShunsLight(p))
            {
                Enter(CreatureState.Stalk, "conoce la linterna: se aparta del haz");
                TargetId = p.PreyId;
                Facing = null;
                TrailScent = null;
                unseenFor = 0f;
                StepAside(p);
                return;
            }
            // Sin luz que la descubra, siempre se acerca callada.
            if (p.InLight || p.PreyDistance < d.StalkFrom || (!p.PreyInDark && random.NextDouble() > d.StalkChance + d.StalkChancePerLevel * Level))
            {
                Alert(p);
                return;
            }
            Enter(CreatureState.Stalk, "acecha");
            TargetId = p.PreyId;
            Facing = null;
            TrailScent = null;
            unseenFor = 0f;
            Goal = p.PreyPosition;
            Speed = d.StalkSpeed;
            if (clock < nextSmother) return;
            nextSmother = clock + d.SmotherCooldown * (1f - 0.12f * Level);
            Do(CreatureAction.Smother);
        }

        // Ha aprendido que la reciben con luz: una vez cada poco, en vez de chillar y venir, se sale del haz y sigue a oscuras.
        private const float AsideSeconds = 2.2f, AsideEvery = 14f;
        private float asideUntil = -1f, nextAside;
        private Vector3 asideGoal;

        /// <summary>Se está saliendo del haz de una linterna (pruebas y depuración).</summary>
        public bool IsSteppingAside => State == CreatureState.Stalk && clock < asideUntil;

        private bool ShunsLight(in Percepts p) =>
            p.InLight && p.SeesPrey && Patterns.KnowsTheTorch && clock >= nextAside && p.PreyDistance > d.StalkUntil + 1f;

        private void StepAside(in Percepts p)
        {
            asideUntil = clock + AsideSeconds;
            nextAside = clock + AsideEvery;
            Vector3 to = p.PreyPosition - p.Self;
            to.y = 0f;
            Vector3 side = new Vector3(to.z, 0f, -to.x).normalized * (random.NextDouble() < 0.5 ? 1f : -1f);
            asideGoal = p.Self + side * 5f - to.normalized * 1.5f;
            Goal = asideGoal;
            Speed = d.InvestigateSpeed;
        }

        private void ThinkStalk(float dt, in Percepts p)
        {
            if (clock < asideUntil && !(p.SeesPrey && p.PreyDistance <= d.StalkUntil))
            {
                Goal = asideGoal;
                Speed = p.Arrived ? 0f : d.InvestigateSpeed;
                return;
            }
            if (asideUntil >= 0f)
            {
                asideUntil = -1f;
                Speed = d.StalkSpeed;
            }
            if (ShunsLight(p))
            {
                StepAside(p);
                return;
            }
            if (p.SeesPrey)
            {
                unseenFor = 0f;
                TargetId = p.PreyId;
                Goal = p.PreyPosition;
                // A quien va a oscuras le salta desde la oscuridad, sin chillido: se la oye encogerse justo antes.
                if (!p.InLight && p.PreyInDark && p.PreyDistance <= d.StalkUntil && p.PreyDistance >= d.PounceRange.x && clock >= nextPounce)
                {
                    lastSeenAt = p.PreyPosition;
                    Coil(p);
                    return;
                }
                // La alumbran, ya está encima o se cansa de esperar: se acabó disimular.
                if (p.InLight || p.PreyDistance <= d.StalkUntil || SecondsInState >= d.StalkSeconds) Alert(p);
                return;
            }
            unseenFor += dt;
            if (unseenFor < 1.2f && !p.Arrived) return;
            if (p.SmellsTrail) Track(p, "la pierde mientras acechaba");
            else if (p.Arrived || unseenFor > 5f) Search(p.Self, "la pierde mientras acechaba");
        }

        private void Coil(in Percepts p)
        {
            Enter(CreatureState.Pounce, "se prepara para saltar");
            nextPounce = clock + d.PounceCooldown * (1f - 0.15f * Level);
            leaping = false;
            pounced = true;
            Speed = 0f;
            Facing = p.PreyPosition;
            Do(CreatureAction.Coil);
        }

        private void ThinkPounce(in Percepts p)
        {
            if (!leaping)
            {
                // Deja de corregir la puntería un instante antes: quien se aparta al final, se libra.
                if (p.SeesPrey && SecondsInState < d.CoilSeconds * 0.7f) Facing = p.PreyPosition;
                if (SecondsInState < d.CoilSeconds) return;
                leaping = true;
                Vector3 to = LeadDodge(p.Self, Facing ?? Goal) - p.Self;
                to.y = 0f;
                Goal = p.Self + to.normalized * (to.magnitude + 1.2f);
                Facing = null;
                Speed = d.LeapSpeed;
                Acceleration = 90f;
                Do(CreatureAction.Leap);
                return;
            }
            bool contact = p.SeesPrey && p.PreyId == TargetId && p.PreyDistance < 1.6f;
            if (!contact && SecondsInState < d.CoilSeconds + d.LeapSeconds) return;
            Acceleration = 16f;
            Speed = 0f;
            Enter(CreatureState.Recover, contact ? "cae encima" : "falla el salto");
            if (contact) Do(CreatureAction.Strike);
        }

        /// <summary>Elige qué muebles registrar cerca de donde la perdió: prioriza los que tienen evidencia y respeta enfriamientos.</summary>
        private void PlanInspection(Vector3 around)
        {
            toInspect.Clear();
            // Cuántos registra lo dice la dificultad.
            int count = Difficulty.HideoutsPerSearch;
            if (Adaptation != null)
                Adaptation.GetSuspiciousHideouts(around, d.InspectRadius, toInspect, count);

            while (toInspect.Count < count)
            {
                float best = d.InspectRadius;
                Vector3? pick = null;
                foreach (var h in hideouts)
                {
                    if (toInspect.Contains(h) || Mathf.Abs(h.y - around.y) > 1.5f) continue;
                    if (Adaptation != null && Adaptation.IsHideoutOnCooldown(h)) continue;
                    float k = Vector3.Distance(h, around) * (0.7f + 0.6f * (float)random.NextDouble());
                    if (k >= best) continue;
                    best = k;
                    pick = h;
                }
                if (pick == null) return;
                toInspect.Add(pick.Value);
            }
        }

        private void Inspect()
        {
            Enter(CreatureState.Inspect, "registra un escondite");
            Goal = toInspect[0];
            toInspect.RemoveAt(0);
            Facing = null;
            Speed = d.InvestigateSpeed;
            inspected = 0f;
            sniffing = false;
        }

        private void ThinkInspect(float dt, in Percepts p)
        {
            if (p.Certain)
            {
                Notice(p);
                return;
            }
            if (!sniffing)
            {
                Vector3 to = Goal - p.Self;
                to.y = 0f;
                if (to.magnitude > 1.0f && !p.Arrived)
                {
                    if (p.Heard && p.NoiseLoudness > 12f) Investigate(p);
                    return;
                }
                sniffing = true;
                Speed = 0f;
                return;
            }
            inspected += dt;
            if (inspected < d.InspectSeconds) return;
            Adaptation?.MarkHideoutInspected(Goal);
            // Aprende a registrar, pero sin pasar del tope de la dificultad.
            float chance = Mathf.Min(Difficulty.HideoutFindChance, d.FindChanceMax, d.FindChance + d.FindChancePerEscape * escapes);
            if (p.SmellsHidden && (p.HiddenShowsLight || RollHideout(Goal, chance, random)))
            {
                TargetId = p.HiddenId;
                Unmasked = p.HiddenId;
                pounced = false;
                Enter(CreatureState.Attack, p.HiddenShowsLight ? "ve luz dentro" : "da con quien se escondía");
                Do(CreatureAction.WindUp);
                return;
            }
            Patterns.NoteEmpty(Goal);
            if (toInspect.Count > 0) Inspect();
            else if (!TakeDuct(p)) Roam(p, "cree que el escondite está vacío");
        }

        /// <summary>
        /// Cruza el edificio por dentro de las paredes hacia la última zona donde notó actividad.
        /// No va hacia los jugadores: no sabe dónde están.
        /// </summary>
        private bool TakeDuct(in Percepts p)
        {
            if (clock < nextDuct || ducts.Count < 2) return false;
            int from = Nearest(p.Self, -1);
            if (Vector3.Distance(ducts[from], p.Self) > 22f) return false;
            int to = Nearest(rumor ?? ducts[random.Next(ducts.Count)], from);
            rumor = null;
            nextDuct = clock + d.DuctCooldown * (1f - 0.15f * Level);
            Enter(CreatureState.Duct, "busca una rejilla");
            Facing = null;
            TrailScent = null;
            inDuct = ductWarned = false;
            Goal = ducts[from];
            DuctExit = ducts[to];
            Speed = d.InvestigateSpeed;
            return true;
        }

        private int Nearest(Vector3 point, int except)
        {
            int best = except == 0 ? 1 : 0;
            for (int i = 0; i < ducts.Count; i++)
                if (i != except && Vector3.Distance(ducts[i], point) < Vector3.Distance(ducts[best], point)) best = i;
            return best;
        }

        private void ThinkDuct(float dt, in Percepts p)
        {
            if (!inDuct)
            {
                if (Notices(p)) return;
                Vector3 to = Goal - p.Self;
                if (Mathf.Abs(to.y) > 1f || new Vector2(to.x, to.z).magnitude > 1f)
                {
                    if (p.Arrived || SecondsInState > 25f) Roam(p, "no llega a la rejilla");
                    return;
                }
                inDuct = true;
                Speed = 0f;
                ductLeft = d.DuctWarningSeconds + Vector3.Distance(p.Self, DuctExit) / d.DuctSpeed;
                Do(CreatureAction.EnterDuct);
                return;
            }
            ductLeft -= dt;
            if (!ductWarned && ductLeft <= d.DuctWarningSeconds)
            {
                ductWarned = true;
                Do(CreatureAction.DuctNoise);
                return;
            }
            if (ductLeft > 0f) return;
            inDuct = false;
            Do(CreatureAction.ExitDuct);
            Search(DuctExit, "sale por una rejilla");
        }

        // ---------------- Transiciones ----------------

        /// <summary>Reacciones comunes de los estados tranquilos, por prioridad: vista, oído, olfato.</summary>
        private bool Notices(in Percepts p)
        {
            if (p.Certain) Notice(p);
            else if (p.Heard) Investigate(p);
            else if (p.SeesPrey) Glimpse(p);
            else if (p.LightFrom.HasValue) TurnToLight(p);
            else if (p.SmellsTrail) Track(p, "encuentra un rastro");
            else return false;
            return true;
        }

        /// <summary>La alumbran y no ve quién: va hacia la luz.</summary>
        private void TurnToLight(in Percepts p)
        {
            Enter(CreatureState.Investigate, "la están alumbrando");
            noiseLoudness = 0f;
            Goal = p.LightFrom.Value;
            Facing = Goal;
            Speed = d.InvestigateSpeed;
        }

        private void Glimpse(in Percepts p)
        {
            if (State != CreatureState.Investigate) Enter(CreatureState.Investigate, "cree ver algo");
            noiseLoudness = 0f;
            Facing = null;
            Goal = p.PreyPosition;
            Speed = d.RoamSpeed;
        }

        private void Investigate(in Percepts p)
        {
            Enter(CreatureState.Investigate, $"oye un ruido ({p.NoiseLoudness:0})");
            noiseLoudness = p.NoiseLoudness;
            Facing = null;
            Goal = p.NoisePosition;
            Speed = d.InvestigateSpeed;
        }

        private void Track(in Percepts p, string reason)
        {
            Enter(CreatureState.Track, reason);
            Facing = null;
            TrailScent = p.TrailScent;
            // Retrocede un instante para que la primera marca cuente como siguiente.
            TrailCursor = p.TrailTime - 0.001;
            sinceTrail = 0f;
            Goal = p.TrailPosition;
            Speed = d.TrackSpeed;
        }

        private void Alert(in Percepts p)
        {
            Enter(CreatureState.Alert, "ve a una presa");
            TargetId = p.PreyId;
            Goal = p.PreyPosition;
            Facing = p.PreyPosition;
            Speed = 0f;
            Do(CreatureAction.Screech);
        }

        private void Chase(in Percepts p, string reason)
        {
            Enter(CreatureState.Chase, reason);
            if (p.SeesPrey)
            {
                TargetId = p.PreyId;
                Goal = p.PreyPosition;
            }
            Facing = null;
            unseenFor = 0f;
            Speed = d.ChaseSpeed + d.ChaseSpeedPerLevel * Level;
            Acceleration = 16f;
            lastHeading = Vector3.zero;
            if (p.SeesPrey) lastSeenAt = p.PreyPosition;
            toInspect.Clear();
            ForgetTrail();
        }

        /// <summary>No borra la última marca seguida: así no vuelve a recorrer en bucle un rastro ya agotado.</summary>
        /// <summary>
        /// La perdió junto a un conducto agachado y no estaba en los muebles: en vez de rondar, espera en la otra boca,
        /// por donde saldría quien se haya metido dentro. Una vez por pérdida.
        /// </summary>
        private bool WatchOtherMouth()
        {
            if (watchedMouth) return false;
            Vector3? other = null;
            float near = MouthReach;
            foreach (var (a, b) in crawlways)
            {
                float da = Vector3.Distance(a, searchCenter), db = Vector3.Distance(b, searchCenter);
                if (da < near) { near = da; other = b; }
                if (db < near) { near = db; other = a; }
            }
            if (other == null) return false;
            Search(other.Value, "vigila la otra boca del conducto");
            watchedMouth = true;
            Speed = d.InvestigateSpeed * 1.15f;
            ambushLeft = MouthWatchSeconds;
            return true;
        }

        private void Search(Vector3 around, string reason)
        {
            Enter(CreatureState.Search, reason);
            Facing = null;
            searchCenter = around;
            Goal = around;
            Speed = 0f;
            pause = 0.6f;
            ambushLeft = 0f;
            TrailScent = null;
        }

        private void ForgetTrail()
        {
            TrailScent = null;
            TrailCursor = double.NegativeInfinity;
        }

        private void Roam(in Percepts p, string reason)
        {
            Enter(CreatureState.Roam, reason);
            Acceleration = 16f;
            Unmasked = null;
            Facing = null;
            TrailScent = null;
            pause = Mathf.Lerp(d.RoamPause.x, d.RoamPause.y, (float)random.NextDouble());
            if (territory.Count == 0)
            {
                roamIndex = 0;
                Goal = p.Self;
                Speed = 0f;
                return;
            }
            // Prefiere lo que lleva más tiempo sin visitar, con algo de azar y sin cruzar todo el mapa cada vez.
            int best = 0;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < territory.Count; i++)
            {
                if (i == roamIndex && territory.Count > 1) continue;
                float score = Mathf.Min(120f, clock - lastVisit[i]) - Vector3.Distance(territory[i], p.Self) * 1.2f + (float)random.NextDouble() * 40f + Patterns.RoamBonus(territory[i]);
                if (score <= bestScore) continue;
                bestScore = score;
                best = i;
            }
            roamIndex = best;
            lastVisit[best] = clock;
            Goal = territory[best];
            Speed = d.RoamSpeed;
        }

        private Vector3 Farthest(Vector3 from)
        {
            Vector3 best = from;
            float distance = -1f;
            foreach (var t in territory)
            {
                float k = Vector3.Distance(t, from);
                if (k <= distance) continue;
                distance = k;
                best = t;
            }
            return best;
        }
    }
}
