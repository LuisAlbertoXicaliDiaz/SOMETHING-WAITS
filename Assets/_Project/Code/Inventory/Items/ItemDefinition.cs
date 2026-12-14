using SomethingWaits.World;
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
        Tool = 5,
        Credential = 6,
    }

    /// <summary>Datos de un tipo de objeto. El id lo asigna el catálogo y es lo que viaja por red.</summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Objeto", fileName = "Item_")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Objeto";
        [SerializeField] private ItemKind kind;
        [Tooltip("Papel concreto en la misión variable (vacío = se deduce del tipo).")]
        [SerializeField] private MissionItemRole missionRole = MissionItemRole.None;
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
        public MissionItemRole EffectiveRole => missionRole != MissionItemRole.None ? missionRole : DefaultRole(kind);
        public Color Color => color;
        public Vector3 Size => size;

        /// <summary>Id de red (≥ 1). Lo fija el catálogo al cargarse.</summary>
        public int Id { get; internal set; }

        public static MissionItemRole DefaultRole(ItemKind itemKind) => itemKind switch
        {
            ItemKind.Key => MissionItemRole.RedKeycard,
            ItemKind.Tool => MissionItemRole.Screwdriver,
            ItemKind.Credential => MissionItemRole.Credential,
            ItemKind.Objective => MissionItemRole.Fuse,
            ItemKind.Battery => MissionItemRole.Battery,
            _ => MissionItemRole.None,
        };

        internal void Configure(string name, ItemKind itemKind, Color itemColor, Vector3 itemSize, MissionItemRole role = MissionItemRole.None)
        {
            displayName = name;
            kind = itemKind;
            missionRole = role;
            color = itemColor;
            size = itemSize;
        }
    }
}
