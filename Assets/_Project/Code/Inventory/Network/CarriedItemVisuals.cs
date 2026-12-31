using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>Muestra en el cuerpo del jugador el fusible que lleva, a partir del inventario replicado.</summary>
    [RequireComponent(typeof(PlayerInventory))]
    [DefaultExecutionOrder(45)] // después de la mano
    public sealed class CarriedItemVisuals : MonoBehaviour
    {
        [SerializeField] private GameObject objective;

        private PlayerInventory inventory;
        private HeldItemVisuals hand;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            hand = GetComponent<HeldItemVisuals>();
            Set(objective, false);
        }

        private void LateUpdate()
        {
            // El propietario no ve su propio cuerpo.
            bool visible = inventory.IsSpawned && !inventory.IsOwner;
            Set(objective, visible && OnBody(ItemKind.Objective));
        }

        /// <summary>Lo que ya se ve en la mano no se repite en el cuerpo.</summary>
        private bool OnBody(ItemKind kind)
        {
            var item = hand != null && hand.ShowsItem ? inventory.Catalog.Get(hand.ShownId) : null;
            return inventory.CountOfKind(kind) > (item != null && item.Kind == kind ? 1 : 0);
        }

        private static void Set(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }
    }
}
