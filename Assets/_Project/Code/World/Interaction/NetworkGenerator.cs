using System;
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
        private MaterialPropertyBlock indicatorBlock;
        private float runningAt;
        private bool fuseJustInstalled;

        public event Action<bool> PowerChanged;
        public GeneratorState State => state.Value;
        public bool IsPowered => candidateActive.Value && state.Value == GeneratorState.Running;
        public float StartupSeconds => startupSeconds;
        public bool HasFuse => !requiresFuse || fuseInstalled.Value;
        public bool IsCandidateActive => candidateActive.Value;
        public bool IsFuseHub => fuseHubMode.Value;
        public string ZoneName => zoneName;
        public int FloorIndex => floorIndex;
        public MissionAccessFlags RequiredAccess => requiredAccess;

        public override void OnNetworkSpawn()
        {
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
            if (IsSpawned && !IsServer) return;
            fuseHubMode.Value = enabled;
        }

        /// <summary>Solo host: activa o desactiva este generador dentro de la selección variable de la partida.</summary>
        public void ServerSetCandidateActive(bool active)
        {
            if (IsSpawned && !IsServer) return;
            candidateActive.Value = active;
            if (!active) state.Value = GeneratorState.Off;
        }

        /// <summary>Solo host: habilita este generador al colocar el fusible central de la misión.</summary>
        public void ServerEnableByExternalFuse()
        {
            if ((IsSpawned && !IsServer) || fuseInstalled.Value) return;
            fuseInstalled.Value = true;
        }

        /// <summary>Solo host: marca el concentrador principal como energizado al encenderse todos los generadores activos.</summary>
        public void ServerForcePowered()
        {
            if (IsSpawned && !IsServer) return;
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
            fuseInstalled.Value = true;
            fuseJustInstalled = true;
        }

        private void OnStateChanged(GeneratorState previous, GeneratorState current)
        {
            if (current == GeneratorState.Starting) PlaySound(ProceduralSounds.GeneratorStart);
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
                if (humSource.clip == null) humSource.clip = ProceduralSounds.GeneratorHum;
                humSource.loop = true;
                if (!humSource.isPlaying) humSource.Play();
            }
            else if (humSource.isPlaying) humSource.Stop();
        }

        private void Update()
        {
            if (IsServer && candidateActive.Value && state.Value == GeneratorState.Starting && Time.time >= runningAt)
                state.Value = GeneratorState.Running;
        }

        public override string GetPrompt()
        {
            if (fuseHubMode.Value)
            {
                if (!HasFuse) return "Colocar fusible";
                return state.Value == GeneratorState.Running
                    ? "Red eléctrica restaurada"
                    : "Fusible instalado · enciende los 3 generadores";
            }

            if (!candidateActive.Value) return "Generador desconectado (no requerido)";
            return state.Value switch
            {
                GeneratorState.Off => HasFuse
                    ? "Encender generador"
                    : (!string.IsNullOrEmpty(zoneName) ? "Coloca primero el fusible en Sala del Generador" : "Colocar fusible"),
                GeneratorState.Starting => "Arrancando...",
                _ => canTurnOff ? "Apagar generador" : "Generador en marcha",
            };
        }

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            !candidateActive.Value ? InteractionResult.NotAllowed
            : !HasFuse ? InteractionResult.MissingFuse
            : fuseHubMode.Value && !fuseJustInstalled ? InteractionResult.Busy
            : state.Value == GeneratorState.Starting || (state.Value == GeneratorState.Running && !canTurnOff) ? InteractionResult.Busy
            : InteractionResult.Ok;

        protected override void ServerInteract(ulong clientId)
        {
            if (fuseJustInstalled)
            {
                fuseJustInstalled = false;
                return;
            }
            if (state.Value == GeneratorState.Off)
            {
                runningAt = Time.time + startupSeconds;
                state.Value = startupSeconds <= 0f ? GeneratorState.Running : GeneratorState.Starting;
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, clientId);
            }
            else
            {
                state.Value = GeneratorState.Off;
            }
        }
    }
}
