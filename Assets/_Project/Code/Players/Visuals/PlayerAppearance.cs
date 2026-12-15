using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Personajes que se pueden llevar. Mismo traje y mismas reglas: solo cambia el aspecto.</summary>
    public enum PlayerLook : byte
    {
        Tecnico = 0,
        Tecnica = 1,
    }

    /// <summary>
    /// Aspecto del jugador, elegido en el menú antes de entrar. El propietario lo pide al entrar y el host lo replica a todos.
    /// No cambia la cápsula, la altura de la vista ni nada del juego.
    /// </summary>
    public sealed class PlayerAppearance : NetworkBehaviour
    {
        private const string PrefKey = "player_look";

        [SerializeField] private CharacterAnimator animator;
        [SerializeField] private GameObject male;
        [SerializeField] private GameObject female;
        [SerializeField] private Vector3[] maleRest;
        [SerializeField] private Vector3[] femaleRest;

        private readonly NetworkVariable<byte> look = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Lo elegido en el menú de este equipo; se recuerda entre partidas.</summary>
        public static PlayerLook Chosen
        {
            get => (PlayerLook)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 1);
            set { PlayerPrefs.SetInt(PrefKey, (int)value); PlayerPrefs.Save(); }
        }

        public static string NameOf(PlayerLook l) => l == PlayerLook.Tecnica ? "La técnica" : "El técnico";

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
            look.Value = (byte)Mathf.Clamp((int)value, 0, 1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestLookRpc(byte value) => ServerSetLook((PlayerLook)value);

        private void OnLookChanged(byte previous, byte current) => Apply();

        private void Apply()
        {
            bool f = Look == PlayerLook.Tecnica;
            if (male != null) male.SetActive(!f);
            if (female != null) female.SetActive(f);
            if (animator != null) animator.SetRestPose(f ? femaleRest : maleRest);
        }
    }
}
