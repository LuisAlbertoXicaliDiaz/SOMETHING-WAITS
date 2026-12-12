using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>Muestra en el cuerpo del jugador lo que lleva (fusible, llave), a partir del inventario replicado.</summary>
    [RequireComponent(typeof(PlayerInventory))]
    public sealed class CarriedItemVisuals : MonoBehaviour
    {
        [SerializeField] private GameObject objective;
        [SerializeField] private GameObject key;

        private PlayerInventory inventory;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            Set(objective, false);
            Set(key, false);
        }

        private void LateUpdate()
        {
            // El propietario no ve su propio cuerpo.
            bool visible = inventory.IsSpawned && !inventory.IsOwner;
            Set(objective, visible && inventory.CountOfKind(ItemKind.Objective) > 0);
            Set(key, visible && inventory.CountOfKind(ItemKind.Key) > 0);
        }

        private static void Set(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }
    }
}
