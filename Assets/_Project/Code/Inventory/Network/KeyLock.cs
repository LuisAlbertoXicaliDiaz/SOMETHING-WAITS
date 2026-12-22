using System;
using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Va junto a algo que se cierra con llave (<see cref="ILockable"/>: puerta, contenedor, escáner): si quien interactúa
    /// lleva todos los objetos requeridos (por ejemplo tarjeta roja, herramienta reutilizable o tarjeta negra + credencial),
    /// el host abre la cerradura y se abre en esa misma acción.
    /// </summary>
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
                ? "Cerrado con llave"
                : $"Requiere: {string.Join(" y ", names)}";
            return cachedLockedPrompt;
        }

        public InteractionResult ServerBeforeInteract(NetworkInteractable target, ulong clientId)
        {
            if (target is not ILockable door || !door.IsLocked || catalog == null) return InteractionResult.Ok;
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

        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId)
        {
            if (target == null || catalog == null) return null;
            if (key == null && (additionalKeys == null || additionalKeys.Length == 0)) return null;
            if (target.NetworkManager == null || !target.NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                return null;

            var inventory = client.PlayerObject.GetComponent<PlayerInventory>();
            var required = CollectRequiredEntries();
            if (required.Count == 0) return null;

            return DescribeMissing(id => inventory != null && inventory.ServerHas(id), required);
        }

        private List<(int id, string name)> CollectRequiredEntries()
        {
            var entries = new List<(int id, string name)>(1 + (additionalKeys?.Length ?? 0));
            var seenIds = new HashSet<int>();
            AddEntry(key);
            if (additionalKeys != null)
            {
                for (int i = 0; i < additionalKeys.Length; i++) AddEntry(additionalKeys[i]);
            }
            return entries;

            void AddEntry(ItemDefinition item)
            {
                if (item == null) return;
                int id = catalog.IdOf(item);
                if (id == InventoryModel.Empty || !seenIds.Add(id)) return;
                string name = string.IsNullOrEmpty(item.DisplayName) ? item.name : item.DisplayName;
                entries.Add((id, name));
            }
        }

        /// <summary>
        /// Lógica pura: devuelve «Te falta: X» nombrando solo los objetos requeridos que el jugador aún no tiene.
        /// </summary>
        public static string DescribeMissing(Func<int, bool> hasItem, IReadOnlyList<(int id, string name)> required)
        {
            if (required == null || required.Count == 0) return null;
            var missing = new List<string>(required.Count);
            for (int i = 0; i < required.Count; i++)
            {
                var (id, name) = required[i];
                if (id == InventoryModel.Empty || string.IsNullOrEmpty(name)) continue;
                if (hasItem != null && hasItem(id)) continue;
                if (!missing.Contains(name)) missing.Add(name);
            }
            return missing.Count == 0 ? null : $"Te falta: {string.Join(" y ", missing)}";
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
