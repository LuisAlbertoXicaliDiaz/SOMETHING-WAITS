using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Solo host: tras el reparto de los objetos obligatorios, las pilas y el mono de cuerda, coloca las bengalas,
    /// jeringas, cuñas y lanzadardos en sitios que hayan quedado libres usando la misma semilla de la partida.
    /// En solitario la jeringa no aparece y en su lugar sale una cuña adicional; en cuanto entra un compañero, vuelve a ser jeringa.
    /// </summary>
    [DefaultExecutionOrder(10)] // después de DecoyScatter: los monos no miran si hay otro objeto en el sitio
    public sealed class SupportItemScatter : MonoBehaviour
    {
        [SerializeField] private NetworkObject pickupPrefab;
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private ItemDefinition flareItem;
        [SerializeField] private ItemDefinition syringeItem;
        [SerializeField] private ItemDefinition doorWedgeItem;
        [SerializeField] private SupportItemsSettings settings;
        [Tooltip("Distancia mínima a cualquier otro objeto ya colocado para no superponerse.")]
        [SerializeField] private float clearance = 0.6f;

        private bool done;
        private readonly List<NetworkPickup> soloSwaps = new(); // cuñas que ocupan el sitio de una jeringa

        /// <summary>Solo pruebas: cuántos objetos de apoyo se repartieron en la última partida.</summary>
        public static int LastFlares { get; private set; }
        public static int LastSyringes { get; private set; }
        public static int LastWedges { get; private set; }
        public static int LastDartGuns { get; private set; }
        public static int LastShotguns { get; private set; }
        public static int LastShells { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStats() => LastFlares = LastSyringes = LastWedges = LastDartGuns = LastShotguns = LastShells = 0;

        private void Update()
        {
            var nm = NetworkManager.Singleton;
            if (done)
            {
                if (soloSwaps.Count > 0 && nm != null && nm.IsServer && nm.ConnectedClientsIds.Count > 1) ServerRestoreSyringes();
                return;
            }
            if (nm == null || !nm.IsListening || !nm.IsServer) return;
            if (!ItemScatter.Enabled)
            {
                done = true;
                return;
            }
            var scatter = FindAnyObjectByType<ItemScatter>();
            if (scatter == null || !scatter.IsPlanned) return;
            done = true;
            int players = Mathf.Max(1, nm.ConnectedClientsIds.Count);
            // El reparto ocurre al abrir la partida, cuando solo está el host: se sortea siempre como en cooperativo.
            Spawn(scatter, SupportItemsSettings.Or(settings).CountsFor(MatchSetup.Difficulty, 2), solo: players <= 1);
        }

        /// <summary>Solo host: ya hay compañeros; las cuñas que nadie ha cogido y guardaban el sitio de una jeringa pasan a serlo.</summary>
        public void ServerRestoreSyringes()
        {
            int id = catalog != null && syringeItem != null ? catalog.IdOf(syringeItem) : InventoryModel.Empty;
            foreach (var pickup in soloSwaps)
            {
                if (id == InventoryModel.Empty || pickup == null || !pickup.IsSpawned || pickup.IsTaken) continue;
                pickup.ServerSetItem(id);
                LastSyringes++;
                LastWedges--;
            }
            soloSwaps.Clear();
        }

        private void Spawn(ItemScatter scatter, SupportItemsSettings.Counts counts, bool solo)
        {
            ResetStats();
            if (pickupPrefab == null || catalog == null) return;

            // Recoge posiciones de pickups ya existentes en escena (obligatorios, pilas, lanzadardos, monos).
            var occupied = new List<Vector3>();
            foreach (var existing in FindObjectsByType<NetworkPickup>(FindObjectsSortMode.None))
            {
                if (existing != null && existing.gameObject.activeInHierarchy)
                    occupied.Add(existing.transform.position);
            }

            var free = new List<Vector3>();
            var zones = new List<string>();
            float sqrClearance = clearance * clearance;
            for (int i = 0; i < scatter.Spots.Count; i++)
            {
                var spot = scatter.Spots[i];
                string spotId = string.IsNullOrEmpty(spot.Id) ? $"{spot.Zone}_{i}" : spot.Id;
                if (scatter.IsUnused(spotId) || scatter.NearPlanned(spot.Position, clearance)) continue;
                bool nearOther = false;
                for (int j = 0; j < occupied.Count; j++)
                {
                    if ((occupied[j] - spot.Position).sqrMagnitude < sqrClearance)
                    {
                        nearOther = true;
                        break;
                    }
                }
                if (nearOther) continue;
                free.Add(spot.Position);
                zones.Add(spot.Zone);
            }

            var assignments = SupportItemPlan.Choose(
                zones,
                counts.Flares,
                counts.Syringes,
                counts.Wedges,
                scatter.ActiveSeed ^ 0x53757070,
                scatter.FavoredZones,
                counts.DartGuns,
                counts.Shotguns,
                counts.Shells);

            foreach (var a in assignments)
            {
                bool swap = solo && a.Kind == ItemKind.Syringe;
                var kind = swap ? ItemKind.DoorWedge : a.Kind;
                ItemDefinition def = kind switch
                {
                    ItemKind.Flare => flareItem,
                    ItemKind.Syringe => syringeItem,
                    ItemKind.DoorWedge => doorWedgeItem,
                    _ => OfKind(kind),
                };
                if (def == null) continue;
                int id = catalog.IdOf(def);
                if (id == InventoryModel.Empty) continue;

                var instance = Instantiate(pickupPrefab, free[a.SpotIndex], Quaternion.Euler(0f, (a.SpotIndex * 97) % 360, 0f));
                var pickup = instance.GetComponent<NetworkPickup>();
                pickup.ServerSetItem(id);
                pickup.ServerSetPlace(free[a.SpotIndex]);
                instance.Spawn(destroyWithScene: true);
                if (swap) soloSwaps.Add(pickup);

                if (kind == ItemKind.Flare) LastFlares++;
                else if (kind == ItemKind.Syringe) LastSyringes++;
                else if (kind == ItemKind.DoorWedge) LastWedges++;
                else if (kind == ItemKind.DartGun) LastDartGuns++;
                else if (kind == ItemKind.Shotgun) LastShotguns++;
                else if (kind == ItemKind.Shells) LastShells++;
            }
        }

        /// <summary>El objeto de ese tipo, del catálogo: así la escena no necesita otra referencia.</summary>
        private ItemDefinition OfKind(ItemKind kind)
        {
            for (int i = 1; i <= catalog.Count; i++) if (catalog.Get(i) is { } item && item.Kind == kind) return item;
            return null;
        }
    }
}
