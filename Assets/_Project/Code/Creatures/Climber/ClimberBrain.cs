using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Climber
{
    /// <summary>
    /// Trepador: cruza el techo hasta donde nota pasos, espera quieto encima y, cuando tiene a alguien debajo, avisa y se deja caer
    /// donde calcula que estará. Acierte o no, se retira. Alumbrarlo lo ahuyenta; si falla, queda en el suelo, vendido.
    /// </summary>
    public sealed class ClimberBrain : CreatureBrain
    {
        private readonly ClimberDefinition d;
        private readonly CreatureHabitat habitat;
        private readonly System.Random random;
        private readonly float[] lastVisit;

        private float clock, pause, unseenFor, lightFor, nextDodge, dodgeUntil = -1f, nextAmbush, nextDuct, ductLeft, rumorAt = float.NegativeInfinity, spareUntil = float.NegativeInfinity;
        private Vector3 rumor, lastSeenAt, heading;
        private ulong? spared;
        private bool falling, inDuct, ductWarned;
        private int roamIndex = -1;

        public ClimberBrain(ClimberDefinition definition, CreatureHabitat habitat, int seed)
        {
            d = definition;
            this.habitat = habitat;
            random = new System.Random(seed);
            lastVisit = new float[habitat.Rounds.Count];
            for (int i = 0; i < lastVisit.Length; i++) lastVisit[i] = -60f - 60f * (float)random.NextDouble();
            Acceleration = 12f;
            Braking = 20f;
            nextDuct = d.DuctCooldown * 0.5f;
            InitAdaptation(d, habitat, seed);
        }

        /// <summary>A quién no puede atacar todavía (pruebas y depuración).</summary>
        public ulong? Spared => clock < spareUntil ? spared : null;

        protected override void Think(float dt, in Percepts p)
        {
            clock += dt;
            if (roamIndex < 0) Roam(p, "recorre el techo");
            if (p.SeesPrey) Note(p.PreyPosition);
            else if (p.Heard) Note(p.NoisePosition);

            bool hanging = State is CreatureState.Roam or CreatureState.Listen or CreatureState.Investigate or CreatureState.Stalk || (State == CreatureState.Pounce && !falling);
            lightFor = hanging && p.InLight ? lightFor + dt : Mathf.Max(0f, lightFor - dt * 0.5f);
            if (hanging && lightFor >= (State == CreatureState.Pounce ? d.LightSecondsCoiled : d.LightSeconds))
            {
                nextAmbush = clock + d.AmbushCooldown;
                Retreat(p.Self, "no soporta la luz");
                Do(CreatureAction.Screech);
                return;
            }
            if (hanging && State != CreatureState.Pounce && p.InLight && lightFor >= d.DodgeLightSeconds && clock >= nextDodge)
            {
                Dodge(p);
                return;
            }
            if (clock < dodgeUntil && !p.Arrived && State is CreatureState.Stalk or CreatureState.Investigate or CreatureState.Roam or CreatureState.Listen) return;

            switch (State)
            {
                case CreatureState.Roam:
                    if (!Notices(p) && p.Arrived) Perch(p, "se queda colgado, esperando");
                    break;
                case CreatureState.Listen:
                    if (Notices(p)) break;
                    pause -= dt;
                    if (pause <= 0f && !TakeDuct(p)) Roam(p, "aquí no viene nadie");
                    break;
                case CreatureState.Investigate:
                    if (p.Certain) Stalk(p, "la tiene debajo");
                    else if (p.Heard) Goal = p.NoisePosition;
                    else if (p.SeesPrey) Goal = p.PreyPosition;
                    else if (p.Arrived) Perch(p, "espera encima del ruido");
                    break;
                case CreatureState.Stalk: ThinkStalk(dt, p); break;
                case CreatureState.Pounce: ThinkPounce(p); break;
                case CreatureState.Recover:
                    if (SecondsInState >= d.GroundedSeconds) Retreat(p.Self, "se rehace y trepa");
                    break;
                case CreatureState.Retreat:
                    if (SecondsInState >= d.RetreatSeconds) { if (!TakeDuct(p)) Roam(p, "vuelve a rondar"); }
                    else if (p.Arrived) Speed = 0f;
                    break;
                case CreatureState.Duct: ThinkDuct(dt, p); break;
            }
        }

        private void Note(Vector3 at)
        {
            rumor = at;
            rumorAt = clock;
        }

        // ---------------- Emboscada ----------------

        private void ThinkStalk(float dt, in Percepts p)
        {
            if (!p.SeesPrey)
            {
                unseenFor += dt;
                Goal = p.Heard ? p.NoisePosition : lastSeenAt + Vector3.ClampMagnitude(heading, 3f) * 0.8f;
                if (unseenFor < d.LoseSightSeconds) return;
                // Si ya sabe por dónde salen, va a colgarse encima.
                if (Patterns.Choose(lastSeenAt, 0f, out var where) is HuntTactic.CutOff or HuntTactic.Ambush) Investigate(where, "va a esperarla donde suele pasar");
                else Perch(p, "la pierde: espera donde la vio");
                return;
            }
            unseenFor = 0f;
            Follow(dt, p);
            TargetId = p.PreyId;
            bool mercy = Spared == p.PreyId;
            // Se adelanta por el techo a donde va (usuario, 2026-12-15): cae delante, no detrás.
            Vector3 ahead = p.PreyPosition + Vector3.ClampMagnitude(heading, 5f) * d.StalkLeadSeconds;
            Goal = ahead;
            Speed = mercy && p.PreyDistance < d.SpareDistance ? 0f : d.StalkSpeed;
            Vector3 toAhead = ahead - p.Self;
            toAhead.y = 0f;
            bool overhead = p.PreyDistance <= d.OverheadDistance || (heading.sqrMagnitude > 0.25f && toAhead.magnitude <= d.OverheadDistance && p.PreyDistance <= d.OverheadDistance * 3f);
            if (mercy || clock < nextAmbush || !p.Certain || !overhead) return;
            Enter(CreatureState.Pounce, "encima: se descuelga");
            falling = false;
            Do(CreatureAction.Coil);
        }

        /// <summary>
        /// Usuario, 2026-12-15: si lo alumbran no espera a quemarse: corre por el techo hacia un lado, fuera del haz, y sigue
        /// acechando desde allí. Si lo vuelven a alumbrar enseguida, huye como siempre.
        /// </summary>
        private void Dodge(in Percepts p)
        {
            Vector3 from = p.LightFrom ?? (p.SeesPrey ? p.PreyPosition : p.Self - Vector3.forward);
            Vector3 beam = p.Self - from;
            beam.y = 0f;
            beam = beam.sqrMagnitude > 0.01f ? beam.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, beam) * (random.NextDouble() < 0.5 ? 1f : -1f);
            lightFor = 0f;
            nextDodge = clock + d.DodgeCooldown;
            dodgeUntil = clock + 1.6f;
            Goal = p.Self + (side + beam * 0.3f).normalized * d.DodgeDistance;
            Facing = null;
            Speed = d.RetreatSpeed;
            Note(Goal);
            Do(CreatureAction.Screech);
        }

        private void Follow(float dt, in Percepts p)
        {
            Vector3 moved = p.PreyPosition - lastSeenAt;
            if (moved.sqrMagnitude < 4f) heading = Vector3.Lerp(heading, Vector3.ClampMagnitude(moved / Mathf.Max(dt, 0.01f), 6f), 1f - Mathf.Exp(-9f * dt));
            lastSeenAt = p.PreyPosition;
        }

        private void ThinkPounce(in Percepts p)
        {
            if (!falling)
            {
                bool aiming = p.SeesPrey && p.PreyId == TargetId && SecondsInState < d.WarnSeconds * d.AimFraction;
                if (aiming)
                {
                    Follow(0.02f, p);
                    Goal = p.PreyPosition;
                    Speed = p.PreyDistance > 0.3f ? d.StalkSpeed : 0f;
                }
                else Speed = 0f;
                if (SecondsInState < d.WarnSeconds + LatencyGrace) return;
                falling = true;
                float ahead = d.WarnSeconds * (1f - d.AimFraction) + LatencyGrace + d.FallSeconds;
                Vector3 aim = lastSeenAt + heading * ahead - p.Self;
                aim.y = 0f;
                aim = Vector3.ClampMagnitude(aim, d.MaxLead);
                Goal = p.Self + aim;
                Facing = null;
                Speed = aim.magnitude / d.FallSeconds;
                Acceleration = 200f;
                Do(CreatureAction.Leap);
                return;
            }
            if (SecondsInState < d.WarnSeconds + LatencyGrace + d.FallSeconds) return;
            Acceleration = 12f;
            Speed = 0f;
            nextAmbush = clock + d.AmbushCooldown;
            Enter(CreatureState.Recover, "cae");
            Do(CreatureAction.Strike);
        }

        public override void OnStunned()
        {
            falling = false;
            base.OnStunned();
        }

        protected override void HandleStrikeResolved(bool hit)
        {
            if (!hit) return;
            spared = TargetId;
            spareUntil = clock + d.SpareSeconds;
            Retreat(Goal, "ha derribado a una presa"); // D-08: no remata
        }

        // ---------------- Transiciones ----------------

        private bool Notices(in Percepts p)
        {
            if (p.Certain && p.SeesPrey) Stalk(p, "ha visto a alguien debajo");
            else if (p.Heard) Investigate(p.NoisePosition, $"nota vibraciones ({p.NoiseLoudness:0})");
            else if (p.SeesPrey) Investigate(p.PreyPosition, "algo se mueve debajo");
            else return false;
            return true;
        }

        private void Investigate(Vector3 at, string reason)
        {
            Enter(CreatureState.Investigate, reason);
            Goal = at;
            Facing = null;
            Speed = d.InvestigateSpeed;
        }

        private void Stalk(in Percepts p, string reason)
        {
            Enter(CreatureState.Stalk, reason);
            TargetId = p.PreyId;
            lastSeenAt = Goal = p.PreyPosition;
            heading = Vector3.zero;
            unseenFor = 0f;
            Facing = null;
            Speed = d.StalkSpeed;
        }

        private void Perch(in Percepts p, string reason)
        {
            Enter(CreatureState.Listen, reason);
            Goal = p.Self;
            Speed = 0f;
            Facing = null;
            pause = Mathf.Lerp(d.PerchSeconds.x, d.PerchSeconds.y, (float)random.NextDouble());
        }

        private void Retreat(Vector3 from, string reason)
        {
            Enter(CreatureState.Retreat, reason);
            falling = false;
            lightFor = 0f;
            Acceleration = 14f;
            Facing = null;
            Speed = d.RetreatSpeed;
            Goal = from;
            float best = float.PositiveInfinity;
            foreach (var r in habitat.Rounds)
            {
                float k = Mathf.Abs(Vector3.Distance(r, from) - 22f) + 5f * (float)random.NextDouble();
                if (k >= best) continue;
                best = k;
                Goal = r;
            }
        }

        private void Roam(in Percepts p, string reason)
        {
            Enter(CreatureState.Roam, reason);
            Facing = null;
            Acceleration = 12f;
            Speed = d.RoamSpeed;
            if (habitat.Rounds.Count == 0)
            {
                roamIndex = 0;
                Goal = p.Self;
                return;
            }
            bool warm = clock - rumorAt < d.RumorSeconds;
            int best = 0;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < habitat.Rounds.Count; i++)
            {
                if (i == roamIndex && habitat.Rounds.Count > 1) continue;
                Vector3 at = habitat.Rounds[i];
                float score = Mathf.Min(120f, clock - lastVisit[i]) - Vector3.Distance(at, p.Self) * 1.4f + (float)random.NextDouble() * 25f + Patterns.RoamBonus(at);
                if (warm) score -= Vector3.Distance(at, rumor) * 3f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = i;
            }
            roamIndex = best;
            lastVisit[best] = clock;
            Goal = habitat.Rounds[best];
        }

        // ---------------- Conductos ----------------

        /// <summary>Se mete por una rejilla y sale cerca de donde notó actividad por última vez. No sabe dónde estáis.</summary>
        private bool TakeDuct(in Percepts p)
        {
            if (clock < nextDuct || habitat.Ducts.Count < 2) return false;
            int from = Nearest(p.Self, -1);
            if (Vector3.Distance(habitat.Ducts[from], p.Self) > 18f) return false;
            int to = Nearest(clock - rumorAt < d.RumorSeconds ? rumor : habitat.Ducts[random.Next(habitat.Ducts.Count)], from);
            nextDuct = clock + d.DuctCooldown;
            Enter(CreatureState.Duct, "busca una rejilla");
            Facing = null;
            inDuct = ductWarned = false;
            Goal = habitat.Ducts[from];
            DuctExit = habitat.Ducts[to];
            Speed = d.InvestigateSpeed;
            return true;
        }

        private int Nearest(Vector3 point, int except)
        {
            int best = except == 0 ? 1 : 0;
            for (int i = 0; i < habitat.Ducts.Count; i++)
                if (i != except && Vector3.Distance(habitat.Ducts[i], point) < Vector3.Distance(habitat.Ducts[best], point)) best = i;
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
            Perch(new Percepts { Self = DuctExit }, "sale por una rejilla");
        }
    }
}
