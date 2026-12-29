using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Observer
{
    /// <summary>
    /// Observador: elige a alguien desde lejos y se acerca solo cuando nadie lo mira. Si lo miran, no mueve ni un dedo;
    /// si lo alumbran de cerca el tiempo suficiente, huye. Mirarlo sin luz solo lo detiene un momento: luego ahoga las lámparas
    /// y viene de frente (usuario, 2026-12-23: quedarse sin linterna tiene que ser peligroso).
    /// Siempre va andando: no se teletransporta ni usa conductos, y los últimos metros los hace despacio.
    /// </summary>
    public sealed class ObserverBrain : CreatureBrain
    {
        private readonly ObserverDefinition d;
        private readonly CreatureHabitat habitat;
        private readonly System.Random random;
        private readonly float[] lastVisit;

        private float clock, hunger, held, burn, released, pause, nextSmother, veiledUntil = -1f, flankUntil = -1f, unlit;
        private bool bold; // ya no le importa que lo miren: solo lo para una luz
        private int roamIndex = -1, banished;
        private bool hasPrey;
        private Vector3 lastSeenAt;
        private CreatureState resume = CreatureState.Roam;

        public ObserverBrain(ObserverDefinition definition, CreatureHabitat habitat, int seed)
        {
            d = definition;
            this.habitat = habitat;
            random = new System.Random(seed);
            lastVisit = new float[habitat.Rounds.Count];
            for (int i = 0; i < lastVisit.Length; i++) lastVisit[i] = -60f * (float)random.NextDouble();
            Braking = 400f; // al mirarlo se para en seco
            Acceleration = 22f;
            nextSmother = d.SmotherCooldown * 0.5f;
            InitAdaptation(d, habitat, seed);
        }

        public override bool IsVeiled => clock < veiledUntil;
        /// <summary>Cuánto le falta para huir de la luz, 0–1 (depuración y pruebas).</summary>
        public float Burn01 => Mathf.Clamp01(burn / BurnLimit);
        /// <summary>Lo han mirado a oscuras demasiado tiempo: viene aunque lo miren.</summary>
        public bool IsBold => bold;
        /// <summary>Veces que lo han echado con luz.</summary>
        public int Banished => banished;
        private float BurnLimit => d.BurnSeconds * (1f + d.BurnResistance * banished);

        protected override void Think(float dt, in Percepts p)
        {
            clock += dt;
            if (roamIndex < 0) Roam(p, "busca desde dónde mirar");
            if (p.SeesPrey && p.Certain)
            {
                hasPrey = true;
                lastSeenAt = p.PreyPosition;
                TargetId = p.PreyId;
            }
            if (hasPrey && State != CreatureState.Retreat) hunger = Mathf.Min(1f, hunger + dt / d.HungerSeconds);
            if (State != CreatureState.Frozen) burn = Mathf.Max(0f, burn - dt * 0.4f);

            if (p.InLight)
            {
                bold = false;
                unlit = 0f;
            }
            else if (!p.Observed && !bold) unlit = Mathf.Max(0f, unlit - dt * 0.5f);

            // Huyendo ya no disimula. En cualquier otro momento, una mirada lo clava, salvo que ya haya perdido el miedo a que lo miren sin luz.
            if (p.Observed && !bold && State is not (CreatureState.Frozen or CreatureState.Retreat or CreatureState.Recover))
            {
                Freeze();
                return;
            }

            switch (State)
            {
                case CreatureState.Frozen: ThinkFrozen(dt, p); break;
                case CreatureState.Roam:
                    if (!p.Observed) bold = false;
                    ThinkRoam(dt, p);
                    break;
                case CreatureState.Investigate:
                    if (Notices(p)) break;
                    if (p.Heard) Goal = p.NoisePosition;
                    else if (p.Arrived) Search(p.Self, "aquí no hay nadie");
                    break;
                case CreatureState.Stalk: ThinkApproach(p); break;
                case CreatureState.Search: ThinkSearch(dt, p); break;
                case CreatureState.Attack:
                    if (!PrepareStrike(p, d, d.WindUpSeconds)) break;
                    Enter(CreatureState.Recover, "golpea");
                    Do(CreatureAction.Strike);
                    break;
                case CreatureState.Recover:
                    if (SecondsInState < d.RecoverSeconds) break;
                    if (hasPrey) Approach("falló");
                    else Search(p.Self, "falló y la perdió");
                    break;
                case CreatureState.Retreat:
                    if (SecondsInState >= d.FleeSeconds) Roam(p, "vuelve a mirar");
                    else if (p.Arrived) Speed = 0f;
                    break;
            }
        }

        // ---------------- Mirada ----------------

        private void Freeze()
        {
            resume = State == CreatureState.Attack ? CreatureState.Stalk : State;
            Enter(CreatureState.Frozen, "la están mirando");
            Speed = 0f;
            Facing = null;
            released = 0f;
        }

        private void ThinkFrozen(float dt, in Percepts p)
        {
            if (p.Observed)
            {
                released = 0f;
                held += dt;
                burn = p.InLight && p.ObserverDistance <= d.BurnDistance ? burn + dt : Mathf.Max(0f, burn - dt * 0.25f);
                if (burn >= BurnLimit)
                {
                    Flee(p.Self, "no aguanta la luz", true);
                    return;
                }
                if (p.InLight) return;
                unlit += dt;
                if (unlit >= d.PatienceSeconds) Embolden(p);
                return;
            }
            released += dt;
            if (released < d.ReleaseSeconds) return;
            bool longStare = held >= d.FlankAfterSeconds;
            if (released > 1f) held = 0f;
            if (hasPrey && longStare) Flank(p);
            else if (hasPrey) Approach("ya no la miran");
            else if (resume == CreatureState.Investigate)
            {
                Enter(CreatureState.Investigate, "sigue hacia el ruido");
                Speed = d.InvestigateSpeed;
            }
            else Roam(p, "ya no la miran");
        }

        /// <summary>Vigilarlo a oscuras no basta: pierde la paciencia, se lleva las luces si puede y viene de frente. Siempre avisa antes.</summary>
        private void Embolden(in Percepts p)
        {
            bold = true;
            held = 0f;
            if (clock >= nextSmother)
            {
                nextSmother = clock + d.SmotherCooldown;
                veiledUntil = clock + d.SmotherSeconds;
                Do(CreatureAction.Smother);
            }
            else Do(CreatureAction.Coil);
            // Si no la había visto, se guía por la mirada; si quien mira está escondido, sigue a lo suyo.
            if (p.SeesPrey) lastSeenAt = p.PreyPosition;
            else if (p.ObserverPosition.HasValue) lastSeenAt = p.ObserverPosition.Value;
            else if (!hasPrey)
            {
                Roam(p, "la miran a oscuras y no sabe quién");
                return;
            }
            hasPrey = true;
            Approach("la miran sin luz: ya no le importa");
            Speed = d.DarkSpeed;
        }

        /// <summary>Si la están mirando mientras viene, no corre: que dé tiempo a encender algo o a irse.</summary>
        private float Pace(in Percepts p, float speed) => bold && p.Observed ? Mathf.Min(speed, d.DarkSpeed) : speed;

        // ---------------- Estados ----------------

        private void ThinkRoam(float dt, in Percepts p)
        {
            if (Notices(p)) return;
            if (p.Heard)
            {
                Enter(CreatureState.Investigate, $"oye algo ({p.NoiseLoudness:0})");
                Goal = p.NoisePosition;
                Facing = null;
                Speed = d.InvestigateSpeed;
                return;
            }
            if (!p.Arrived && Speed > 0f) return;
            Speed = 0f;
            pause -= dt;
            if (pause <= 0f) Roam(p, "cambia de sitio");
        }

        /// <summary>
        /// Usuario, 2026-12-15: lo han tenido mucho rato a la vista. En cuanto apartan los ojos no avanza de frente:
        /// rodea deprisa a quien miraba y se planta a su espalda. Si se vuelve, lo encuentra en otro sitio.
        /// </summary>
        private void Flank(in Percepts p)
        {
            held = 0f;
            Enter(CreatureState.Stalk, "se cambia de sitio mientras no la miran");
            Vector3 away = lastSeenAt - p.Self;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, away) * (((int)(clock * 10f) & 1) == 0 ? 1f : -1f);
            Facing = null;
            Goal = lastSeenAt + (away + side * 0.6f).normalized * d.FlankDistance;
            Speed = d.FlankSpeed;
            flankUntil = clock + d.FlankSeconds;
        }

        // Ha aprendido que lo echan con luz: se queda justo fuera de su alcance y espera a que la apaguen. Si no la apagan, da la vuelta.
        private const float DarkWaitSeconds = 14f, DarkWaitEvery = 45f, OutOfReach = 1.5f;
        private float darkWaitUntil = -1f, nextDarkWait;

        /// <summary>Plantado al borde de la luz, esperando a que se apague (pruebas y depuración).</summary>
        public bool IsWaitingForTheDark => State == CreatureState.Stalk && clock < darkWaitUntil;

        private bool WaitsForTheDark(in Percepts p)
        {
            if (bold || !p.SeesPrey || p.PreyInDark || !Patterns.KnowsTheTorch)
            {
                darkWaitUntil = -1f; // la ha apagado: viene
                return false;
            }
            if (darkWaitUntil < 0f)
            {
                float edge = d.BurnDistance + OutOfReach;
                if (clock < nextDarkWait || p.PreyDistance > edge || p.PreyDistance < d.CloseDistance) return false;
                darkWaitUntil = clock + DarkWaitSeconds;
                nextDarkWait = darkWaitUntil + DarkWaitEvery;
            }
            lastSeenAt = p.PreyPosition;
            if (clock >= darkWaitUntil)
            {
                darkWaitUntil = -1f;
                Flank(p);
                return true;
            }
            Goal = p.Self;
            Speed = 0f;
            Facing = p.PreyPosition;
            return true;
        }

        private void ThinkApproach(in Percepts p)
        {
            if (clock < flankUntil && !p.Arrived && !(p.SeesPrey && p.PreyDistance <= d.AttackDistance)) return;
            flankUntil = -1f;
            if (WaitsForTheDark(p)) return;
            if (p.SeesPrey)
            {
                Goal = p.PreyPosition;
                Speed = Pace(p, p.PreyDistance < d.CloseDistance ? d.CloseSpeed : Mathf.Lerp(d.ApproachSpeed.x, d.ApproachSpeed.y, hunger));
                if (p.PreyDistance > d.AttackDistance) return;
                TargetId = p.PreyId;
                Enter(CreatureState.Attack, bold ? "a su alcance y sin luz que la pare" : "a su alcance y sin que la miren");
                Facing = p.PreyPosition;
                Speed = 0f;
                Do(CreatureAction.WindUp);
                return;
            }
            Goal = p.Heard ? p.NoisePosition : lastSeenAt;
            if (p.Heard) lastSeenAt = p.NoisePosition;
            Speed = Pace(p, Mathf.Lerp(d.ApproachSpeed.x, d.ApproachSpeed.y, hunger));
            if (!p.Arrived || SecondsInState <= 0.5f) return;
            if (Patterns.Choose(p.Self, 0f, out var where) is HuntTactic.CutOff or HuntTactic.Ambush)
            {
                // No busca a ciegas: va a mirar donde suelen aparecer.
                Enter(CreatureState.Investigate, "va a donde suelen aparecer");
                hasPrey = false;
                Goal = where;
                Facing = null;
                Speed = d.InvestigateSpeed;
            }
            else Search(p.Self, "la pierde de vista");
        }

        private void ThinkSearch(float dt, in Percepts p)
        {
            if (Notices(p)) return;
            if (p.Heard)
            {
                lastSeenAt = p.NoisePosition;
                Approach("la oye cerca");
                return;
            }
            if (SecondsInState >= d.SearchSeconds)
            {
                Roam(p, "la da por perdida");
                return;
            }
            if (!p.Arrived && Speed > 0f) return;
            Speed = 0f;
            pause -= dt;
            if (pause > 0f) return;
            pause = 1.6f;
            float a = (float)random.NextDouble() * Mathf.PI * 2f;
            Goal = lastSeenAt + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (2f + 3f * (float)random.NextDouble());
            Speed = d.RoamSpeed;
        }

        protected override void HandleStrikeResolved(bool hit)
        {
            Unmasked = null;
            if (hit) Flee(Goal, "ha derribado a una presa", false); // D-08: no remata
        }

        // ---------------- Transiciones ----------------

        private bool Notices(in Percepts p)
        {
            if (!p.Certain || !p.SeesPrey) return false;
            Approach("elige a alguien");
            return true;
        }

        private void Approach(string reason)
        {
            Enter(CreatureState.Stalk, reason);
            Facing = null;
            Goal = lastSeenAt;
            Speed = Mathf.Lerp(d.ApproachSpeed.x, d.ApproachSpeed.y, hunger);
        }

        private void Search(Vector3 around, string reason)
        {
            Enter(CreatureState.Search, reason);
            hasPrey = false;
            lastSeenAt = around;
            Goal = around;
            Facing = null;
            Speed = 0f;
            pause = 0.8f;
        }

        private void Flee(Vector3 from, string reason, bool burned)
        {
            Enter(CreatureState.Retreat, reason);
            if (burned)
            {
                banished++;
                Do(CreatureAction.Screech);
            }
            // Lejos, y sin pasar por delante de quien la echa.
            Vector3 threat = hasPrey ? lastSeenAt - from : Vector3.zero;
            hasPrey = false;
            hunger = burn = held = unlit = 0f;
            bold = false;
            Facing = null;
            Goal = from;
            float far = float.NegativeInfinity;
            foreach (var r in habitat.Rounds)
            {
                float k = Vector3.Distance(r, from);
                if (threat.sqrMagnitude > 1f && Vector3.Angle(threat, r - from) < 80f) k -= 200f;
                if (k <= far) continue;
                far = k;
                Goal = r;
            }
            Speed = d.FleeSpeed;
        }

        private void Roam(in Percepts p, string reason)
        {
            Enter(CreatureState.Roam, reason);
            hasPrey = false;
            unlit = 0f;
            Facing = null;
            hunger *= 0.5f;
            pause = Mathf.Lerp(d.RoamPause.x, d.RoamPause.y, (float)random.NextDouble());
            Speed = d.RoamSpeed;
            if (habitat.Rounds.Count == 0)
            {
                roamIndex = 0;
                Goal = p.Self;
                Speed = 0f;
                return;
            }
            int best = 0;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < habitat.Rounds.Count; i++)
            {
                if (i == roamIndex && habitat.Rounds.Count > 1) continue;
                float score = Mathf.Min(120f, clock - lastVisit[i]) - Vector3.Distance(habitat.Rounds[i], p.Self) + (float)random.NextDouble() * 50f + Patterns.RoamBonus(habitat.Rounds[i]);
                if (score <= bestScore) continue;
                bestScore = score;
                best = i;
            }
            roamIndex = best;
            lastVisit[best] = clock;
            Goal = habitat.Rounds[best];
        }
    }
}
