using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cinemática final (D-20): el ascensor se cierra, la criatura golpea las puertas, la cabina sube por el hueco y se abre
    /// en el exterior, de noche y con lluvia. La lanza el host al escapar; todos la ven a la vez y se omite si votan todos.
    /// El host lleva el reloj, los votos y quién iba dentro; cada equipo solo la dibuja (<see cref="EscapeCamera"/>, EscapeHud).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class EscapeSequence : NetworkBehaviour
    {
        [SerializeField, Min(0.1f)] private float fadeOutSeconds = 1.6f;

        private readonly NetworkVariable<bool> playing = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> skipped = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> finished = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> startedAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> players = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> totalAtEscape = new(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> creatureIndex = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkList<ulong> voters = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>Quienes iban en la cabina al salir: los demás dejan su hueco.</summary>
        private readonly NetworkList<ulong> escaped = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly SkipVote vote = new();
        private float endedAt = float.NegativeInfinity;

        /// <summary>Las pruebas de otros sistemas la desactivan para ir directos a los resultados.</summary>
        public static bool Enabled { get; set; } = true;
        public static EscapeSequence Instance { get; private set; }
        public static bool IsPlaying => Instance != null && Instance.IsSpawned && Instance.playing.Value;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Enabled = true;
            Instance = null;
        }

        /// <summary>Solo host: ha terminado o la han omitido todos.</summary>
        public event Action ServerFinished;

        /// <summary>Lo que dura la película de cada mapa; el guion y los planos están en World/Film y en sus cámaras.</summary>
        public float Duration => MatchMaps.InForest ? ForestEscapeFilm.Length : EscapeCamera.Length;
        public float FadeOutSeconds => fadeOutSeconds;
        public float Elapsed => playing.Value && NetworkManager != null ? Mathf.Max(0f, (float)(NetworkManager.ServerTime.Time - startedAt.Value)) : 0f;
        public int Players => players.Value;
        /// <summary>Jugadores totales de la partida al escapar (incluye caídos, calculado en el momento de escapar, nunca al inicio).</summary>
        public int TotalPlayersAtEscape => Mathf.Max(escaped.Count, totalAtEscape.Value);
        /// <summary>Índice replicado (0..5, mismo orden que MatchSetup.Creatures) de la criatura que aparece en la cinemática.</summary>
        public byte CreatureIndex => creatureIndex.Value;
        public string CreatureId => EscapeCreatureTracker.IdOf(creatureIndex.Value);
        public int Votes => voters.Count;
        public bool LocalVoted => NetworkManager != null && voters.Contains(NetworkManager.LocalClientId);
        public bool WasSkipped => skipped.Value;
        /// <summary>Ya se ha visto (u omitido): toca la pantalla de resultados.</summary>
        public bool HasFinished => finished.Value;
        public float SinceEnd => Time.unscaledTime - endedAt;
        public int EscapedCount => escaped.Count;
        public ulong EscapedAt(int index) => escaped[index];

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer) EscapeCreatureTracker.Reset();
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
            escaped.Dispose();
            base.OnDestroy();
        }

        private void OnPlaying(bool previous, bool current)
        {
            if (!current) endedAt = Time.unscaledTime;
        }

        /// <summary>Solo host: empieza con quienes iban dentro. La criatura la elige el host y todos ven la misma.</summary>
        public void ServerPlay(System.Collections.Generic.IEnumerable<ulong> inside, byte? forcedCreatureIndex = null, int? totalPlayersOverride = null)
        {
            if (!IsServer || playing.Value || finished.Value) return;
            escaped.Clear();
            foreach (ulong id in inside) escaped.Add(id);
            byte chosen = forcedCreatureIndex.HasValue && forcedCreatureIndex.Value < MatchSetup.Creatures.Length
                ? forcedCreatureIndex.Value
                : EscapeCreatureTracker.PickCreatureIndex();
            creatureIndex.Value = chosen;
            int liveCount = NetworkManager != null ? NetworkManager.ConnectedClientsIds.Count : 1;
            totalAtEscape.Value = Mathf.Max(escaped.Count, totalPlayersOverride ?? liveCount);
            if (!Enabled)
            {
                ServerEnd(skip: true);
                return;
            }
            vote.Clear();
            voters.Clear();
            skipped.Value = false;
            players.Value = liveCount;
            startedAt.Value = NetworkManager.ServerTime.Time;
            playing.Value = true;
        }

        /// <summary>Solo pruebas: reinicia el estado en el host para probar varios escenarios en la misma escena.</summary>
        public void ServerResetForTests()
        {
            if (!IsServer) return;
            vote.Clear();
            voters.Clear();
            escaped.Clear();
            playing.Value = false;
            skipped.Value = false;
            finished.Value = false;
        }

        public void RequestToggleVote()
        {
            if (!IsSpawned || !playing.Value) return;
            VoteRpc();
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

        private void ServerEnd(bool skip)
        {
            skipped.Value = skip;
            playing.Value = false;
            finished.Value = true;
            ServerFinished?.Invoke();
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
            bool unanimous = vote.IsUnanimous(connected.Count);
            if (Elapsed < Duration && !unanimous) return;
            ServerEnd(unanimous && Elapsed < Duration);
        }
    }
}
