using System.Collections.Generic;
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
        private static void ResetOpen()
        {
            Open = null;
            Readers.Clear();
        }

        private static readonly Dictionary<ulong, ReadableNote> Readers = new();

        /// <summary>Solo host: tiene una nota abierta y sigue delante de ella. Lo que diga su equipo no basta si se ha alejado.</summary>
        public static bool ServerIsReading(ulong clientId)
        {
            if (!Readers.TryGetValue(clientId, out var note) || note == null) return false;
            foreach (var prey in PreyRegistry.All)
                if (prey.PreyId == clientId) return (note.transform.position - prey.Eyes).magnitude <= note.InteractionRange + LeaveMargin + 0.5f;
            return false;
        }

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

        protected override void ServerInteract(ulong clientId)
        {
            if (Readers.TryGetValue(clientId, out var note) && note == this) Readers.Remove(clientId);
            else Readers[clientId] = this;
            ToggleRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        /// <summary>Se ha apartado o ha dejado de mirarla: se cerró en su equipo sin pasar por el host.</summary>
        [Rpc(SendTo.Server)]
        private void ClosedRpc(RpcParams rpcParams = default)
        {
            ulong clientId = rpcParams.Receive.SenderClientId;
            if (Readers.TryGetValue(clientId, out var note) && note == this) Readers.Remove(clientId);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void ToggleRpc(RpcParams rpcParams)
        {
            Open = Open == this ? null : this;
            PlaySound(ProceduralSounds.Paper, 0.6f);
        }

        private void Update()
        {
            if (Open != this || LocalStillReading()) return;
            Open = null;
            if (IsSpawned) ClosedRpc();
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
