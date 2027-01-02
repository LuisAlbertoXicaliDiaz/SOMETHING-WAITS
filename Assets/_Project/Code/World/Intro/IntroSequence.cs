using System;
using System.Collections.Generic;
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
        [SerializeField] private string objective = "Encuentra la tarjeta roja de seguridad";
        [SerializeField] private AudioSource audioSource;

        /// <summary>Los sonidos sueltos de la película que toca, a la vez en todos los equipos. «!» delante: de los que se hacen por código.</summary>
        private static (float at, string clip, float volume)[] Cues => MatchMaps.InForest ? forestCues ??= ForestCues() : labCues ??= LabCues();
        private static (float at, string clip, float volume)[] labCues, forestCues;

        private static (float, string, float)[] LabCues()
        {
            float Start(string shot) => IntroCamera.ShotNamed(shot).Start;
            var cues = new List<(float at, string clip, float volume)> { (0.35f, "radio_ruido", 0.16f), (3.1f, "lejos_2", 0.45f) };
            for (int i = 0; i < 12; i++) cues.Add((Start("superficie") + 0.25f + i * 0.49f, $"pisada_agua_{i % 4 + 1}", 0.15f + 0.012f * i)); // cruzan el patio
            float room = Start("habitacion"), lift = Start("ascensor"), run = IntroCamera.GlimpseFrom;
            cues.AddRange(new[]
            {
                (room - 0.1f, "!power", 0.5f), (IntroCamera.ShotNamed("habitacion").End - 0.34f, "interruptor_salta", 0.5f),
                (lift + 0.25f, "!clang", 0.6f), (lift + IntroCamera.CountsSomeone, "interruptor_salta", 0.8f), (lift + IntroCamera.CountsSomeone + 0.1f, "ascensor_campana", 0.35f),
                (Start("seguridad") + 0.1f, "radio_ruido", 0.18f), (Start("criogenia") + 1.2f, "rastreador_aviso", 0.4f),
                (run - 0.2f, "!lamp", 0.8f), (IntroCamera.GlimpseBolt, "rastreador_rugido", 0.85f), (IntroCamera.GlimpseTo - 0.02f, "!hit", 0.9f), (IntroCamera.Shots[^1].End - 0.4f, "!door", 0.75f),
            });
            return Ordered(cues);
        }

        private static (float, string, float)[] ForestCues()
        {
            float Start(string shot) => IntroCamera.ShotNamed(shot).Start;
            float road = Start("carretera");
            return Ordered(new List<(float at, string clip, float volume)>
            {
                (0.1f, "bosque_viento", 0.45f), (0.3f, "radio_ruido", 0.16f), (Start("recuerdo") - 1.3f, "inquietud_cerca_2", 0.55f), (Start("recuerdo"), "golpe_mirada", 0.28f),
                (Start("recuerdo_cara") + 1.3f, "interruptor_salta", 0.28f), (Start("recuerdo_cara") + 2.0f, "interruptor_salta", 0.28f), (Start("recuerdo_cara") + 2.7f, "interruptor_salta", 0.28f), // su linterna
                (Start("recuerdo_cara") + 5.3f, "golpe_mirada", 0.45f), (Start("recuerdo_vuelta") - 0.1f, "bosque_viento", 0.40f),
                (road + 3.95f, "lejos_3", 0.5f), (road + 0.5f, "radio_ruido", 0.16f), (Start("hoguera") - 0.05f, "bosque_hoguera_plano", 0.6f), (Start("hoguera") + 0.2f, "radio_ruido", 0.16f),
                (Start("cabanas") + 0.3f, "bosque_rama_2", 0.75f), (IntroCamera.GlimpseStop + 0.1f, "bosque_rama_1", 1f), // pisa una rama y se queda quieta
                (IntroCamera.GlimpseBolt, "golpe_mirada", 0.6f), (IntroCamera.Shots[^1].End - 0.4f, "!door", 0.75f),
            });
        }

        private static (float, string, float)[] Ordered(List<(float at, string clip, float volume)> cues)
        {
            cues.Sort((a, b) => a.at.CompareTo(b.at));
            return cues.ToArray();
        }

        private readonly NetworkVariable<bool> playing = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> skipped = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> startedAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> players = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkList<ulong> voters = new(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly SkipVote vote = new();
        private int nextCue;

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

        public string Objective => MatchMaps.InForest ? "Reúne las seis muestras del 07" : objective;
        /// <summary>Lo que dura la película del mapa: el guion y los planos están en <see cref="FilmScript"/> e <see cref="IntroCamera"/>.</summary>
        public float Duration => IntroCamera.Shots[^1].End;
        public float Elapsed => playing.Value && NetworkManager != null ? Mathf.Max(0f, (float)(NetworkManager.ServerTime.Time - startedAt.Value)) : 0f;
        public int Players => players.Value;
        public int Votes => voters.Count;
        public bool LocalVoted => NetworkManager != null && voters.Contains(NetworkManager.LocalClientId);
        /// <summary>True si el grupo omitió la cinemática por unanimidad (fundido rápido al control).</summary>
        public bool WasSkipped => skipped.Value;
        /// <summary>Segundos desde que acabó en este equipo: la pantalla se aclara poco a poco.</summary>
        public float SinceEnd => Time.unscaledTime - endedAt;

        private float endedAt = float.NegativeInfinity;

        private void Awake()
        {
            if (GetComponent<IntroCamera>() == null) gameObject.AddComponent<IntroCamera>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (audioSource != null) audioSource.spatialBlend = 0f;
            playing.OnValueChanged += OnPlaying;
            if (playing.Value) SyncLateJoinCues();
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
            else SyncLateJoinCues();
        }

        private void SyncLateJoinCues()
        {
            float elapsed = Elapsed;
            nextCue = 0;
            // Si un jugador entra tarde en mitad de la intro, no dispara en cascada los sonidos pasados.
            while (nextCue < Cues.Length && Cues[nextCue].at < elapsed - 0.35f) nextCue++;
        }

        private void UpdateSoundCues()
        {
            if (!playing.Value || audioSource == null) return;
            float t = Elapsed;
            while (nextCue < Cues.Length && t >= Cues[nextCue].at)
            {
                var (_, name, volume) = Cues[nextCue++];
                var clip = name switch
                {
                    "!power" => ProceduralSounds.PowerDown,
                    "!clang" => ProceduralSounds.DistantClang,
                    "!lamp" => ProceduralSounds.LampCut,
                    "!hit" => ProceduralSounds.MetalPanelHit,
                    "!door" => ProceduralSounds.DoorSlide,
                    _ => SoundFiles.Get(name),
                };
                if (clip != null) audioSource.PlayOneShot(clip, volume);
            }
        }

        public void ServerPlay()
        {
            if (!IsServer || playing.Value) return;
            vote.Clear();
            voters.Clear();
            skipped.Value = false;
            players.Value = NetworkManager.ConnectedClientsIds.Count;
            startedAt.Value = NetworkManager.ServerTime.Time;
            playing.Value = true;
        }

        /// <summary>Jugador local: pone o retira su voto para omitirla.</summary>
        public void RequestToggleVote()
        {
            if (!IsSpawned || !playing.Value) return;
            if (audioSource != null) audioSource.PlayOneShot(ProceduralSounds.Click, 0.5f);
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

        private void Update()
        {
            if (!IsSpawned) return;
            UpdateSoundCues();
            if (!IsServer || !playing.Value) return;
            var connected = NetworkManager.ConnectedClientsIds;
            if (players.Value != connected.Count) players.Value = connected.Count;
            if (voters.Count > 0)
            {
                vote.KeepOnly(connected);
                for (int i = voters.Count - 1; i >= 0; i--) if (!vote.Has(voters[i])) voters.RemoveAt(i);
            }
            bool unanimous = vote.IsUnanimous(connected.Count);
            if (Elapsed < Duration && !unanimous) return;
            skipped.Value = unanimous && Elapsed < Duration;
            playing.Value = false;
            ServerFinished?.Invoke();
        }
    }
}
