using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Permite usar a un compañero derribado para reanimarlo. Hay que quedarse a su lado hasta terminar.</summary>
    [RequireComponent(typeof(PlayerVitals))]
    public sealed class PlayerRevive : NetworkInteractable
    {
        [Tooltip("Zona de detección (trigger): solo activa mientras está derribado.")]
        [SerializeField] private Collider zone;

        private PlayerVitals vitals;
        private PlayerIdentity identity;

        protected override void Awake()
        {
            base.Awake();
            vitals = GetComponent<PlayerVitals>();
            identity = GetComponent<PlayerIdentity>();
            zone.enabled = false;
        }

        private void Update()
        {
            bool active = IsSpawned && vitals.IsDowned;
            if (zone.enabled != active) zone.enabled = active;
        }

        public override bool IsAvailable => vitals.IsDowned;

        public override string GetPrompt() => vitals.IsBeingRevived ? "Reanimando... no te alejes" : $"Reanimar a {identity.DisplayName}";

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (!vitals.IsDowned || clientId == OwnerClientId) return InteractionResult.NotAllowed;
            return vitals.IsBeingRevived ? InteractionResult.Busy : InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId) => vitals.ServerBeginRevive(clientId);
    }
}
