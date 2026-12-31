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
        /// <summary>Lanzadardos de un solo dardo: se gasta al disparar.</summary>
        DartGun = 7,
        /// <summary>Mono de cuerda con platillos: se le da cuerda, se lanza y hace ruido 20 s. Un solo uso.</summary>
        Decoy = 8,
        /// <summary>Bengala de emergencia: primer uso enciende (30 s), segundo lanza. Un solo uso.</summary>
        Flare = 9,
        /// <summary>Jeringa de adrenalina: reanima a un compañero derribado en 1 s. Un solo uso.</summary>
        Syringe = 10,
        /// <summary>Cuña para puertas de bisagra cerradas: retrasa 5 s a la criatura y cualquiera la quita en 1 s.</summary>
        DoorWedge = 11,
        /// <summary>Cinta VHS: se ve en el televisor de la estación forestal.</summary>
        VideoTape = 12,
        /// <summary>Escopeta de dos cañones: aturde a las criaturas y tira a los compañeros. No se gasta: se recarga.</summary>
        Shotgun = 13,
        /// <summary>Dos cartuchos de escopeta: una recarga entera.</summary>
        Shells = 14,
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

        [Tooltip("Cuánto se mueve y gira la mano entera, con el objeto dentro, para que se vea bien (prototipo).")]
        [SerializeField] private Vector3 handPosition;
        [SerializeField] private Vector3 handEuler;
        [Tooltip("Giro de la mano en lo más alto del gesto de usar (prototipo).")]
        [SerializeField] private Vector3 useEuler;
        [Tooltip("Se lee en la mano (tarjetas, credencial, nota): la mano se queda en su sitio aunque la linterna esté guardada.")]
        [SerializeField] private bool readInHand;

        [Header("Apuntar (armas)")]
        [Tooltip("Se puede llevar al centro de la vista y apuntar con la mira.")]
        [SerializeField] private bool canAim;
        [Tooltip("Punto de la mira, en el espacio del modelo en la mano: al apuntar queda en el centro de la vista.")]
        [SerializeField] private Vector3 sightPoint;
        [SerializeField] private Vector3 sightForward = Vector3.forward;
        [SerializeField] private Vector3 sightUp = Vector3.up;

        public bool CanAim => canAim;
        public Vector3 SightPoint => sightPoint;
        public Vector3 SightForward => sightForward;
        public Vector3 SightUp => sightUp;
        public Vector3 HandPosition => handPosition;
        public Vector3 HandEuler => handEuler;
        public Vector3 UseEuler => useEuler;
        public bool ReadInHand => readInHand;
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
