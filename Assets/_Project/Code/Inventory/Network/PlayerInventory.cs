using System;
using SomethingWaits.Net;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Inventario del jugador. El host guarda el estado real (<see cref="InventoryModel"/>) y lo replica
    /// en una lista que solo él escribe. El propietario elige hueco (1–4, rueda): lo ve al instante y pide al host
    /// que lo valide y se lo enseñe a los demás. También pide usar (clic izquierdo), soltar (G) o cambiar la batería de la linterna (R).
    /// </summary>
    public sealed partial class PlayerInventory : NetworkBehaviour, IDropsHeld, ICarriesObjective, IMissionItemCarrier, IWedgeCarrier, IFlareLight, IRemembered
    {
        [SerializeField, Min(1)] private int capacity = InventoryModel.DefaultCapacity;
        [SerializeField] private ItemCatalog catalog;
        [Tooltip("Prefab de red para los objetos soltados (debe estar en la lista de prefabs de red).")]
        [SerializeField] private NetworkObject pickupPrefab;
        [SerializeField] private Transform dropOrigin;
        [SerializeField] private DartSettings darts;
        [Tooltip("Mono de cuerda lanzado (objeto de red).")]
        [SerializeField] private NetworkObject decoyPrefab;
        [SerializeField] private DecoySettings decoys;
        [Tooltip("Bengala encendida en el mundo (objeto de red).")]
        [SerializeField] private NetworkObject flarePrefab;
        [SerializeField] private FlareSettings flares;
        [SerializeField] private SyringeSettings syringes;
        [SerializeField] private DoorWedgeSettings doorWedges;
        [SerializeField] private SampleVialSettings sampleVial;
        [SerializeField] private float dropDistance = 0.9f;
        [Tooltip("Objetos con los que aparece el jugador (handoff 003: linterna y una batería de repuesto).")]
        [SerializeField] private ItemDefinition[] startingItems = new ItemDefinition[0];

        private readonly NetworkList<int> slots = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        // Apuntando con el arma: lo escribe el propietario, como la inclinación de la mirada. Solo se ve; no decide nada del disparo.
        private readonly NetworkVariable<bool> aiming = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<byte> heldSlot = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<sbyte> litFlareSlot = new(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> litFlareStartedAt = new(-1d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> vialReactionLevel = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly SampleVialDetectorModel vialDetector = new();
        private VialReactionLevel? vialLevelTestOverride;
        private InventoryModel model;
        private int selectedSlot;

        /// <summary>Se dispara en todos los equipos cuando cambia el contenido.</summary>
        public event Action Changed;
        /// <summary>Solo host: objeto añadido o retirado (para estímulos y misión en hitos posteriores).</summary>
        public static event Action<PlayerInventory, int> ServerItemAdded;
        public static event Action<PlayerInventory, int> ServerItemRemoved;

        public ItemCatalog Catalog => catalog;
        public int Capacity => IsSpawned && slots.Count > 0 ? slots.Count : model.Capacity;
        public bool CarriesObjective => CountOfKind(ItemKind.Objective) > 0;
        public MissionItemRole CarriedRoles
        {
            get
            {
                if (catalog == null) return MissionItemRole.None;
                MissionItemRole roles = MissionItemRole.None;
                int count = IsServer ? model.Capacity : slots.Count;
                for (int i = 0; i < count; i++)
                {
                    int id = IsServer ? model[i] : slots[i];
                    var item = catalog.Get(id);
                    if (item != null) roles |= item.EffectiveRole;
                }
                return roles;
            }
        }
        /// <summary>Hueco elegido: el propietario ve el suyo sin esperar; los demás, el que ha validado el host.</summary>
        public int SelectedSlot => IsSpawned && !IsOwner ? heldSlot.Value : selectedSlot;
        /// <summary>El que ha validado el host.</summary>
        public int ReplicatedSlot => heldSlot.Value;
        /// <summary>Objeto del hueco elegido, según el contenido replicado (0 = mano vacía).</summary>
        public int HeldItemId => GetItem(SelectedSlot);
        public bool IsFull => IsServer ? model.IsFull : CountReplicated() >= Capacity;
        public FlareSettings FlareConfig => FlareSettings.Or(flares);
        public SyringeSettings SyringeConfig => SyringeSettings.Or(syringes);
        public DoorWedgeSettings DoorWedgeConfig => DoorWedgeSettings.Or(doorWedges);
        public SampleVialSettings VialConfig => SampleVialSettings.Or(sampleVial);
        public bool IsHoldingVial
        {
            get
            {
                if (!IsSpawned || catalog == null || IsIncapacitated) return false;
                var item = catalog.Get(HeldItemId);
                return item != null && item.EffectiveRole == MissionItemRole.Vial;
            }
        }
        /// <summary>Nivel replicado por el host (0 lejos, 1 media, 2 cerca). Guardado en inventario siempre es 0.</summary>
        public VialReactionLevel VialLevel => IsHoldingVial ? (VialReactionLevel)vialReactionLevel.Value : VialReactionLevel.Calm;
        /// <summary>Valor replicado bruto (pruebas).</summary>
        public byte ReplicatedVialLevel => vialReactionLevel.Value;
        public int LitFlareSlot => litFlareSlot.Value;
        public float LitFlareElapsed => IsSpawned && litFlareStartedAt.Value >= 0d
            ? Mathf.Max(0f, (float)(NetworkManager.ServerTime.Time - litFlareStartedAt.Value))
            : 0f;
        public bool HasLitFlare => IsSpawned && litFlareSlot.Value >= 0 && litFlareStartedAt.Value >= 0d && FlareConfig.IsBurning(LitFlareElapsed);
        public bool IsHoldingLitFlare => HasLitFlare && SelectedSlot == litFlareSlot.Value;
        public float LitFlareIntensity => HasLitFlare ? FlareConfig.Intensity(LitFlareElapsed) : 0f;
        /// <summary>Posición de la punta encendida en mano (actualizada por HeldItemVisuals).</summary>
        public Vector3 HeldFlareWorldPosition { get; set; }

        bool IFlareLight.IsBurning => HasLitFlare;
        Vector3 IFlareLight.Position => IsHoldingLitFlare && HeldFlareWorldPosition != Vector3.zero
            ? HeldFlareWorldPosition
            : transform.position + Vector3.up * 1.25f + transform.forward * 0.35f;
        float IFlareLight.LightRadius => FlareConfig.LightRadius;
        float IFlareLight.AttractRadius => FlareConfig.AttractRadius;
        float IFlareLight.AttractCooldown => FlareConfig.AttractCooldown;
        Transform IFlareLight.IgnoreRoot => transform;

        private void Awake() => model = new InventoryModel(capacity);

        public override void OnNetworkSpawn()
        {
            FlareLightRegistry.Add(this);
            slots.OnListChanged += OnListChanged;
            heldSlot.OnValueChanged += OnHeldChanged;
            selectedSlot = IsServer ? 0 : heldSlot.Value; // quien vuelve conserva el que tenía en la mano
            if (IsServer)
            {
                heldSlot.Value = 0;
                litFlareSlot.Value = -1;
                litFlareStartedAt.Value = -1d;
                vialReactionLevel.Value = 0;
                rounds.Value = 0;
                gunBusyUntil.Value = 0d;
                vialDetector.Reset();
                vialLevelTestOverride = null;
                ServerCreatureProximity.EnsureSubscribed();
                model.Clear();
                slots.Clear();
                for (int i = 0; i < model.Capacity; i++) slots.Add(InventoryModel.Empty);
                if (catalog != null)
                    foreach (var item in startingItems) if (item != null) ServerTryAdd(catalog.IdOf(item));
                SyncEquipment();
                if (TryGetComponent(out IVitals vitals))
                {
                    vitals.ServerDowned += OnServerDowned;
                    vitals.ServerDied += DropEverything;
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            FlareLightRegistry.Remove(this);
            if (TryGetComponent(out IVitals vitals))
            {
                vitals.ServerDowned -= OnServerDowned;
                vitals.ServerDied -= DropEverything;
            }
            slots.OnListChanged -= OnListChanged;
            heldSlot.OnValueChanged -= OnHeldChanged;
            // Si un jugador se desconecta, suelta cualquier bengala encendida y deja en el suelo los objetos imprescindibles.
            if (!IsServer || NetworkManager == null || NetworkManager.ShutdownInProgress || catalog == null) return;
            ServerDropLitFlareIfAny(Vector3.down);
            for (int i = 0; i < model.Capacity; i++)
            {
                int id = model[i];
                if (!IsCritical(id)) continue;
                if (model.TryRemoveAt(i) != InventoryModel.Empty)
                    ServerSpawnPickup(id);
            }
        }

        /// <summary>Sin esto el equipo podría no acabar: no se va con quien se desconecta. La nota de la caja fuerte tampoco.</summary>
        private bool IsCritical(int id)
        {
            var item = catalog != null ? catalog.Get(id) : null;
            return item != null && (item.Kind is ItemKind.Objective or ItemKind.Key or ItemKind.Tool or ItemKind.Credential
                || (item.EffectiveRole & (MissionItemRole.MandatoryRoles | MissionItemRole.CodeNote)) != 0);
        }

        private struct Memory { public int[] Items; public byte Held; public ushort Rounds; }

        /// <summary>Solo lo que se va con él: lo imprescindible y la bengala encendida se quedan en el suelo, y no puede haber dos.</summary>
        void IRemembered.ServerRemember(PlayerRecord record)
        {
            var items = new int[model.Capacity];
            for (int i = 0; i < items.Length; i++) if (!IsCritical(model[i]) && litFlareSlot.Value != i) items[i] = model[i];
            record.Put(new Memory { Items = items, Held = heldSlot.Value, Rounds = rounds.Value });
        }

        void IRemembered.ServerRestore(PlayerRecord record)
        {
            if (!record.TryGet(out Memory was)) return;
            ServerSetCapacity(was.Items.Length);
            for (int i = 0; i < was.Items.Length; i++)
            {
                model.TrySetAt(i, was.Items[i]);
                slots[i] = was.Items[i];
            }
            heldSlot.Value = was.Held;
            rounds.Value = was.Rounds;
            SyncEquipment();
        }

        private bool IsDowned => TryGetComponent(out IVitals vitals) && vitals.IsDowned;
        private bool IsDarted => TryGetComponent(out IVitals vitals) && vitals.IsDarted;
        /// <summary>Con la cápsula de «El traslado» en brazos no se puede usar, soltar ni recargar nada.</summary>
        private bool HandsFull => IsSpawned && TransferMission.IsCarrying(OwnerClientId);
        private bool IsIncapacitated => IsDowned || IsDarted || HandsFull;

        private static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x)
            && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
            && !float.IsNaN(v.z) && !float.IsInfinity(v.z);

        /// <summary>Al caer, el fusible y la llave de la celda quedan en el suelo y cualquier bengala encendida cae ardiendo.</summary>
        private void OnServerDowned()
        {
            ServerDropLitFlareIfAny(Vector3.down);
            int id = FindItemOfKind(ItemKind.Objective);
            if (id != InventoryModel.Empty) ServerDrop(model.IndexOf(id));
            for (int i = 0; i < model.Capacity; i++)
                if (catalog.Get(model[i])?.EffectiveRole == MissionItemRole.CellKey) ServerDrop(i);
        }

        /// <summary>Al morir, todo lo que llevaba queda para los demás: llaves, baterías y bengala encendida.</summary>
        private void DropEverything()
        {
            ServerDropLitFlareIfAny(Vector3.down);
            for (int i = 0; i < model.Capacity; i++) ServerDrop(i);
        }

        private void OnListChanged(NetworkListEvent<int> e) => Changed?.Invoke();
        private void OnHeldChanged(byte previous, byte current)
        {
            // Encendida no se guarda: si no, las criaturas notarían una luz que nadie ve.
            if (IsServer && litFlareSlot.Value == previous && previous != current) ServerDropLitFlareIfAny(transform.forward * 1.2f);
            Changed?.Invoke();
        }

        /// <summary>Contenido replicado del hueco (válido en todos los equipos).</summary>
        public int GetItem(int slot) => slot >= 0 && slot < slots.Count ? slots[slot] : InventoryModel.Empty;

        /// <summary>Solo host: amplía o reduce los huecos del inventario (p. ej. mochila táctica de Logística).</summary>
        public void ServerSetCapacity(int newCapacity)
        {
            if (!IsServer || newCapacity < 1 || newCapacity == model.Capacity) return;
            model.Resize(newCapacity);
            while (slots.Count < newCapacity) slots.Add(InventoryModel.Empty);
            while (slots.Count > newCapacity) slots.RemoveAt(slots.Count - 1);
            if (heldSlot.Value >= newCapacity) heldSlot.Value = (byte)(newCapacity - 1);
            Changed?.Invoke();
        }

        public int SlotCount() => slots.Count;

        private int CountReplicated()
        {
            int n = 0;
            for (int i = 0; i < slots.Count; i++) if (slots[i] != InventoryModel.Empty) n++;
            return n;
        }

        // ---------------- Propietario ----------------

        /// <summary>D-20: el jugador local está leyendo la nota de la caja fuerte que lleva en la mano (solo en su equipo).</summary>
        public static bool ReadingCodeNote { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetReading() => ReadingCodeNote = false;

        private bool HoldsCodeNote()
        {
            var item = catalog != null ? catalog.Get(GetItem(selectedSlot)) : null;
            return item != null && item.EffectiveRole == MissionItemRole.CodeNote;
        }

        private void Update()
        {
            if (IsSpawned && IsServer && litFlareSlot.Value >= 0 && litFlareStartedAt.Value >= 0d && !FlareConfig.IsBurning(LitFlareElapsed))
                ServerExpireLitFlare();
            // Tampoco cabe encendida en un escondite: queda ardiendo fuera.
            if (IsSpawned && IsServer && litFlareSlot.Value >= 0 && HidingSpot.Of(OwnerClientId) is { } spot)
                ServerLeaveLitFlareAt(spot.ExitPosition);
            if (IsSpawned && IsServer && litFlareSlot.Value >= 0 && HandsFull) ServerLeaveLitFlareAt(transform.position);
            if (IsSpawned && IsServer) ServerTickVialDetector();

            // Se deja de leer al cambiar de objeto, soltarla o caer.
            if (IsSpawned && IsOwner && ReadingCodeNote && (!HoldsCodeNote() || IsIncapacitated)) ReadingCodeNote = false;
            if (!IsSpawned || !IsOwner || Cursor.lockState != CursorLockMode.Locked) return;
            if (TryGetComponent(out IVitals vitals) && vitals.IsDead) return;
            if (ControlInput.GameplayBlocked) return;
            FindActions();
            if (HandsFull)
            {
                if (Pressed(6)) ((TransferMission)SurpriseMission.Active).RequestPutDown();
                return;
            }
            for (int i = 0; i < 4; i++)
                if (Pressed(i)) Select(i);
            if (Capacity >= 5 && Keyboard.current != null && Keyboard.current.digit5Key.wasPressedThisFrame) Select(4);
            if (Pressed(4)) Select((selectedSlot + Capacity - 1) % Capacity);
            if (Pressed(5)) Select((selectedSlot + 1) % Capacity);
            if (Pressed(6)) RequestDrop(selectedSlot);
            if (Pressed(7)) RequestReloadOrBattery();
            if (Pressed(8)) RequestUseSelected();
            var scroll = actions[9];
            float wheel = scroll != null && ControlInput.IsGameplayActionAllowed(scroll) ? scroll.ReadValue<float>() : 0f;
            if (wheel > 0.1f) Select((selectedSlot + Capacity - 1) % Capacity);
            else if (wheel < -0.1f) Select((selectedSlot + 1) % Capacity);
        }

        // Las acciones se buscan una vez: pedirlas por nombre en cada fotograma componía una cadena por cada una.
        private static readonly string[] ActionPaths =
        {
            "Player/Select1", "Player/Select2", "Player/Select3", "Player/Select4", "Player/Previous", "Player/Next",
            "Player/Drop", "Player/Battery", "Player/UseSelected", "Player/InventoryWheel",
        };
        private readonly InputAction[] actions = new InputAction[10];
        private InputActionAsset actionsFrom;

        private void FindActions()
        {
            var asset = InputSystem.actions;
            if (asset == actionsFrom && actionsFrom != null) return;
            actionsFrom = asset;
            for (int i = 0; i < ActionPaths.Length; i++) actions[i] = asset != null ? asset.FindAction(ActionPaths[i], false) : null;
        }

        private bool Pressed(int i)
        {
            var action = actions[i];
            return action != null && ControlInput.IsGameplayActionAllowed(action) && action.WasPressedThisFrame();
        }

        public void Select(int slot)
        {
            if (slot < 0 || slot >= Capacity || slot == selectedSlot || (IsSpawned && !IsOwner)) return;
            selectedSlot = slot;
            if (IsSpawned) SelectRpc((byte)slot);
            Changed?.Invoke();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SelectRpc(byte slot, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId == OwnerClientId) ServerSelect(slot);
        }

        /// <summary>Solo host: qué hueco enseña. No cambia el contenido; un hueco que no existe se ignora.</summary>
        public bool ServerSelect(int slot)
        {
            if (!IsServer || !model.IsValidSlot(slot)) return false;
            heldSlot.Value = (byte)slot;
            return true;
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
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null) return;
            ServerDrop(slot);
        }

        /// <summary>Está apuntando con el arma (en todos los equipos).</summary>
        public bool IsAiming => aiming.Value;

        /// <summary>El propietario avisa a los demás de que apunta o deja de apuntar.</summary>
        internal void ShowAiming(bool on)
        {
            if (IsSpawned && IsOwner && aiming.Value != on) aiming.Value = on;
        }

        /// <summary>Pide al host usar el objeto del hueco elegido (batería: recargar). La linterna solo va con F.</summary>
        public void RequestUseSelected()
        {
            if (!IsSpawned || GetItem(selectedSlot) == InventoryModel.Empty) return;
            var item = catalog != null ? catalog.Get(GetItem(selectedSlot)) : null;
            if (item != null && item.EffectiveRole == MissionItemRole.CodeNote)
            {
                // Leerla no toca nada de la partida: se abre solo aquí, sin pasar por el host.
                ReadingCodeNote = !ReadingCodeNote;
                return;
            }
            if (item != null && item.Kind == ItemKind.Shells) RequestReload();
            else if (item != null && item.Kind == ItemKind.Shotgun && dropOrigin != null) FireShotgunRpc(selectedSlot, dropOrigin.forward);
            else if (item != null && item.Kind == ItemKind.DartGun && dropOrigin != null) FireDartRpc(selectedSlot, dropOrigin.forward);
            else if (item != null && item.Kind == ItemKind.Decoy && dropOrigin != null) ThrowDecoyRpc(selectedSlot, dropOrigin.forward);
            else if (item != null && item.Kind == ItemKind.Flare && dropOrigin != null) UseFlareRpc(selectedSlot, dropOrigin.forward);
            else if (item != null && item.Kind == ItemKind.Syringe && dropOrigin != null) UseSyringeRpc(selectedSlot, dropOrigin.forward);
            else if (item != null && item.Kind == ItemKind.DoorWedge && dropOrigin != null) PlaceWedgeRpc(selectedSlot, dropOrigin.forward);
            else UseSlotRpc(selectedSlot);
        }

        /// <summary>Pide al host cambiar la batería de la linterna con una del inventario.</summary>
        public void RequestUseBattery()
        {
            if (IsSpawned) UseBatteryRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseSlotRpc(int slot, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsIncapacitated) return;
            Reply(ServerUseSlot(slot));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void FireDartRpc(int slot, Vector3 direction, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null) return;
            Reply(ServerFireDart(slot, direction));
        }

        /// <summary>
        /// Solo host: dispara el lanzadardos del hueco hacia donde mira el jugador (la dirección la manda él; el origen es el del host).
        /// Se gasta haya acierto o no. Lo que reciba el dardo decide cuánto le dura.
        /// </summary>
        public ItemUseResult ServerFireDart(int slot, Vector3 direction)
        {
            if (!IsServer || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null || !model.IsValidSlot(slot)) return ItemUseResult.Nothing;
            var item = catalog != null ? catalog.Get(model[slot]) : null;
            if (item == null || item.Kind != ItemKind.DartGun || !IsFinite(direction) || direction.sqrMagnitude < 0.01f) return ItemUseResult.Nothing;
            var settings = DartSettings.Or(darts);
            Vector3 origin = dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.5f;
            direction.Normalize();
            model.TryRemoveAt(slot);
            slots[slot] = InventoryModel.Empty;

            Vector3 end = origin + direction * settings.Range;
            bool struck = false;
            IDartTarget wall = null;
            float wallAt = settings.Range;
            var hits = Physics.RaycastAll(origin, direction, settings.Range, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue; // su propio cuerpo
                end = hit.point;
                wallAt = hit.distance;
                wall = hit.collider.GetComponentInParent<IDartTarget>();
                break;
            }
            var body = DartBodies.Along(origin, direction, wallAt, transform, out float bodyAt);
            if (body != null) end = origin + direction * bodyAt;
            var target = body ?? wall;
            struck = target != null && target.ServerDart(settings);
            DartShotRpc(origin, end, body != null ? DartEnd.Body : wallAt < settings.Range ? DartEnd.Hard : DartEnd.Air);
            return struck ? ItemUseResult.DartHit : ItemUseResult.DartMissed;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ThrowDecoyRpc(int slot, Vector3 direction, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null) return;
            Reply(ServerThrowDecoy(slot, direction));
        }

        /// <summary>
        /// Solo host: da cuerda al mono del hueco (clic-clic, lo oyen todos) y, al cabo de un momento, lo lanza hacia donde mira el
        /// jugador (la dirección la manda él). Sale del inventario en cuanto se le da cuerda: es de un solo uso.
        /// </summary>
        public ItemUseResult ServerThrowDecoy(int slot, Vector3 direction)
        {
            if (!IsServer || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null || !model.IsValidSlot(slot)) return ItemUseResult.Nothing;
            var item = catalog != null ? catalog.Get(model[slot]) : null;
            if (item == null || item.Kind != ItemKind.Decoy || decoyPrefab == null || !IsFinite(direction) || direction.sqrMagnitude < 0.01f) return ItemUseResult.Nothing;
            model.TryRemoveAt(slot);
            slots[slot] = InventoryModel.Empty;
            WindDecoyRpc();
            StartCoroutine(ThrowAfterWinding(direction.normalized));
            return ItemUseResult.DecoyThrown;
        }

        private System.Collections.IEnumerator ThrowAfterWinding(Vector3 direction)
        {
            var settings = DecoySettings.Or(decoys);
            if (settings.WindSeconds > 0f) yield return new WaitForSeconds(settings.WindSeconds);
            if (!IsSpawned) yield break;
            Vector3 origin = dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.5f;
            // Si mientras daba cuerda lo han tumbado, se le cae a los pies en vez de lanzarlo.
            Vector3 velocity = IsIncapacitated ? Vector3.down : direction * settings.ThrowSpeed + Vector3.up * settings.ThrowLift;
            var instance = Instantiate(decoyPrefab, origin + direction * 0.25f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            instance.Spawn(destroyWithScene: true);
            if (instance.TryGetComponent(out NetworkDecoy decoy)) decoy.ServerLaunch(velocity, transform);
        }

        [Rpc(SendTo.Everyone)]
        private void WindDecoyRpc()
        {
            var clip = SoundFiles.Get("mono_cuerda");
            Vector3 at = dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.4f;
            if (clip != null) AudioSource.PlayClipAtPoint(clip, at, 0.9f);
        }

        // ---------------- Bengala, jeringa y cuña ----------------

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseFlareRpc(int slot, Vector3 direction, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null) return;
            Reply(ServerUseFlare(slot, direction));
        }

        /// <summary>
        /// Solo host: primer uso enciende la bengala (30 s totales); segundo uso la lanza conservando el tiempo transcurrido.
        /// </summary>
        public ItemUseResult ServerUseFlare(int slot, Vector3 direction)
        {
            if (!IsServer || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null || !model.IsValidSlot(slot)) return ItemUseResult.Nothing;
            var item = catalog != null ? catalog.Get(model[slot]) : null;
            if (item == null || item.Kind != ItemKind.Flare) return ItemUseResult.Nothing;

            if (litFlareSlot.Value == slot)
            {
                if (!IsFinite(direction) || direction.sqrMagnitude < 0.01f) direction = transform.forward;
                var s = FlareConfig;
                Vector3 velocity = direction.normalized * s.ThrowSpeed + Vector3.up * s.ThrowLift;
                return ServerDropLitFlareIfAny(velocity) ? ItemUseResult.FlareThrown : ItemUseResult.Nothing;
            }
            if (litFlareSlot.Value >= 0) return ItemUseResult.FlareAlreadyLit;

            litFlareSlot.Value = (sbyte)slot;
            litFlareStartedAt.Value = NetworkManager.ServerTime.Time;
            FlareIgniteRpc();
            return ItemUseResult.FlareLit;
        }

        private bool ServerDropLitFlareIfAny(Vector3 velocity)
        {
            if (!IsServer || litFlareSlot.Value < 0) return false;
            int slot = litFlareSlot.Value;
            double startedAt = litFlareStartedAt.Value;
            litFlareSlot.Value = -1;
            litFlareStartedAt.Value = -1d;

            if (model.IsValidSlot(slot))
            {
                int removed = model.TryRemoveAt(slot);
                slots[slot] = InventoryModel.Empty;
                if (removed != InventoryModel.Empty) ServerItemRemoved?.Invoke(this, removed);
            }

            if (flarePrefab == null || startedAt < 0d) return false;
            Vector3 origin = dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.4f;
            Vector3 flat = velocity.sqrMagnitude > 0.01f ? new Vector3(velocity.x, 0f, velocity.z) : transform.forward;
            if (flat.sqrMagnitude < 0.01f) flat = transform.forward;
            Vector3 spawnPos = origin + flat.normalized * 0.25f;
            if (Physics.Linecast(origin, spawnPos, out var hit, ~0, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController))
                spawnPos = origin;

            var instance = Instantiate(flarePrefab, spawnPos, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            instance.Spawn(destroyWithScene: true);
            if (instance.TryGetComponent(out NetworkFlare flare))
                flare.ServerLaunch(startedAt, velocity, transform);
            return true;
        }

        private void ServerExpireLitFlare() => ServerLeaveLitFlareAt(DropPosition());

        /// <summary>Solo host: la saca del inventario y la deja en el suelo con el tiempo que lleve ardiendo.</summary>
        private void ServerLeaveLitFlareAt(Vector3 place)
        {
            if (!IsServer || litFlareSlot.Value < 0) return;
            int slot = litFlareSlot.Value;
            double startedAt = litFlareStartedAt.Value;
            litFlareSlot.Value = -1;
            litFlareStartedAt.Value = -1d;
            if (model.IsValidSlot(slot))
            {
                int removed = model.TryRemoveAt(slot);
                slots[slot] = InventoryModel.Empty;
                if (removed != InventoryModel.Empty) ServerItemRemoved?.Invoke(this, removed);
            }
            if (flarePrefab != null && startedAt >= 0d)
            {
                var instance = Instantiate(flarePrefab, place, Quaternion.Euler(0f, transform.eulerAngles.y, 90f));
                instance.Spawn(destroyWithScene: true);
                if (instance.TryGetComponent(out NetworkFlare flare))
                    flare.ServerPlaceOnGround(startedAt, place);
            }
        }

        [Rpc(SendTo.Everyone)]
        private void FlareIgniteRpc()
        {
            Vector3 at = dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.4f;
            AudioSource.PlayClipAtPoint(ProceduralSounds.FlareIgnite, at, 0.85f);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseSyringeRpc(int slot, Vector3 direction, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null) return;
            Reply(ServerUseSyringe(slot, direction));
        }

        /// <summary>
        /// Solo host: inicia la reanimación rápida (1 s) con jeringa sobre un compañero derribado cercano y a la vista.
        /// La jeringa solo se gasta si completa la reanimación; dos jugadores a la vez solo gastan una.
        /// </summary>
        public ItemUseResult ServerUseSyringe(int slot, Vector3 direction)
        {
            if (!IsServer || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null || !model.IsValidSlot(slot)) return ItemUseResult.Nothing;
            int syringeId = model[slot];
            var item = catalog != null ? catalog.Get(syringeId) : null;
            if (item == null || item.Kind != ItemKind.Syringe) return ItemUseResult.Nothing;
            if (!IsFinite(direction) || direction.sqrMagnitude < 0.01f) direction = transform.forward;
            direction.Normalize();

            var s = SyringeConfig;
            Vector3 origin = dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.45f;
            IRevivable best = null;
            float bestAngle = s.AimMaxAngle;
            var all = RevivableRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                var candidate = all[i];
                if (candidate == null) continue;
                float dist = Vector3.Distance(transform.position, candidate.Root.position);
                bool los = HasClearLineOfSight(origin, candidate.Center, candidate.Root);
                if (!SyringeRules.CanStart(true, IsIncapacitated, HidingSpot.Of(OwnerClientId) != null,
                        candidate.OwnerId == OwnerClientId, candidate.IsDowned, candidate.IsDead, candidate.IsBeingRevived,
                        dist, s.Range, los))
                    continue;

                float angle = Vector3.Angle(direction, candidate.Center - origin);
                if (angle <= bestAngle)
                {
                    bestAngle = angle;
                    best = candidate;
                }
            }

            if (best == null) return ItemUseResult.SyringeNoTarget;

            bool started = best.ServerBeginFastRevive(
                OwnerClientId,
                s.ReviveSeconds,
                canContinue: () => IsSpawned && !IsIncapacitated && HidingSpot.Of(OwnerClientId) == null && ServerHas(syringeId),
                onCompleted: () =>
                {
                    if (ServerTryConsume(syringeId))
                        SyringeUseRpc(best.Center);
                });
            return started ? ItemUseResult.SyringeStarted : ItemUseResult.SyringeNoTarget;
        }

        private bool HasClearLineOfSight(Vector3 from, Vector3 to, Transform targetRoot)
        {
            Vector3 d = to - from;
            float dist = d.magnitude;
            if (dist < 0.05f) return true;
            var hits = Physics.RaycastAll(from, d / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var t = hits[i].collider.transform;
                if (t.IsChildOf(transform) || (targetRoot != null && t.IsChildOf(targetRoot))) continue;
                if (hits[i].collider is CharacterController) continue;
                return false;
            }
            return true;
        }

        [Rpc(SendTo.Everyone)]
        private void SyringeUseRpc(Vector3 at) => AudioSource.PlayClipAtPoint(ProceduralSounds.SyringeUse, at, 0.85f);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void PlaceWedgeRpc(int slot, Vector3 direction, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null) return;
            Reply(ServerPlaceWedge(slot, direction));
        }

        /// <summary>Solo host: coloca una cuña en la puerta de bisagra cerrada a la que apunta el jugador.</summary>
        public ItemUseResult ServerPlaceWedge(int slot, Vector3 direction)
        {
            if (!IsServer || IsIncapacitated || HidingSpot.Of(OwnerClientId) != null || !model.IsValidSlot(slot)) return ItemUseResult.Nothing;
            int wedgeId = model[slot];
            var item = catalog != null ? catalog.Get(wedgeId) : null;
            if (item == null || item.Kind != ItemKind.DoorWedge) return ItemUseResult.Nothing;
            if (!IsFinite(direction) || direction.sqrMagnitude < 0.01f) direction = transform.forward;
            direction.Normalize();

            var s = DoorWedgeConfig;
            Vector3 origin = dropOrigin != null ? dropOrigin.position : transform.position + Vector3.up * 1.45f;
            float maxDist = s.PlaceRange + NetworkInteractable.ServerSlack;
            var hits = Physics.RaycastAll(origin, direction, maxDist, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            NetworkDoor door = null;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                door = hits[i].collider.GetComponentInParent<NetworkDoor>();
                if (door != null) break;
                if (!hits[i].collider.isTrigger) break;
            }

            if (door == null || door.DistanceFrom(transform.position + Vector3.up * NetworkInteractable.PlayerCenterHeight) > maxDist)
                return ItemUseResult.WedgeInvalidDoor;
            if (!door.CanBeWedged) return ItemUseResult.WedgeInvalidDoor;
            if (!door.ServerPlaceWedge(s.ExtraForceSeconds, s.RemoveSeconds, OwnerClientId))
                return ItemUseResult.WedgeInvalidDoor;

            model.TryRemoveAt(slot);
            slots[slot] = InventoryModel.Empty;
            ServerItemRemoved?.Invoke(this, wedgeId);
            return ItemUseResult.WedgePlaced;
        }

        /// <summary>Solo host: devuelve la cuña al jugador tras quitarla de una puerta (o al suelo si tiene el inventario lleno).</summary>
        public void ServerRecoverWedge(Vector3 fallbackDropPosition)
        {
            if (!IsServer || catalog == null) return;
            int wedgeId = InventoryModel.Empty;
            for (int i = 1; i <= catalog.Count; i++)
            {
                var def = catalog.Get(i);
                if (def != null && def.Kind == ItemKind.DoorWedge)
                {
                    wedgeId = i;
                    break;
                }
            }
            if (wedgeId == InventoryModel.Empty) return;
            if (ServerTryAdd(wedgeId) >= 0) return;
            Vector3 at = Physics.Raycast(fallbackDropPosition + Vector3.up * 0.4f, Vector3.down, out var ground, 3f, ~0, QueryTriggerInteraction.Ignore)
                ? ground.point
                : DropPosition();
            ServerSpawnItemAt(wedgeId, at);
        }

        /// <summary>Dónde acaba el dardo: solo cambia cómo suena.</summary>
        private enum DartEnd : byte { Air, Body, Hard }

        [Rpc(SendTo.Everyone)]
        private void DartShotRpc(Vector3 origin, Vector3 end, DartEnd into)
        {
            PlayAt("dardo_disparo", origin, 1f, 2.5f, 0f);
            if (into == DartEnd.Air) return;
            // El dardo tarda en llegar: a lo lejos, el golpe se oye después del disparo.
            PlayAt(into == DartEnd.Body ? "dardo_impacto" : "dardo_pared", end, 1f, 5f, 0.05f + Vector3.Distance(origin, end) / 60f);
        }

        /// <summary>Sonido suelto en un punto. <paramref name="near"/>: hasta dónde se oye entero (PlayClipAtPoint usa 1 m y a diez ya no se nota).</summary>
        private static void PlayAt(string clip, Vector3 at, float volume, float near, float delay)
        {
            var sound = SoundFiles.Get(clip);
            if (sound == null) return;
            var source = new GameObject("Sonido_" + clip).AddComponent<AudioSource>();
            source.transform.position = at;
            source.clip = sound;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = near;
            source.maxDistance = 45f;
            source.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
            source.PlayDelayed(delay);
            Destroy(source.gameObject, delay + sound.length / 0.9f);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseBatteryRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || IsIncapacitated) return;
            Reply(ServerUseBattery());
        }

        private void Reply(ItemUseResult result)
        {
            if (Describe(result) != null) FeedbackRpc(result, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void FeedbackRpc(ItemUseResult result, RpcParams rpcParams) => PlayerFeedback.ShowLocal(Describe(result));

        public static string Describe(ItemUseResult result) => result switch
        {
            ItemUseResult.NoBattery => "No tienes baterías",
            ItemUseResult.AlreadyFull => "La linterna ya está cargada",
            ItemUseResult.NotEquipped => EquipmentText.Describe(EquipmentUseResult.NotEquipped),
            ItemUseResult.Recharging => EquipmentText.Describe(EquipmentUseResult.Busy),
            ItemUseResult.FlashlightEmpty => EquipmentText.Describe(EquipmentUseResult.Empty),
            ItemUseResult.UseKeyOnDoor => $"Usa la llave en su puerta ({ControlInput.Prompt("Interact")})",
            ItemUseResult.UseOnTarget => $"Llévalo a su sitio y pulsa {ControlInput.Prompt("Interact")}",
            ItemUseResult.DartHit => "Dardo en el blanco",
            ItemUseResult.DartMissed => "El dardo se ha perdido",
            ItemUseResult.ShotgunEmpty => FindItemOfKindText(),
            ItemUseResult.ShotgunNoShells => "No tienes cartuchos",
            ItemUseResult.ShotgunStillLoaded => "Aún le queda un cartucho",
            ItemUseResult.ShellsNeedGun => "Son para la escopeta",
            ItemUseResult.DecoyThrown => null,
            ItemUseResult.FlareLit => null,
            ItemUseResult.FlareThrown => null,
            ItemUseResult.FlareAlreadyLit => "Ya tienes una bengala encendida",
            ItemUseResult.SyringeStarted => "Aplicando adrenalina (1 s)...",
            ItemUseResult.SyringeNoTarget => "Apunta de cerca a un compañero derribado",
            ItemUseResult.WedgePlaced => "Cuña colocada",
            ItemUseResult.WedgeInvalidDoor => "Solo sirve en una puerta de bisagra cerrada",
            _ => null,
        };

        /// <summary>Solo host: usar el objeto de un hueco según su tipo.</summary>
        public ItemUseResult ServerUseSlot(int slot)
        {
            if (!IsServer || IsIncapacitated || !model.IsValidSlot(slot)) return ItemUseResult.Nothing;
            var item = catalog != null ? catalog.Get(model[slot]) : null;
            if (item == null) return ItemUseResult.Nothing;
            switch (item.Kind)
            {
                case ItemKind.Flashlight:
                    return ItemUseResult.Nothing; // solo va con F: el clic ni la toca ni dice nada
                case ItemKind.Battery: return ServerUseBattery();
                case ItemKind.Key: return ItemUseResult.UseKeyOnDoor;
                case ItemKind.Objective: return ItemUseResult.UseOnTarget;
                default: return ItemUseResult.Nothing;
            }
        }

        /// <summary>
        /// Solo host: gasta una batería y empieza el cambio de batería (3 s) de la linterna.
        /// La batería se gasta al empezar: no se puede reutilizar ni duplicar.
        /// </summary>
        public ItemUseResult ServerUseBattery()
        {
            if (!IsServer || IsIncapacitated) return ItemUseResult.Nothing;
            var rechargeable = GetComponent<IRechargeable>();
            if (rechargeable == null) return ItemUseResult.Nothing;
            var equipment = GetComponent<IHandEquipment>();
            if (equipment != null && !equipment.IsEquipped) return ItemUseResult.NotEquipped;
            if (rechargeable.IsRecharging) return ItemUseResult.Recharging;
            int batteryId = FindItemOfKind(ItemKind.Battery);
            if (batteryId == InventoryModel.Empty) return ItemUseResult.NoBattery;
            if (!rechargeable.ServerCanRecharge) return ItemUseResult.AlreadyFull;

            ServerTryConsume(batteryId);
            rechargeable.ServerBeginRecharge(1f);
            return ItemUseResult.Ok;
        }

        /// <summary>Solo host: avisa al equipo (linterna) de si el jugador lleva su objeto.</summary>
        private void SyncEquipment()
        {
            var equipment = GetComponent<IHandEquipment>();
            if (IsServer && equipment != null) equipment.ServerSetEquipped(FindItemOfKind(ItemKind.Flashlight) != InventoryModel.Empty);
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

        /// <summary>Solo host: calcula el nivel de reacción del vial en mano (0, 1 o 2) y replica solo ese nivel.</summary>
        private void ServerTickVialDetector()
        {
            bool dead = TryGetComponent(out IVitals vitals) && vitals.IsDead;
            bool holdingVial = !dead && !IsIncapacitated && catalog != null
                && model.IsValidSlot(heldSlot.Value)
                && catalog.Get(model[heldSlot.Value]) is { EffectiveRole: MissionItemRole.Vial };

            if (!holdingVial)
            {
                vialDetector.Reset();
                vialLevelTestOverride = null;
                if (vialReactionLevel.Value != 0) vialReactionLevel.Value = 0;
                return;
            }

            if (vialLevelTestOverride.HasValue)
            {
                byte forced = (byte)vialLevelTestOverride.Value;
                if (vialReactionLevel.Value != forced) vialReactionLevel.Value = forced;
                return;
            }

            float dist = ServerCreatureProximity.NearestDistance(transform.position);
            var level = vialDetector.Tick(dist, MatchSetup.Difficulty, Time.deltaTime, VialConfig);
            if (vialReactionLevel.Value != (byte)level) vialReactionLevel.Value = (byte)level;
        }

        /// <summary>Solo host (pruebas y capturas): fija un nivel concreto mientras el vial está en la mano.</summary>
        public void ServerSetVialLevelForTests(VialReactionLevel? level)
        {
            if (!IsServer) return;
            vialLevelTestOverride = level;
            if (level.HasValue) vialReactionLevel.Value = (byte)level.Value;
            else
            {
                vialDetector.Reset();
                vialReactionLevel.Value = 0;
            }
        }

        public bool ServerHas(int itemId) => IsServer && model.Contains(itemId);

        /// <summary>Solo host. Devuelve el hueco ocupado o -1 si no cabe.</summary>
        public int ServerTryAdd(int itemId)
        {
            if (!IsServer) return -1;
            int slot = model.TryAdd(itemId);
            if (slot < 0) return -1;
            slots[slot] = itemId;
            if (catalog != null && catalog.Get(itemId) is { Kind: ItemKind.Shotgun }) SetRounds(slot, ShotgunConfig.LoadedWhenFound);
            ServerItemAdded?.Invoke(this, itemId);
            SyncEquipment();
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
            SyncEquipment();
            return true;
        }

        /// <summary>Solo host. Saca el objeto y lo deja en el suelo delante del jugador. Si es una bengala encendida, cae ardiendo.</summary>
        public NetworkPickup ServerDrop(int slot)
        {
            if (!IsServer || !model.IsValidSlot(slot)) return null;
            if (litFlareSlot.Value == slot)
            {
                ServerDropLitFlareIfAny(transform.forward * 1.4f + Vector3.up * 0.4f);
                return null;
            }
            int itemId = model[slot];
            if (itemId == InventoryModel.Empty || pickupPrefab == null) return null;
            int loaded = RoundsIn(slot);

            model.TryRemoveAt(slot);
            slots[slot] = InventoryModel.Empty;
            ServerItemRemoved?.Invoke(this, itemId);
            SyncEquipment();

            var pickup = ServerSpawnPickup(itemId);
            if (catalog != null && catalog.Get(itemId) is { Kind: ItemKind.Shotgun }) pickup.ServerRounds = loaded; // los cartuchos que le quedaban van con ella
            StimulusService.TryEmit(StimulusType.DropItem, pickup.transform.position, OwnerClientId);
            return pickup;
        }

        /// <summary>Solo host: deja un objeto en el suelo en un sitio concreto (herramientas de prueba, F4).</summary>
        public NetworkPickup ServerSpawnItemAt(int itemId, Vector3 position)
        {
            if (!IsServer || pickupPrefab == null || catalog == null || catalog.Get(itemId) == null) return null;
            var instance = Instantiate(pickupPrefab, position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            var pickup = instance.GetComponent<NetworkPickup>();
            pickup.ServerSetItem(itemId);
            instance.Spawn(destroyWithScene: true);
            return pickup;
        }

        /// <summary>Solo host: deja en el suelo, delante, un objeto que no sale del inventario (suministros de Logística).</summary>
        public NetworkPickup ServerSpawnInFront(int itemId) =>
            IsServer && pickupPrefab != null && catalog != null && catalog.Get(itemId) != null ? ServerSpawnPickup(itemId) : null;

        private NetworkPickup ServerSpawnPickup(int itemId)
        {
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

    public enum ItemUseResult : byte
    {
        Ok = 0,
        Nothing = 1,
        NoBattery = 2,
        AlreadyFull = 3,
        NotEquipped = 4,
        Recharging = 5,
        FlashlightEmpty = 6,
        UseKeyOnDoor = 7,
        UseOnTarget = 8,
        DartHit = 9,
        DartMissed = 10,
        DecoyThrown = 11,
        FlareLit = 12,
        FlareThrown = 13,
        FlareAlreadyLit = 14,
        SyringeStarted = 15,
        SyringeNoTarget = 16,
        WedgePlaced = 17,
        WedgeInvalidDoor = 18,
        ShotgunFired = 19,
        ShotgunEmpty = 20,
        ShotgunNoShells = 21,
        ShotgunStillLoaded = 22,
        ShotgunReloaded = 23,
        ShellsNeedGun = 24,
    }
}
