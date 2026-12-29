using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Swine
{
    /// <summary>
    /// El Carnicero: ronda a cuatro patas hozando y olfateando. No distingue a quien está quieto y a oscuras: se acerca, lo olfatea y se va,
    /// si aguanta sin moverse. Un movimiento, un ruido o una luz y chilla, se pone de pie y ya no suelta a su presa hasta perderla de vista.
    /// Los escondites los trata como el Cabrío: directo si vio entrar a alguien; si no, solo con pistas.
    /// </summary>
    public sealed class SwineBrain : CreatureBrain
    {
        private readonly SwineDefinition d;
        private readonly CreatureHabitat habitat;
        private readonly System.Random random;
        private readonly List<Vector3> toInspect = new();

        private float clock, feedFor, unseenFor, recoverFor, bloodSince, inspectTimer, retreatFor, ambushLeft, sniffed, preySpeed, boredUntil = -1f;
        private int spot = -1;
        private bool settled, hit, bloody, visited, inspectArrived, inspectWitnessed, inspectJustified, wokeCalm, sniffing, tracked;
        private Vector3 lastSeenAt, blood, preyWas;
        private ulong preyId, boredOf;

        /// <summary>Tiene delante a alguien quieto y lo está olfateando.</summary>
        public bool IsSniffing => sniffing && State == CreatureState.Investigate;

        public SwineBrain(SwineDefinition definition, CreatureHabitat habitat, int seed)
        {
            d = definition;
            this.habitat = habitat;
            random = new System.Random(seed);
            Acceleration = 7f;
            Braking = 12f;
            InitAdaptation(d, habitat, seed);
        }

        protected override bool MarksHideouts => true;

        protected override void Think(float dt, in Percepts p)
        {
            clock += dt;
            Measure(dt, p);
            RememberBlood(p);
            if (!settled)
            {
                settled = true;
                Feed(p, "encuentra algo que hozar");
            }
            switch (State)
            {
                case CreatureState.Feed:
                    if (Moves(p) && p.Certain) Alert(p, "levanta el hocico: algo se ha movido");
                    else if (p.Heard && p.NoiseLoudness >= d.FeedHearing) Investigate(p.NoisePosition, $"deja de hozar por un ruido ({p.NoiseLoudness:0.0})");
                    else if (SecondsInState >= feedFor) Wander("ya no queda nada aquí");
                    break;
                case CreatureState.Roam:
                    if (!Notices(p) && p.Arrived) Feed(p, "hoza en el suelo");
                    break;
                case CreatureState.Investigate:
                    ThinkInvestigate(dt, p);
                    break;
                case CreatureState.Alert:
                    Speed = 0f;
                    Remember(p);
                    Facing = lastSeenAt;
                    if (SecondsInState < d.AlertSeconds || TryWitnessedHideoutIntercept(p)) break;
                    Chase("va a por ella");
                    break;
                case CreatureState.Chase:
                    ThinkChase(dt, p);
                    break;
                case CreatureState.Attack:
                    if (!PrepareStrike(p, d, d.WindUpSeconds)) break;
                    hit = false;
                    Stop(d.MissRecoverSeconds, "descarga la pezuña");
                    Do(CreatureAction.Strike);
                    break;
                case CreatureState.Inspect:
                    ThinkInspect(dt, p);
                    break;
                case CreatureState.Recover:
                    Speed = 0f;
                    if (SecondsInState < (hit ? Mathf.Max(recoverFor, d.HitRecoverSeconds) : recoverFor)) break;
                    if (wokeCalm)
                    {
                        wokeCalm = false; // no iba detrás de nadie: no hay último sitio donde buscar
                        if (!Notices(p)) Wander("se despierta y sigue a lo suyo");
                    }
                    else if (hit) Leave(p, "ya tiene lo que quería", d.PostAttackRetreatSeconds);
                    else if (TryWitnessedHideoutIntercept(p)) break;
                    else if (p.SeesPrey)
                    {
                        Remember(p);
                        Chase("no la suelta");
                    }
                    else Search(lastSeenAt, "se le ha escapado", lost: true);
                    break;
                case CreatureState.Search:
                    if (Notices(p)) break;
                    if (toInspect.Count > 0)
                    {
                        Vector3 next = toInspect[0];
                        toInspect.RemoveAt(0);
                        BeginInspect(next, witnessed: false, "revisa un escondite sospechoso");
                        break;
                    }
                    if (ambushLeft > 0f)
                    {
                        if (!p.Arrived && Speed > 0f && SecondsInState < 20f) break;
                        Speed = 0f;
                        ambushLeft -= dt;
                        if (ambushLeft <= 0f) Wander("no ha venido nadie");
                        break;
                    }
                    if (SecondsInState >= d.SearchSeconds) Wander("pierde el olor");
                    else if (p.Arrived) Goal = lastSeenAt + Around(4f);
                    break;
                case CreatureState.Retreat:
                    if (SecondsInState >= retreatFor) Wander("vuelve a rondar");
                    else if (p.Arrived) Speed = 0f;
                    break;
            }
        }

        // ---------------- Solo ve lo que se mueve ----------------

        /// <summary>A qué velocidad va lo que tiene a la vista.</summary>
        private void Measure(float dt, in Percepts p)
        {
            if (!p.SeesPrey || p.PreyInHideout) { tracked = false; return; }
            if (!tracked || p.PreyId != preyId)
            {
                tracked = true;
                preyId = p.PreyId;
                preySpeed = 0f;
            }
            else if (dt > 1e-4f)
            {
                Vector3 moved = p.PreyPosition - preyWas;
                moved.y = 0f;
                preySpeed = Mathf.Lerp(preySpeed, moved.magnitude / dt, 1f - Mathf.Exp(-10f * dt));
            }
            preyWas = p.PreyPosition;
        }

        /// <summary>La ve de verdad: se mueve, lleva luz o la tiene pegada.</summary>
        private bool Moves(in Percepts p) => p.SeesPrey && (preySpeed > d.StillSpeed || !p.PreyInDark || p.PreyDistance <= d.TouchDistance);

        private bool Bored(in Percepts p) => p.PreyId == boredOf && clock < boredUntil;

        private void ThinkInvestigate(float dt, in Percepts p)
        {
            if (Moves(p) && (p.Certain || sniffing)) { Alert(p, sniffing ? "se ha movido delante de su hocico" : "ha visto moverse a alguien"); return; }
            if (p.InLight && p.SeesPrey) { Alert(p, "la están alumbrando"); return; }
            if (sniffing && p.Heard && p.NoiseLoudness >= d.FeedHearing) { Alert(p, "hace ruido delante de su hocico"); return; }
            if (p.Heard && !sniffing) Goal = p.NoisePosition;
            if (p.SeesPrey && !Bored(p))
            {
                Facing = p.PreyPosition;
                if (p.PreyDistance > d.SniffDistance)
                {
                    Goal = p.PreyPosition;
                    Speed = sniffing ? 0f : d.RoamSpeed;
                    if (!sniffing) return;
                }
                sniffing = true;
                Speed = 0f;
                sniffed += dt;
                if (sniffed < d.SniffSeconds) return;
                boredOf = p.PreyId;
                boredUntil = clock + d.BoredSeconds;
                Wander("no se mueve: no es comida");
                return;
            }
            sniffing = false;
            Facing = null;
            Speed = d.InvestigateSpeed;
            if (p.Arrived) Search(p.Self, "aquí olía a algo");
        }

        private void ThinkChase(float dt, in Percepts p)
        {
            Remember(p);
            if (TryWitnessedHideoutIntercept(p)) return;
            unseenFor = p.SeesPrey ? 0f : unseenFor + dt;
            if (!p.SeesPrey && p.Heard) lastSeenAt = p.NoisePosition;
            Goal = lastSeenAt;
            Speed = d.ChaseSpeed;
            if (p.SeesPrey && p.PreyDistance <= d.AttackDistance && !p.LaneBlocked)
            {
                Enter(CreatureState.Attack, "levanta la pezuña");
                TargetId = p.PreyId;
                Facing = p.PreyPosition;
                Speed = 0f;
                Do(CreatureAction.WindUp);
            }
            else if (unseenFor >= d.LoseSightSeconds || unseenFor > 0.8f && p.Arrived) Search(lastSeenAt, "la pierde de vista", lost: true);
        }

        private bool TryWitnessedHideoutIntercept(in Percepts p)
        {
            if (p.SmellsHidden && p.SeesPrey && p.PreyId == p.HiddenId)
            {
                Vector3 spotAt = FindNearestHideout(p.PreyPosition, 2.2f) ?? p.PreyPosition;
                toInspect.Clear();
                BeginInspect(spotAt, witnessed: true, "la vio esconderse aquí");
                return true;
            }
            // Si sabe que está dentro de un escondite (CreatureSenses.KnowsHideout), va directo a abrirlo sin estrellarse.
            // Estar de pie al lado de uno no es estar escondido: ahí se le embiste como en cualquier otro sitio.
            if (p.SeesPrey && p.Certain && p.PreyInHideout)
            {
                var insideHideout = FindNearestHideout(p.PreyPosition, 0.9f);
                if (insideHideout.HasValue)
                {
                    toInspect.Clear();
                    BeginInspect(insideHideout.Value, witnessed: true, "la vio meterse en el escondite");
                    return true;
                }
            }
            return false;
        }

        private void BeginInspect(Vector3 hideoutPos, bool witnessed, string reason)
        {
            Enter(CreatureState.Inspect, reason);
            Goal = hideoutPos;
            Facing = hideoutPos;
            Speed = witnessed ? d.ChaseSpeed : d.InvestigateSpeed;
            inspectArrived = false;
            inspectWitnessed = witnessed;
            // Solo se entra en Inspect si vio la entrada o si Adaptation confirmó sospecha >= umbral al planificar.
            inspectJustified = witnessed || (Adaptation != null && Adaptation.HasHideoutEvidence(hideoutPos));
            inspectTimer = 0f;
        }

        private void ThinkInspect(float dt, in Percepts p)
        {
            // Solo interrumpe la inspección si ve a alguien AL DESCUBIERTO lejos del escondite que está revisando
            // (CreatureSenses.KnowsHideout reporta SeesPrey en el propio escondite mientras se acerca).
            if (p.Certain && p.SeesPrey && !p.SmellsHidden && Vector3.Distance(p.PreyPosition, Goal) > 1.5f)
            {
                toInspect.Clear();
                Alert(p, "ve a alguien al descubierto");
                return;
            }
            if (!inspectArrived)
            {
                Vector3 to = Goal - p.Self;
                to.y = 0f;
                if (to.magnitude > 1.35f && !p.Arrived)
                {
                    if (!inspectWitnessed && p.Heard && p.NoiseLoudness > 12f)
                    {
                        toInspect.Clear();
                        Investigate(p.NoisePosition, "oye algo fuerte mientras revisa");
                    }
                    return;
                }
                inspectArrived = true;
                Speed = 0f;
                Facing = Goal;
                inspectTimer = 0f;
                return;
            }

            inspectTimer += dt;
            float needed = inspectWitnessed ? 0.55f : d.InspectSeconds;
            if (inspectTimer < needed) return;

            bool hadEvidence = inspectJustified || Patterns.Suspects(Goal) || (Adaptation != null && Adaptation.HasHideoutEvidence(Goal));
            Adaptation?.MarkHideoutInspected(Goal);

            bool sure = inspectWitnessed || p.HiddenShowsLight || (p.SeesPrey && p.PreyId == p.HiddenId);
            if (p.SmellsHidden && (sure || (hadEvidence && RollHideout(Goal, Difficulty.HideoutFindChance, random))))
            {
                TargetId = p.HiddenId;
                Unmasked = p.HiddenId;
                hit = true;
                toInspect.Clear();
                Stop(d.HitRecoverSeconds, inspectWitnessed ? "saca a quien vio esconderse" : p.HiddenShowsLight ? "ve luz dentro" : "encuentra a quien se escondía");
                Do(CreatureAction.Strike);
                return;
            }

            Patterns.NoteEmpty(Goal);
            if (toInspect.Count > 0)
            {
                Vector3 next = toInspect[0];
                toInspect.RemoveAt(0);
                BeginInspect(next, witnessed: false, "revisa otro escondite con señales");
                return;
            }

            Wander("el escondite parece vacío");
        }

        private Vector3? FindNearestHideout(Vector3 near, float radius)
        {
            Vector3? best = null;
            float bestDist = radius;
            foreach (var h in habitat.Hideouts)
            {
                if (Mathf.Abs(h.y - near.y) > 1.5f) continue;
                float dist = Vector3.Distance(h, near);
                if (dist >= bestDist) continue;
                bestDist = dist;
                best = h;
            }
            return best;
        }

        private void Stop(float seconds, string reason)
        {
            Enter(CreatureState.Recover, reason);
            Speed = 0f;
            Facing = null;
            recoverFor = seconds;
        }

        public override void OnStunned()
        {
            if (State != CreatureState.Recover) // un segundo dardo no cambia lo que estaba haciendo
                wokeCalm = State is CreatureState.Feed or CreatureState.Roam or CreatureState.Investigate or CreatureState.Inspect or CreatureState.Retreat;
            hit = false;
            sniffing = false;
            recoverFor = 0f;
            base.OnStunned();
        }

        protected override void HandleStrikeResolved(bool landed)
        {
            Unmasked = null;
            hit = landed;
        }

        // ---------------- Percepción ----------------

        private void Remember(in Percepts p)
        {
            if (!p.SeesPrey) return;
            lastSeenAt = p.PreyPosition;
            TargetId = p.PreyId;
        }

        private void RememberBlood(in Percepts p)
        {
            if (!p.SmellsBlood || (bloody && (p.BloodPosition - blood).sqrMagnitude < 1f)) return;
            bloody = true;
            visited = false;
            blood = p.BloodPosition;
            bloodSince = clock;
        }

        private bool Notices(in Percepts p)
        {
            if (Moves(p) && p.Certain) Alert(p, "ha visto moverse a alguien");
            else if (p.Heard) Investigate(p.NoisePosition, $"oye algo ({p.NoiseLoudness:0.0})");
            else if (p.SeesPrey && !Bored(p)) Investigate(p.PreyPosition, "le llega un olor");
            else if (p.LightFrom.HasValue) Investigate(p.LightFrom.Value, "la están alumbrando");
            else return false;
            return true;
        }

        // ---------------- Transiciones ----------------

        private void Feed(in Percepts p, string reason)
        {
            Enter(CreatureState.Feed, reason);
            Facing = null;
            Goal = p.Self;
            Speed = 0f;
            if (bloody && (p.Self - blood).sqrMagnitude < 9f) visited = true;
            feedFor = Mathf.Lerp(d.FeedSeconds.x, d.FeedSeconds.y, (float)random.NextDouble());
        }

        private void Wander(string reason)
        {
            bool toBlood = bloody && !visited && clock - bloodSince >= d.BloodDelay;
            Enter(CreatureState.Roam, toBlood ? "huele sangre" : reason);
            Facing = null;
            toInspect.Clear();
            Speed = d.RoamSpeed;
            if (toBlood) Goal = blood;
            else if (habitat.Rounds.Count > 0)
            {
                int next = random.Next(habitat.Rounds.Count);
                if (next == spot) next = (next + 1) % habitat.Rounds.Count;
                // De varias al azar, la que más usan. Sin nada aprendido, la primera.
                float best = Patterns.Interest(habitat.Rounds[next]);
                for (int i = 0; i < 3 && Patterns.Escapes > 0; i++)
                {
                    int other = random.Next(habitat.Rounds.Count);
                    float interest = Patterns.Interest(habitat.Rounds[other]);
                    if (other == spot || interest <= best) continue;
                    best = interest;
                    next = other;
                }
                spot = next;
                Goal = habitat.Rounds[next];
            }
        }

        private void Investigate(Vector3 at, string reason)
        {
            Enter(CreatureState.Investigate, reason);
            Facing = null;
            Goal = at;
            Speed = d.InvestigateSpeed;
            sniffing = false;
            sniffed = 0f;
        }

        private void Alert(in Percepts p, string reason)
        {
            Enter(CreatureState.Alert, reason);
            Remember(p);
            Facing = lastSeenAt;
            Speed = 0f;
            sniffing = false;
            boredUntil = -1f;
            toInspect.Clear();
            Do(CreatureAction.Screech);
        }

        private void Chase(string reason)
        {
            Enter(CreatureState.Chase, reason);
            Facing = null;
            unseenFor = 0f;
            Goal = lastSeenAt;
            Speed = d.ChaseSpeed;
        }

        private void Search(Vector3 at, string reason, bool lost = false)
        {
            toInspect.Clear();
            ambushLeft = 0f;
            Vector3 where = at;
            var tactic = lost ? Patterns.Choose(at, Mathf.Max(d.InspectRadius, 6f), out where) : HuntTactic.Habit;
            if (tactic == HuntTactic.CutOff)
            {
                Investigate(where, "se adelanta: siempre salen por ahí");
                return;
            }
            if (tactic == HuntTactic.Hideouts && (Adaptation == null || !Adaptation.IsHideoutOnCooldown(where)))
            {
                BeginInspect(where, witnessed: false, "recuerda dónde se esconden");
                return;
            }
            if (tactic == HuntTactic.Ambush)
            {
                Enter(CreatureState.Search, "les espera donde más pasan");
                Facing = null;
                lastSeenAt = Goal = where;
                Speed = d.InvestigateSpeed;
                ambushLeft = Patterns.AmbushSeconds();
                return;
            }
            if (Adaptation != null && d.InspectRadius > 0f)
                Adaptation.GetSuspiciousHideouts(at, d.InspectRadius, toInspect, d.Adaptation.MaxHideoutsPerSearch);
            if (toInspect.Count > 0)
            {
                Vector3 first = toInspect[0];
                toInspect.RemoveAt(0);
                BeginInspect(first, witnessed: false, "registra un escondite con pistas");
                return;
            }
            Enter(CreatureState.Search, reason);
            Facing = null;
            lastSeenAt = at;
            Goal = at;
            Speed = d.InvestigateSpeed;
        }

        /// <summary>Se aleja a cuatro patas lejos de donde atacó: deja margen para reanimar y vuelve luego a acechar.</summary>
        private void Leave(in Percepts p, string reason, float duration)
        {
            Enter(CreatureState.Retreat, reason);
            Facing = null;
            toInspect.Clear();
            retreatFor = duration;
            Speed = d.RetreatSpeed;
            Goal = p.Self;
            float far = float.NegativeInfinity;
            foreach (var r in habitat.Rounds)
            {
                float away = Mathf.Min(Vector3.Distance(r, p.Self), 30f) + (float)random.NextDouble() * 6f;
                if (away <= far) continue;
                far = away;
                Goal = r;
            }
        }

        private Vector3 Around(float reach)
        {
            float a = (float)random.NextDouble() * Mathf.PI * 2f, r = reach * Mathf.Sqrt((float)random.NextDouble());
            return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }
    }
}
