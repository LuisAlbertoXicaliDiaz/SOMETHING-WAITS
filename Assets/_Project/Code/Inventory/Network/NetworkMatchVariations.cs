using System;
using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Aplica en el host las variaciones por partida (atajos encadenados, rejillas atornilladas y luces fundidas)
    /// usando la misma semilla de <see cref="ItemScatter"/> tras colocar los objetos y validando con sus
    /// posiciones reales. Puertas/rejillas sincronizan su estado y visual (<see cref="LockedVisual"/>) mediante
    /// <see cref="NetworkDoor.IsLocked"/>; las luces fundidas se replican en <see cref="deadLightsMask"/>
    /// para clientes y reconexiones.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkMatchVariations : NetworkBehaviour, IMatchVariationApplier
    {
        [Serializable]
        public struct SerializedEdge
        {
            public string Id;
            public string FromZone;
            public string ToZone;
            public MissionAccessFlags BaseRequiredAccess;
            public bool IsMainAccess;
            public bool IsProtectedD19;
        }

        [Serializable]
        public struct DoorVariationSlot
        {
            public string Id;
            public VariationKind Kind;
            public string EdgeId;
            public string Zone;
            public NetworkDoor Door;
        }

        [Serializable]
        public struct LightVariationSlot
        {
            public string Id;
            public string Zone;
            public PoweredLights Light;
        }

        [SerializeField] private MatchVariationConfig config;
        [SerializeField] private ItemScatter scatter;
        [SerializeField] private string startZone = "Seguridad";
        [SerializeField] private string[] allZones = Array.Empty<string>();
        [SerializeField] private string[] missionGoalZones = Array.Empty<string>();
        [SerializeField] private SerializedEdge[] topologyEdges = Array.Empty<SerializedEdge>();
        [SerializeField] private DoorVariationSlot[] doorSlots = Array.Empty<DoorVariationSlot>();
        [SerializeField] private LightVariationSlot[] lightSlots = Array.Empty<LightVariationSlot>();

        private readonly NetworkVariable<int> deadLightsMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> appliedSeed = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public static bool Enabled { get; set; } = true;
        public static NetworkMatchVariations Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Enabled = true;
            Instance = null;
        }

        public int AppliedSeed => appliedSeed.Value;
        public int DeadLightsMask => deadLightsMask.Value;
        public MatchVariationResult LastResult { get; private set; }
        public IReadOnlyList<DoorVariationSlot> DoorSlots => doorSlots;
        public IReadOnlyList<LightVariationSlot> LightSlots => lightSlots;
        public IReadOnlyList<SerializedEdge> TopologyEdges => topologyEdges;
        public MatchVariationConfig Config => config;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;
            deadLightsMask.OnValueChanged += OnDeadLightsChanged;
            ApplyDeadLights(deadLightsMask.Value);
        }

        public override void OnNetworkDespawn()
        {
            deadLightsMask.OnValueChanged -= OnDeadLightsChanged;
            if (Instance == this) Instance = null;
            base.OnNetworkDespawn();
        }

        private void OnDeadLightsChanged(int previous, int current) => ApplyDeadLights(current);

        private void ApplyDeadLights(int mask)
        {
            if (lightSlots == null) return;
            for (int i = 0; i < lightSlots.Length && i < 31; i++)
            {
                var light = lightSlots[i].Light;
                if (light != null) light.SetDead((mask & (1 << i)) != 0);
            }
        }

        /// <summary>
        /// Solo host: resuelve y aplica las variaciones para la semilla del reparto actual.
        /// Si <see cref="ItemScatter.Enabled"/> está desactivado (pruebas con mapa fijo), no altera nada.
        /// </summary>
        public bool ServerApplyVariations(int seed)
        {
            if (!IsServer) return false;
            if (!Enabled || !ItemScatter.Enabled)
            {
                ServerClearVariations();
                return true;
            }
            return ServerApplyForSeed(seed, overridePlacements: null);
        }

        /// <summary>Solo host (y pruebas): resuelve y aplica variaciones para una semilla concreta.</summary>
        public bool ServerApplyForSeed(int seed, IReadOnlyList<MandatoryItemPlacement> overridePlacements = null)
        {
            if (!IsServer) return false;
            var result = ResolveForSeed(seed, overridePlacements);
            LastResult = result;
            appliedSeed.Value = seed;

            if (!result.IsValid || result.UsedFallback)
            {
                ServerClearVariations();
                return false;
            }

            var lockedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < result.ChainedShortcutIds.Length; i++) lockedIds.Add(result.ChainedShortcutIds[i]);
            for (int i = 0; i < result.BoltedGrateIds.Length; i++) lockedIds.Add(result.BoltedGrateIds[i]);

            for (int i = 0; i < doorSlots.Length; i++)
            {
                var door = doorSlots[i].Door;
                if (door == null) continue;
                bool shouldLock = lockedIds.Contains(doorSlots[i].Id);
                if (shouldLock && door.IsOpen) door.ServerSetOpen(false);
                door.ServerSetLocked(shouldLock);
            }

            var deadIds = new HashSet<string>(result.DeadLightIds, StringComparer.OrdinalIgnoreCase);
            int mask = 0;
            for (int i = 0; i < lightSlots.Length && i < 31; i++)
            {
                if (deadIds.Contains(lightSlots[i].Id)) mask |= 1 << i;
            }
            deadLightsMask.Value = mask;
            ApplyDeadLights(mask);
            return true;
        }

        /// <summary>Solo host: devuelve todas las puertas candidatas y luces a su estado base.</summary>
        public void ServerClearVariations()
        {
            if (!IsServer) return;
            for (int i = 0; i < doorSlots.Length; i++)
            {
                if (doorSlots[i].Door != null) doorSlots[i].Door.ServerSetLocked(false);
            }
            deadLightsMask.Value = 0;
            ApplyDeadLights(0);
        }

        /// <summary>
        /// Resuelve en C# puro las variaciones sobre la topología real configurada en esta escena.
        /// Público para pruebas con 500+ semillas sobre el mapa real.
        /// </summary>
        public MatchVariationResult ResolveForSeed(int seed, IReadOnlyList<MandatoryItemPlacement> overridePlacements = null)
        {
            var edges = new PassageEdge[topologyEdges.Length];
            for (int i = 0; i < topologyEdges.Length; i++)
            {
                var e = topologyEdges[i];
                edges[i] = new PassageEdge(e.Id, e.FromZone, e.ToZone, e.BaseRequiredAccess, e.IsMainAccess, e.IsProtectedD19);
            }

            var placements = overridePlacements ?? (scatter != null ? scatter.BuildRealMandatoryPlacements() : Array.Empty<MandatoryItemPlacement>());
            var topology = new MapTopologySpec(startZone, allZones, missionGoalZones, edges, placements);

            var candidates = new List<VariationCandidate>(doorSlots.Length + lightSlots.Length);
            for (int i = 0; i < doorSlots.Length; i++)
            {
                var s = doorSlots[i];
                if (string.IsNullOrEmpty(s.Id)) continue;
                candidates.Add(new VariationCandidate(s.Id, s.Kind, s.EdgeId, s.Zone));
            }
            for (int i = 0; i < lightSlots.Length; i++)
            {
                var l = lightSlots[i];
                if (string.IsNullOrEmpty(l.Id)) continue;
                candidates.Add(new VariationCandidate(l.Id, VariationKind.DeadLight, string.Empty, l.Zone));
            }

            var rules = config != null ? config.ToRules() : MatchVariationRules.Default;
            return MatchVariationPlan.Resolve(seed, in topology, candidates, in rules);
        }
    }
}
