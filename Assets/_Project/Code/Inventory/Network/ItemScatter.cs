using System;
using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Sitios donde pueden aparecer los objetos. En cada partida el host sortea una distribución con semilla:
    /// saberse el mapa de memoria no basta. Si existe configuración variable (o roles por punto), valida que no haya
    /// bloqueos ni ciclos y selecciona también los generadores activos; si no, conserva el reparto clásico de Lab_01.
    /// </summary>
    public sealed class ItemScatter : MonoBehaviour, IMissionLayoutProvider
    {
        [Serializable]
        public struct Spot
        {
            public Vector3 Position;
            public string Zone;
            public bool Locked;
            public bool NearGenerator;

            [Header("Misión variable (opcional)")]
            public string Id;
            public int Floor;
            public string Surface;
            public MissionAccessFlags RequiredAccess;
            public MissionItemRole AllowedRoles;
        }

        [SerializeField] private NetworkPickup[] items = Array.Empty<NetworkPickup>();
        [SerializeField] private Spot[] spots = Array.Empty<Spot>();
        [Tooltip("Opcional: activa el reparto variable con validación anti-bloqueo, reintentos y respaldo.")]
        [SerializeField] private MissionLayoutConfig layoutConfig;
        [Tooltip("Zonas grandes que siempre reciben algún objeto opcional y un señuelo (p. ej. el muelle).")]
        [SerializeField] private string[] favoredZones = Array.Empty<string>();

        public IReadOnlyList<string> FavoredZones => favoredZones;

        private readonly Dictionary<NetworkPickup, Vector3> plan = new();
        private readonly HashSet<NetworkPickup> placedPickups = new();
        private bool planned;
        private bool generatorsResolved;
        private bool usesVariableLayout;
        private bool layoutValid = true;
        private bool usedFallback;
        private int activeSeed;
        private int activeGeneratorMask;
        private int requiredGeneratorCount;
        private string lastLayoutError = string.Empty;

        /// <summary>Las pruebas que necesitan los objetos en un sitio conocido lo desactivan.</summary>
        public static bool Enabled { get; set; } = true;
        /// <summary>Solo pruebas: semilla fija (null = al azar).</summary>
        public static int? SeedOverride { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOverrides()
        {
            Enabled = true;
            SeedOverride = null;
        }

        public IReadOnlyList<Spot> Spots => spots;
        public IReadOnlyList<NetworkPickup> Items => items;

        public bool UsesVariableLayout => usesVariableLayout;
        public bool LayoutValid => layoutValid;
        public bool UsedFallback => usedFallback;
        public int ActiveSeed => activeSeed;
        public int ActiveGeneratorMask => activeGeneratorMask;
        public int RequiredGeneratorCount => requiredGeneratorCount;
        public string LastLayoutError => lastLayoutError;
        public int RequiredFuses => requiredFuses;
        private int requiredFuses = 1;
        /// <summary>El host ya ha sorteado esta partida.</summary>
        public bool IsPlanned => planned;

        /// <summary>
        /// Devuelve las ubicaciones reales de los objetos obligatorios tras el reparto, para validar
        /// variaciones de partida con sus posiciones efectivas sin riesgo de bloqueo.
        /// </summary>
        public List<MandatoryItemPlacement> BuildRealMandatoryPlacements()
        {
            var result = new List<MandatoryItemPlacement>();
            if (items == null || spots == null) return result;

            for (int i = 0; i < items.Length; i++)
            {
                var pickup = items[i];
                if (pickup == null || pickup.Item == null) continue;
                var role = pickup.Item.EffectiveRole;
                bool mandatory = (role & MissionItemRole.MandatoryRoles) != 0 || role == MissionItemRole.CodeNote;
                if (!mandatory) continue;

                Vector3 pos = plan.TryGetValue(pickup, out var plannedPos) ? plannedPos : pickup.transform.position;
                int spotIdx = FindNearestSpotIndex(pos);
                string zone = spotIdx >= 0 ? spots[spotIdx].Zone : string.Empty;
                MissionAccessFlags extraAccess = spotIdx >= 0 ? spots[spotIdx].RequiredAccess : MissionAccessFlags.None;
                if (layoutConfig != null && !string.IsNullOrEmpty(zone))
                    extraAccess = layoutConfig.AccessOf(zone, extraAccess);
                if (string.IsNullOrEmpty(zone)) continue;

                result.Add(new MandatoryItemPlacement(pickup.name, zone, MissionItemSpec.DefaultGrants(role), extraAccess));
            }
            return result;
        }

        private int FindNearestSpotIndex(Vector3 position)
        {
            int best = -1;
            float bestSqr = float.PositiveInfinity;
            for (int i = 0; i < spots.Length; i++)
            {
                float sqr = (spots[i].Position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Hay un objeto de la misión sorteado a menos de <paramref name="radius"/> metros (para no ponerle otro encima).</summary>
        public bool NearPlanned(Vector3 position, float radius)
        {
            foreach (var p in plan.Values)
                if ((p - position).sqrMagnitude < radius * radius) return true;
            return false;
        }

        /// <summary>
        /// Solo host: asegura una única planificación determinista para la partida (objetos + generadores candidatos).
        /// Resuelve correctamente el orden de spawn de Netcode si un pickup aparece antes que LabMission.
        /// </summary>
        public bool ServerEnsureLayout(IReadOnlyList<GeneratorCandidateInfo> generators, int? seedOverride = null)
        {
            bool hasGenerators = generators != null && generators.Count > 0;
            if (planned && (generatorsResolved || !hasGenerators)) return layoutValid;

            bool replanForGenerators = planned && !generatorsResolved && hasGenerators;
            planned = true;
            if (hasGenerators) generatorsResolved = true;
            plan.Clear();
            if (!replanForGenerators) placedPickups.Clear();

            activeSeed = replanForGenerators
                ? activeSeed
                : (seedOverride ?? SeedOverride ?? UnityEngine.Random.Range(int.MinValue, int.MaxValue));
            usesVariableLayout = layoutConfig != null || HasVariableSpotMetadata() || hasGenerators;

            if (!usesVariableLayout)
            {
                PlanLegacy(activeSeed);
                return layoutValid;
            }

            var rules = layoutConfig != null ? layoutConfig.ToRules() : MissionLayoutRules.Default;
            if (!hasGenerators)
                rules.RequiredGenerators = 0;
            rules.FavoredZones = favoredZones;
            requiredGeneratorCount = rules.RequiredGenerators;

            var itemSpecs = BuildItemSpecs();
            var candidates = BuildSpotCandidates();
            var sources = WithRealAccess(generators);
            var fallback = layoutConfig != null ? layoutConfig.ToFallback() : null;

            var result = MissionLayoutPlan.Generate(itemSpecs, candidates, sources, rules, activeSeed, fallback);
            layoutValid = result.IsValid;
            usedFallback = result.UsedFallback;
            activeGeneratorMask = result.ActiveGeneratorMask;
            lastLayoutError = result.ErrorMessage;

            if (!result.IsValid)
            {
                Debug.LogError($"[ItemScatter] Distribución variable inválida (semilla {activeSeed}): {result.ErrorMessage}");
                return false;
            }

            if (result.UsedFallback)
                Debug.LogWarning($"[ItemScatter] Semilla {activeSeed}: {result.ErrorMessage}");

            var uniquePickups = new HashSet<NetworkPickup>();
            for (int i = 0; i < items.Length && i < result.ItemSpotIndices.Length; i++)
            {
                var pickup = items[i];
                int spotIndex = result.ItemSpotIndices[i];
                if (pickup == null || spotIndex < 0 || spotIndex >= spots.Length) continue;
                if (!uniquePickups.Add(pickup)) continue;
                var pos = spots[spotIndex].Position;
                plan[pickup] = pos;
                if (replanForGenerators && pickup.IsSpawned && !pickup.IsTaken)
                    pickup.ServerSetPlace(pos);
            }

            return true;
        }

        /// <summary>Solo host: sitio que le toca a este objeto en esta partida (una sola vez por objeto).</summary>
        public bool TryPlace(NetworkPickup item, out Vector3 position)
        {
            position = default;
            if (!Enabled || item == null) return false;
            if (!planned)
                ServerEnsureLayout(Array.Empty<GeneratorCandidateInfo>(), SeedOverride);
            if (!layoutValid) return false;
            if (!plan.TryGetValue(item, out position)) return false;
            if (!placedPickups.Add(item)) return false;
            return true;
        }

        private void PlanLegacy(int seed)
        {
            layoutValid = true;
            usedFallback = false;
            activeGeneratorMask = 0;
            requiredGeneratorCount = 0;
            lastLayoutError = string.Empty;

            var kinds = Array.ConvertAll(items, i => i != null ? i.InitialKind : default);
            var places = Array.ConvertAll(spots, s => new ScatterPlan.Place(s.Zone, s.Locked, s.NearGenerator));
            var chosen = ScatterPlan.Assign(kinds, places, seed);
            for (int i = 0; i < items.Length; i++)
                if (items[i] != null && chosen[i] >= 0) plan[items[i]] = spots[chosen[i]].Position;
        }

        private bool HasVariableSpotMetadata()
        {
            for (int i = 0; i < spots.Length; i++)
                if (spots[i].AllowedRoles != MissionItemRole.None || spots[i].RequiredAccess != MissionAccessFlags.None)
                    return true;
            return false;
        }

        private MissionItemSpec[] BuildItemSpecs()
        {
            var roles = new MissionItemRole[items.Length];
            for (int i = 0; i < items.Length; i++) roles[i] = items[i] != null ? items[i].InitialRole : MissionItemRole.None;
            var rules = layoutConfig != null ? layoutConfig.ItemsFor(MatchSetup.Difficulty) : MissionLayoutConfig.DefaultItems(MatchSetup.Difficulty);
            var specs = SpecsFor(roles, rules, out requiredFuses);
            return specs;
        }

        /// <summary>
        /// Qué es obligatorio y dónde puede ir cada objeto (D-20). Público y puro para probarlo en EditMode:
        /// las tarjetas de color siempre van dentro de un mueble, el vial en la nevera, el segundo fusible en un cuadro
        /// eléctrico y, si la dificultad lo pide, la tarjeta negra en la caja fuerte.
        /// </summary>
        public static MissionItemSpec[] SpecsFor(IReadOnlyList<MissionItemRole> roles, MissionLayoutConfig.DifficultyItems rules, out int fuses)
        {
            int fuseItems = 0;
            foreach (var r in roles) if (r == MissionItemRole.Fuse) fuseItems++;
            fuses = Mathf.Clamp(rules.Fuses, 1, Mathf.Max(1, fuseItems));
            var specs = new MissionItemSpec[roles.Count];
            int fuseIndex = 0;
            for (int i = 0; i < roles.Count; i++)
            {
                var role = roles[i];
                bool mandatory = (role & MissionItemRole.MandatoryRoles) != 0;
                string surface = null;
                switch (role)
                {
                    case MissionItemRole.BlueKeycard:
                    case MissionItemRole.GreenKeycard:
                        surface = SurfaceContainer;
                        break;
                    case MissionItemRole.YellowKeycard:
                        surface = SurfaceContainer;
                        mandatory = rules.YellowRequired;
                        break;
                    case MissionItemRole.Vial:
                        surface = SurfaceFridge;
                        break;
                    case MissionItemRole.Fuse:
                        if (fuseIndex > 0) surface = SurfacePanel;
                        mandatory = fuseIndex < fuses;
                        fuseIndex++;
                        break;
                    case MissionItemRole.BlackKeycard:
                        if (rules.BlackKeyInSafe) surface = SurfaceSafe;
                        break;
                    case MissionItemRole.CodeNote:
                        mandatory = true; // las cajas fuertes siempre guardan algo (usuario, 2026-12-24): tienen que poder abrirse
                        break;
                }
                specs[i] = new MissionItemSpec(i, role, mandatory, MissionItemSpec.DefaultGrants(role), surface);
            }
            return specs;
        }

        // Superficies de los sitios dentro de muebles (las pone el generador del laboratorio).
        public const string SurfaceContainer = "Contenedor";
        public const string SurfaceFridge = "Contenedor/Nevera";
        public const string SurfacePanel = "Contenedor/Cuadro";
        public const string SurfaceSafe = "Contenedor/CajaFuerte";

        /// <summary>Lo que de verdad hace falta para llegar a una zona, camino incluido.</summary>
        public MissionAccessFlags AccessOf(string zone, MissionAccessFlags declared) => layoutConfig != null ? layoutConfig.AccessOf(zone, declared) : declared;

        /// <summary>El punto existe en la escena pero no se sortea: el objeto no se alcanzaría.</summary>
        public bool IsUnused(string spotId) => layoutConfig != null && layoutConfig.IsUnused(spotId);

        private GeneratorCandidateInfo[] WithRealAccess(IReadOnlyList<GeneratorCandidateInfo> generators)
        {
            if (generators == null) return Array.Empty<GeneratorCandidateInfo>();
            var real = new GeneratorCandidateInfo[generators.Count];
            for (int i = 0; i < real.Length; i++)
            {
                var g = generators[i];
                real[i] = new GeneratorCandidateInfo(g.Index, g.Id, g.Zone, g.Floor, g.Position, AccessOf(g.Zone, g.RequiredAccess));
            }
            return real;
        }

        private SpotCandidate[] BuildSpotCandidates()
        {
            var candidates = new SpotCandidate[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                var requiredAccess = s.RequiredAccess != MissionAccessFlags.None
                    ? s.RequiredAccess
                    : (s.Locked ? MissionAccessFlags.RedKeycard : MissionAccessFlags.None);
                var allowedRoles = s.AllowedRoles != MissionItemRole.None
                    ? s.AllowedRoles
                    : (MissionItemRole.MandatoryRoles | MissionItemRole.Battery);
                requiredAccess = AccessOf(s.Zone, requiredAccess);
                string id = string.IsNullOrEmpty(s.Id) ? $"{s.Zone}_{i}" : s.Id;
                if (IsUnused(id)) allowedRoles = MissionItemRole.None; // se conserva el índice
                candidates[i] = new SpotCandidate(id, s.Zone, s.Floor, s.Surface, s.Position, requiredAccess, allowedRoles, s.NearGenerator);
            }
            return candidates;
        }
    }
}
