using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// El anclaje de la pared. Con las dos llaves y la luz devuelta se suelta manteniendo pulsado; hace ruido mientras cede.
    /// Soltar el botón, alejarse o caer a la mitad empieza de cero.
    /// </summary>
    public sealed class CapsuleAnchor : NetworkInteractable, IHoldInteractable, ILockPromptProvider
    {
        private const ulong Nobody = ulong.MaxValue;

        [SerializeField] private TransferMission mission;
        [Tooltip("Cómo se llama el sitio; solo para las pruebas y el registro.")]
        [SerializeField] private string place = string.Empty;
        [SerializeField] private GameObject body;
        [SerializeField] private Transform leftClaw, rightClaw;
        [SerializeField] private Transform[] keys = System.Array.Empty<Transform>();
        [SerializeField] private AudioSource loopSource;

        private readonly NetworkVariable<ulong> holder = new(Nobody, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> progress = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private HoldModel hold;
        private float nextNoise, open;
        private bool shown;

        public string Place => place;
        public TransferMission Mission => mission;
        public float HoldSeconds => mission != null ? mission.ReleaseSeconds : 4f;
        public float HoldProgressOf(ulong clientId) => holder.Value == clientId ? progress.Value : 0f;
        /// <summary>Todo listo para soltarla.</summary>
        public bool IsReady => mission != null && mission.CanRelease;
        public override bool IsAvailable => shown && mission != null && mission.IsSpawned && mission.IsActiveMission && !mission.IsFree && mission.Anchor == this;

        protected override void Awake()
        {
            base.Awake();
            hold = new HoldModel(HoldSeconds);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            hold = new HoldModel(HoldSeconds);
            open = mission != null && mission.IsFree ? 1f : 0f;
        }

        public void Show(bool on)
        {
            shown = on;
            if (body != null && body.activeSelf != on) body.SetActive(on);
        }

        public void ShowOpen() => SurpriseSounds.Play(audioSource, SurpriseSounds.Fit);

        public override string GetPrompt() => !IsAvailable ? string.Empty : IsReady ? "Mantén para soltar la cápsula" : GetLockedPrompt();

        public string GetLockedPrompt()
        {
            if (mission == null) return string.Empty;
            int missing = mission.Pieces.Length - mission.PiecesFound;
            return missing == 2 ? "Le faltan las dos llaves" : missing == 1 ? "Le falta una llave" : mission.IsPowered ? string.Empty : "Sin corriente";
        }

        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => GetLockedPrompt();

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (!IsAvailable || hold.Holder.HasValue && hold.Holder != clientId) return InteractionResult.Busy;
            if (!mission.HasKeys) return InteractionResult.Locked;
            if (!mission.IsPowered) return InteractionResult.NoPower;
            return mission.CanCarry(clientId) ? InteractionResult.Ok : InteractionResult.NotAllowed;
        }

        protected override void ServerInteract(ulong clientId)
        {
            if (!hold.Begin(clientId)) return;
            holder.Value = clientId;
            progress.Value = 0f;
            nextNoise = 0f;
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
            if (!hold.Holder.HasValue) Clear();
        }

        private void Clear()
        {
            holder.Value = Nobody;
            progress.Value = 0f;
        }

        private void Update()
        {
            if (!IsSpawned || !shown) return;
            if (IsServer && holder.Value != Nobody) ServerTick();
            Draw();
        }

        private void ServerTick()
        {
            ulong who = holder.Value;
            if (Time.time >= nextNoise)
            {
                nextNoise = Time.time + 1f;
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, who, mission.NoiseScale);
            }
            if (hold.Tick(Time.deltaTime, IsAvailable && mission.CanCarry(who) && ServerStillHolds(who)))
            {
                Clear();
                mission.ServerRelease(who);
                return;
            }
            progress.Value = hold.Progress;
            if (!hold.Holder.HasValue) Clear();
        }

        private void Draw()
        {
            bool free = mission.IsFree, turning = holder.Value != Nobody;
            SurpriseSounds.Loop(loopSource, SurpriseSounds.Unclamp, turning);
            // Las llaves se ven puestas en cuanto el equipo las tiene y alguien empieza.
            foreach (var k in keys)
            {
                if (k == null) continue;
                if (k.gameObject.activeSelf != (turning || free)) k.gameObject.SetActive(turning || free);
                k.localRotation = Quaternion.Euler(0f, 0f, -90f * (free ? 1f : progress.Value));
            }
            open = Mathf.MoveTowards(open, free ? 1f : 0f, Time.deltaTime * 3.5f);
            var claw = Quaternion.Euler(75f * Mathf.SmoothStep(0f, 1f, open), 0f, 0f);
            if (leftClaw != null) leftClaw.localRotation = claw;
            if (rightClaw != null) rightClaw.localRotation = claw;
        }
    }
}
