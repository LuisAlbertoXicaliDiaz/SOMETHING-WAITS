using SomethingWaits.Net;
using SomethingWaits.World;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Identidad replicada del jugador. Solo el host escribe el número de jugador (1..6),
    /// derivado de la plaza asignada en la aprobación de conexión.
    /// </summary>
    public sealed class PlayerIdentity : NetworkBehaviour, IPlayerDisplayName, IRemembered
    {
        private static readonly Color[] SlotColors =
        {
            new Color(0.85f, 0.25f, 0.25f),
            new Color(0.25f, 0.55f, 0.90f),
            new Color(0.30f, 0.75f, 0.35f),
            new Color(0.90f, 0.75f, 0.20f),
            new Color(0.65f, 0.35f, 0.85f),
            new Color(0.95f, 0.55f, 0.20f),
        };

        [SerializeField] private Renderer[] tintedRenderers;

        private readonly NetworkVariable<int> playerNumber = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<FixedString32Bytes> displayName = new NetworkVariable<FixedString32Bytes>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Quién es en la voz de la sala. Lo pone el host con lo que dice la conexión: nadie puede hacerse pasar por otro.</summary>
        private readonly NetworkVariable<FixedString64Bytes> voiceId = new NetworkVariable<FixedString64Bytes>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private string voiceText = string.Empty;

        private MaterialPropertyBlock block;
        private const string PrefKey = "player_name";
        /// <summary>Letras que caben en la ficha.</summary>
        public const int MaxName = 14;
        private bool asked; // solo host: ya atendió el nombre que recordaba su equipo

        /// <summary>Nombre elegido en este equipo; vacío si no ha elegido. Se recuerda entre partidas.</summary>
        public static string ChosenName
        {
            get => Clean(PlayerPrefs.GetString(LocalProfile.Key(PrefKey), string.Empty));
            set { PlayerPrefs.SetString(LocalProfile.Key(PrefKey), Clean(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Deja solo letras, números, espacios sueltos y - _ . ' con el largo máximo. Lo aplica también el host a lo que llega.</summary>
        public static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            var kept = new System.Text.StringBuilder(MaxName);
            foreach (char c in raw)
            {
                if (kept.Length >= MaxName) break;
                if (char.IsLetterOrDigit(c) || c is '-' or '_' or '.' or '\'') kept.Append(c);
                else if (char.IsWhiteSpace(c) && kept.Length > 0 && kept[^1] != ' ') kept.Append(' ');
            }
            string name = kept.ToString().TrimEnd();
            while (System.Text.Encoding.UTF8.GetByteCount(name) > FixedString32Bytes.UTF8MaxLengthInBytes) name = name[..^1]; // alfabetos de 3 bytes por letra
            return name;
        }

        /// <summary>1..6, o 0 si aún no está asignado.</summary>
        public int PlayerNumber => playerNumber.Value;
        public string DisplayName => displayName.Value.ToString();
        /// <summary>Vacío si no hay voz.</summary>
        public string VoiceId => voiceText;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                var session = NetworkManager.GetComponent<SessionService>();
                int slot = session != null && session.TryGetSlot(OwnerClientId, out int s) ? s : (int)OwnerClientId;
                playerNumber.Value = slot + 1;
                displayName.Value = new FixedString32Bytes(DefaultName);
                if (session != null) ServerSetVoice(session.VoiceIdOf(OwnerClientId));
            }
            voiceId.OnValueChanged += OnVoiceChanged;
            voiceText = voiceId.Value.ToString();
            if (IsOwner && ChosenName.Length > 0) RequestNameRpc(ChosenName);

            playerNumber.OnValueChanged += OnNumberChanged;
            ApplyVisuals();
        }

        public override void OnNetworkDespawn()
        {
            playerNumber.OnValueChanged -= OnNumberChanged;
            voiceId.OnValueChanged -= OnVoiceChanged;
            TellGone();
        }

        // ---------------- Volver tras un corte (T-21) ----------------

        private struct Memory { public FixedString32Bytes Name; }

        void IRemembered.ServerRemember(PlayerRecord record) => record.Put(new Memory { Name = displayName.Value });

        void IRemembered.ServerRestore(PlayerRecord record)
        {
            if (!record.TryGet(out Memory was)) return;
            displayName.Value = was.Name;
            asked = true;
        }

        /// <summary>Antes que ningún otro componente se despida: el inventario suelta sus cosas al desaparecer.</summary>
        public override void OnNetworkPreDespawn()
        {
            if (IsServer && NetworkManager.TryGetComponent(out SessionService session)) session.ServerRemember(OwnerClientId, gameObject);
            base.OnNetworkPreDespawn();
        }

        /// <summary>Cuando todos sus componentes ya están listos y antes de que los demás lo reciban.</summary>
        protected override void OnNetworkPostSpawn()
        {
            base.OnNetworkPostSpawn();
            if (IsServer && NetworkManager.TryGetComponent(out SessionService session) && session.ServerRestore(OwnerClientId, gameObject)) BackRpc();
        }

        [Rpc(SendTo.NotOwner)]
        private void BackRpc()
        {
            if (!TeamLobby.IsOpen) PlayerFeedback.ShowInfo($"{DisplayName} ha vuelto", NoticeTopic.Team);
        }

        /// <summary>Cada equipo lo dice por su cuenta: el que se cae ya no puede.</summary>
        private void TellGone()
        {
            if (IsOwner || TeamLobby.IsOpen || PlayerNumber <= 0 || NetworkManager == null || NetworkManager.ShutdownInProgress || !NetworkManager.IsListening) return;
            PlayerFeedback.ShowInfo($"{DisplayName} se ha desconectado. Tiene {ReturnBook.Window:0} s para volver", NoticeTopic.Team);
        }

        /// <summary>Solo host. Público para pruebas.</summary>
        public void ServerSetVoice(string id)
        {
            if (IsServer) voiceId.Value = new FixedString64Bytes(id ?? string.Empty);
        }

        private void OnVoiceChanged(FixedString64Bytes previous, FixedString64Bytes current) => voiceText = current.ToString();

        private string DefaultName => $"Jugador {playerNumber.Value}";

        /// <summary>Jugador local: pide llamarse así. Vacío: vuelve a «Jugador N».</summary>
        public void RequestName(string value)
        {
            ChosenName = value;
            RequestNameRpc(ChosenName);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestNameRpc(string value) => ServerSetName(value);

        /// <summary>Solo host. Al entrar siempre se atiende; después, solo con la sala previa abierta. Público para pruebas.</summary>
        public bool ServerSetName(string value)
        {
            if (!IsServer || (asked && !TeamLobby.IsOpen)) return false;
            asked = true;
            string name = Clean(value);
            displayName.Value = new FixedString32Bytes(name.Length > 0 ? name : DefaultName);
            return true;
        }

        private float saidAt = float.NegativeInfinity; // solo host

        /// <summary>Jugador local: dice una de las frases rápidas a todo el equipo.</summary>
        public void RequestSay(int phrase)
        {
            if (IsSpawned && IsOwner && Phrases.Exists(phrase)) SayRpc((byte)phrase);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SayRpc(byte phrase) => ServerSay(phrase);

        /// <summary>Solo host. Un muerto no avisa a los vivos (D-16), y nadie llena la pantalla de los demás. Público para pruebas.</summary>
        public bool ServerSay(int phrase)
        {
            if (!IsServer || !Phrases.Exists(phrase) || Time.unscaledTime < saidAt + Phrases.Wait) return false;
            if (TryGetComponent(out PlayerVitals vitals) && vitals.IsDead) return false;
            saidAt = Time.unscaledTime;
            HeardRpc((byte)phrase);
            return true;
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void HeardRpc(byte phrase) => Phrases.Hear(this, phrase, Time.unscaledTime);

        private void OnNumberChanged(int previous, int current) => ApplyVisuals();

        private void ApplyVisuals()
        {
            gameObject.name = $"Player_{PlayerNumber}_{(IsOwner ? "Local" : "Remote")}";
            if (PlayerNumber <= 0 || tintedRenderers == null) return;

            block ??= new MaterialPropertyBlock();
            var color = SlotColors[(PlayerNumber - 1) % SlotColors.Length];
            foreach (var r in tintedRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
