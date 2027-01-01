using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Uno de los dos botones que giran la antena. Gira mientras se mantiene.</summary>
    public sealed class AntennaButton : NetworkInteractable, IHoldInteractable, ILockPromptProvider
    {
        [SerializeField] private DistressMission mission;
        [Tooltip("−1, a la izquierda; 1, a la derecha.")]
        [SerializeField] private int side = 1;
        [SerializeField] private Transform button;

        private readonly NetworkVariable<ulong> holder = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private Vector3 rest;

        public int Side => side;
        public override bool IsAvailable => mission != null && mission.IsSpawned && mission.IsActiveMission && !mission.IsComplete && !mission.IsTransmitting && mission.AllMounted;
        public float HoldProgressOf(ulong clientId) => 0f;
        public ulong HolderId => holder.Value;

        protected override void Awake()
        {
            base.Awake();
            if (button != null) rest = button.localPosition;
        }

        public override string GetPrompt() =>
            !IsAvailable ? string.Empty : !mission.IsPowered ? "Sin corriente" : side < 0 ? "Mantén para girar la antena a la izquierda" : "Mantén para girar la antena a la derecha";
        public string GetLockedPrompt() => string.Empty;

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            !IsAvailable || holder.Value != ulong.MaxValue && holder.Value != clientId ? InteractionResult.Busy : mission.IsPowered ? InteractionResult.Ok : InteractionResult.NoPower;

        protected override void ServerInteract(ulong clientId) => holder.Value = clientId;

        public void RequestRelease()
        {
            if (IsSpawned) ReleaseRpc();
        }

        [Rpc(SendTo.Server)]
        private void ReleaseRpc(RpcParams rpcParams = default) => ServerRelease(rpcParams.Receive.SenderClientId);

        public void ServerRelease(ulong clientId)
        {
            if (IsServer && holder.Value == clientId) holder.Value = ulong.MaxValue;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            bool held = holder.Value != ulong.MaxValue;
            if (button != null) button.localPosition = Vector3.MoveTowards(button.localPosition, rest - button.localRotation * Vector3.up * (held ? 0.005f : 0f), Time.deltaTime * 0.06f);
            if (!IsServer || !held) return;
            if (!IsAvailable || !ServerStillHolds(holder.Value)) holder.Value = ulong.MaxValue;
            else mission.ServerAim(side, Time.deltaTime);
        }
    }
}
