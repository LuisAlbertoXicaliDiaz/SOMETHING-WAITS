using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Punto de interacción ante el capó de la camioneta: monta la siguiente pieza disponible manteniendo pulsado.
    /// Soltar, alejarse o caer a la mitad devuelve el progreso a cero sin perder la pieza.
    /// </summary>
    public sealed class TruckMount : NetworkInteractable, IHoldInteractable, ILockPromptProvider
    {
        [SerializeField] private TruckRepair repair;
        [SerializeField] private AudioSource loopSource;

        private readonly NetworkVariable<ulong> holder = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> progress = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> holdingPiece = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private HoldModel hold;
        private float nextNoise;
        private MissionPieceId playingClipFor;

        public TruckRepair Repair => repair;
        public float HoldSeconds => repair != null ? repair.MountSeconds : 4f;
        public override bool IsAvailable => repair != null && repair.IsActiveMission && !repair.IsComplete;
        public float HoldProgressOf(ulong clientId) => holder.Value == clientId ? progress.Value : 0f;
        public MissionPieceId ActivePiece => holder.Value != ulong.MaxValue ? (MissionPieceId)holdingPiece.Value : (repair != null ? repair.NextToMount : MissionPieceId.None);

        protected override void Awake()
        {
            base.Awake();
            hold = new HoldModel(HoldSeconds);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            hold = new HoldModel(HoldSeconds);
        }

        public override string GetPrompt()
        {
            if (repair == null) return string.Empty;
            var next = ActivePiece;
            return next switch
            {
                MissionPieceId.Hose => "Mantén para montar la manguera",
                MissionPieceId.Jerrycan => "Mantén para echar la gasolina",
                MissionPieceId.Battery => "Mantén para montar la batería",
                _ => repair.MissingPrompt,
            };
        }

        public string GetLockedPrompt() => repair != null ? repair.MissingPrompt : string.Empty;
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => GetLockedPrompt();
        /// <summary>Solo pruebas: comprueba si otro cliente podría empezar a montar.</summary>
        public InteractionResult ServerCanMount(ulong clientId) => ServerCanInteract(clientId);

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (repair == null || !repair.IsActiveMission || repair.IsComplete) return InteractionResult.Busy;
            if (hold.Holder.HasValue && hold.Holder != clientId) return InteractionResult.Busy;
            if (repair.NextToMount == MissionPieceId.None) return InteractionResult.Locked;
            return InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            var next = repair.NextToMount;
            if (next == MissionPieceId.None || !hold.Begin(clientId)) return;
            holder.Value = clientId;
            holdingPiece.Value = (byte)next;
            progress.Value = 0f;
            StimulusService.TryEmit(StimulusType.DoorSlow, transform.position, clientId, repair.MountNoiseScale);
            nextNoise = Time.time + repair.MountNoiseInterval;
        }

        public void RequestRelease()
        {
            if (IsSpawned) ReleaseRpc();
        }

        [Rpc(SendTo.Server)]
        private void ReleaseRpc(RpcParams rpcParams = default) => ServerRelease(rpcParams.Receive.SenderClientId);

        /// <summary>Solo host. Público para pruebas.</summary>
        public void ServerRelease(ulong clientId)
        {
            if (!IsServer) return;
            hold.Cancel(clientId);
            if (!hold.Holder.HasValue)
            {
                holder.Value = ulong.MaxValue;
                holdingPiece.Value = 0;
                progress.Value = 0f;
            }
        }

        private void Update()
        {
            if (!IsSpawned) return;
            UpdateLoopSound();
            if (!IsServer || holder.Value == ulong.MaxValue) return;
            ulong who = holder.Value;
            var piece = (MissionPieceId)holdingPiece.Value;
            bool valid = StillValid(who, piece);
            bool done = hold.Tick(Time.deltaTime, valid);
            progress.Value = hold.Progress;
            if (!hold.Holder.HasValue)
            {
                holder.Value = ulong.MaxValue;
                holdingPiece.Value = 0;
                if (!done) progress.Value = 0f;
            }
            if (done)
            {
                repair.ServerMount(piece);
                progress.Value = 0f;
            }
            else if (hold.Holder.HasValue && Time.time >= nextNoise)
            {
                nextNoise = Time.time + repair.MountNoiseInterval;
                StimulusService.TryEmit(StimulusType.DoorSlow, transform.position, who, repair.MountNoiseScale);
            }
        }

        private bool StillValid(ulong clientId, MissionPieceId piece)
        {
            if (repair == null || !repair.IsActiveMission || repair.IsComplete || repair.NextToMount != piece) return false;
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return false;
            var obj = client.PlayerObject;
            if (obj.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDarted)) return false;
            if (HidingSpot.Of(clientId) != null) return false;
            return DistanceFrom(obj.transform.position + Vector3.up * PlayerCenterHeight) <= InteractionRange + ServerSlack;
        }

        private void UpdateLoopSound()
        {
            if (loopSource == null) return;
            var active = holder.Value != ulong.MaxValue ? (MissionPieceId)holdingPiece.Value : MissionPieceId.None;
            if (active == MissionPieceId.None)
            {
                if (loopSource.isPlaying) loopSource.Stop();
                playingClipFor = MissionPieceId.None;
                return;
            }
            if (playingClipFor != active)
            {
                playingClipFor = active;
                loopSource.clip = SoundFiles.Get(active == MissionPieceId.Jerrycan ? "montar_gasolina" : "montar_trinquete");
                loopSource.loop = true;
            }
            if (loopSource.clip != null && !loopSource.isPlaying) loopSource.Play();
        }
    }
}
