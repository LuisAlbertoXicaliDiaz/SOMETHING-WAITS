using System;
using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Va junto a una <see cref="NetworkDoor"/> con llave o herramienta: si quien interactúa lleva todos los objetos
    /// requeridos (por ejemplo tarjeta roja, herramienta reutilizable o tarjeta negra + credencial),
    /// el host abre la cerradura y la puerta se abre en esa misma acción.
    /// </summary>
    [RequireComponent(typeof(NetworkDoor))]
    public sealed class KeyLock : MonoBehaviour, IServerInteractionHook, ILockPromptProvider
    {
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private ItemDefinition key;
        [Tooltip("Objetos adicionales exigidos a la vez (ej. Tarjeta negra + Credencial para el área final).")]
        [SerializeField] private ItemDefinition[] additionalKeys = Array.Empty<ItemDefinition>();
        [SerializeField] private bool consumeKey = true;

        public ItemDefinition Key => key;
        public IReadOnlyList<ItemDefinition> AdditionalKeys => additionalKeys;
        public bool ConsumeKey => consumeKey;

        private string cachedLockedPrompt;

        public string GetLockedPrompt()
        {
            if (cachedLockedPrompt != null) return cachedLockedPrompt;
            var names = new List<string>(1 + (additionalKeys?.Length ?? 0));
            if (key != null && !string.IsNullOrEmpty(key.DisplayName)) names.Add(key.DisplayName);
            if (additionalKeys != null)
            {
                for (int i = 0; i < additionalKeys.Length; i++)
                {
                    var extra = additionalKeys[i];
                    if (extra != null && !string.IsNullOrEmpty(extra.DisplayName) && !names.Contains(extra.DisplayName))
                        names.Add(extra.DisplayName);
                }
            }
            cachedLockedPrompt = names.Count == 0
                ? "Puerta cerrada con llave"
                : $"Requiere: {string.Join(" y ", names)}";
            return cachedLockedPrompt;
        }

        public InteractionResult ServerBeforeInteract(NetworkInteractable target, ulong clientId)
        {
            var door = (NetworkDoor)target;
            if (!door.IsLocked || catalog == null) return InteractionResult.Ok;
            if (key == null && (additionalKeys == null || additionalKeys.Length == 0)) return InteractionResult.Ok;
            if (!target.NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                return InteractionResult.Ok;

            var inventory = client.PlayerObject.GetComponent<PlayerInventory>();
            if (inventory == null) return InteractionResult.Ok;

            var requiredIds = CollectRequiredIds();
            if (requiredIds.Count == 0 || !HasAllRequired(inventory.ServerHas, requiredIds))
                return InteractionResult.Ok; // seguirá "Cerrada con llave"

            if (consumeKey)
            {
                for (int i = 0; i < requiredIds.Count; i++)
                    inventory.ServerTryConsume(requiredIds[i]);
            }
            door.ServerSetLocked(false);
            return InteractionResult.Ok;
        }

        private List<int> CollectRequiredIds()
        {
            var ids = new List<int>(1 + (additionalKeys?.Length ?? 0));
            if (key != null)
            {
                int id = catalog.IdOf(key);
                if (id != InventoryModel.Empty) ids.Add(id);
            }
            if (additionalKeys != null)
            {
                for (int i = 0; i < additionalKeys.Length; i++)
                {
                    var extra = additionalKeys[i];
                    if (extra == null) continue;
                    int id = catalog.IdOf(extra);
                    if (id != InventoryModel.Empty && !ids.Contains(id)) ids.Add(id);
                }
            }
            return ids;
        }

        /// <summary>Lógica pura reutilizable y verificable en EditMode para cerraduras simples y compuestas.</summary>
        public static bool HasAllRequired(Func<int, bool> hasItem, IReadOnlyList<int> requiredItemIds)
        {
            if (hasItem == null || requiredItemIds == null || requiredItemIds.Count == 0) return false;
            for (int i = 0; i < requiredItemIds.Count; i++)
            {
                int id = requiredItemIds[i];
                if (id == InventoryModel.Empty || !hasItem(id)) return false;
            }
            return true;
        }
    }
}
