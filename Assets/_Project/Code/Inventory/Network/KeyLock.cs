using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Va junto a una <see cref="NetworkDoor"/> con llave: si quien interactúa lleva la llave indicada,
    /// el host abre la cerradura (y gasta la llave si así se configura) y la puerta se abre en esa misma acción.
    /// </summary>
    [RequireComponent(typeof(NetworkDoor))]
    public sealed class KeyLock : MonoBehaviour, IServerInteractionHook
    {
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private ItemDefinition key;
        [SerializeField] private bool consumeKey = true;

        public ItemDefinition Key => key;

        public InteractionResult ServerBeforeInteract(NetworkInteractable target, ulong clientId)
        {
            var door = (NetworkDoor)target;
            if (!door.IsLocked || key == null || catalog == null) return InteractionResult.Ok;
            if (!target.NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                return InteractionResult.Ok;

            var inventory = client.PlayerObject.GetComponent<PlayerInventory>();
            int keyId = catalog.IdOf(key);
            if (inventory == null || !inventory.ServerHas(keyId)) return InteractionResult.Ok; // seguirá "Cerrada con llave"

            if (consumeKey) inventory.ServerTryConsume(keyId);
            door.ServerSetLocked(false);
            return InteractionResult.Ok;
        }
    }
}
