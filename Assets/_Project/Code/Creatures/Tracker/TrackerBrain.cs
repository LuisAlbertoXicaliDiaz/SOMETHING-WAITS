using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Rastreador: ronda → investiga ruidos → sigue rastros → avisa → persigue → golpea → se retira.
    /// No aprende entre encuentros (memoria y adaptación llegan en la Fase 4).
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

        public TrackerBrain(TrackerDefinition definition, IReadOnlyList<Vector3> territory, int seed)
        {
            d = definition;
            this.territory = territory;
            random = new System.Random(seed);
            lastVisit = new float[territory.Count];
            for (int i = 0; i < lastVisit.Length; i++) lastVisit[i] = -100f - (float)random.NextDouble() * 50f;
        }

        protected override void Think(float dt, in Percepts p)
        {
            clock += dt;
            if (roamIndex < 0) Roam(p, "empieza a rondar");

            switch (State)
            {
                case CreatureState.Roam: ThinkRoam(dt, p); break;
                case CreatureState.Investigate: ThinkInvestigate(p); break;
                case CreatureState.Track: ThinkTrack(dt, p); break;
                case CreatureState.Search: ThinkSearch(dt, p); break;
                case CreatureState.Alert: ThinkAlert(p); break;
                case CreatureState.Chase: ThinkChase(dt, p); break;
                case CreatureState.Attack: ThinkAttack(p); break;
                case CreatureState.Recover:
                    if (SecondsInState < d.RecoverSeconds) break;
                    if (p.SeesPrey) Chase(p, "falló y aún la ve");
                    else Search(p.Self, "falló y la perdió");
                    break;
                case CreatureState.Retreat:
                    if (SecondsInState >= d.RetreatSeconds) Roam(p, "termina la retirada");
                    else if (p.Arrived) Speed = 0f;
                    break;
            }
        }

        // ---------------- Estados ----------------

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
            if (p.Certain) Alert(p);
            else if (p.Heard && (p.NoiseLoudness >= noiseLoudness * 0.5f || SecondsInState > 2f)) Investigate(p);
            else if (p.SeesPrey) Glimpse(p);
            else if (p.Arrived) Search(p.Self, "no hay nada en el origen del ruido");
        }

        private void ThinkTrack(float dt, in Percepts p)
        {
            if (p.Certain)
            {
                Alert(p);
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
            else if (sinceTrail >= d.TrackGiveUpSeconds) Search(p.Self, "el rastro se acaba");
        }

        private void ThinkSearch(float dt, in Percepts p)
        {
            if (Notices(p)) return;
            if (SecondsInState >= d.SearchSeconds)
            {
                Roam(p, "no encuentra nada");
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
                Goal = p.PreyPosition;
                unseenFor = 0f;
                if (p.PreyDistance > d.AttackDistance) return;
                Enter(CreatureState.Attack, "a su alcance");
                Speed = 0f;
                Facing = p.PreyPosition;
                Do(CreatureAction.WindUp);
                return;
            }
            unseenFor += dt;
            if (p.Heard) Goal = p.NoisePosition;
            if (unseenFor < d.LoseSightSeconds && !p.Arrived) return;
            // Perdida de vista: lo suyo es el rastro.
            TrailCursor = double.NegativeInfinity;
            TrailScent = null;
            if (p.SmellsTrail) Track(p, "la pierde de vista y sigue su rastro");
            else if (p.Arrived) Search(p.Self, "la pierde de vista");
        }

        private void ThinkAttack(in Percepts p)
        {
            if (p.SeesPrey && p.PreyId == TargetId && SecondsInState < d.WindUpSeconds * 0.6f) Facing = p.PreyPosition;
            if (SecondsInState < d.WindUpSeconds) return;
            Enter(CreatureState.Recover, "golpea");
            Facing = null;
            Do(CreatureAction.Strike);
        }

        public override void OnStrikeResolved(bool hit)
        {
            if (!hit) return;
            // D-08: derriba y se aleja; no remata.
            Enter(CreatureState.Retreat, "ha derribado a una presa");
            Goal = Farthest(Goal);
            Speed = d.RetreatSpeed;
            ForgetTrail();
        }

        // ---------------- Transiciones ----------------

        /// <summary>Reacciones comunes de los estados tranquilos, por prioridad: vista, oído, olfato.</summary>
        private bool Notices(in Percepts p)
        {
            if (p.Certain) Alert(p);
            else if (p.Heard) Investigate(p);
            else if (p.SeesPrey) Glimpse(p);
            else if (p.SmellsTrail) Track(p, "encuentra un rastro");
            else return false;
            return true;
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
            Speed = d.ChaseSpeed;
            ForgetTrail();
        }

        /// <summary>No borra la última marca seguida: así no vuelve a recorrer en bucle un rastro ya agotado.</summary>
        private void Search(Vector3 around, string reason)
        {
            Enter(CreatureState.Search, reason);
            Facing = null;
            searchCenter = around;
            Goal = around;
            Speed = 0f;
            pause = 0.6f;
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
                float score = Mathf.Min(120f, clock - lastVisit[i]) - Vector3.Distance(territory[i], p.Self) * 1.2f + (float)random.NextDouble() * 40f;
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
