using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Personajes que se pueden llevar. Mismas reglas para todos: solo cambia el aspecto (D-25). El valor viaja por la red: no reordenar.</summary>
    public enum PlayerLook : byte
    {
        Tecnico = 0,
        Medico = 1,
        Investigador = 2,
        Explorador = 3,
        Comunicador = 4,
        Logistica = 5,
    }

    /// <summary>
    /// Aspecto del jugador, elegido en el menú antes de entrar. El propietario lo pide al entrar y el host lo replica a todos.
    /// No cambia la cápsula, la altura de la vista ni nada del juego.
    /// </summary>
    public sealed class PlayerAppearance : NetworkBehaviour
    {
        private const string PrefKey = "player_look";

        [SerializeField] private CharacterAnimator animator;
        [Tooltip("Un modelo por personaje, en el orden de PlayerLook. Solo hay uno activo.")]
        [SerializeField] private CharacterSkeleton[] looks;
        [Tooltip("Brazos en primera persona (derecho e izquierdo).")]
        [SerializeField] private Renderer[] arms;
        [Tooltip("La mano real de cada personaje, ya cerrada sobre el mango: derecha e izquierda, en el orden de PlayerLook.")]
        [SerializeField] private Mesh[] armMeshes;
        [Tooltip("Los materiales del cuerpo que usa cada una de esas mallas.")]
        [SerializeField] private ArmMaterials[] armMaterials;

        [System.Serializable]
        public struct ArmMaterials { public Material[] Materials; }

        [Tooltip("Mano izquierda cerrada sobre cada objeto. Si falta alguno, se usa la de siempre.")]
        [SerializeField] private ItemHand[] itemHands = System.Array.Empty<ItemHand>();

        [System.Serializable]
        public struct ItemHand { public PlayerLook Look; public string Item; public Mesh Mesh; }

        /// <summary>Lo llama el editor al montar el jugador.</summary>
        public void SetItemHands(ItemHand[] all) => itemHands = all;

        private SomethingWaits.World.IHeldItem held;
        private string shownItem;

        private void Awake() => held = GetComponent<SomethingWaits.World.IHeldItem>();

        private void LateUpdate()
        {
            if (!IsOwner || held == null || held.ShownName == shownItem) return; // los demás no ven estos brazos
            shownItem = held.ShownName;
            GripItem();
        }

        /// <summary>La mano izquierda toma la forma del objeto que lleva.</summary>
        private void GripItem()
        {
            int now = Mathf.Clamp(look.Value, 0, Count - 1), left = now * 2 + 1;
            if (arms.Length < 2 || arms[1] == null || left >= armMeshes.Length) return;
            Mesh mesh = armMeshes[left];
            foreach (var h in itemHands) if ((int)h.Look == now && h.Item == shownItem && h.Mesh != null) mesh = h.Mesh;
            arms[1].GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        /// <summary>Cuántos personajes hay.</summary>
        public const int Count = 6;
        private static readonly string[] Names = { "Técnico", "Médica", "Investigador", "Explorador", "Comunicadora", "Logística" };
        private static readonly string[] People = { "Tomás", "Elena", "Héctor", "Damián", "Valeria", "Mateo" };

        private readonly NetworkVariable<byte> look = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Lo elegido en el menú de este equipo; se recuerda entre partidas.</summary>
        public static PlayerLook Chosen
        {
            get => (PlayerLook)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, Count - 1);
            set { PlayerPrefs.SetInt(PrefKey, (int)value); PlayerPrefs.Save(); }
        }

        /// <summary>Nombre propio del personaje; <see cref="NameOf"/> da su oficio.</summary>
        public static string PersonOf(PlayerLook l) => People[Mathf.Clamp((int)l, 0, Count - 1)];

        public static string NameOf(PlayerLook l) => Names[Mathf.Clamp((int)l, 0, Count - 1)];

        /// <summary>El anterior o el siguiente de la lista, dando la vuelta.</summary>
        public static PlayerLook Next(PlayerLook l, int step) => (PlayerLook)((((int)l + step) % Count + Count) % Count);

        public PlayerLook Look => (PlayerLook)look.Value;

        public override void OnNetworkSpawn()
        {
            look.OnValueChanged += OnLookChanged;
            Apply();
            if (IsOwner) RequestLookRpc((byte)Chosen);
        }

        public override void OnNetworkDespawn() => look.OnValueChanged -= OnLookChanged;

        /// <summary>El host fija el aspecto (también para pruebas).</summary>
        public void ServerSetLook(PlayerLook value)
        {
            if (!IsServer) return;
            look.Value = (byte)Mathf.Clamp((int)value, 0, Count - 1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestLookRpc(byte value) => ServerSetLook((PlayerLook)value);

        private void OnLookChanged(byte previous, byte current) => Apply();

        private void Apply()
        {
            int now = Mathf.Clamp(look.Value, 0, Count - 1);
            for (int i = 0; i < looks.Length; i++) if (looks[i] != null) looks[i].gameObject.SetActive(i == now);
            if (animator != null && now < looks.Length) animator.SetRestPose(looks[now].RestPose);
            if (animator != null && now < looks.Length && looks[now].Motion != null) animator.SetMotion(looks[now].Motion);
            if (animator != null) animator.SetManner(now);
            for (int i = 0; i < arms.Length; i++)
            {
                int which = now * 2 + i;
                if (arms[i] == null || which >= armMeshes.Length || which >= armMaterials.Length) continue;
                arms[i].GetComponent<MeshFilter>().sharedMesh = armMeshes[which];
                arms[i].sharedMaterials = armMaterials[which].Materials;
            }
            GripItem();
        }
    }
}
