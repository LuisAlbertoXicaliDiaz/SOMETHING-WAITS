using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Lista de objetos de la partida. El id de cada objeto es su posición + 1, igual en host y clientes
    /// porque todos cargan el mismo asset. No reordenar durante una partida.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Catálogo de objetos", fileName = "ItemCatalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [SerializeField] private ItemDefinition[] items = new ItemDefinition[0];

        [Tooltip("Contorno de los objetos de la misión cuando están en el suelo o sobre un mueble.")]
        [SerializeField] private Material outline;

        public Material Outline => outline;
        public int Count => items.Length;

        private void OnEnable() => AssignIds();

        public void AssignIds()
        {
            for (int i = 0; i < items.Length; i++) if (items[i] != null) items[i].Id = i + 1;
        }

        public ItemDefinition Get(int id) => id >= 1 && id <= items.Length ? items[id - 1] : null;

        public int IdOf(ItemDefinition item)
        {
            for (int i = 0; i < items.Length; i++) if (items[i] == item) return i + 1;
            return InventoryModel.Empty;
        }

        public string NameOf(int id)
        {
            var item = Get(id);
            return item != null ? item.DisplayName : null;
        }

        internal void SetItems(ItemDefinition[] list)
        {
            items = list;
            AssignIds();
        }
    }
}
