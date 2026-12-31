using SomethingWaits.Net;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Personajes que se pueden llevar. Cada uno tiene su rol (<c>SomethingWaits.Roles</c>). El valor viaja por la red: no reordenar.</summary>
    public enum PlayerLook : byte
    {
        Tecnico = 0,
        Medico = 1,
        Investigador = 2,
        Explorador = 3,
        Comunicador = 4,
        Logistica = 5,
        Guardabosques = 6,
        Vigia = 7,
    }

    /// <summary>
    /// Personaje del jugador, elegido en la sala previa. El propietario lo pide y el host lo replica a todos.
    /// Aquí solo está el aspecto; las ventajas de cada uno las lee <c>SomethingWaits.Roles.PlayerRole</c> de <see cref="Look"/>.
    /// </summary>
    public sealed class PlayerAppearance : NetworkBehaviour, IRemembered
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

        /// <summary>El brazo izquierdo de la vista propia.</summary>
        public Transform LeftArm => arms.Length > 1 && arms[1] != null ? arms[1].transform : null;

        /// <summary>La mano izquierda de este personaje cerrada sobre un objeto, y su piel.</summary>
        public Mesh HandOn(string item, out Material[] skin)
        {
            int now = Mathf.Clamp(look.Value, 0, Count - 1), left = now * 2 + 1;
            skin = left < armMaterials.Length ? armMaterials[left].Materials : null;
            foreach (var h in itemHands) if ((int)h.Look == now && h.Item == item) return h.Mesh;
            return null;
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
        public const int Count = 8;
        private static readonly string[] Names = { "Técnico", "Médica", "Investigador", "Explorador", "Comunicadora", "Logística", "Guardabosques", "Vigía forestal" };
        private static readonly string[] People = { "Tomás", "Elena", "Héctor", "Damián", "Valeria", "Mateo", "Andrés", "Vanesa" };

        private readonly NetworkVariable<byte> look = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> ready = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private static readonly System.Collections.Generic.List<PlayerAppearance> all = new();
        private bool asked; // solo host: ya pidió el personaje que recordaba su equipo

        /// <summary>Todos los jugadores presentes en este equipo.</summary>
        public static System.Collections.Generic.IReadOnlyList<PlayerAppearance> All => all;

        /// <summary>Ha dicho que está listo en la sala previa.</summary>
        public bool Ready => ready.Value;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        /// <summary>Lo elegido en el menú de este equipo; se recuerda entre partidas.</summary>
        public static PlayerLook Chosen
        {
            get => (PlayerLook)Mathf.Clamp(PlayerPrefs.GetInt(LocalProfile.Key(PrefKey), 0), 0, Count - 1);
            set { PlayerPrefs.SetInt(LocalProfile.Key(PrefKey), (int)value); PlayerPrefs.Save(); }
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
            // Entra ya con uno distinto al de los demás; si el que recordaba su equipo está libre, se lo da al pedirlo.
            if (IsServer) look.Value = (byte)TeamLobby.FirstFree(look.Value, TakenByOthers(), Count);
            all.Add(this);
            Apply();
            if (IsOwner) RequestLookRpc((byte)Chosen);
        }

        public override void OnNetworkDespawn()
        {
            look.OnValueChanged -= OnLookChanged;
            all.Remove(this);
        }

        private struct Memory { public byte Look; }

        void IRemembered.ServerRemember(PlayerRecord record) => record.Put(new Memory { Look = look.Value });

        /// <summary>El mismo personaje. En partida nadie ha podido cogerlo; en la sala previa, puede que sí.</summary>
        void IRemembered.ServerRestore(PlayerRecord record)
        {
            if (!record.TryGet(out Memory was)) return;
            look.Value = (byte)TeamLobby.FirstFree(was.Look, TakenByOthers(), Count);
            asked = true; // el que recuerde su equipo ya no cuenta
        }

        private int TakenByOthers()
        {
            int mask = 0;
            foreach (var p in all) if (p != this) mask |= 1 << p.look.Value;
            return mask;
        }

        /// <summary>Jugador local: pide un personaje. Se recuerda para la próxima partida.</summary>
        public void RequestLook(PlayerLook value)
        {
            Chosen = value;
            RequestLookRpc((byte)value);
        }

        /// <summary>Jugador local: elige este personaje y queda listo con él. Va en un solo mensaje: si otro se adelanta, no queda listo con el que tenía.</summary>
        public void RequestPick(PlayerLook value)
        {
            Chosen = value;
            RequestPickRpc((byte)value);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestPickRpc(byte value)
        {
            if (ServerTryTake((PlayerLook)value)) ServerSetReady(true);
        }

        /// <summary>Jugador local: listo para bajar, o todavía no.</summary>
        public void RequestReady(bool value) => RequestReadyRpc(value);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestReadyRpc(bool value) => ServerSetReady(value);

        /// <summary>Solo host. Público para pruebas.</summary>
        public void ServerSetReady(bool value)
        {
            if (IsServer && TeamLobby.IsOpen) ready.Value = value;
        }

        /// <summary>Solo host: se lo da si nadie más lo lleva. Al entrar siempre se atiende; después, solo con la sala abierta y sin estar listo.</summary>
        public bool ServerTryTake(PlayerLook value)
        {
            if (!IsServer || (asked && !TeamLobby.IsOpen)) return false;
            asked = true;
            int wanted = Mathf.Clamp((int)value, 0, Count - 1);
            if (wanted == look.Value) return true;
            if (ready.Value) return false; // listo: antes tiene que soltar el que lleva
            if ((TakenByOthers() & (1 << wanted)) != 0) return false;
            look.Value = (byte)wanted;
            return true;
        }

        /// <summary>El host fija el aspecto sin mirar si se repite (pruebas y capturas).</summary>
        public void ServerSetLook(PlayerLook value)
        {
            if (!IsServer) return;
            look.Value = (byte)Mathf.Clamp((int)value, 0, Count - 1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestLookRpc(byte value) => ServerTryTake((PlayerLook)value);

        /// <summary>El cuerpo que lleva puesto, con sus niveles de detalle, para perfilarlo.</summary>
        public void CollectBody(System.Collections.Generic.List<LODGroup> into)
        {
            into.Clear();
            int now = Mathf.Clamp(look.Value, 0, Count - 1);
            if (now < looks.Length && looks[now] != null) looks[now].GetComponentsInChildren(false, into);
        }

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
