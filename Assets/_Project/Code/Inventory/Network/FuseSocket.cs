using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Va junto a un <see cref="NetworkGenerator"/> sin fusible: si quien interactúa lleva el fusible,
    /// el host lo gasta y lo instala. Arrancarlo requiere una segunda interacción.
    /// </summary>
    [RequireComponent(typeof(NetworkGenerator))]
    public sealed class FuseSocket : MonoBehaviour, IServerInteractionHook
    {
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private ItemDefinition fuse;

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
