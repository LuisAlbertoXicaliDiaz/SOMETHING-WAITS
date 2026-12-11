using System;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Inventario del jugador. El host guarda el estado real (<see cref="InventoryModel"/>) y lo replica
    /// en una lista que solo él escribe. El propietario elige hueco (1–4, rueda) localmente y pide soltar (G).
    /// </summary>
    public sealed class PlayerInventory : NetworkBehaviour
    {
        [SerializeField, Min(1)] private int capacity = InventoryModel.DefaultCapacity;
        [SerializeField] private ItemCatalog catalog;
        [Tooltip("Prefab de red para los objetos soltados (debe estar en la lista de prefabs de red).")]
        [SerializeField] private NetworkObject pickupPrefab;
        [SerializeField] private Transform dropOrigin;
        [SerializeField] private float dropDistance = 0.9f;

        private readonly NetworkList<int> slots = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private InventoryModel model;
        private int selectedSlot;

        /// <summary>Se dispara en todos los equipos cuando cambia el contenido.</summary>
        public event Action Changed;
        /// <summary>Solo host: objeto añadido o retirado (para estímulos y misión en hitos posteriores).</summary>
        public static event Action<PlayerInventory, int> ServerItemAdded;
        public static event Action<PlayerInventory, int> ServerItemRemoved;

        public ItemCatalog Catalog => catalog;
        public int Capacity => model.Capacity;
        public int SelectedSlot => selectedSlot;
        public bool IsFull => IsServer ? model.IsFull : CountReplicated() >= Capacity;

        private void Awake() => model = new InventoryModel(capacity);

        public override void OnNetworkSpawn()
        {
            slots.OnListChanged += OnListChanged;
            if (IsServer)
            {
                model.Clear();
                slots.Clear();
                for (int i = 0; i < model.Capacity; i++) slots.Add(InventoryModel.Empty);
            }
        }

        public override void OnNetworkDespawn() => slots.OnListChanged -= OnListChanged;

        private void OnListChanged(NetworkListEvent<int> e) => Changed?.Invoke();

        /// <summary>Contenido replicado del hueco (válido en todos los equipos).</summary>
        public int GetItem(int slot) => slot >= 0 && slot < slots.Count ? slots[slot] : InventoryModel.Empty;

        public int SlotCount() => slots.Count;

        private int CountReplicated()
        {
            int n = 0;
            for (int i = 0; i < slots.Count; i++) if (slots[i] != InventoryModel.Empty) n++;
            return n;
        }

        // ---------------- Propietario ----------------

        private void Update()
        {
            if (!IsSpawned || !IsOwner || Cursor.lockState != CursorLockMode.Locked) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) Select(0);
                if (kb.digit2Key.wasPressedThisFrame) Select(1);
                if (kb.digit3Key.wasPressedThisFrame) Select(2);
                if (kb.digit4Key.wasPressedThisFrame) Select(3);
                if (kb.gKey.wasPressedThisFrame) RequestDrop(selectedSlot);
                if (kb.rKey.wasPressedThisFrame) RequestUseBattery();
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel > 0.1f) Select((selectedSlot + Capacity - 1) % Capacity);
                else if (wheel < -0.1f) Select((selectedSlot + 1) % Capacity);
            }
        }

        public void Select(int slot)
        {
            if (slot < 0 || slot >= Capacity) return;
            selectedSlot = slot;
            Changed?.Invoke();
        }

        /// <summary>Pide al host soltar el objeto del hueco. No cambia nada localmente.</summary>
        public void RequestDrop(int slot)
        {
            if (IsSpawned && GetItem(slot) != InventoryModel.Empty) DropRpc(slot);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void DropRpc(int slot, RpcParams rpcParams = default)
        {
            // Doble comprobación: solo el dueño de este inventario puede soltar sus objetos.
            if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
            ServerDrop(slot);
        }

        /// <summary>Pide al host gastar una batería del inventario para recargar el equipo (linterna).</summary>
        public void RequestUseBattery()
        {
            if (IsSpawned) UseBatteryRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseBatteryRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
            var result = ServerUseBattery();
            if (result != BatteryUseResult.Ok) BatteryFeedbackRpc(result, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void BatteryFeedbackRpc(BatteryUseResult result, RpcParams rpcParams) => PlayerFeedback.ShowLocal(Describe(result));

        public static string Describe(BatteryUseResult result) => result switch
        {
            BatteryUseResult.NoBattery => "No tienes baterías",
            BatteryUseResult.AlreadyFull => "La linterna ya está cargada",
            BatteryUseResult.NothingToRecharge => "No llevas nada que recargar",
            _ => null,
        };

        /// <summary>Solo host: gasta una batería y recarga el equipo del jugador.</summary>
        public BatteryUseResult ServerUseBattery()
        {
            if (!IsServer) return BatteryUseResult.NothingToRecharge;
            var rechargeable = GetComponent<IRechargeable>();
            if (rechargeable == null) return BatteryUseResult.NothingToRecharge;
            int batteryId = FindItemOfKind(ItemKind.Battery);
            if (batteryId == InventoryModel.Empty) return BatteryUseResult.NoBattery;
            if (!rechargeable.ServerCanRecharge) return BatteryUseResult.AlreadyFull;

            ServerTryConsume(batteryId);
            rechargeable.ServerRecharge(1f);
            return BatteryUseResult.Ok;
        }

        /// <summary>Id del primer objeto del tipo indicado que hay en el inventario (replicado).</summary>
        public int FindItemOfKind(ItemKind kind)
        {
            if (catalog == null) return InventoryModel.Empty;
            for (int i = 0; i < slots.Count; i++)
            {
                var item = catalog.Get(slots[i]);
                if (item != null && item.Kind == kind) return slots[i];
            }
            return InventoryModel.Empty;
        }

        public int CountOfKind(ItemKind kind)
        {
            if (catalog == null) return 0;
            int n = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                var item = catalog.Get(slots[i]);
                if (item != null && item.Kind == kind) n++;
            }
            return n;
        }

        // ---------------- Host ----------------

        public bool ServerHas(int itemId) => IsServer && model.Contains(itemId);

        /// <summary>Solo host. Devuelve el hueco ocupado o -1 si no cabe.</summary>
        public int ServerTryAdd(int itemId)
        {
            if (!IsServer) return -1;
            int slot = model.TryAdd(itemId);
            if (slot < 0) return -1;
            slots[slot] = itemId;
            ServerItemAdded?.Invoke(this, itemId);
            return slot;
        }

        /// <summary>Solo host. Gasta una unidad (p. ej. una llave al abrir).</summary>
        public bool ServerTryConsume(int itemId)
        {
            if (!IsServer) return false;
            int slot = model.IndexOf(itemId);
            if (slot < 0) return false;
            model.TryRemoveAt(slot);
            slots[slot] = InventoryModel.Empty;
            ServerItemRemoved?.Invoke(this, itemId);
            return true;
        }

        /// <summary>Solo host. Saca el objeto y lo deja en el suelo delante del jugador.</summary>
        public NetworkPickup ServerDrop(int slot)
        {
            if (!IsServer || !model.IsValidSlot(slot)) return null;
            int itemId = model[slot];
            if (itemId == InventoryModel.Empty || pickupPrefab == null) return null;

            model.TryRemoveAt(slot);
            slots[slot] = InventoryModel.Empty;
            ServerItemRemoved?.Invoke(this, itemId);

            var instance = Instantiate(pickupPrefab, DropPosition(), Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            var pickup = instance.GetComponent<NetworkPickup>();
            pickup.ServerSetItem(itemId);
            instance.Spawn(destroyWithScene: true);
            return pickup;
        }

        private Vector3 DropPosition()
        {
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 origin = (dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.2f);
            Vector3 target = transform.position + forward * dropDistance + Vector3.up * 1.2f;

            // No soltar atravesando paredes: si hay algo delante, se deja junto al jugador.
            if (Physics.Linecast(origin, target, out var wallHit, ~0, QueryTriggerInteraction.Ignore) && !(wallHit.collider is CharacterController))
                target = transform.position + Vector3.up * 1.2f;

            if (Physics.Raycast(target, Vector3.down, out var floor, 5f, ~0, QueryTriggerInteraction.Ignore))
                return floor.point;
            return transform.position;
        }
    }

    public enum BatteryUseResult : byte
    {
        Ok = 0,
        NoBattery = 1,
        AlreadyFull = 2,
        NothingToRecharge = 3,
    }
}
