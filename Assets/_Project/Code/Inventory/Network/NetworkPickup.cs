using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Objeto en el suelo que se puede recoger. Al recogerlo el host lo pasa al inventario y lo
    /// retira de la red en la misma operación, así nunca existe a la vez en el suelo y en un inventario.
    /// </summary>
    public sealed class NetworkPickup : NetworkInteractable
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private ItemDefinition initialItem;
        [SerializeField] private Transform visual;
        [SerializeField] private Renderer[] tinted;

        private readonly NetworkVariable<int> itemId = new(InventoryModel.Empty, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        // Sitio sorteado por el host (solo objetos de la escena): se aplica al aparecer, también a quien entra después.
        private readonly NetworkVariable<Vector3> place = new(Vector3.positiveInfinity, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private bool hasPendingPlace, hasPendingItemId;
        private Vector3 pendingPlace;
        private int pendingItemId;
        private bool taken;
        private GameObject modelInstance, shownModel;
        private MaterialPropertyBlock block;

        public int ItemId => itemId.Value;
        /// <summary>Solo host: cartuchos que le quedan si es una escopeta que alguien ha soltado; negativo, los de fábrica.</summary>
        public int ServerRounds { get; set; } = -1;
        public ItemDefinition Item => catalog != null ? catalog.Get(itemId.Value) : null;
        public bool IsTaken => taken;
        public ItemKind InitialKind => initialItem != null ? initialItem.Kind : default;
        public MissionItemRole InitialRole => initialItem != null ? initialItem.EffectiveRole : MissionItemRole.None;

        private static readonly System.Collections.Generic.List<NetworkPickup> spawned = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => spawned.Clear();

        /// <summary>Añade a <paramref name="results"/> llaves, herramientas u objetivos sin recoger dentro de <paramref name="radius"/>.</summary>
        public static void CollectKeyItems(Vector3 from, float radius, System.Collections.Generic.List<Vector3> results)
        {
            float r2 = radius * radius;
            foreach (var p in spawned)
            {
                if (p == null || p.taken || !p.gameObject.activeInHierarchy) continue;
                var item = p.Item;
                if (item == null || item.Kind is not (ItemKind.Key or ItemKind.Tool or ItemKind.Objective)) continue;
                if ((p.transform.position - from).sqrMagnitude <= r2) results.Add(p.transform.position);
            }
        }

        public override void OnNetworkSpawn()
        {
            spawned.Add(this);
            if (IsServer)
            {
                if (hasPendingItemId)
                {
                    itemId.Value = pendingItemId;
                    hasPendingItemId = false;
                }
                else if (itemId.Value == InventoryModel.Empty && initialItem != null && catalog != null)
                {
                    itemId.Value = catalog.IdOf(initialItem);
                }

                if (hasPendingPlace)
                {
                    place.Value = pendingPlace;
                    hasPendingPlace = false;
                }
                else if (IsInScene)
                {
                    var scatter = FindAnyObjectByType<ItemScatter>();
                    if (scatter != null && scatter.TryPlace(this, out var at)) place.Value = at;
                }
            }
            place.OnValueChanged += OnPlaced;
            ApplyPlace();
            itemId.OnValueChanged += OnItemChanged;
            ApplyVisual();
        }

        public override void OnNetworkDespawn()
        {
            spawned.Remove(this);
            itemId.OnValueChanged -= OnItemChanged;
            place.OnValueChanged -= OnPlaced;
            // Los objetos colocados en la escena no se destruyen (Netcode lo desaconseja): se ocultan en todos los equipos.
            if (IsInScene) gameObject.SetActive(false);
        }

        private bool IsInScene => NetworkObject.IsSceneObject != false;

        private void OnItemChanged(int previous, int current) => ApplyVisual();
        private void OnPlaced(Vector3 previous, Vector3 current) => ApplyPlace();

        private void ApplyPlace()
        {
            if (!float.IsInfinity(place.Value.x)) transform.position = place.Value;
        }

        /// <summary>Solo host: actualiza la posición replicada si la misión resuelve el reparto tras el spawn.</summary>
        public void ServerSetPlace(Vector3 position)
        {
            if (!IsSpawned)
            {
                hasPendingPlace = true;
                pendingPlace = position;
                transform.position = position;
                return;
            }
            if (!IsServer) return;
            place.Value = position;
            ApplyPlace();
        }

        /// <summary>Solo host, antes o después de aparecer: qué objeto es.</summary>
        public void ServerSetItem(int id)
        {
            if (!IsSpawned)
            {
                hasPendingItemId = true;
                pendingItemId = id;
                return;
            }
            if (!IsServer) return;
            itemId.Value = id;
            ApplyVisual();
        }

        private void ApplyVisual()
        {
            var item = Item;
            if (item == null) return;
            if (item.Model != null)
            {
                ShowModel(item.Model);
                return;
            }
            if (visual != null) visual.localScale = item.Size;
            block ??= new MaterialPropertyBlock();
            if (tinted == null) return;
            foreach (var r in tinted)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColor, item.Color);
                r.SetPropertyBlock(block);
            }
        }

        private void ShowModel(GameObject prefab)
        {
            if (shownModel == prefab) return;
            shownModel = prefab;
            if (modelInstance != null) Destroy(modelInstance);
            modelInstance = Instantiate(prefab, transform);
            ItemOutline.Add(modelInstance, catalog.Outline);
            if (visual != null) visual.gameObject.SetActive(false);
        }

        public override string GetPrompt()
        {
            var item = Item;
            return item != null ? $"Recoger {item.DisplayName}" : "Recoger";
        }

        /// <summary>Dentro de un mueble cerrado no se apunta ni se coge (D-20).</summary>
        public override bool IsAvailable => !NetworkContainer.Hides(transform.position);

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (NetworkContainer.Hides(transform.position)) return InteractionResult.NotAllowed;
            if (taken || itemId.Value == InventoryModel.Empty) return InteractionResult.Busy;
            var inventory = InventoryOf(clientId);
            if (inventory == null) return InteractionResult.NotAllowed;
            return inventory.IsFull ? InteractionResult.InventoryFull : InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            var inventory = InventoryOf(clientId);
            int slot = inventory != null ? inventory.ServerTryAdd(itemId.Value) : -1;
            if (slot < 0) return;
            if (ServerRounds >= 0) inventory.ServerSetRounds(slot, ServerRounds);
            taken = true;
            StimulusService.TryEmit(StimulusType.PickupItem, transform.position, clientId);
            PlayPickupSoundRpc(transform.position);
            NetworkObject.Despawn(destroy: !IsInScene);
        }

        // El objeto desaparece al instante: el sonido se reproduce en un punto suelto en cada equipo.
        [Rpc(SendTo.Everyone)]
        private void PlayPickupSoundRpc(Vector3 position) => AudioSource.PlayClipAtPoint(ProceduralSounds.Click, position, 0.6f);

        private PlayerInventory InventoryOf(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return null;
            return client.PlayerObject.GetComponent<PlayerInventory>();
        }

        private void Update()
        {
            // Giro suave para que se distinga en el greybox (solo visual).
            if (visual != null && visual.gameObject.activeSelf) visual.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
        }
    }
}
