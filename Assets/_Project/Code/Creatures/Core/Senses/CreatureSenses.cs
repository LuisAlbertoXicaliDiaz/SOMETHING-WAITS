using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Vista, oído y olfato de una criatura, en el host. Es la única puerta entre el mundo y sus decisiones:
    /// convierte cuerpos, ruidos y rastros en <see cref="Percepts"/> tras comprobar distancia, ángulo y obstáculos.
    /// </summary>
    public sealed class CreatureSenses
    {
        private const float CompanyRadius = 8f;
        private static readonly RaycastHit[] Hits = new RaycastHit[24];

        private readonly CreatureDefinition definition;
        private readonly Transform root, head;
        private readonly Dictionary<ulong, float> attention = new();
        private readonly List<ulong> keys = new();
        private readonly Dictionary<ulong, float> lastSeen = new();
        private readonly Dictionary<ulong, float> hideouts = new(); // hasta cuándo recuerda dónde se metió
        private readonly HashSet<ulong> hiddenBefore = new();
        private readonly Dictionary<IFlareLight, float> flareAttractUntil = new();
        private readonly List<(Vector3 at, float time)> blood = new();
        private readonly HashSet<ulong> bleeding = new();
        private float clock;

        private bool heard;
        private Vector3 noisePosition;
        private float noiseLoudness;

        public CreatureSenses(CreatureDefinition definition, Transform root, Transform head)
        {
            this.definition = definition;
            this.root = root;
            this.head = head;
        }

        public float AttentionOn(ulong prey) => attention.TryGetValue(prey, out float a) ? a : 0f;

        /// <summary>Llega un ruido del mundo. Se guarda solo el más fuerte y solo su lugar: no quién lo hizo.</summary>
        public void Hear(in Stimulus stimulus, IStimulusAttenuation attenuation)
        {
            // Descarta lo inaudible antes de lanzar rayos.
            if (attenuation.Perceived(stimulus, head.position) < definition.HearingThreshold) return;
            int walls = Obstacles(stimulus.Position + Vector3.up * 0.8f, head.position);
            float loudness = SenseRules.Loudness(stimulus, head.position, walls, attenuation, definition);
            if (loudness < definition.HearingThreshold || (heard && loudness <= noiseLoudness)) return;
            heard = true;
            noisePosition = stimulus.Position;
            noiseLoudness = loudness;
        }

        /// <summary>Dentro de un conducto no ve ni huele; lo que oiga se pierde.</summary>
        public Percepts Blind()
        {
            heard = false;
            return new Percepts { Self = root.position };
        }

        public Percepts Sense(float dt, CreatureBrain brain, bool arrived, bool inWalls = false)
        {
            var p = new Percepts { Self = root.position, Arrived = arrived };
            Look(dt, brain, ref p);
            if (!inWalls) FeelLight(ref p);
            SniffHideout(ref p);
            SniffBlood(ref p);
            if (heard)
            {
                p.Heard = true;
                p.NoisePosition = noisePosition;
                p.NoiseLoudness = noiseLoudness;
                heard = false;
            }
            if (!inWalls && !p.SeesPrey && !p.Heard && !p.InLight) SeeDistantFlare(ref p);
            Smell(brain, ref p);
            return p;
        }

        private void Look(float dt, CreatureBrain brain, ref Percepts p)
        {
            clock += dt;
            keys.Clear();
            keys.AddRange(attention.Keys);
            foreach (ulong k in keys) attention[k] = Mathf.Max(0f, attention[k] - definition.AttentionDecay * dt);

            float best = float.NegativeInfinity;
            foreach (var prey in PreyRegistry.All)
            {
                if (prey.IsHidden && hiddenBefore.Add(prey.PreyId))
                {
                    bool watched = AttentionOn(prey.PreyId) >= 0.6f && lastSeen.TryGetValue(prey.PreyId, out float at) && clock - at <= definition.WitnessSeconds;
                    hideouts[prey.PreyId] = watched ? clock + definition.HideoutMemorySeconds : 0f;
                }
                else if (!prey.IsHidden) hiddenBefore.Remove(prey.PreyId);
                if (!prey.CanBeHunted) continue;
                if (prey.IsHidden)
                {
                    if (hideouts[prey.PreyId] <= clock && SeesLeakedLight(prey)) hideouts[prey.PreyId] = clock + definition.HideoutMemorySeconds;
                    if (hideouts[prey.PreyId] <= clock) continue;
                    // No la ve: recuerda dónde se ha metido y va a por ella.
                    attention[prey.PreyId] = 1.4f;
                    Vector3 spot = prey.Feet - root.position;
                    spot.y = 0f;
                    if (1.4f - spot.magnitude * 0.05f <= best) continue;
                    best = 1.4f - spot.magnitude * 0.05f;
                    p.SeesPrey = p.Certain = true;
                    p.PreyId = prey.PreyId;
                    p.PreyPosition = prey.Feet;
                    p.PreyDistance = spot.magnitude;
                    p.PreyInHideout = true;
                    continue;
                }
                Vector3 flat = prey.Feet - root.position;
                flat.y = 0f;
                float angle = Vector3.Angle(new Vector3(root.forward.x, 0f, root.forward.z), flat);
                float gain = SenseRules.AttentionPerSecond(flat.magnitude, angle, prey.Visibility, definition);
                if (gain <= 0f || !CanSee(prey)) continue;
                bool dark = !prey.TryGetBeam(out _, out _, out _);
                if (dark) gain *= definition.DarkAttention;
                float a = Mathf.Min(1.4f, AttentionOn(prey.PreyId) + (gain + definition.AttentionDecay) * dt);
                attention[prey.PreyId] = a;
                lastSeen[prey.PreyId] = clock;
                float score = a - flat.magnitude * 0.05f;
                if (brain.SparedPrey == prey.PreyId) score -= 2f; // antes cualquier otra
                if (brain.FixedPrey == prey.PreyId) score += 4f;
                if (score <= best) continue;
                best = score;
                p.SeesPrey = true;
                p.Certain = a >= 1f;
                p.PreyId = prey.PreyId;
                p.PreyPosition = prey.Feet;
                p.PreyDistance = flat.magnitude;
                p.PreyInHideout = false;
                p.PreyInDark = dark;
            }
            if (!p.SeesPrey) return;
            p.PreyReading = ReadableNote.ServerIsReading(p.PreyId);
            foreach (var other in PreyRegistry.All)
                p.OtherPreyNear |= other.PreyId != p.PreyId && other.CanBeHunted && !other.IsHidden && (other.Feet - p.PreyPosition).sqrMagnitude < CompanyRadius * CompanyRadius;
        }

        /// <summary>¿Recuerda haberla visto meterse donde está ahora?</summary>
        public bool KnowsHideout(ulong prey) => hideouts.TryGetValue(prey, out float until) && until > clock;

        public bool CanSee(IPrey prey) => prey.IsHidden ? KnowsHideout(prey.PreyId) :
            HasLineOfSight(head.position, prey.Eyes, prey.Root) || HasLineOfSight(head.position, prey.Feet + Vector3.up * 0.5f, prey.Root);

        private bool HasLineOfSight(Vector3 from, Vector3 to, Transform ignore = null) =>
            !SteamCloudRegistry.BlocksLineOfSight(from, to) && Obstacles(from, to, ignore) == 0;

        /// <summary>Luz que sale por la rendija de un escondite, si mira hacia allí y no hay nada en medio.</summary>
        private bool SeesLeakedLight(IPrey prey)
        {
            if (!prey.TryGetBeam(out _, out _, out _)) return false;
            Vector3 to = prey.Eyes - head.position;
            return to.magnitude <= definition.LeakedLightDistance && Vector3.Angle(root.forward, new Vector3(to.x, 0f, to.z)) <= definition.ViewHalfAngle
                && HasLineOfSight(head.position, prey.Eyes, prey.Root);
        }

        /// <summary>Una linterna o una bengala encendida le da de lleno: nota la luz, nunca quién la lleva.</summary>
        private void FeelLight(ref Percepts p)
        {
            foreach (var prey in PreyRegistry.All)
            {
                if (!IsLitBy(prey)) continue;
                p.InLight = true;
                p.LightFrom = prey.Feet;
                return;
            }
            Vector3 body = definition.BodyFollowsHead ? head.position : root.position + Vector3.up * 0.9f;
            var flares = FlareLightRegistry.All;
            for (int i = 0; i < flares.Count; i++)
            {
                var flare = flares[i];
                if (flare == null || !flare.IsBurning) continue;
                Vector3 at = flare.Position;
                if (Vector3.Distance(at, body) > flare.LightRadius) continue;
                if (Obstacles(at, body, flare.IgnoreRoot) != 0) continue;
                p.InLight = true;
                p.LightFrom = at;
                return;
            }
        }

        /// <summary>Contrapartida de la bengala: si ve la llama roja a lo lejos (y el vapor no la tapa), puede ir a investigar ese punto.</summary>
        private void SeeDistantFlare(ref Percepts p)
        {
            var flares = FlareLightRegistry.All;
            if (flares.Count == 0) return;
            Vector3 flatForward = new Vector3(root.forward.x, 0f, root.forward.z);
            if (flatForward.sqrMagnitude < 1e-4f) flatForward = Vector3.forward;
            for (int i = 0; i < flares.Count; i++)
            {
                var flare = flares[i];
                if (flare == null || !flare.IsBurning) continue;
                if (flareAttractUntil.TryGetValue(flare, out float until) && clock < until) continue;
                Vector3 at = flare.Position;
                Vector3 flat = at - root.position;
                flat.y = 0f;
                float dist = flat.magnitude;
                if (dist > flare.AttractRadius || dist <= flare.LightRadius * 0.65f) continue;
                if (Vector3.Angle(flatForward, flat) > definition.ViewHalfAngle) continue;
                if (!HasLineOfSight(head.position, at, flare.IgnoreRoot)) continue;
                flareAttractUntil[flare] = clock + Mathf.Max(0.5f, flare.AttractCooldown);
                p.Heard = true;
                p.NoisePosition = at;
                p.NoiseLoudness = Mathf.Max(definition.HearingThreshold + 2f, 12f);
                return;
            }
        }

        /// <summary>
        /// ¿La tiene alguien a la vista? Cuenta estar dentro de su campo de visión sin nada en medio, y lo bastante cerca o alumbrada.
        /// </summary>
        public bool IsObserved(bool veiled, out float distance) => IsObserved(veiled, out distance, out _);

        public bool IsObserved(bool veiled, out float distance, out Vector3? from)
        {
            from = null;
            distance = float.PositiveInfinity;
            if (definition.ObservedDistance <= 0f) return false;
            float naked = veiled ? definition.ObservedInDarkDistance : definition.ObservedDistance;
            Vector3 up = Vector3.up * (head.position.y - root.position.y), side = root.right * 0.28f;
            foreach (var prey in PreyRegistry.All)
            {
                if (!prey.CanWatch) continue;
                Vector3 eyes = prey.Eyes;
                float apart = Vector3.Distance(eyes, root.position + up * 0.6f);
                if (apart >= distance || apart > Mathf.Max(naked, definition.LitDistance)) continue;
                if (apart > naked && !IsLitBy(prey)) continue;
                if (!Glimpsed(root.position + up) && !Glimpsed(root.position + up * 0.55f) && !Glimpsed(root.position + up * 0.75f + side) && !Glimpsed(root.position + up * 0.75f - side)) continue;
                distance = apart;
                from = prey.CanBeHunted && !prey.IsHidden ? prey.Feet : null;

                bool Glimpsed(Vector3 point) =>
                    Vector3.Angle(prey.Gaze, point - eyes) <= definition.ObserverHalfAngle && Obstacles(eyes, point, prey.Root) == 0;
            }
            return !float.IsPositiveInfinity(distance);
        }

        private bool IsLitBy(IPrey prey)
        {
            if (!prey.TryGetBeam(out var origin, out var direction, out float halfAngle)) return false;
            Vector3 body = definition.BodyFollowsHead ? head.position : root.position + Vector3.up * 0.9f, to = body - origin;
            return to.magnitude <= definition.LitDistance && Vector3.Angle(direction, to) <= halfAngle * 0.7f && Obstacles(origin, body, prey.Root) == 0;
        }

        /// <summary>Recuerda dónde ha caído alguien (olor), no quién ni si sigue allí.</summary>
        private void SniffBlood(ref Percepts p)
        {
            if (definition.BloodRadius <= 0f) return;
            blood.RemoveAll(b => clock - b.time > definition.BloodSeconds);
            foreach (var prey in PreyRegistry.All)
            {
                if (!prey.Root.TryGetComponent(out IVitals vitals)) continue;
                if (!vitals.IsDowned) bleeding.Remove(prey.PreyId);
                else if (bleeding.Add(prey.PreyId)) blood.Add((prey.Feet, clock));
            }
            float best = definition.BloodRadius;
            foreach (var b in blood)
            {
                float away = Vector3.Distance(b.at, root.position);
                if (away >= best) continue;
                best = away;
                p.SmellsBlood = true;
                p.BloodPosition = b.at;
            }
        }

        private void SniffHideout(ref Percepts p)
        {
            foreach (var prey in PreyRegistry.All)
            {
                if (!prey.IsHidden || !prey.CanBeHunted || (prey.Feet - root.position).sqrMagnitude > 1.7f * 1.7f) continue;
                p.SmellsHidden = true;
                p.HiddenId = prey.PreyId;
                p.HiddenShowsLight = prey.TryGetBeam(out _, out _, out _);
                return;
            }
        }

        private void Smell(CreatureBrain brain, ref Percepts p)
        {
            var trails = TrailService.Instance;
            if (trails == null) return;
            if (!trails.Field.TryFind(root.position, definition.SmellRadius, Time.timeAsDouble, trails.Settings.LifetimeSeconds,
                    brain.TrailCursor, brain.TrailScent, out var mark)) return;
            p.SmellsTrail = true;
            p.TrailPosition = mark.Position;
            p.TrailTime = mark.Time;
            p.TrailScent = mark.Scent;
        }

        /// <summary>Obstáculos sólidos entre dos puntos, sin contar los cuerpos de jugadores ni el propio.</summary>
        private int Obstacles(Vector3 from, Vector3 to, Transform ignore = null)
        {
            Vector3 d = to - from;
            float length = d.magnitude;
            if (length < 0.05f) return 0;
            int n = Physics.RaycastNonAlloc(from, d / length, Hits, length, ~0, QueryTriggerInteraction.Ignore), count = 0;
            for (int i = 0; i < n; i++)
            {
                var t = Hits[i].collider.transform;
                if (t.IsChildOf(root) || (ignore != null && t.IsChildOf(ignore))) continue;
                if (Hits[i].collider is CharacterController) continue;
                count++;
            }
            return count;
        }
    }
}
