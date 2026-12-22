using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Solo host: tras el reparto de los objetos obligatorios, las pilas y el mono de cuerda, coloca las bengalas,
    /// jeringas y cuñas en sitios que hayan quedado libres usando la misma semilla de la partida.
    /// En solitario la jeringa no aparece y en su lugar sale una cuña adicional.
    /// </summary>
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

        /// <summary>Solo pruebas: cuántos objetos de apoyo se repartieron en la última partida.</summary>
        public static int LastFlares { get; private set; }
        public static int LastSyringes { get; private set; }
        public static int LastWedges { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStats() => LastFlares = LastSyringes = LastWedges = 0;

        private void Update()
        {
            if (done) return;
            var nm = NetworkManager.Singleton;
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
            Spawn(scatter, SupportItemsSettings.Or(settings).CountsFor(MatchSetup.Difficulty, players));
        }

        private void Spawn(ItemScatter scatter, SupportItemsSettings.Counts counts)
        {
            LastFlares = LastSyringes = LastWedges = 0;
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
                scatter.FavoredZones);

            foreach (var a in assignments)
            {
                ItemDefinition def = a.Kind switch
                {
                    ItemKind.Flare => flareItem,
                    ItemKind.Syringe => syringeItem,
                    ItemKind.DoorWedge => doorWedgeItem,
                    _ => null,
                };
                if (def == null) continue;
                int id = catalog.IdOf(def);
                if (id == InventoryModel.Empty) continue;

                var instance = Instantiate(pickupPrefab, free[a.SpotIndex], Quaternion.Euler(0f, (a.SpotIndex * 97) % 360, 0f));
                var pickup = instance.GetComponent<NetworkPickup>();
                pickup.ServerSetItem(id);
                pickup.ServerSetPlace(free[a.SpotIndex]);
                instance.Spawn(destroyWithScene: true);

                if (a.Kind == ItemKind.Flare) LastFlares++;
                else if (a.Kind == ItemKind.Syringe) LastSyringes++;
                else if (a.Kind == ItemKind.DoorWedge) LastWedges++;
            }
        }
    }
}
