using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>
    /// Cabrío: va de un sitio a otro comiendo, y mientras come nota poco. Cuando ve a alguien bala, baja la cabeza y embiste recto.
    /// Apartarse lo evita; si se estrella queda aturdido. La sangre de quien cae lo atrae, pero tarde y sin rematar (D-08).
    /// </summary>
    public sealed class GoatBrain : CreatureBrain
    {
        private readonly GoatDefinition d;
        private readonly CreatureHabitat habitat;
        private readonly System.Random random;

        private float clock, feedFor, unseenFor, recoverFor, bloodSince;
        private int charges, spot = -1;
        private bool settled, hit, bloody, visited;
        private Vector3 lastSeenAt, aim, started, blood;

        public GoatBrain(GoatDefinition definition, CreatureHabitat habitat, int seed)
        {
            d = definition;
            this.habitat = habitat;
            random = new System.Random(seed);
            Acceleration = 12f;
            Braking = 14f;
        }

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
                    if (p.SeesPrey && p.PreyDistance <= d.ChargeRange) Coil("baja la cabeza");
                    else Chase("busca por dónde embestir");
                    break;
                case CreatureState.Chase:
                    Remember(p);
                    unseenFor = p.SeesPrey ? 0f : unseenFor + dt;
                    if (!p.SeesPrey && p.Heard) lastSeenAt = p.NoisePosition;
                    Goal = lastSeenAt;
                    if (p.SeesPrey && p.PreyDistance <= d.ChargeRange && SecondsInState >= 0.4f) Coil("la tiene enfrente");
                    else if (unseenFor >= d.LoseSightSeconds || (unseenFor > 0.5f && p.Arrived)) Search(lastSeenAt, "la pierde de vista");
                    break;
                case CreatureState.Attack: ThinkCoil(p); break;
                case CreatureState.Pounce: ThinkCharge(p); break;
                case CreatureState.Recover:
                    Speed = 0f;
                    if (SecondsInState < recoverFor) break;
                    if (hit) Leave(p, "ya la ha tumbado");
                    else if (charges >= d.MaxCharges) Leave(p, "está agotado");
                    else if (p.SeesPrey) Chase("se revuelve");
                    else Search(lastSeenAt, "se ha perdido");
                    break;
                case CreatureState.Search:
                    if (Notices(p)) break;
                    if (SecondsInState >= d.SearchSeconds) Wander("se aburre de buscar");
                    else if (p.Arrived) Goal = lastSeenAt + Around(4f);
                    break;
                case CreatureState.Retreat:
                    if (SecondsInState >= d.RestSeconds) Wander("vuelve a tener hambre");
                    break;
            }
            if (State != CreatureState.Pounce) Rush = null;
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
            aim = lastSeenAt - p.Self;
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
                Stop(d.StunSeconds, "se estrella");
                Do(CreatureAction.Crash);
            }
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

        public override void OnStrikeResolved(bool landed) => hit = landed;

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
            Speed = d.RoamSpeed;
            if (toBlood) Goal = blood;
            else if (habitat.Rounds.Count > 0)
            {
                int next = random.Next(habitat.Rounds.Count);
                if (next == spot) next = (next + 1) % habitat.Rounds.Count;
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

        private void Search(Vector3 at, string reason)
        {
            Enter(CreatureState.Search, reason);
            Facing = null;
            lastSeenAt = at;
            Goal = at;
            Speed = d.InvestigateSpeed;
        }

        /// <summary>Se va lejos de donde ha golpeado: da tiempo a levantar a quien haya caído.</summary>
        private void Leave(in Percepts p, string reason)
        {
            Enter(CreatureState.Retreat, reason);
            Facing = null;
            Speed = d.InvestigateSpeed;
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
