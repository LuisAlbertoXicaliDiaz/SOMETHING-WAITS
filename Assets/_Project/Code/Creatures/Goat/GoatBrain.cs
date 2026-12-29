using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>
    /// Cabrío: acecha, avisa, embiste en línea recta cuando tiene el camino libre y tras el ataque corre para reposicionarse antes de volver a cazar.
    /// Si ve entrar a alguien en un escondite lo recuerda y va directo a registrarlo; si no, solo inspecciona escondites
    /// con evidencia perceptible cercana (ruido, rastro, pérdida de vista o luz filtrada). Haberte visto o la luz son seguros;
    /// con las demás pistas puede que no dé contigo.
    /// </summary>
    public sealed class GoatBrain : CreatureBrain
    {
        private readonly GoatDefinition d;
        private readonly CreatureHabitat habitat;
        private readonly System.Random random;
        private readonly List<Vector3> toInspect = new();

        private float clock, feedFor, unseenFor, recoverFor, bloodSince, inspectTimer, retreatFor;
        private int charges, spot = -1;
        private bool settled, hit, bloody, visited, inspectArrived, inspectWitnessed, inspectJustified, wokeCalm;
        private Vector3 lastSeenAt, aim, started, blood;
        private float ambushLeft;

        public GoatBrain(GoatDefinition definition, CreatureHabitat habitat, int seed)
        {
            d = definition;
            this.habitat = habitat;
            random = new System.Random(seed);
            Acceleration = 12f;
            Braking = 14f;
            InitAdaptation(d, habitat, seed);
        }

        protected override bool MarksHideouts => true;

        protected override void Think(float dt, in Percepts p)
        {
            clock += dt;
            RememberBlood(p);
            if (!settled)
            {
                settled = true;
                Feed(p, "encuentra algo que comer");
            }
            switch (State)
            {
                case CreatureState.Feed:
                    if (p.SeesPrey && (p.Certain && p.PreyDistance <= d.FeedNotice * 1.5f || p.PreyDistance <= d.FeedNotice * 0.5f)) Alert(p, "levanta la cabeza: hay alguien");
                    else if (p.Heard && p.NoiseLoudness >= d.FeedHearing) Investigate(p.NoisePosition, $"deja de comer por un ruido ({p.NoiseLoudness:0.0})");
                    else if (SecondsInState >= feedFor) Wander("ya no queda nada aquí");
                    break;
                case CreatureState.Roam:
                    if (!Notices(p) && p.Arrived) Feed(p, "baja la cabeza a comer");
                    break;
                case CreatureState.Investigate:
                    if (p.Certain) Alert(p, "ha visto a alguien");
                    else if (p.Heard) Goal = p.NoisePosition;
                    else if (p.SeesPrey) Goal = p.PreyPosition;
                    else if (p.Arrived) Search(p.Self, "aquí sonaba algo");
                    break;
                case CreatureState.Alert:
                    Speed = 0f;
                    Remember(p);
                    Facing = lastSeenAt;
                    if (SecondsInState < d.AlertSeconds) break;
                    if (TryWitnessedHideoutIntercept(p)) break;
                    if (p.SeesPrey && p.PreyDistance <= d.ChargeRange && !p.LaneBlocked) Coil("baja la cabeza");
                    else Chase("busca por dónde embestir");
                    break;
                case CreatureState.Chase:
                    Remember(p);
                    if (TryWitnessedHideoutIntercept(p)) break;
                    unseenFor = p.SeesPrey ? 0f : unseenFor + dt;
                    if (!p.SeesPrey && p.Heard) lastSeenAt = p.NoisePosition;
                    Vector3 cutGoal = default;
                    if (p.SeesPrey && p.PreyDistance > d.ChargeRange && Adaptation != null &&
                        Adaptation.TryGetInterceptGoal(p.Self, p.PreyPosition, out cutGoal))
                        Goal = cutGoal;
                    else if (!p.SeesPrey && Adaptation != null && Adaptation.TryContinueIntercept(p.Self, out cutGoal))
                        Goal = cutGoal;
                    else
                        Goal = lastSeenAt;
                    // Con algo en medio no embiste: lo rodea hasta tenerla limpia. Si ya no puede acercarse más, lo intenta igual.
                    if (p.SeesPrey && p.PreyDistance <= d.ChargeRange && SecondsInState >= 0.4f && (!p.LaneBlocked || p.Arrived)) Coil("la tiene enfrente");
                    else if (unseenFor >= d.LoseSightSeconds || (unseenFor > 0.5f && p.Arrived)) Search(lastSeenAt, "la pierde de vista", lost: true);
                    break;
                case CreatureState.Inspect:
                    ThinkInspect(dt, p);
                    break;
                case CreatureState.Attack: ThinkCoil(p); break;
                case CreatureState.Pounce: ThinkCharge(p); break;
                case CreatureState.Recover:
                    Speed = 0f;
                    if (SecondsInState < recoverFor) break;
                    if (wokeCalm)
                    {
                        // No iba detrás de nadie: no hay último sitio donde buscar.
                        wokeCalm = false;
                        if (!Notices(p)) Wander("se despierta y sigue a lo suyo");
                    }
                    else if (hit) Leave(p, "se retira tras embestir", d.PostAttackRetreatSeconds);
                    else if (charges >= d.MaxCharges) Leave(p, "está agotado y se reposiciona", d.RestSeconds);
                    else if (TryWitnessedHideoutIntercept(p)) break;
                    else if (p.SeesPrey) Chase("se revuelve");
                    else Search(lastSeenAt, "se ha perdido", lost: true);
                    break;
                case CreatureState.Search:
                    if (Notices(p)) break;
                    if (toInspect.Count > 0)
                    {
                        BeginInspect(toInspect[0], witnessed: false, "revisa un escondite sospechoso");
                        toInspect.RemoveAt(0);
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
                    if (SecondsInState >= d.SearchSeconds) Wander("se aburre de buscar");
                    else if (p.Arrived) Goal = lastSeenAt + Around(4f);
                    break;
                case CreatureState.Retreat:
                    if (SecondsInState >= retreatFor) Wander("vuelve a acechar");
                    else if (p.Arrived) Speed = 0f;
                    break;
            }
            if (State != CreatureState.Pounce) Rush = null;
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
                hit = false;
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

        private void ThinkCoil(in Percepts p)
        {
            Speed = 0f;
            float seconds = d.CoilSeconds + LatencyGrace;
            if (SecondsInState < seconds * d.AimFraction)
            {
                Remember(p);
                Facing = lastSeenAt;
            }
            if (SecondsInState < seconds) return;
            if (TryWitnessedHideoutIntercept(p)) return;
            if (p.SeesPrey && p.LaneBlocked && !p.Arrived)
            {
                Chase("se ha puesto detrás de algo: lo rodea");
                return;
            }
            aim = LeadDodge(p.Self, lastSeenAt) - p.Self;
            aim.y = 0f;
            aim = aim.sqrMagnitude > 0.01f ? aim.normalized : Vector3.forward;
            started = p.Self;
            charges++;
            Enter(CreatureState.Pounce, "embiste");
            Facing = null;
            Rush = aim;
            Speed = d.ChargeSpeed;
            Do(CreatureAction.Leap);
        }

        private void ThinkCharge(in Percepts p)
        {
            if (p.SeesPrey)
            {
                Vector3 to = p.PreyPosition - p.Self;
                to.y = 0f;
                float along = Vector3.Dot(to, aim);
                if (along > -0.3f && along <= d.AttackDistance && (to - aim * along).magnitude <= d.ChargeHalfWidth)
                {
                    TargetId = p.PreyId;
                    hit = false;
                    Stop(d.HitRecoverSeconds, "cornea");
                    Do(CreatureAction.Strike);
                    return;
                }
            }
            if (p.Blocked)
            {
                if (p.SmellsHidden && p.SeesPrey && p.PreyId == p.HiddenId)
                {
                    TargetId = p.HiddenId;
                    Unmasked = p.HiddenId;
                    Stop(d.HitRecoverSeconds, "saca a quien vio esconderse");
                    Do(CreatureAction.Strike);
                    return;
                }
                Stop(d.SkidSeconds, "frena ante la pared");
            }
            else if (Vector3.Dot(lastSeenAt - p.Self, aim) < -d.OvershootDistance) Stop(d.SkidSeconds, "se ha pasado y se revuelve");
            else if (Vector3.Distance(started, p.Self) >= d.ChargeDistance || SecondsInState > 3f) Stop(d.SkidSeconds, "resbala y se para");
        }

        private void Stop(float seconds, string reason)
        {
            Enter(CreatureState.Recover, reason);
            Speed = 0f;
            Rush = null;
            hit = false;
            recoverFor = seconds;
        }

        public override void OnStunned()
        {
            if (State != CreatureState.Recover) // un segundo dardo no cambia lo que estaba haciendo
                wokeCalm = State is CreatureState.Feed or CreatureState.Roam or CreatureState.Investigate or CreatureState.Inspect or CreatureState.Retreat;
            hit = false;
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
            if (p.Certain) Alert(p, "ha visto a alguien");
            else if (p.Heard) Investigate(p.NoisePosition, $"oye algo ({p.NoiseLoudness:0.0})");
            else if (p.SeesPrey) Investigate(p.PreyPosition, "algo se mueve");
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
            charges = 0;
            if (bloody && (p.Self - blood).sqrMagnitude < 9f) visited = true;
            feedFor = Mathf.Lerp(d.FeedSeconds.x, d.FeedSeconds.y, (float)random.NextDouble());
        }

        private void Wander(string reason)
        {
            bool toBlood = bloody && !visited && clock - bloodSince >= d.BloodDelay;
            Enter(CreatureState.Roam, toBlood ? "huele sangre" : reason);
            Facing = null;
            charges = 0;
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
        }

        private void Alert(in Percepts p, string reason)
        {
            Enter(CreatureState.Alert, reason);
            Remember(p);
            Facing = lastSeenAt;
            Speed = 0f;
            charges = 0;
            toInspect.Clear();
            Do(CreatureAction.Screech);
        }

        private void Coil(string reason)
        {
            Enter(CreatureState.Attack, reason);
            Facing = lastSeenAt;
            Speed = 0f;
            Do(CreatureAction.Coil);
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

        /// <summary>Corre para reposicionarse lejos de donde atacó: deja margen para reanimar y vuelve luego a acechar.</summary>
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
