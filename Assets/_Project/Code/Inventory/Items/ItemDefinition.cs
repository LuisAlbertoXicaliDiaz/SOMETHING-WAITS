using UnityEngine;

namespace SomethingWaits.Inventory
{
    public enum ItemKind
    {
        Generic = 0,
        Key = 1,
        Battery = 2,
        Objective = 3,
        Flashlight = 4,
    }

    /// <summary>Datos de un tipo de objeto. El id lo asigna el catálogo y es lo que viaja por red.</summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Objeto", fileName = "Item_")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Objeto";
        [SerializeField] private ItemKind kind;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private Vector3 size = new Vector3(0.25f, 0.25f, 0.25f);

        [Tooltip("Modelo que se ve en el suelo. Vacío = bloque de color.")]
        [SerializeField] private GameObject model;
        [SerializeField] private Texture2D icon;

        [Header("En la mano izquierda")]
        [SerializeField] private Vector3 heldPosition;
        [SerializeField] private Vector3 heldEuler;
        [SerializeField, Min(0.01f)] private float heldScale = 0.6f;

        public Vector3 HeldPosition => heldPosition;
        public Vector3 HeldEuler => heldEuler;
        public float HeldScale => heldScale;

        public GameObject Model => model;
        public Texture2D Icon => icon;
        public string DisplayName => displayName;
        public ItemKind Kind => kind;
        public Color Color => color;
        public Vector3 Size => size;

        /// <summary>Id de red (≥ 1). Lo fija el catálogo al cargarse.</summary>
        public int Id { get; internal set; }

        internal void Configure(string name, ItemKind itemKind, Color itemColor, Vector3 itemSize)
        {
            displayName = name;
            kind = itemKind;
            color = itemColor;
            size = itemSize;
        }
    }
}
