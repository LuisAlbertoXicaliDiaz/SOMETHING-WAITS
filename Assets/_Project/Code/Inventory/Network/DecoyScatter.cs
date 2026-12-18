using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Solo host: al empezar la partida reparte los monos de cuerda por los sitios de objetos que el reparto de la misión ha
    /// dejado libres, con la misma semilla. Menos monos en Pesadilla. Si las pruebas desactivan el reparto, no pone ninguno.
    /// </summary>
    public sealed class DecoyScatter : MonoBehaviour
    {
        [SerializeField] private NetworkObject pickupPrefab;
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private ItemDefinition decoyItem;
        [SerializeField] private DecoySettings settings;
        [Tooltip("Distancia mínima a un objeto de la misión para no ponerlo encima.")]
        [SerializeField] private float clearance = 0.6f;

        private bool done;

        /// <summary>Solo pruebas: monos puestos por el último reparto.</summary>
        public static int LastCount { get; private set; }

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
            Spawn(scatter, DecoySettings.Or(settings).CountFor(MatchSetup.IsNightmare));
        }

        private void Spawn(ItemScatter scatter, int count)
        {
            LastCount = 0;
            if (pickupPrefab == null || catalog == null || decoyItem == null || count <= 0) return;
            int id = catalog.IdOf(decoyItem);
            if (id == InventoryModel.Empty) return;

            var free = new List<Vector3>();
            var zones = new List<string>();
            for (int i = 0; i < scatter.Spots.Count; i++)
            {
                var spot = scatter.Spots[i];
                string spotId = string.IsNullOrEmpty(spot.Id) ? $"{spot.Zone}_{i}" : spot.Id;
                if (scatter.IsUnused(spotId) || scatter.NearPlanned(spot.Position, clearance)) continue;
                free.Add(spot.Position);
                zones.Add(spot.Zone);
            }
            foreach (int index in DecoyPlan.Choose(zones, count, scatter.ActiveSeed ^ 0x4D6F6E6F, scatter.FavoredZones))
            {
                var instance = Instantiate(pickupPrefab, free[index], Quaternion.Euler(0f, (index * 137) % 360, 0f));
                var pickup = instance.GetComponent<NetworkPickup>();
                pickup.ServerSetItem(id);
                pickup.ServerSetPlace(free[index]);
                instance.Spawn(destroyWithScene: true);
                LastCount++;
            }
        }
    }
}
