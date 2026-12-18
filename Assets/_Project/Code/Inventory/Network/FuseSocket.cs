using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Va junto a un <see cref="NetworkGenerator"/> sin fusible: si quien interactúa lleva el fusible,
    /// el host lo gasta y lo instala. Arrancarlo requiere una segunda interacción.
    /// </summary>
    [RequireComponent(typeof(NetworkGenerator))]
    public sealed class FuseSocket : MonoBehaviour, IServerInteractionHook, ILockPromptProvider
    {
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private ItemDefinition fuse;

        /// <summary>Dice lo que falta, como las puertas, en vez de ofrecer colocar algo que no se lleva.</summary>
        public string GetLockedPrompt()
        {
            var network = NetworkManager.Singleton;
            var local = network != null && network.LocalClient != null ? network.LocalClient.PlayerObject : null;
            bool carries = local != null && local.TryGetComponent(out PlayerInventory bag) && bag.CarriesObjective;
            var generator = GetComponent<NetworkGenerator>();
            string count = generator != null && generator.FusesRequired > 1 ? $" ({generator.FusesPlaced}/{generator.FusesRequired})" : "";
            return carries ? $"Colocar fusible{count}" : $"Requiere: {fuse.DisplayName}{count}";
        }

        public InteractionResult ServerBeforeInteract(NetworkInteractable target, ulong clientId)
        {
            var generator = (NetworkGenerator)target;
            if (generator.HasFuse) return InteractionResult.Ok;
            if (!target.NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                return InteractionResult.NotAllowed;

            var inventory = client.PlayerObject.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.ServerTryConsume(catalog.IdOf(fuse))) return InteractionResult.MissingFuse;
            generator.ServerInstallFuse();
            return InteractionResult.Ok;
        }
    }
}
