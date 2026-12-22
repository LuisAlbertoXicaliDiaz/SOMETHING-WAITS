using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Escáner de muestras de Dirección (D-20). Hasta que alguien mete el vial (lo hace la cerradura de Inventario,
    /// que lo gasta) está «cerrado»; analizado, da paso a la energía de la extracción: sin vial, el ascensor no arranca.
    /// Como fuente de energía responde solo si además la tiene la que lleva delante (la misión).
    /// </summary>
    public sealed class NetworkScanner : NetworkInteractable, ILockable, IPowerSource
    {
        [Tooltip("Energía que el escáner deja pasar cuando el vial está analizado (la misión).")]
        [SerializeField] private MonoBehaviour upstream;
        [SerializeField] private GameObject vialVisual;
        [SerializeField] private Renderer screen;

        private readonly NetworkVariable<bool> scanned = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private IPowerSource upstreamPower;
        private ILockPromptProvider lockPrompt;
        private bool lastPowered;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public event Action<bool> PowerChanged;

        public bool IsScanned => scanned.Value;
        public override bool IsLocked => !scanned.Value;
        public bool IsPowered => scanned.Value && (upstreamPower == null || upstreamPower.IsPowered);
        public override bool IsAvailable => !scanned.Value;

        protected override void Awake()
        {
            base.Awake();
            upstreamPower = upstream as IPowerSource;
            lockPrompt = GetComponent<ILockPromptProvider>();
        }

        public override void OnNetworkSpawn()
        {
            scanned.OnValueChanged += OnScanned;
            if (upstreamPower != null) upstreamPower.PowerChanged += OnUpstream;
            Apply();
        }

        public override void OnNetworkDespawn()
        {
            scanned.OnValueChanged -= OnScanned;
            if (upstreamPower != null) upstreamPower.PowerChanged -= OnUpstream;
        }

        private void OnScanned(bool previous, bool current)
        {
            PlaySound(ProceduralSounds.ConsoleBeep);
            Apply();
        }

        private void OnUpstream(bool powered) => Apply();

        private void Apply()
        {
            if (vialVisual != null) vialVisual.SetActive(scanned.Value);
            if (screen != null)
            {
                var block = new MaterialPropertyBlock();
                screen.GetPropertyBlock(block);
                var c = scanned.Value ? new Color(0.3f, 1.6f, 0.6f) : new Color(1.4f, 0.5f, 0.1f);
                block.SetColor(BaseColorId, c);
                block.SetColor(EmissionColorId, c);
                screen.SetPropertyBlock(block);
            }
            bool powered = IsPowered;
            if (powered == lastPowered) return;
            lastPowered = powered;
            PowerChanged?.Invoke(powered);
        }

        public override string GetPrompt()
        {
            if (scanned.Value) return "Muestra analizada";
            if (LocalPlayerCarriesVial()) return "Analizar la muestra";
            return lockPrompt != null ? lockPrompt.GetLockedPrompt() : "Escáner de muestras";
        }

        private static bool LocalPlayerCarriesVial()
        {
            var network = NetworkManager.Singleton;
            var local = network != null && network.LocalClient != null ? network.LocalClient.PlayerObject : null;
            return local != null && local.TryGetComponent(out IMissionItemCarrier bag) && (bag.CarriedRoles & MissionItemRole.Vial) != 0;
        }

        protected override InteractionResult ServerCanInteract(ulong clientId) => InteractionResult.Ok;

        // La cerradura ya lo ha abierto con el vial: no queda nada que hacer.
        protected override void ServerInteract(ulong clientId) => StimulusService.TryEmit(StimulusType.Switch, transform.position, clientId);

        public void ServerSetLocked(bool locked)
        {
            if (IsServer) scanned.Value = !locked;
        }
    }
}
