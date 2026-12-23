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
        [Tooltip("Mano y manga de cada personaje para los brazos en primera persona, por parejas.")]
        [SerializeField] private Material[] armMaterials;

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
            if (armMaterials.Length < (now + 1) * 2) return;
            var pair = new[] { armMaterials[now * 2], armMaterials[now * 2 + 1] };
            foreach (var a in arms) if (a != null) a.sharedMaterials = pair;
        }
    }
}
