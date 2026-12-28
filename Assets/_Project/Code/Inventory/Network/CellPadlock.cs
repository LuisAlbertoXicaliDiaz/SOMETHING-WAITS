using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Candado blindado de la celda de Dogdi: solo lo abre su llave, manteniendo pulsado, y se oye. Al abrirse gasta la llave,
    /// desaparece y abre la reja, que desde entonces es una puerta normal (también desde dentro).
    /// El host cuenta el tiempo y comprueba en cada instante que quien lo abre sigue ahí, en pie y con la llave.
    /// </summary>
    public sealed class CellPadlock : NetworkInteractable, IHoldInteractable, IGuardedCell, ILockPromptProvider
    {
        public const string NeedsKey = "Candado blindado: hace falta su llave";
        /// <summary>Lo que dice la reja: no sabe si llevas la llave, así que manda al candado.</summary>
        public const string GateText = "La cierra un candado blindado: ábrelo con su llave";

        [SerializeField] private NetworkDoor door;
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private ItemDefinition key;
        [Tooltip("Lo que hay en la celda (la credencial).")]
        [SerializeField] private NetworkPickup guarded;
        [SerializeField, Min(0.1f)] private float holdSeconds = 3f;
        [SerializeField] private GameObject visual;

        private readonly NetworkVariable<bool> open = new();
        private readonly NetworkVariable<ulong> holder = new(ulong.MaxValue);
        private readonly NetworkVariable<float> progress = new();
        private HoldModel hold;
        private bool looted;
        private float nextRattle;

        public bool IsOpen => open.Value;
        public bool IsLooted => looted;
        public float HoldSeconds => holdSeconds;
        public NetworkDoor Door => door;
        public ItemDefinition Key => key;
        public override bool IsAvailable => !open.Value;
        public float HoldProgressOf(ulong clientId) => holder.Value == clientId ? progress.Value : 0f;

        protected override void Awake()
        {
            base.Awake();
            hold = new HoldModel(holdSeconds);
        }

        public override void OnNetworkSpawn()
        {
            open.OnValueChanged += OnOpened;
            Show(!open.Value);
        }

        public override void OnNetworkDespawn() => open.OnValueChanged -= OnOpened;

        public override string GetPrompt() => LocalHasKey ? "Mantén para abrir el candado" : NeedsKey;

        /// <summary>El jugador de este equipo lleva la llave.</summary>
        public bool LocalHasKey
        {
            get
            {
                var me = IsSpawned && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
                return me != null && me.TryGetComponent(out PlayerInventory inventory) && Carries(inventory);
            }
        }

        /// <summary>También en el cliente: lo mira en sus huecos replicados.</summary>
        private bool Carries(PlayerInventory inventory)
        {
            int id = catalog.IdOf(key);
            for (int i = 0; i < inventory.Capacity; i++) if (inventory.GetItem(i) == id) return true;
            return false;
        }

        public string GetLockedPrompt() => NeedsKey;
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => NeedsKey;

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            open.Value || hold.Holder.HasValue && hold.Holder != clientId ? InteractionResult.Busy
            : HasKey(clientId, out _) ? InteractionResult.Ok : InteractionResult.Locked;

        protected override void ServerInteract(ulong clientId)
        {
            if (!hold.Begin(clientId)) return;
            holder.Value = clientId;
            StimulusService.TryEmit(StimulusType.DoorSlow, transform.position, clientId);
            RattleRpc();
            nextRattle = Time.time + 0.8f;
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
            if (IsServer) hold.Cancel(clientId);
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;
            looted |= guarded != null && guarded.IsTaken;
            if (open.Value || holder.Value == ulong.MaxValue) return;
            ulong who = holder.Value;
            bool done = hold.Tick(Time.deltaTime, StillThere(who));
            progress.Value = hold.Progress;
            if (!hold.Holder.HasValue) holder.Value = ulong.MaxValue;
            if (done) ServerOpen(who);
            else if (hold.Holder.HasValue && Time.time >= nextRattle)
            {
                nextRattle = Time.time + 0.8f;
                RattleRpc();
            }
        }

        private void ServerOpen(ulong who)
        {
            if (!HasKey(who, out var inventory)) return;
            inventory.ServerTryConsume(catalog.IdOf(key));
            open.Value = true;
            door.ServerSetLocked(false);
            door.ServerSetOpen(true);
            StimulusService.TryEmit(StimulusType.DoorFast, transform.position, who);
        }

        private bool HasKey(ulong clientId, out PlayerInventory inventory)
        {
            inventory = null;
            return NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                && client.PlayerObject.TryGetComponent(out inventory) && inventory.ServerHas(catalog.IdOf(key));
        }

        private bool StillThere(ulong clientId)
        {
            if (!HasKey(clientId, out var inventory)) return false;
            if (inventory.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDarted)) return false;
            return HidingSpot.Of(clientId) == null && DistanceFrom(inventory.transform.position + Vector3.up * PlayerCenterHeight) <= InteractionRange + ServerSlack;
        }

        private void OnOpened(bool was, bool now)
        {
            Show(!now);
            if (now && !was) PlaySound(ProceduralSounds.Thunk, 1f);
        }

        private void Show(bool shut)
        {
            if (visual != null) visual.SetActive(shut);
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = shut;
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void RattleRpc() => PlaySound(ProceduralSounds.Click, 0.9f);
    }
}
