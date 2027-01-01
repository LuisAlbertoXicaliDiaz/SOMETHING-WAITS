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
        [Tooltip("Texto PROVISIONAL de registro de incidente (sección 22).")]
        [SerializeField, TextArea] private string[] lines =
        {
            "CENTRAL: Equipo de recuperación, aquí Central. Instalación 04, once días sin contacto.",
            "CENTRAL: La energía se cortó desde dentro. Los accesos están bloqueados y no responde nadie del personal.",
            "CENTRAL: La única salida es el ascensor del sector norte. Necesita energía… y una muestra analizada.",
            "CENTRAL: Los micrófonos de dentro siguen abiertos. Hay algo moviéndose que no es del personal.",
            "CENTRAL: No os separéis. Os abrimos la compuerta.",
        };
        [SerializeField] private string objective = "Encuentra la tarjeta roja de seguridad";
        [Header("Prototipo")]
        [SerializeField, Min(0.1f)] private float firstLineAt = 0.6f;
        [SerializeField, Min(0.5f)] private float secondsPerLine = 4.2f;
        [SerializeField, Min(0.5f)] private float objectiveSeconds = 2.5f;
        [SerializeField] private AudioSource audioSource;

        /// <summary>Tiempos (s) de las marcas sonoras sincronizadas con Elapsed.</summary>
        public static float[] SoundCueTimes => MatchMaps.InForest ? forestCues : labCues;
        /// <summary>Un golpe lejos, se va la luz, el ascensor cruje, algo respira, falla el pasillo, se lanza, corte y compuerta.</summary>
        private static readonly float[] labCues = { 2.6f, 4.75f, 9.4f, 14.5f, 19.95f, 21.05f, 22.03f, 23.9f };
        /// <summary>Aullido lejano al callar el motor, la hoguera, una rama tras los árboles, la mirada, la carrera y la verja.</summary>
        private static readonly float[] forestCues = { 3.95f, 4.75f, 12.9f, 22.0f, 22.7f, 23.9f };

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

        private string[] cachedLines;
        private string cachedLinesSource;

        public string[] Lines
        {
            get
            {
                var active = SurpriseMission.Active;
                string radio = active != null && active.IsActiveMission ? SurpriseRules.RadioOf(active.Kind) : string.Empty;
                if (lines == null || lines.Length == 0 || string.IsNullOrEmpty(radio)) return lines;
                if (cachedLinesSource == radio && cachedLines != null && cachedLines.Length == lines.Length) return cachedLines;
                cachedLines = (string[])lines.Clone();
                cachedLines[cachedLines.Length - 1] = radio;
                cachedLinesSource = radio;
                return cachedLines;
            }
        }
        public string Objective => objective;
        public float FirstLineAt => firstLineAt;
        public float SecondsPerLine => secondsPerLine;
        public float ObjectiveAt => firstLineAt + lines.Length * secondsPerLine;
        public float Duration => ObjectiveAt + objectiveSeconds;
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
            while (nextCue < SoundCueTimes.Length && SoundCueTimes[nextCue] < elapsed - 0.35f) nextCue++;
        }

        private void UpdateSoundCues()
        {
            if (!playing.Value || audioSource == null) return;
            float t = Elapsed;
            while (nextCue < SoundCueTimes.Length && t >= SoundCueTimes[nextCue])
            {
                PlayCue(nextCue);
                nextCue++;
            }
        }

        private void PlayCue(int index)
        {
            if (MatchMaps.InForest) { PlayForestCue(index); return; }
            var (clip, vol) = index switch
            {
                0 => (SoundFiles.Get("lejos_2"), 0.5f),
                1 => (ProceduralSounds.PowerDown, 0.6f),
                2 => (ProceduralSounds.DistantClang, 0.65f),
                3 => (SoundFiles.Get("rastreador_aviso"), 0.4f),
                4 => (ProceduralSounds.LampCut, 0.8f),
                5 => (SoundFiles.Get("rastreador_rugido"), 0.85f),
                6 => (ProceduralSounds.MetalPanelHit, 0.9f),
                _ => (ProceduralSounds.DoorSlide, 0.75f),
            };
            if (clip != null) audioSource.PlayOneShot(clip, vol);
        }

        private void PlayForestCue(int index)
        {
            var (clip, vol) = index switch
            {
                0 => (SoundFiles.Get("lejos_3"), 0.5f),
                1 => (SoundFiles.Get("bosque_hoguera_plano"), 0.6f),
                2 => (SoundFiles.Get("bosque_rama_2"), 0.75f),
                3 => (SoundFiles.Get("bosque_rama_1"), 1f), // pisa una rama y se queda quieta
                4 => (SoundFiles.Get("golpe_mirada"), 0.6f),
                _ => (ProceduralSounds.DoorSlide, 0.75f),
            };
            if (clip != null) audioSource.PlayOneShot(clip, vol);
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
