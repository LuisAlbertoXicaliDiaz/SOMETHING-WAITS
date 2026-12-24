using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>
    /// Residente: ocupa una zona que crece mientras no haya energía. Dentro oye hasta los pasos, cierra las puertas y golpea con el
    /// brazo grande, lento y anunciado. Fuera de ella no persigue: salir de su zona es la forma de librarse.
    /// </summary>
    public sealed class ResidentBrain : CreatureBrain
    {
        private readonly ResidentDefinition d;
        private readonly CreatureHabitat habitat;
        private readonly System.Random random, looks;

        private float clock, grown, pause, unseenFor, nextLunge, heardAt = float.NegativeInfinity, nextSeal, quietFor, nextLook, noiseGrowth, outsideFor;
        private Vector3 home, lastSeenAt, lastNoiseAt;
        private bool settled, powered, hit, sealPending, wokeCalm, retreatingAfterHit;

        public ResidentBrain(ResidentDefinition definition, CreatureHabitat habitat, int seed)
        {
            d = definition;
            this.habitat = habitat;
            random = new System.Random(seed);
            Acceleration = 9f;
            Braking = 12f;
            looks = new System.Random(seed ^ 0x100C);
            InitAdaptation(d, habitat, seed);
        }

        // Salida completa: acumula ruidos fuertes y, si puede, revienta la pared.
        public enum WallStage : byte { Inside, Breaking, Loose }
        private readonly Queue<float> loud = new();
        private float stageAt, nextExit, lastLoud = float.NegativeInfinity;
        private bool wallBorn, returning, fedOutside;

        /// <summary>Dentro de la pared, reventándola o suelta. Siempre dentro si no vive en la pared.</summary>
        public WallStage Stage { get; private set; }

        public Vector3 Home => home;
        public float Radius => Mathf.Lerp(d.StartRadius, d.GrownRadius, grown / d.GrowSeconds) * (powered ? d.PoweredShare : 1f) + noiseGrowth;

        private bool IsMine(Vector3 point, float margin = 0f)
        {
            Vector3 to = point - home;
            return Mathf.Abs(to.y) < 2.5f && new Vector2(to.x, to.z).magnitude <= Radius + margin;
        }

        /// <summary>Le incumbe: está en su zona o a un paso, o lo tiene encima mientras sigue en casa.</summary>
        private bool Concerns(Vector3 point, Vector3 self) =>
            Stage == WallStage.Loose || IsMine(point, d.Leash) || (IsMine(self, d.Leash) && Vector3.Distance(point, self) <= d.PersonalSpace);

        protected override void Think(float dt, in Percepts sensed)
        {
            clock += dt;
            Percepts p = sensed;
            if (p.InWalls)
            {
                // Dentro de la pared está ciego: sabe dónde hay alguien mientras lo oiga y un momento después.
                if (p.Heard) heardAt = clock;
                if (clock - heardAt > d.WallMemorySeconds) p.SeesPrey = p.Certain = p.WallReach = false;
                p.InLight = false;
                p.LightFrom = null;
            }
            powered = p.Powered;
            if (!powered) grown = Mathf.Min(d.GrowSeconds, grown + dt);
            if (!settled)
            {
                settled = true;
                home = Closest(p.Self);
                Dormant(p, "hace suyo este sitio");
            }
            // Usuario, 2026-12-15: un ruido fuerte cerca de su zona la agranda; con silencio vuelve poco a poco a su tamaño.
            if (p.Heard && p.NoiseLoudness >= d.HearingThreshold * d.LoudNoiseFactor && IsMine(p.NoisePosition, d.LoudNoiseReach) && !IsMine(p.NoisePosition))
                noiseGrowth = Mathf.Min(d.NoiseGrowthMax, noiseGrowth + d.NoiseGrowth);
            else noiseGrowth = Mathf.Max(0f, noiseGrowth - d.NoiseGrowthDecay * dt);
            Lair = new Vector4(home.x, home.y, home.z, Radius);
            quietFor = p.Heard || p.SeesPrey || p.InLight ? 0f : quietFor + dt;
            if (ThinkWall(p)) return;

            switch (State)
            {
                case CreatureState.Listen:
                    if (Notices(p)) break;
                    pause -= dt;
                    if (clock >= nextLook)
                    {
                        // Quieto, pero no mirando siempre a la misma pared.
                        nextLook = clock + Mathf.Lerp(d.LookSeconds.x, d.LookSeconds.y, (float)looks.NextDouble());
                        float a = (float)looks.NextDouble() * Mathf.PI * 2f;
                        Facing = p.Self + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3f;
                    }
                    if (pause > 0f) break;
                    if (quietFor >= d.MoveHouseSeconds) MoveHouse(p);
                    else Patrol("recorre su zona");
                    break;
                case CreatureState.Roam:
                    if (!Notices(p) && p.Arrived) Dormant(p, "se funde con la pared");
                    break;
                case CreatureState.Investigate:
                    if (p.Certain && Concerns(p.PreyPosition, p.Self)) Alert(p, "hay alguien en su casa");
                    else if (p.Heard && IsMine(p.NoisePosition)) Goal = p.NoisePosition;
                    else if (p.SeesPrey && Concerns(p.PreyPosition, p.Self)) Goal = p.PreyPosition;
                    else if (p.Arrived) Search(p.Self, "aquí había algo");
                    break;
                case CreatureState.Alert:
                    Speed = 0f;
                    if (p.SeesPrey) { lastSeenAt = p.PreyPosition; TargetId = p.PreyId; }
                    Facing = lastSeenAt;
                    if (SecondsInState >= d.AlertSeconds) Chase("a por quien ha entrado");
                    break;
                case CreatureState.Chase: ThinkChase(dt, p); break;
                case CreatureState.Attack: ThinkAttack(p); break;
                case CreatureState.Recover:
                    Speed = 0f;
                    if (SecondsInState < (hit ? d.HitRecoverSeconds : d.MissRecoverSeconds)) break;
                    if (wokeCalm)
                    {
                        // No iba detrás de nadie: no hay último sitio que registrar, y no sale de su zona.
                        wokeCalm = false;
                        if (!Notices(p)) GoHome("se despierta y vuelve a su sitio");
                    }
                    else if (hit) RetreatAfterHit(p); // D-08: no remata y se aleja del lugar del golpe aunque esté en su base
                    else if (p.SeesPrey) Chase("otra vez");
                    else Search(lastSeenAt, "desencaja el puño y busca");
                    break;
                case CreatureState.Search:
                    if (Notices(p)) break;
                    if (SecondsInState >= d.SearchSeconds) GoHome("no encuentra a nadie");
                    else if (p.Arrived) Goal = lastSeenAt + Around(3.5f);
                    break;
                case CreatureState.Retreat:
                    if (!retreatingAfterHit && SecondsInState > 4f && Notices(p)) break;
                    if (retreatingAfterHit && SecondsInState > 10f && Notices(p)) { retreatingAfterHit = false; break; }
                    if (p.Arrived && (!retreatingAfterHit || SecondsInState > 1.2f))
                    {
                        retreatingAfterHit = false;
                        Dormant(p, "vuelve a su sitio");
                    }
                    break;
            }
        }

        /// <summary>Lo que decide sobre salir entera y volver. Devuelve si este instante ya está decidido.</summary>
        private bool ThinkWall(in Percepts p)
        {
            wallBorn |= p.InWalls;
            if (!wallBorn) return false;
            switch (Stage)
            {
                case WallStage.Inside:
                    if (p.Heard && p.NoiseLoudness >= d.HearingThreshold * d.LoudNoiseFactor && IsMine(p.NoisePosition, d.Leash) && clock - lastLoud >= d.FullExitNoiseGap)
                    {
                        lastLoud = clock;
                        loud.Enqueue(clock);
                        lastNoiseAt = p.NoisePosition;
                    }
                    while (loud.Count > 0 && clock - loud.Peek() > d.FullExitWindow) loud.Dequeue();
                    if (loud.Count < d.FullExitNoises || clock < nextExit || !p.WallDoor.HasValue
                        || State is CreatureState.Attack or CreatureState.Recover || retreatingAfterHit) return false;
                    loud.Clear();
                    Stage = WallStage.Breaking;
                    stageAt = clock;
                    Enter(CreatureState.Alert, "se harta del ruido y revienta la pared");
                    Speed = 0f;
                    Goal = p.WallDoor.Value;
                    Facing = null;
                    return true;
                case WallStage.Breaking:
                    if (clock - stageAt < d.FullExitWarnSeconds) return true;
                    Stage = WallStage.Loose;
                    stageAt = clock;
                    returning = fedOutside = sealPending = false;
                    lastSeenAt = lastNoiseAt;
                    Enter(CreatureState.Alert, "sale entera");
                    Do(CreatureAction.Screech);
                    return true;
            }

            // Suelta: caza como siempre hasta que se le acaba el rato, acierta o no le queda nadie a quien seguir.
            if (State == CreatureState.Recover)
            {
                if (hit) fedOutside = true;
                return false;
            }
            if (!returning)
            {
                bool idle = State is CreatureState.Listen or CreatureState.Roam or CreatureState.Retreat;
                if (!idle && (clock - stageAt < d.LooseSeconds || State == CreatureState.Attack)) return false;
                returning = true;
                retreatingAfterHit = false;
                Enter(CreatureState.Retreat, "vuelve a la pared");
                Goal = p.WallDoor ?? home;
            }
            else if (State != CreatureState.Retreat) Enter(CreatureState.Retreat, "sigue hacia la pared"); // la durmió un dardo por el camino
            Facing = null;
            Speed = d.ChaseSpeed * 0.85f;
            if (p.WallDoor is Vector3 door && (p.Arrived || (Goal - home).sqrMagnitude < 0.01f)) Goal = door;
            Vector3 left = Goal - p.Self;
            left.y = 0f;
            if (!p.WallDoor.HasValue || left.magnitude > 0.9f || (p.WallDoor.Value - Goal).magnitude > 1.5f) return true;
            Stage = WallStage.Inside;
            returning = false;
            nextExit = clock + d.FullExitCooldown;
            nextLunge = clock + d.WallCooldown;
            heardAt = float.NegativeInfinity;
            if (fedOutside) RetreatAfterHit(p);
            else Dormant(p, "vuelve a estar dentro");
            return true;
        }

        private void ThinkChase(float dt, in Percepts p)
        {
            if (sealPending)
            {
                sealPending = false;
                if (clock >= nextSeal && !wallBorn)
                {
                    nextSeal = clock + d.SealCooldown;
                    Do(CreatureAction.SealDoors);
                }
            }
            if (p.SeesPrey)
            {
                unseenFor = 0f;
                TargetId = p.PreyId;
                lastSeenAt = p.PreyPosition;
            }
            else
            {
                unseenFor += dt;
                if (p.Heard && IsMine(p.NoisePosition)) lastSeenAt = p.NoisePosition;
            }
            // Usuario, 2026-12-15: no se rinde justo en el borde; aún la sigue unos metros fuera antes de volver.
            if (!Concerns(lastSeenAt, p.Self))
            {
                outsideFor += dt;
                Vector3 away = lastSeenAt - home;
                away.y = 0f;
                if (outsideFor >= d.OutsideChaseSeconds || away.magnitude > Radius + d.Leash + d.OutsideChaseLimit)
                {
                    GoHome("se ha ido de su zona");
                    return;
                }
            }
            else outsideFor = 0f;
            Vector3 cutGoal = default;
            if (p.SeesPrey && p.PreyDistance > d.AttackDistance && Adaptation != null &&
                Adaptation.TryGetInterceptGoal(p.Self, p.PreyPosition, out cutGoal) && IsMine(cutGoal, d.Leash))
                Goal = cutGoal;
            else if (!p.SeesPrey && Adaptation != null && Adaptation.TryContinueIntercept(p.Self, out cutGoal) && IsMine(cutGoal, d.Leash))
                Goal = cutGoal;
            else
                Goal = lastSeenAt;
            Speed = (IsMine(p.Self) ? HuntSpeed : Mathf.Min(HuntSpeed, d.OutsideSpeed)) * (powered ? d.PoweredSpeed : 1f) * (p.InWalls ? d.WallSpeed : 1f);
            if (p.InWalls ? p.WallReach && clock >= nextLunge : p.SeesPrey && p.PreyDistance <= d.AttackDistance)
            {
                Enter(CreatureState.Attack, "levanta el brazo");
                Speed = 0f;
                Facing = p.PreyPosition;
                Do(CreatureAction.WindUp);
            }
            else if (unseenFor >= d.LoseSightSeconds || (unseenFor > 0.5f && p.Arrived)) Search(lastSeenAt, "la pierde de vista");
        }

        private void ThinkAttack(in Percepts p)
        {
            // Apunta mientras levanta el brazo; después ya no corrige.
            if (p.SeesPrey && p.PreyId == TargetId) lastSeenAt = p.PreyPosition;
            if (p.InWalls)
            {
                Speed = 0f;
                if (p.SeesPrey && p.PreyId == TargetId && SecondsInState < d.WallAimSeconds) Facing = p.PreyPosition;
                if (SecondsInState < d.WallWindUpSeconds + LatencyGrace) return;
                nextLunge = clock + d.WallCooldown;
            }
            else if (!PrepareStrike(p, d, d.WindUpSeconds)) return;
            Speed = 0f;
            hit = false;
            Enter(CreatureState.Recover, "golpea");
            Do(CreatureAction.Strike);
        }

        public override void OnStunned()
        {
            if (State != CreatureState.Recover) // un segundo dardo no cambia lo que estaba haciendo
                wokeCalm = State is not (CreatureState.Alert or CreatureState.Chase or CreatureState.Attack or CreatureState.Search);
            hit = false;
            base.OnStunned();
        }

        protected override void HandleStrikeResolved(bool landed) => hit = landed;

        // ---------------- Transiciones ----------------

        /// <summary>Solo le importa lo que pasa en su zona. Lo que percibe fuera no le hace moverse.</summary>
        private bool Notices(in Percepts p)
        {
            if (p.Certain && p.SeesPrey && Concerns(p.PreyPosition, p.Self)) Alert(p, "ha visto a alguien en su casa");
            else if (p.Heard && (IsMine(p.NoisePosition) || Concerns(p.NoisePosition, p.Self) && Vector3.Distance(p.NoisePosition, p.Self) <= d.PersonalSpace)) Investigate(p.NoisePosition, $"nota pasos en las paredes ({p.NoiseLoudness:0.0})");
            else if (p.SeesPrey && Concerns(p.PreyPosition, p.Self)) Investigate(p.PreyPosition, "algo se mueve en su casa");
            else if (p.LightFrom is Vector3 light && Concerns(light, p.Self)) Investigate(light, "alguien la alumbra en su casa");
            else return false;
            return true;
        }

        private void Investigate(Vector3 at, string reason)
        {
            Enter(CreatureState.Investigate, reason);
            Facing = null;
            Goal = at;
            Speed = d.InvestigateSpeed * (powered ? d.PoweredSpeed : 1f);
        }

        private void Alert(in Percepts p, string reason)
        {
            Enter(CreatureState.Alert, reason);
            TargetId = p.PreyId;
            lastSeenAt = p.PreyPosition;
            Facing = p.PreyPosition;
            Speed = 0f;
            sealPending = true;
            Do(CreatureAction.Screech);
        }

        private float HuntSpeed => Stage == WallStage.Loose ? Mathf.Min(d.LooseSpeed, d.ChaseSpeed) : d.ChaseSpeed;

        private void Chase(string reason)
        {
            outsideFor = 0f;
            Enter(CreatureState.Chase, reason);
            Facing = null;
            unseenFor = 0f;
            Goal = lastSeenAt;
            Speed = HuntSpeed;
        }

        private void Search(Vector3 at, string reason)
        {
            Enter(CreatureState.Search, reason);
            Facing = null;
            lastSeenAt = at;
            Goal = at;
            Speed = d.InvestigateSpeed;
        }

        private void GoHome(string reason)
        {
            retreatingAfterHit = false;
            Enter(CreatureState.Retreat, reason);
            Facing = null;
            Goal = home;
            Speed = d.InvestigateSpeed;
        }

        /// <summary>Tras acertar un golpe (D-08), se aleja realmente del jugador derribado en vez de quedarse parado en casa.</summary>
        private void RetreatAfterHit(in Percepts p)
        {
            retreatingAfterHit = true;
            Enter(CreatureState.Retreat, "ya tiene lo suyo y se retira");
            Facing = null;
            Vector3 target = home;
            float bestDist = Vector3.Distance(home, p.Self);
            if (bestDist < 10f)
            {
                float bestScore = float.NegativeInfinity;
                foreach (var r in habitat.Rounds)
                {
                    float away = Vector3.Distance(r, p.Self);
                    if (away < 10f) continue;
                    // Prefiere un punto alejado entre 14 y 28 m para dejar respirar al derribado y reubicarse.
                    float score = -Mathf.Abs(away - 20f) + (float)random.NextDouble() * 4f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        target = r;
                    }
                }
                if (bestScore > float.NegativeInfinity) home = target;
            }
            Goal = target;
            Speed = d.ChaseSpeed * 0.85f;
        }

        private void Dormant(in Percepts p, string reason)
        {
            Enter(CreatureState.Listen, reason);
            Facing = null;
            Goal = p.Self;
            Speed = 0f;
            pause = Mathf.Lerp(d.DormantSeconds.x, d.DormantSeconds.y, (float)random.NextDouble());
        }

        private void Patrol(string reason)
        {
            Enter(CreatureState.Roam, reason);
            Facing = null;
            Speed = d.RoamSpeed;
            Goal = home + Around(Radius * 0.75f);
            float best = float.PositiveInfinity;
            foreach (var r in habitat.Rounds)
            {
                float score = (float)random.NextDouble() - 0.8f * Patterns.Interest(r); // ronda más por donde pasan
                if (!IsMine(r) || score >= best) continue;
                best = score;
                Goal = r;
            }
        }

        /// <summary>Nadie pasa por aquí: se lleva su zona a otra parte, y empieza pequeña.</summary>
        private void MoveHouse(in Percepts p)
        {
            quietFor = 0f;
            Vector3 old = home;
            float best = float.NegativeInfinity;
            foreach (var r in habitat.Rounds)
            {
                float away = Vector3.Distance(r, old), score = (float)random.NextDouble() * 20f - Mathf.Abs(away - 25f) + 18f * Patterns.Interest(r); // se instala donde hay gente
                if (away < 12f || score <= best) continue;
                best = score;
                home = r;
            }
            grown *= 0.5f;
            GoHome("se muda a otra parte del edificio");
        }

        /// <summary>El sitio más cercano, antes de su planta que de otra: justo encima o debajo puede haber uno más próximo en línea recta.</summary>
        private Vector3 Closest(Vector3 from)
        {
            Vector3 best = from;
            float near = float.PositiveInfinity;
            foreach (var r in habitat.Rounds)
            {
                float away = Vector3.Distance(r, from) + (Mathf.Abs(r.y - from.y) > 2.5f ? 1000f : 0f);
                if (away >= near) continue;
                near = away;
                best = r;
            }
            return best;
        }

        private Vector3 Around(float reach)
        {
            float a = (float)random.NextDouble() * Mathf.PI * 2f, r = reach * Mathf.Sqrt((float)random.NextDouble());
            return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }
    }
}
