using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    public enum GeneratorState : byte
    {
        Off = 0,
        Starting = 1,
        Running = 2,
    }

    /// <summary>
    /// Generador: apagado → arrancando (unos segundos) → en marcha. Da energía solo en marcha.
    /// El arranque lo cronometra el host. Opcionalmente necesita un fusible (lo instala Inventario con FuseSocket).
    /// </summary>
    public sealed class NetworkGenerator : NetworkInteractable, IPowerSource
    {
        [SerializeField, Min(0f)] private float startupSeconds = 3f;
        [SerializeField] private AudioSource humSource;
        [Tooltip("Necesita que alguien instale un fusible antes de arrancar (misión del laboratorio).")]
        [SerializeField] private bool requiresFuse;
        [Tooltip("Si es falso, una vez en marcha no se puede apagar (evita dejar a alguien encerrado sin energía).")]
        [SerializeField] private bool canTurnOff = true;
        [SerializeField] private GameObject fuseVisual;
        [Header("Candidato variable (opcional)")]
        [SerializeField] private string zoneName = "";
        [SerializeField] private int floorIndex;
        [SerializeField] private MissionAccessFlags requiredAccess = MissionAccessFlags.None;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private Light statusLight;
        [Header("Ruidoso (bosque)")]
        [Tooltip("Segundos, ya en marcha, en que sigue atrayendo criaturas; luego se asienta. 0 = solo el ruido de arrancarlo.")]
        [SerializeField, Min(0f)] private float noiseSeconds;
        [SerializeField, Min(0.5f)] private float noiseInterval = 5f;
        [Tooltip("Lo que dice mientras no se puede arrancar. Vacío = el del laboratorio, que pide el fusible.")]
        [SerializeField] private string waitingPrompt = "";
        [Tooltip("Sonidos propios (Resources/Audio). Vacíos = los de siempre.")]
        [SerializeField] private string startClip = "", humClip = "";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color InactiveIndicator = new(0.06f, 0.06f, 0.07f, 1f);
        private static readonly Color WaitingFuseIndicator = new(1.2f, 0.16f, 0.12f, 1f);
        private static readonly Color ReadyIndicator = new(4.2f, 1.8f, 0.28f, 1f);
        private static readonly Color RunningIndicator = new(0.3f, 3.6f, 1.1f, 1f);
        private static readonly Color ReadyLightColor = new(1f, 0.62f, 0.18f, 1f);
        private static readonly Color RunningLightColor = new(0.35f, 1f, 0.55f, 1f);

        private readonly NetworkVariable<GeneratorState> state = new(GeneratorState.Off, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> fuseInstalled = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> candidateActive = new(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> fuseHubMode = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        // D-20: el panel central puede pedir más de un fusible (2 en Normal y Difícil).
        private readonly NetworkVariable<int> fusesPlaced = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> fusesRequired = new(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private int pendingFusesRequired;
        private bool partialFuseJustPlaced;
        private bool hasPendingCandidateActive, pendingCandidateActive;
        private bool hasPendingFuseHubMode, pendingFuseHubMode;
        private bool pendingExternalFuse, pendingForcePowered;
        private MaterialPropertyBlock indicatorBlock;
        private float runningAt;
        private float noisyUntil, nextNoise, noiseScale = 1f; // solo host
        private float shownRunningAt = float.NegativeInfinity;
        private bool fuseJustInstalled;
        private ILockPromptProvider fusePrompt;

        public event Action<bool> PowerChanged;
        public GeneratorState State => state.Value;
        public bool IsPowered => IsCandidateActive && state.Value == GeneratorState.Running;
        public float StartupSeconds => startupSeconds;
        public float NoiseSeconds => noiseSeconds;
        /// <summary>En este equipo: arrancando o recién arrancado, cuando más se le oye.</summary>
        public bool IsLoud => IsSpawned && IsCandidateActive && (state.Value == GeneratorState.Starting || (state.Value == GeneratorState.Running && Time.time - shownRunningAt < noiseSeconds));
        public bool HasFuse => !requiresFuse || fuseInstalled.Value || pendingExternalFuse;
        public int FusesPlaced => fusesPlaced.Value;
        public int FusesRequired => Mathf.Max(1, fusesRequired.Value);
        public bool IsCandidateActive => !IsSpawned && hasPendingCandidateActive ? pendingCandidateActive : candidateActive.Value;
        public bool IsFuseHub => !IsSpawned && hasPendingFuseHubMode ? pendingFuseHubMode : fuseHubMode.Value;
        /// <summary>Se apunta a él si pulsar hace algo (colocar el fusible, arrancar, apagar) o, sin fusible, para avisar de que no hay energía.</summary>
        public override bool IsAvailable =>
            !IsCandidateActive ? false
            : !HasFuse ? true
            : !IsFuseHub && (state.Value == GeneratorState.Off || (state.Value == GeneratorState.Running && canTurnOff));
        /// <summary>El fusible va aquí: el panel central o un generador suelto, nunca un candidato de la misión.</summary>
        public bool TakesFuse => IsFuseHub || string.IsNullOrEmpty(zoneName);

        private static readonly List<NetworkGenerator> Active = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActiveGenerators() => Active.Clear();

        /// <summary>
        /// La máquina que dice si el edificio tiene luz: el panel central de la misión o, si no hay, un generador suelto.
        /// Nunca un candidato: encender uno no devuelve la luz.
        /// </summary>
        public static NetworkGenerator FindMain()
        {
            NetworkGenerator alone = null;
            for (int i = 0; i < Active.Count; i++)
            {
                var g = Active[i];
                if (g == null) continue;
                if (g.IsFuseHub) return g;
                if (g.TakesFuse) alone = g;
            }
            return alone;
        }
        /// <summary>Metros al generador de la misión sin arrancar más cercano; infinito si no queda ninguno.</summary>
        public static float NearestPending(Vector3 from)
        {
            float best = float.PositiveInfinity;
            foreach (var g in Active)
                if (g != null && g.IsCandidateActive && !g.TakesFuse && g.State != GeneratorState.Running)
                    best = Mathf.Min(best, Vector3.Distance(from, g.transform.position));
            return best;
        }

        public string ZoneName => zoneName;
        public int FloorIndex => floorIndex;
        public MissionAccessFlags RequiredAccess => requiredAccess;

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable() => Active.Remove(this);

        protected override void Awake()
        {
            base.Awake();
            fusePrompt = GetComponent<ILockPromptProvider>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                if (hasPendingFuseHubMode)
                {
                    fuseHubMode.Value = pendingFuseHubMode;
                    hasPendingFuseHubMode = false;
                }
                if (hasPendingCandidateActive)
                {
                    candidateActive.Value = pendingCandidateActive;
                    if (!pendingCandidateActive) state.Value = GeneratorState.Off;
                    hasPendingCandidateActive = false;
                }
                if (pendingFusesRequired > 0)
                {
                    fusesRequired.Value = pendingFusesRequired;
                    pendingFusesRequired = 0;
                }
                if (pendingExternalFuse)
                {
                    if (!fuseInstalled.Value) fuseInstalled.Value = true;
                    pendingExternalFuse = false;
                }
                if (pendingForcePowered)
                {
                    if (!fuseInstalled.Value) fuseInstalled.Value = true;
                    if (state.Value != GeneratorState.Running) state.Value = GeneratorState.Running;
                    pendingForcePowered = false;
                }
            }
            state.OnValueChanged += OnStateChanged;
            fuseInstalled.OnValueChanged += OnFuseChanged;
            candidateActive.OnValueChanged += OnCandidateActiveChanged;
            fuseHubMode.OnValueChanged += OnFuseHubChanged;
            ApplyFuse();
            ApplyHum();
            ApplyIndicator();
            PowerChanged?.Invoke(IsPowered);
        }

        public override void OnNetworkDespawn()
        {
            state.OnValueChanged -= OnStateChanged;
            fuseInstalled.OnValueChanged -= OnFuseChanged;
            candidateActive.OnValueChanged -= OnCandidateActiveChanged;
            fuseHubMode.OnValueChanged -= OnFuseHubChanged;
        }

        private void OnCandidateActiveChanged(bool previous, bool current)
        {
            ApplyHum();
            ApplyIndicator();
            PowerChanged?.Invoke(IsPowered);
        }

        private void OnFuseHubChanged(bool previous, bool current) => ApplyIndicator();

        /// <summary>Solo host: marca esta máquina como panel central del fusible en el flujo variable.</summary>
        public void ServerSetFuseHubMode(bool enabled)
        {
            if (!IsSpawned)
            {
                hasPendingFuseHubMode = true;
                pendingFuseHubMode = enabled;
                return;
            }
            if (!IsServer) return;
            fuseHubMode.Value = enabled;
        }

        /// <summary>Solo host: activa o desactiva este generador dentro de la selección variable de la partida.</summary>
        public void ServerSetCandidateActive(bool active)
        {
            if (!IsSpawned)
            {
                hasPendingCandidateActive = true;
                pendingCandidateActive = active;
                return;
            }
            if (!IsServer) return;
            candidateActive.Value = active;
            if (!active) state.Value = GeneratorState.Off;
        }

        /// <summary>Solo host: habilita este generador al colocar el fusible central de la misión.</summary>
        public void ServerEnableByExternalFuse()
        {
            if (!IsSpawned)
            {
                pendingExternalFuse = true;
                return;
            }
            if (!IsServer || fuseInstalled.Value) return;
            fuseInstalled.Value = true;
        }

        /// <summary>Solo host: marca el concentrador principal como energizado al encenderse todos los generadores activos.</summary>
        public void ServerForcePowered()
        {
            if (!IsSpawned)
            {
                pendingForcePowered = true;
                return;
            }
            if (!IsServer) return;
            if (!fuseInstalled.Value) fuseInstalled.Value = true;
            if (state.Value != GeneratorState.Running) state.Value = GeneratorState.Running;
        }

        private void OnFuseChanged(bool previous, bool current)
        {
            PlaySound(ProceduralSounds.Thunk);
            ApplyFuse();
            ApplyIndicator();
        }

        private void ApplyFuse()
        {
            if (fuseVisual != null) fuseVisual.SetActive(fuseInstalled.Value);
        }

        private void ApplyIndicator()
        {
            bool active = candidateActive.Value;
            bool running = active && state.Value == GeneratorState.Running;
            bool ready = active && HasFuse && !running && !fuseHubMode.Value;

            // Los generadores candidatos no elegidos en la semilla se ocultan por completo
            // para no estorbar ni confundir con máquinas muertas (el NetworkObject sigue spawneado).
            if (!fuseHubMode.Value && !string.IsNullOrEmpty(zoneName))
            {
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                    if (r != null && r.enabled != active) r.enabled = active;
                foreach (var c in GetComponentsInChildren<Collider>(true))
                    if (c != null && c.enabled != active) c.enabled = active;
            }

            if (indicatorRenderer != null)
            {
                indicatorBlock ??= new MaterialPropertyBlock();
                Color c = !active ? InactiveIndicator
                    : running ? RunningIndicator
                    : ready ? ReadyIndicator
                    : WaitingFuseIndicator;
                indicatorRenderer.GetPropertyBlock(indicatorBlock);
                indicatorBlock.SetColor(BaseColorId, c);
                indicatorBlock.SetColor(EmissionColorId, c);
                indicatorRenderer.SetPropertyBlock(indicatorBlock);
            }

            if (statusLight != null)
            {
                if (running)
                {
                    statusLight.color = RunningLightColor;
                    statusLight.intensity = 1.15f;
                    statusLight.range = 3.5f;
                    statusLight.enabled = true;
                }
                else if (ready)
                {
                    statusLight.color = ReadyLightColor;
                    statusLight.intensity = 1.6f;
                    statusLight.range = 4.6f;
                    statusLight.enabled = true;
                }
                else
                {
                    statusLight.enabled = false;
                }
            }
        }

        /// <summary>Solo host: instala el fusible. La misma interacción no arranca el generador.</summary>
        public void ServerInstallFuse()
        {
            if (!IsServer || fuseInstalled.Value) return;
            fusesPlaced.Value++;
            if (fusesPlaced.Value < FusesRequired)
            {
                partialFuseJustPlaced = true; // falta otro: se nota, pero aún no hay corriente
                PlaySound(ProceduralSounds.Thunk);
                return;
            }
            fuseInstalled.Value = true;
            fuseJustInstalled = true;
        }

        /// <summary>Solo host, antes o después de aparecer: cuántos fusibles pide (según la dificultad).</summary>
        public void ServerSetFusesRequired(int count)
        {
            count = Mathf.Max(1, count);
            if (!IsSpawned) { pendingFusesRequired = count; return; }
            if (IsServer) fusesRequired.Value = count;
        }

        private void OnStateChanged(GeneratorState previous, GeneratorState current)
        {
            if (current == GeneratorState.Starting)
            {
                PlaySound(startClip.Length > 0 ? SoundFiles.Get(startClip) : ProceduralSounds.GeneratorStart);
                SoundSubtitles.ReportSpatial("Generador arrancando", transform.position, audioSource != null ? audioSource.maxDistance : 24f);
            }
            else if (current == GeneratorState.Running)
            {
                shownRunningAt = Time.time;
                SoundSubtitles.ReportSpatial("Generador en marcha", transform.position, audioSource != null ? audioSource.maxDistance : 24f);
            }
            else if (current == GeneratorState.Off) PlaySound(ProceduralSounds.Thunk);
            ApplyHum();
            ApplyIndicator();
            if ((previous == GeneratorState.Running) != (current == GeneratorState.Running)) PowerChanged?.Invoke(IsPowered);
        }

        private void ApplyHum()
        {
            if (humSource == null) return;
            if (candidateActive.Value && state.Value == GeneratorState.Running)
            {
                if (humSource.clip == null) humSource.clip = humClip.Length > 0 ? SoundFiles.Get(humClip) : ProceduralSounds.GeneratorHum;
                humSource.loop = true;
                if (!humSource.isPlaying) humSource.Play();
            }
            else if (humSource.isPlaying) humSource.Stop();
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || !candidateActive.Value || state.Value == GeneratorState.Off) return;
            if (state.Value == GeneratorState.Starting && Time.time >= runningAt) state.Value = GeneratorState.Running;
            if (Time.time >= noisyUntil || Time.time < nextNoise) return;
            nextNoise = Time.time + noiseInterval;
            StimulusService.TryEmit(StimulusType.Machinery, transform.position, Stimulus.NoSource, noiseScale);
        }

        public override string GetPrompt()
        {
            if (fuseHubMode.Value)
            {
                if (!HasFuse) return FusePrompt;
                return state.Value == GeneratorState.Running
                    ? "Red eléctrica restaurada"
                    : "Fusible instalado · enciende los 3 generadores";
            }

            return state.Value switch
            {
                GeneratorState.Off => HasFuse ? "Encender generador" : TakesFuse ? FusePrompt : waitingPrompt.Length > 0 ? waitingPrompt : WaitingPrompt,
                GeneratorState.Starting => "Arrancando...",
                _ => canTurnOff ? "Apagar generador" : "Generador en marcha",
            };
        }

        /// <summary>Texto pedido por el usuario para las consolas elegidas mientras falta el fusible.</summary>
        public const string WaitingPrompt = "Sin energía: arranca el generador";

        private string FusePrompt => fusePrompt != null ? fusePrompt.GetLockedPrompt() : "Colocar fusible";

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            !candidateActive.Value ? InteractionResult.NotAllowed
            : !HasFuse ? (partialFuseJustPlaced ? InteractionResult.Ok : waitingPrompt.Length > 0 ? InteractionResult.NoPower : InteractionResult.MissingFuse)
            : fuseHubMode.Value && !fuseJustInstalled ? InteractionResult.Busy
            : state.Value == GeneratorState.Starting || (state.Value == GeneratorState.Running && !canTurnOff) ? InteractionResult.Busy
            : InteractionResult.Ok;

        protected override void ServerInteract(ulong clientId)
        {
            if (fuseJustInstalled || partialFuseJustPlaced)
            {
                fuseJustInstalled = false;
                partialFuseJustPlaced = false;
                return;
            }
            if (state.Value == GeneratorState.Off)
            {
                var traits = NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) ? RoleTraits.Of(client.PlayerObject) : RoleTraits.Neutral;
                float seconds = startupSeconds * traits.GeneratorTime;
                runningAt = Time.time + seconds;
                state.Value = seconds <= 0f ? GeneratorState.Running : GeneratorState.Starting;
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, clientId, traits.GeneratorNoise);
                noiseScale = traits.GeneratorNoise;
                noisyUntil = noiseSeconds > 0f ? runningAt + noiseSeconds : 0f;
                nextNoise = Time.time + noiseInterval;
            }
            else
            {
                state.Value = GeneratorState.Off;
            }
        }
    }
}
