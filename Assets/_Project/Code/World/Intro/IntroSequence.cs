using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Introducción de la partida, igual y a la vez en todos los equipos. La lanza el host al autorizar la entrada,
    /// cuando ya están todos y no entra nadie más. Acaba sola o cuando todos votan omitirla: nadie se queda bloqueado.
    /// El host lleva el reloj y los votos; cada equipo solo la dibuja (IntroHud).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class IntroSequence : NetworkBehaviour
    {
        [Tooltip("Texto PROVISIONAL: el definitivo está pendiente (propuesta 001 §8.8).")]
        [SerializeField, TextArea] private string[] lines =
        {
            "El laboratorio lleva once días sin responder.",
            "Alguien cortó la energía desde dentro y cerró las puertas. Del personal no se sabe nada.",
            "Solo queda una salida: el ascensor del fondo. Sin energía no se mueve.",
        };
        [SerializeField] private string objective = "Encuentra la tarjeta roja de seguridad";
        [Header("Prototipo")]
        [SerializeField, Min(0.1f)] private float firstLineAt = 1f;
        [SerializeField, Min(0.5f)] private float secondsPerLine = 4f;
        [SerializeField, Min(0.5f)] private float objectiveSeconds = 4f;
        [SerializeField] private AudioSource audioSource;

        private readonly NetworkVariable<bool> playing = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> startedAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> players = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkList<ulong> voters = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly SkipVote vote = new();

        /// <summary>Las pruebas de otros sistemas la desactivan para entrar directamente.</summary>
        public static bool Enabled { get; set; } = true;
        public static IntroSequence Instance { get; private set; }
        public static bool IsPlaying => Instance != null && Instance.IsSpawned && Instance.playing.Value;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Enabled = true;
            Instance = null;
        }

        /// <summary>Solo host: ha terminado o la han omitido todos.</summary>
        public event Action ServerFinished;

        public string[] Lines => lines;
        public string Objective => objective;
        public float FirstLineAt => firstLineAt;
        public float SecondsPerLine => secondsPerLine;
        public float ObjectiveAt => firstLineAt + lines.Length * secondsPerLine;
        public float Duration => ObjectiveAt + objectiveSeconds;
        public float Elapsed => playing.Value && NetworkManager != null ? Mathf.Max(0f, (float)(NetworkManager.ServerTime.Time - startedAt.Value)) : 0f;
        public int Players => players.Value;
        public int Votes => voters.Count;
        public bool LocalVoted => NetworkManager != null && voters.Contains(NetworkManager.LocalClientId);
        /// <summary>Segundos desde que acabó en este equipo: la pantalla se aclara poco a poco.</summary>
        public float SinceEnd => Time.unscaledTime - endedAt;

        private float endedAt = float.NegativeInfinity;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            playing.OnValueChanged += OnPlaying;
        }

        public override void OnNetworkDespawn()
        {
            playing.OnValueChanged -= OnPlaying;
            if (Instance == this) Instance = null;
        }

        public override void OnDestroy()
        {
            voters.Dispose();
            base.OnDestroy();
        }

        private void OnPlaying(bool previous, bool current)
        {
            if (!current) endedAt = Time.unscaledTime;
            else if (audioSource != null) audioSource.PlayOneShot(ProceduralSounds.DistantClang, 0.6f);
        }

        public void ServerPlay()
        {
            if (!IsServer || playing.Value) return;
            vote.Clear();
            voters.Clear();
            players.Value = NetworkManager.ConnectedClientsIds.Count;
            startedAt.Value = NetworkManager.ServerTime.Time;
            playing.Value = true;
        }

        /// <summary>Jugador local: pone o retira su voto para omitirla.</summary>
        public void RequestToggleVote()
        {
            if (IsSpawned && playing.Value) VoteRpc();
        }

        [Rpc(SendTo.Server)]
        private void VoteRpc(RpcParams rpcParams = default) => ServerToggleVote(rpcParams.Receive.SenderClientId);

        /// <summary>Solo host. Público para pruebas.</summary>
        public void ServerToggleVote(ulong clientId)
        {
            if (!IsServer || !playing.Value || !NetworkManager.ConnectedClients.ContainsKey(clientId)) return;
            if (vote.Toggle(clientId)) voters.Add(clientId);
            else voters.Remove(clientId);
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || !playing.Value) return;
            var connected = NetworkManager.ConnectedClientsIds;
            if (players.Value != connected.Count) players.Value = connected.Count;
            if (voters.Count > 0)
            {
                vote.KeepOnly(connected);
                for (int i = voters.Count - 1; i >= 0; i--) if (!vote.Has(voters[i])) voters.RemoveAt(i);
            }
            if (Elapsed < Duration && !vote.IsUnanimous(connected.Count)) return;
            playing.Value = false;
            ServerFinished?.Invoke();
        }
    }
}
