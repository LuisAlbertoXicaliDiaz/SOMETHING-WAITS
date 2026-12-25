using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Nota pegada en la pared. El host valida que se está al lado y la abre solo en el equipo de quien la lee.
    /// No pausa la partida, no bloquea los controles y no hace ruido para las criaturas: se cierra al apartarse.
    /// </summary>
    public sealed class ReadableNote : NetworkInteractable
    {
        private const float LeaveMargin = 0.6f, LookAwayAngle = 55f;

        [SerializeField] private string title = "";
        [SerializeField, TextArea(3, 12)] private string body = "";
        [Tooltip("Mueble que la guarda: cerrado, no se puede leer. Opcional.")]
        [SerializeField] private NetworkContainer inside;
        [Header("Plano de evacuación (opcional)")]
        [SerializeField] private Texture2D mapTexture;
        [SerializeField] private Vector2 mapMarkerUv = new Vector2(0.5f, 0.5f);

        /// <summary>La que está leyendo el jugador local, o null.</summary>
        public static ReadableNote Open { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOpen() => Open = null;

        public string Title => title;
        public string Body => body;
        public bool IsMap => mapTexture != null;
        public Texture2D MapTexture => mapTexture;
        public Vector2 MapMarkerUv => mapMarkerUv;

        public override bool IsAvailable => inside == null || inside.IsOpen;

        public override string GetPrompt() => IsMap
            ? (Open == this ? "Cerrar mapa" : "Ver mapa")
            : (Open == this ? "Dejar de leer" : "Leer");

        protected override InteractionResult ServerCanInteract(ulong clientId) => IsAvailable ? InteractionResult.Ok : InteractionResult.Busy;

        protected override void ServerInteract(ulong clientId) => ToggleRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        private void ToggleRpc(RpcParams rpcParams)
        {
            Open = Open == this ? null : this;
            PlaySound(ProceduralSounds.Paper, 0.6f);
        }

        private void Update()
        {
            if (Open == this && !LocalStillReading()) Open = null;
        }

        private bool LocalStillReading()
        {
            var me = IsSpawned && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            if (me == null || ThreatSense.IsScaring || !me.TryGetComponent(out IPrey prey)) return false;
            if (me.TryGetComponent(out IVitals vitals) && vitals.IsDowned) return false;
            Vector3 to = transform.position - prey.Eyes;
            return !prey.IsHidden && to.magnitude <= InteractionRange + LeaveMargin && Vector3.Angle(prey.Gaze, to) <= LookAwayAngle;
        }

        public override void OnNetworkDespawn()
        {
            if (Open == this) Open = null;
        }
    }
}
