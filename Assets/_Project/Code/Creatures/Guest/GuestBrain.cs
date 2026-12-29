using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>
    /// El Huésped: recorre la casa tarareando → oye algo, calla y escucha → va → registra sala por sala → si te ve, te mira →
    /// viene, cada vez más deprisa. Al perderte calcula por dónde has seguido y te corta el paso.
    /// Solo abre un escondite si tiene un motivo: haberte visto entrar o luz por la rendija (seguro), o una pista
    /// como un ruido junto a él (puede que no dé contigo).
    /// </summary>
    public sealed class GuestBrain : CreatureBrain
    {
        private struct Place
        {
            public Vector3 At;
            public bool IsHideout;
        }

        private readonly GuestDefinition d;
        private readonly CreatureHabitat habitat;
        private readonly System.Random random;
        private readonly float[] lastVisit;
        private readonly List<Place> plan = new();
        private readonly List<(Vector3 at, float time)> noises = new();

        private float clock, pause, unseenFor, sightFor, rumorAt = float.NegativeInfinity, looking;
        private Vector3 rumor, lastSeenAt, heading, suspect, lookFrom;
        private int roamIndex = -1;
        private bool arrivedAtPlace;
        private float ambush;

        public GuestBrain(GuestDefinition definition, CreatureHabitat habitat, int seed)
        {
            d = definition;
            this.habitat = habitat;
            random = new System.Random(seed);
            lastVisit = new float[habitat.Rounds.Count];
            for (int i = 0; i < lastVisit.Length; i++) lastVisit[i] = -60f - 60f * (float)random.NextDouble();
            InitAdaptation(d, habitat, seed);
        }

        /// <summary>Sitios que le quedan por registrar (depuración y pruebas).</summary>
        public int PlacesLeft => plan.Count;

        /// <summary>¿Ha percibido señales recientes justificadas junto a este punto?</summary>
        public bool HasClue(Vector3 spot)
        {
            foreach (var n in noises)
                if (clock - n.time <= d.NoiseMemorySeconds && (n.at - spot).sqrMagnitude <= d.ClueRadius * d.ClueRadius) return true;
            // Recién revisado, solo cuenta una señal nueva.
            if (Adaptation != null && Adaptation.IsHideoutOnCooldown(spot)) return false;
            return Patterns.Suspects(spot) || (Adaptation != null && Adaptation.HasHideoutEvidence(spot));
        }

        protected override void Think(float dt, in Percepts p)
        {
            clock += dt;
            if (roamIndex < 0) Roam(p, "empieza a recorrer la casa");
            if (p.Heard) Remember(p.NoisePosition);
            if (p.SeesPrey)
            {
                rumor = p.PreyPosition;
                rumorAt = clock;
            }

            switch (State)
            {
                case CreatureState.Roam: ThinkRoam(dt, p); break;
                case CreatureState.Listen: ThinkListen(p); break;
                case CreatureState.Investigate: ThinkInvestigate(p); break;
                case CreatureState.Search: ThinkSearch(dt, p); break;
                case CreatureState.Inspect: ThinkInspect(dt, p); break;
                case CreatureState.Stalk: ThinkStare(p); break;
                case CreatureState.Alert:
                    if (p.SeesPrey) Facing = Goal = p.PreyPosition;
                    if (SecondsInState >= d.WarnSeconds) Chase(p, "viene");
                    break;
                case CreatureState.Chase: ThinkChase(dt, p); break;
                case CreatureState.Attack: ThinkAttack(p); break;
                case CreatureState.Recover:
                    if (SecondsInState < d.RecoverSeconds) break;
                    if (p.SeesPrey) Chase(p, "falló y aún la ve");
                    else Lost(p.Self, "falló y la perdió");
                    break;
                case CreatureState.Retreat:
                    if (SecondsInState >= d.LeaveSeconds) Roam(p, "vuelve");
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
            if (pause <= 0f) Roam(p, "siguiente sala");
        }

        private void ThinkListen(in Percepts p)
        {
            if (p.Certain)
            {
                Notice(p);
                return;
            }
            // Otro ruido mientras escucha: ya sabe hacia dónde.
            if (p.Heard) Facing = suspect = p.NoisePosition;
            if (SecondsInState < d.ListenSeconds && !(p.Heard && SecondsInState > 0.4f)) return;
            GoTo(suspect, "va hacia el ruido");
        }

        private void ThinkInvestigate(in Percepts p)
        {
            if (p.Certain) Notice(p);
            else if (p.Heard) Goal = suspect = p.NoisePosition;
            else if (p.SeesPrey) Goal = suspect = p.PreyPosition;
            else if (p.Arrived) Lost(suspect, "no hay nadie: registra la zona");
        }

        private void ThinkSearch(float dt, in Percepts p)
        {
            if (p.Certain)
            {
                Notice(p);
                return;
            }
            if (p.Heard)
            {
                // Ya está buscando: no se para a escuchar, va.
                suspect = p.NoisePosition;
                GoTo(suspect, "oye algo mientras registra");
                return;
            }
            if (!arrivedAtPlace)
            {
                if (!p.Arrived) return;
                arrivedAtPlace = true;
                Speed = 0f;
                looking = Mathf.Lerp(d.LookAroundSeconds.x, d.LookAroundSeconds.y, (float)random.NextDouble());
                if (ambush > 0f) looking = ambush; // no registra: espera
                ambush = 0f;
                lookFrom = p.Self;
                pause = 0f;
            }
            looking -= dt;
            pause -= dt;
            if (pause <= 0f)
            {
                // Mira a un lado y a otro de la sala.
                pause = 0.9f;
                float a = (float)random.NextDouble() * Mathf.PI * 2f;
                Facing = lookFrom + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3f;
            }
            if (looking <= 0f) NextPlace(p);
        }

        private void ThinkInspect(float dt, in Percepts p)
        {
            if (p.Certain)
            {
                Notice(p);
                return;
            }
            if (!arrivedAtPlace)
            {
                Vector3 to = Goal - p.Self;
                to.y = 0f;
                if (to.magnitude > 1f && !p.Arrived) return;
                arrivedAtPlace = true;
                Speed = 0f;
                looking = d.InspectSeconds;
                return;
            }
            looking -= dt;
            if (looking > 0f) return;
            bool clueBeforeCooldown = HasClue(Goal);
            Adaptation?.MarkHideoutInspected(Goal);
            if (p.SmellsHidden && (p.HiddenShowsLight || (clueBeforeCooldown && RollHideout(Goal, Difficulty.HideoutFindChance, random))))
            {
                TargetId = p.HiddenId;
                Unmasked = p.HiddenId;
                Strike(p.HiddenShowsLight ? "ve luz dentro" : "el ruido venía de aquí");
                return;
            }
            // La pista queda gastada: no vuelve a probar suerte con lo mismo.
            Vector3 spot = Goal;
            noises.RemoveAll(n => (n.at - spot).sqrMagnitude <= d.ClueRadius * d.ClueRadius);
            Patterns.NoteEmpty(Goal);
            NextPlace(p);
        }

        private void ThinkStare(in Percepts p)
        {
            if (p.SeesPrey)
            {
                TargetId = p.PreyId;
                Facing = lastSeenAt = p.PreyPosition;
                if (p.InLight || p.PreyDistance < d.StareFrom * 0.8f || SecondsInState >= d.StareSeconds) Warn(p);
                return;
            }
            if (SecondsInState >= 0.8f) GoTo(lastSeenAt, "se le escapa mientras la miraba");
        }

        private void ThinkChase(float dt, in Percepts p)
        {
            if (p.SeesPrey)
            {
                sightFor += dt;
                unseenFor = 0f;
                TargetId = p.PreyId;
                Vector3 moved = p.PreyPosition - lastSeenAt;
                if (moved.sqrMagnitude < 4f) heading = Vector3.Lerp(heading, moved / Mathf.Max(dt, 0.01f), 0.4f);
                lastSeenAt = p.PreyPosition;
                Vector3 cutGoal = default;
                bool intercept = p.PreyDistance > d.AttackDistance && Adaptation != null && Adaptation.TryGetInterceptGoal(p.Self, p.PreyPosition, out cutGoal);
                Goal = intercept ? cutGoal : p.PreyPosition;
                Speed = Mathf.Lerp(d.ChaseSpeed.x, d.ChaseSpeed.y, sightFor / d.AccelerateSeconds);
                if (p.PreyDistance > d.AttackDistance) return;
                Facing = p.PreyPosition;
                Strike("a su alcance");
                return;
            }
            if (Adaptation != null && Adaptation.TryContinueIntercept(p.Self, out var activeCut))
            {
                Goal = activeCut;
                Speed = Mathf.Max(d.ChaseSpeed.x, Speed);
                return;
            }
            sightFor = Mathf.Max(0f, sightFor - dt * 3f);
            unseenFor += dt;
            if (p.Heard) Goal = p.NoisePosition;
            if (unseenFor < d.LoseSightSeconds && !p.Arrived) return;
            CutOff(p);
        }

        private void ThinkAttack(in Percepts p)
        {
            if (!PrepareStrike(p, d, d.WindUpSeconds)) return;
            Enter(CreatureState.Recover, "agarra");
            Facing = null;
            Do(CreatureAction.Strike);
        }

        protected override void HandleStrikeResolved(bool hit)
        {
            Unmasked = null;
            if (!hit) return;
            // D-08: derriba y se va andando; no remata.
            plan.Clear();
            noises.Clear();
            Enter(CreatureState.Retreat, "ha derribado a una presa");
            Goal = Away(Goal);
            Speed = d.LeaveSpeed;
        }

        // ---------------- Transiciones ----------------

        private bool Notices(in Percepts p)
        {
            if (p.Certain) Notice(p);
            else if (p.Heard) Listen(p);
            else if (p.SeesPrey)
            {
                Enter(CreatureState.Listen, "cree ver a alguien");
                suspect = p.PreyPosition;
                Facing = suspect;
                Speed = 0f;
            }
            else if (p.LightFrom.HasValue)
            {
                Enter(CreatureState.Listen, "la están alumbrando");
                suspect = p.LightFrom.Value;
                Facing = suspect;
                Speed = 0f;
            }
            else return false;
            return true;
        }

        private void Listen(in Percepts p)
        {
            Enter(CreatureState.Listen, $"oye un ruido ({p.NoiseLoudness:0}) y calla");
            suspect = p.NoisePosition;
            Facing = suspect;
            Speed = 0f;
        }

        private void Notice(in Percepts p)
        {
            plan.Clear();
            TargetId = p.PreyId;
            lastSeenAt = p.PreyPosition;
            if (p.InLight || p.PreyDistance < d.StareFrom)
            {
                Warn(p);
                return;
            }
            Enter(CreatureState.Stalk, "la mira");
            Facing = p.PreyPosition;
            Speed = 0f;
        }

        private void Warn(in Percepts p)
        {
            Enter(CreatureState.Alert, "la ha elegido");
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
                lastSeenAt = p.PreyPosition;
            }
            Goal = lastSeenAt;
            Facing = null;
            Speed = d.ChaseSpeed.x;
            unseenFor = sightFor = 0f;
            heading = Vector3.zero;
            plan.Clear();
        }

        private void Strike(string reason)
        {
            Enter(CreatureState.Attack, reason);
            Speed = 0f;
            Do(CreatureAction.WindUp);
        }

        private void GoTo(Vector3 place, string reason)
        {
            Enter(CreatureState.Investigate, reason);
            suspect = place;
            Goal = place;
            Facing = null;
            Speed = d.InvestigateSpeed;
        }

        /// <summary>La pierde de vista en plena persecución: no va al último sitio, va a donde cree que saldrá.</summary>
        private void CutOff(in Percepts p)
        {
            Vector3 direction = heading.sqrMagnitude > 0.3f ? heading.normalized : (lastSeenAt - p.Self).normalized;
            Vector3 guess = lastSeenAt + direction * d.CutOffDistance;
            Vector3? pick = null;
            float best = d.SearchRadius;
            foreach (var r in habitat.Rounds)
            {
                if (Mathf.Abs(r.y - lastSeenAt.y) > 1.5f) continue;
                float k = Vector3.Distance(r, guess);
                if (k >= best) continue;
                best = k;
                pick = r;
            }
            var tactic = Patterns.Choose(lastSeenAt, d.SearchRadius, out var where);
            if (tactic == HuntTactic.CutOff) pick = where;
            Plan(lastSeenAt);
            if (tactic == HuntTactic.Ambush)
            {
                plan.Insert(0, new Place { At = where });
                NextPlace(p, "les espera donde más pasan");
                ambush = Patterns.AmbushSeconds();
                return;
            }
            if (tactic == HuntTactic.Hideouts && (Adaptation == null || !Adaptation.IsHideoutOnCooldown(where)))
            {
                plan.RemoveAll(x => (x.At - where).sqrMagnitude < 0.25f);
                plan.Insert(0, new Place { At = where, IsHideout = true });
                NextPlace(p, "recuerda dónde se esconden");
                return;
            }
            if (pick.HasValue) plan.Insert(plan.Count > 0 && plan[0].IsHideout ? 1 : 0, new Place { At = pick.Value });
            NextPlace(p, tactic == HuntTactic.CutOff ? "se adelanta: siempre salen por ahí" : "la pierde de vista y le corta el paso");
        }

        private void Lost(Vector3 around, string reason)
        {
            Plan(around);
            NextPlace(new Percepts { Self = around }, reason);
        }

        /// <summary>
        /// Qué registrar alrededor de un punto: primero los escondites que le dan motivo; luego salas cercanas,
        /// las que lleva más tiempo sin ver, y algún escondite de camino (que no abrirá sin un motivo).
        /// </summary>
        private void Plan(Vector3 around)
        {
            plan.Clear();
            int hideoutsAdded = 0;
            int maxHideouts = Adaptation != null ? Adaptation.Settings.MaxHideoutsPerSearch : 2;
            foreach (var h in habitat.Hideouts)
            {
                if (hideoutsAdded >= maxHideouts) break;
                bool hasClue = HasClue(h);
                if (!hasClue && Adaptation != null && Adaptation.IsHideoutOnCooldown(h)) continue;
                if (Mathf.Abs(h.y - around.y) < 1.5f && Vector3.Distance(h, around) < d.SearchRadius && hasClue)
                {
                    plan.Add(new Place { At = h, IsHideout = true });
                    hideoutsAdded++;
                }
            }
            while (plan.Count < d.SearchPlaces)
            {
                Place? pick = null;
                float best = float.PositiveInfinity;
                foreach (var r in habitat.Rounds) Consider(r, false, 0f);
                if (hideoutsAdded < maxHideouts)
                    foreach (var h in habitat.Hideouts)
                        if (Adaptation == null || !Adaptation.IsHideoutOnCooldown(h)) Consider(h, true, 2.5f);
                if (pick == null) return;
                plan.Add(pick.Value);
                if (pick.Value.IsHideout) hideoutsAdded++;

                void Consider(Vector3 at, bool hideout, float penalty)
                {
                    float away = Vector3.Distance(at, around);
                    if (away > d.SearchRadius || Mathf.Abs(at.y - around.y) > 1.5f) return;
                    foreach (var x in plan) if ((x.At - at).sqrMagnitude < 4f) return;
                    float score = away + penalty + 5f * (float)random.NextDouble();
                    if (score >= best) return;
                    best = score;
                    pick = new Place { At = at, IsHideout = hideout };
                }
            }
        }

        private void NextPlace(in Percepts p, string reason = "sigue registrando")
        {
            if (plan.Count == 0)
            {
                Roam(p, "no encuentra a nadie");
                return;
            }
            var next = plan[0];
            plan.RemoveAt(0);
            Enter(next.IsHideout ? CreatureState.Inspect : CreatureState.Search, reason);
            Goal = next.At;
            Facing = null;
            Speed = d.SearchSpeed;
            arrivedAtPlace = false;
            ambush = 0f;
        }

        private void Remember(Vector3 at)
        {
            rumor = at;
            rumorAt = clock;
            noises.RemoveAll(n => clock - n.time > d.NoiseMemorySeconds);
            if (noises.Count >= 16) noises.RemoveAt(0);
            noises.Add((at, clock));
        }

        private void Roam(in Percepts p, string reason)
        {
            Enter(CreatureState.Roam, reason);
            Unmasked = null;
            Facing = null;
            plan.Clear();
            pause = Mathf.Lerp(d.RoamPause.x, d.RoamPause.y, (float)random.NextDouble());
            Speed = d.RoamSpeed;
            if (habitat.Rounds.Count == 0)
            {
                roamIndex = 0;
                Goal = p.Self;
                Speed = 0f;
                return;
            }
            // Sala por sala, sin cruzar la casa. Si hace poco notó algo, no se aleja de allí: no sabe dónde estáis, pero sí por dónde.
            bool warm = clock - rumorAt < d.RumorSeconds;
            int best = 0;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < habitat.Rounds.Count; i++)
            {
                if (i == roamIndex && habitat.Rounds.Count > 1) continue;
                Vector3 at = habitat.Rounds[i];
                float score = Mathf.Min(120f, clock - lastVisit[i]) - Vector3.Distance(at, p.Self) * 1.6f + (float)random.NextDouble() * 25f + Patterns.RoamBonus(at);
                if (warm) score -= Vector3.Distance(at, rumor) * 3f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = i;
            }
            roamIndex = best;
            lastVisit[best] = clock;
            Goal = habitat.Rounds[best];
        }

        /// <summary>Se aparta lo justo para dejar que os levantéis: 14–30 m, no a la otra punta.</summary>
        private Vector3 Away(Vector3 from)
        {
            Vector3 best = from;
            float bestScore = float.PositiveInfinity;
            foreach (var r in habitat.Rounds)
            {
                float k = Mathf.Abs(Vector3.Distance(r, from) - 20f) + 4f * (float)random.NextDouble();
                if (k >= bestScore) continue;
                bestScore = k;
                best = r;
            }
            return best;
        }
    }
}
