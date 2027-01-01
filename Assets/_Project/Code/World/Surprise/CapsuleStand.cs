using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>La base junto al ascensor: lo único que se puede usar con la cápsula en brazos.</summary>
    public sealed class CapsuleStand : NetworkInteractable, ILockPromptProvider
    {
        [SerializeField] private TransferMission mission;

        public override bool WorksWithFullHands => true;
        public override bool IsAvailable => mission != null && mission.IsSpawned && mission.IsActiveMission && !mission.IsComplete;
        public override string GetPrompt() => !IsAvailable ? string.Empty : TransferMission.IsCarrying(NetworkManager.LocalClientId) ? "Poner la cápsula" : "Aquí va la cápsula";
        public string GetLockedPrompt() => "Aquí va la cápsula";
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => GetLockedPrompt();

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            !IsAvailable ? InteractionResult.Busy : mission.HolderId == clientId ? InteractionResult.Ok : InteractionResult.Locked;

        protected override void ServerInteract(ulong clientId) => mission.ServerDeliver(clientId);
    }
}
