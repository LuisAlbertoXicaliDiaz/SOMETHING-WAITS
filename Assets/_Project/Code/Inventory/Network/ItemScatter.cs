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
            requiredGeneratorCount = rules.RequiredGenerators;

            var itemSpecs = BuildItemSpecs();
            var candidates = BuildSpotCandidates();
            var fallback = layoutConfig != null ? layoutConfig.ToFallback() : null;

            var result = MissionLayoutPlan.Generate(itemSpecs, candidates, generators ?? Array.Empty<GeneratorCandidateInfo>(), rules, activeSeed, fallback);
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
            var specs = new MissionItemSpec[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var pickup = items[i];
                var role = pickup != null ? pickup.InitialRole : MissionItemRole.None;
                bool mandatory = (role & MissionItemRole.MandatoryRoles) != 0;
                var grants = MissionItemSpec.DefaultGrants(role);
                specs[i] = new MissionItemSpec(i, role, mandatory, grants);
            }
            return specs;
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
                string id = string.IsNullOrEmpty(s.Id) ? $"{s.Zone}_{i}" : s.Id;
                candidates[i] = new SpotCandidate(id, s.Zone, s.Floor, s.Surface, s.Position, requiredAccess, allowedRoles, s.NearGenerator);
            }
            return candidates;
        }
    }
}
