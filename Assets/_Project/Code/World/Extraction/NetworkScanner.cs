using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Escáner de muestras de Dirección (D-20). Al insertar el vial inicia un análisis de 12 s (zumbido, luz que recorre
    /// el tubo, barra en pantalla y ruido fuerte que atrae a las criaturas mientras dura). Solo al completarse da paso a la energía de extracción,
    /// fija las coincidencias en el edificio en el host y deja el resultado legible en la pantalla y con E.
    /// </summary>
    public sealed class NetworkScanner : NetworkInteractable, ILockable, IPowerSource
    {
        private const float LeaveMargin = 0.6f, LookAwayAngle = 60f;
        /// <summary>Metros a los que un jugador oye el escáner: parecido a lo que alcanza para las criaturas.</summary>
        private const float HumRange = 20f, NoiseRange = 36f;
        private const string StartSound = "escaner_arranque", HumSound = "escaner_centrifuga", ShriekSound = "escaner_chirrido", EndSound = "escaner_fin";
        private const int DisplayWidth = 256, DisplayHeight = 128;

        [Tooltip("Energía que el escáner deja pasar cuando el vial está analizado (la misión).")]
        [SerializeField] private MonoBehaviour upstream;
        [SerializeField] private GameObject vialVisual;
        [SerializeField] private Renderer screen;
        [SerializeField] private SampleVialSettings settings;

        private readonly NetworkVariable<byte> state = new((byte)ScannerState.Waiting, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> analysisStartedAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> analysisEndsAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> buildingMatches = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private IPowerSource upstreamPower;
        private ILockPromptProvider lockPrompt;
        private bool lastPowered;
        private bool justUnlockedThisInteract;
        private ulong startedByClientId = Stimulus.NoSource;
        private string startedByDisplayName = string.Empty;
        private float? testDurationOverride;

        // Presentación local del análisis y pantalla dinámica.
        private Transform scanRing;
        private Light scanLight;
        private AudioSource humAudio, noiseAudio;
        private int lastShriek;
        private Renderer displayQuad;
        private Texture2D displayTex;
        private Material displayMat;
        private Color32[] displayPixels;
        private int lastDrawnPercent = -2;
        private int lastDrawnMatches = -1;
        private ScannerState lastDrawnState = (ScannerState)255;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        /// <summary>Escáner cuyo resultado está leyendo ahora el jugador local con E, o null.</summary>
        public static NetworkScanner OpenScreen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOpenScreen() => OpenScreen = null;

        public event Action<bool> PowerChanged;

        public SampleVialSettings Config => SampleVialSettings.Or(settings);
        public ScannerState State => (ScannerState)state.Value;
        public bool IsScanned => State == ScannerState.Completed;
        public bool IsAnalyzing => State == ScannerState.Analyzing;
        public override bool IsLocked => State == ScannerState.Waiting;
        public bool IsPowered => IsScanned && (upstreamPower == null || upstreamPower.IsPowered);
        public override bool IsAvailable => State is ScannerState.Waiting or ScannerState.Completed;
        public float AnalysisDuration => testDurationOverride ?? Config.AnalysisSeconds;
        /// <summary>Coincidencias fijadas por el host al terminar el análisis (jugadores en partida + 1).</summary>
        public int BuildingMatches => buildingMatches.Value;
        public string ResultTitle => ScannerAnalysisModel.ResultTitle;
        public string ResultBody => ScannerAnalysisModel.FormatResultBody(buildingMatches.Value);
        public string ResultFullText => ScannerAnalysisModel.FormatResultFull(buildingMatches.Value);

        /// <summary>Progreso 0–1 del análisis actual (sincronizado con ServerTime, válido tras reconectar).</summary>
        public float AnalysisProgress
        {
            get
            {
                if (State == ScannerState.Completed) return 1f;
                if (State != ScannerState.Analyzing || !IsSpawned || NetworkManager == null) return 0f;
                return ScannerAnalysisModel.ComputeProgress(NetworkManager.ServerTime.Time, analysisStartedAt.Value, analysisEndsAt.Value);
            }
        }

        public float RemainingSeconds => State == ScannerState.Analyzing && IsSpawned && NetworkManager != null
            ? ScannerAnalysisModel.RemainingSeconds(NetworkManager.ServerTime.Time, analysisEndsAt.Value)
            : 0f;

        protected override void Awake()
        {
            base.Awake();
            upstreamPower = upstream as IPowerSource;
            lockPrompt = GetComponent<ILockPromptProvider>();
        }

        public override void OnNetworkSpawn()
        {
            state.OnValueChanged += OnStateChanged;
            buildingMatches.OnValueChanged += OnMatchesChanged;
            if (upstreamPower != null) upstreamPower.PowerChanged += OnUpstream;
            EnsurePresentationObjects();
            Apply();
        }

        public override void OnNetworkDespawn()
        {
            state.OnValueChanged -= OnStateChanged;
            buildingMatches.OnValueChanged -= OnMatchesChanged;
            if (upstreamPower != null) upstreamPower.PowerChanged -= OnUpstream;
            if (OpenScreen == this) OpenScreen = null;
            StopHum();
            if (scanRing != null) scanRing.gameObject.SetActive(false);
            if (scanLight != null) scanLight.enabled = false;
        }

        public override void OnDestroy()
        {
            if (OpenScreen == this) OpenScreen = null;
            if (displayTex != null) Destroy(displayTex);
            if (displayMat != null) Destroy(displayMat);
            base.OnDestroy(); // Netcode libera aquí las variables de red
        }

        private void OnStateChanged(byte previous, byte current)
        {
            var prev = (ScannerState)previous;
            var next = (ScannerState)current;
            if (prev == ScannerState.Waiting && next == ScannerState.Analyzing)
                PlayNoise(StartSound, "Máquina arrancando");
            else if (next == ScannerState.Completed && prev != ScannerState.Completed)
                PlayNoise(EndSound, "Máquina frenando");
            if (next != ScannerState.Completed && OpenScreen == this) OpenScreen = null;
            Apply();
        }

        private void OnMatchesChanged(int previous, int current) => UpdateDisplayTexture(AnalysisProgress, force: true);

        private void OnUpstream(bool powered) => Apply();

        private void Update()
        {
            if (!IsSpawned) return;

            if (OpenScreen == this && !LocalStillReading()) OpenScreen = null;

            if (IsServer && State == ScannerState.Analyzing && NetworkManager != null
                && ScannerAnalysisModel.IsComplete(NetworkManager.ServerTime.Time, analysisEndsAt.Value))
            {
                ServerFinishAnalysis();
            }

            if (State == ScannerState.Analyzing)
            {
                UpdateShriek();
                UpdateScanEffects();
                UpdateDisplayTexture(AnalysisProgress);
            }
        }

        private bool LocalStillReading()
        {
            if (State != ScannerState.Completed) return false;
            var me = IsSpawned && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            if (me == null || ThreatSense.IsScaring || !me.TryGetComponent(out IPrey prey)) return false;
            if (me.TryGetComponent(out IVitals vitals) && vitals.IsDowned) return false;
            Vector3 screenWorld = transform.TransformPoint(new Vector3(0f, 1.12f, 0f));
            Vector3 to = screenWorld - prey.Eyes;
            return !prey.IsHidden && to.magnitude <= InteractionRange + LeaveMargin && Vector3.Angle(prey.Gaze, to) <= LookAwayAngle;
        }

        private void Apply()
        {
            var cur = State;
            if (vialVisual != null) vialVisual.SetActive(cur != ScannerState.Waiting);

            if (screen != null)
            {
                var block = new MaterialPropertyBlock();
                screen.GetPropertyBlock(block);
                var c = cur switch
                {
                    ScannerState.Completed => new Color(0.28f, 1.5f, 0.58f),
                    ScannerState.Analyzing => new Color(0.35f, 1.05f, 1.25f),
                    _ => new Color(1.4f, 0.55f, 0.10f),
                };
                block.SetColor(BaseColorId, c);
                block.SetColor(EmissionColorId, c);
                screen.SetPropertyBlock(block);
            }

            bool analyzing = cur == ScannerState.Analyzing;
            if (scanRing != null) scanRing.gameObject.SetActive(analyzing);
            if (scanLight != null) scanLight.enabled = analyzing;
            if (analyzing) StartHum();
            else StopHum();

            UpdateDisplayTexture(AnalysisProgress, force: true);

            bool powered = IsPowered;
            if (powered == lastPowered) return;
            lastPowered = powered;
            PowerChanged?.Invoke(powered);
        }

        private void EnsurePresentationObjects()
        {
            if (scanRing == null)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "LuzBarridoTubo";
                if (ring.TryGetComponent(out Collider c)) Destroy(c);
                ring.transform.SetParent(transform, false);
                ring.transform.localPosition = new Vector3(0.26f, 1.04f, 0.12f);
                ring.transform.localScale = new Vector3(0.044f, 0.0055f, 0.044f);
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    var mat = new Material(shader) { name = "ScannerBeamRing", hideFlags = HideFlags.HideAndDontSave };
                    mat.color = new Color(0.45f, 1.8f, 1.6f, 1f);
                    ring.GetComponent<Renderer>().sharedMaterial = mat;
                }
                ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                scanRing = ring.transform;

                var lightGo = new GameObject("LuzBarrido");
                lightGo.transform.SetParent(scanRing, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.02f, 0.05f);
                scanLight = lightGo.AddComponent<Light>();
                scanLight.type = LightType.Point;
                scanLight.color = new Color(0.35f, 0.95f, 0.85f);
                scanLight.range = 1.6f;
                scanLight.intensity = 1.25f;
                scanLight.shadows = LightShadows.None;
                scanRing.gameObject.SetActive(false);
                scanLight.enabled = false;
            }

            if (humAudio == null)
            {
                humAudio = AddSource("ZumbidoAnalisis", HumRange, 0.6f);
                humAudio.loop = true;
                humAudio.clip = SoundFiles.Get(HumSound);
                noiseAudio = AddSource("RuidoAnalisis", NoiseRange, 1f);
                // Cargados al entrar: el primero no da un tirón al meter el vial.
                SoundFiles.Get(StartSound);
                SoundFiles.Get(ShriekSound);
                SoundFiles.Get(EndSound);
            }

            if (displayQuad == null && screen != null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Pantalla_Display";
                if (quad.TryGetComponent(out Collider c)) Destroy(c);
                quad.transform.SetParent(transform, false);
                // Justo delante de Pantalla (0, 1.125, 0) inclinada -20° en X, mirando hacia +Z (hacia el jugador).
                var tilt = Quaternion.Euler(-20f, 0f, 0f);
                quad.transform.localPosition = new Vector3(0f, 1.125f, 0f) + tilt * new Vector3(0f, 0f, 0.0045f);
                quad.transform.localRotation = tilt * Quaternion.Euler(0f, 180f, 0f);
                quad.transform.localScale = new Vector3(0.43f, 0.19f, 1f);

                displayTex = new Texture2D(DisplayWidth, DisplayHeight, TextureFormat.RGBA32, mipChain: false)
                {
                    name = "ScannerScreenTex",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
                displayPixels = new Color32[DisplayWidth * DisplayHeight];

                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
                if (shader != null)
                {
                    displayMat = new Material(shader) { name = "ScannerScreenMat", hideFlags = HideFlags.HideAndDontSave };
                    displayMat.SetTexture("_BaseMap", displayTex);
                    displayMat.mainTexture = displayTex;
                    displayQuad = quad.GetComponent<Renderer>();
                    displayQuad.sharedMaterial = displayMat;
                    displayQuad.shadowCastingMode = ShadowCastingMode.Off;
                    displayQuad.receiveShadows = false;
                }
            }
        }

        private AudioSource AddSource(string childName, float range, float volume)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.05f, 0.1f);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.5f;
            source.maxDistance = range;
            source.dopplerLevel = 0f;
            source.volume = volume;
            return source;
        }

        private void PlayNoise(string sound, string subtitle)
        {
            var clip = SoundFiles.Get(sound);
            if (noiseAudio != null && clip != null) noiseAudio.PlayOneShot(clip);
            SoundSubtitles.ReportSpatial(subtitle, transform.position, NoiseRange);
        }

        /// <summary>Chirridos dados hasta ahora. Sale de la hora del host: todos los oyen a la vez y quien entra tarde no oye los pasados.</summary>
        private int ShriekCount() => ScannerAnalysisModel.NoisePulses(
            NetworkManager.ServerTime.Time, analysisStartedAt.Value, analysisEndsAt.Value, Config.ScanNoiseInterval);

        /// <summary>El eje chirría cada pocos segundos: lo oyen los jugadores y, en el host, atrae a las criaturas.</summary>
        private void UpdateShriek()
        {
            if (humAudio != null) humAudio.pitch = Mathf.Lerp(0.9f, 1.22f, AnalysisProgress);
            int count = ShriekCount();
            if (count <= lastShriek) return;
            lastShriek = count;
            PlayNoise(ShriekSound, "Chirrido de metal");
            // Sin autor: el ruido es de la máquina y el informe no lo suma a quien puso el vial.
            if (IsServer) StimulusService.TryEmit(StimulusType.Machinery, transform.position, Stimulus.NoSource, Config.ScanPulseNoiseScale);
        }

        private void UpdateScanEffects()
        {
            float t = Time.time;
            float sweep = 0.5f + 0.5f * Mathf.Sin(t * (AccessibilityPreferences.ReduceFlicker ? 1.8f : 4.2f));
            if (scanRing != null)
                scanRing.localPosition = new Vector3(0.26f, Mathf.Lerp(1.005f, 1.128f, sweep), 0.12f);
            if (scanLight != null)
            {
                float pulse = AccessibilityPreferences.ReduceFlicker ? 0.92f : (0.85f + 0.15f * Mathf.Sin(t * 7f));
                scanLight.intensity = 1.25f * pulse;
            }
        }

        private void StartHum()
        {
            if (humAudio == null || humAudio.clip == null || humAudio.isPlaying) return;
            lastShriek = ShriekCount();
            humAudio.Play();
        }

        private void StopHum()
        {
            if (humAudio != null && humAudio.isPlaying) humAudio.Stop();
        }

        private void UpdateDisplayTexture(float progress, bool force = false)
        {
            if (displayTex == null || displayPixels == null) return;
            var cur = State;
            int pct = cur == ScannerState.Analyzing ? Mathf.Clamp(Mathf.RoundToInt(progress * 100f), 0, 100) : (cur == ScannerState.Completed ? 100 : -1);
            int matches = buildingMatches.Value;
            if (!force && cur == lastDrawnState && pct == lastDrawnPercent && matches == lastDrawnMatches) return;
            lastDrawnState = cur;
            lastDrawnPercent = pct;
            lastDrawnMatches = matches;

            const int W = DisplayWidth, H = DisplayHeight;
            Color32 bg, fg, dim;
            if (cur == ScannerState.Completed)
            {
                bg = new Color32(7, 24, 14, 255);
                fg = new Color32(105, 255, 152, 255);
                dim = new Color32(34, 118, 64, 255);
            }
            else if (cur == ScannerState.Analyzing)
            {
                bg = new Color32(9, 22, 28, 255);
                fg = new Color32(115, 238, 255, 255);
                dim = new Color32(32, 88, 104, 255);
            }
            else
            {
                bg = new Color32(30, 15, 4, 255);
                fg = new Color32(255, 178, 52, 255);
                dim = new Color32(128, 76, 18, 255);
            }

            for (int i = 0; i < displayPixels.Length; i++) displayPixels[i] = bg;

            // Marco y línea de cabecera.
            FillRect(displayPixels, W, H, 2, 2, W - 4, 2, dim);
            FillRect(displayPixels, W, H, 2, H - 4, W - 4, 2, dim);
            FillRect(displayPixels, W, H, 2, 2, 2, H - 4, dim);
            FillRect(displayPixels, W, H, W - 4, 2, 2, H - 4, dim);
            FillRect(displayPixels, W, H, 8, H - 24, W - 16, 1, dim);

            if (cur == ScannerState.Waiting)
            {
                PixelFont.DrawText(displayPixels, W, H, "FILTRO BIOLOGICO", 12, H - 10, 1, fg);
                PixelFont.DrawText(displayPixels, W, H, "EN ESPERA", 12, 82, 2, fg);
                PixelFont.DrawText(displayPixels, W, H, "INSERTE VIAL DE MUESTRA", 12, 46, 1, dim);
                PixelFont.DrawText(displayPixels, W, H, MatchMaps.InForest ? "TELEFERICO BLOQUEADO" : "ASCENSOR BLOQUEADO", 12, 26, 1, fg);
            }
            else if (cur == ScannerState.Analyzing)
            {
                PixelFont.DrawText(displayPixels, W, H, "ANALIZANDO MUESTRA 07", 12, H - 10, 1, fg);
                int bx = 14, by = 46, bw = W - 28, bh = 26;
                FillRect(displayPixels, W, H, bx, by, bw, 2, fg);
                FillRect(displayPixels, W, H, bx, by + bh - 2, bw, 2, fg);
                FillRect(displayPixels, W, H, bx, by, 2, bh, fg);
                FillRect(displayPixels, W, H, bx + bw - 2, by, 2, bh, fg);
                int fillW = Mathf.RoundToInt((bw - 8) * Mathf.Clamp01(progress));
                if (fillW > 0) FillRect(displayPixels, W, H, bx + 4, by + 4, fillW, bh - 8, fg);
                PixelFont.DrawText(displayPixels, W, H, $"{pct}%", 14, 30, 2, fg);
                PixelFont.DrawText(displayPixels, W, H, "ESCANEO EN CURSO", 96, 26, 1, dim);
            }
            else
            {
                PixelFont.DrawText(displayPixels, W, H, "MUESTRA 07 · ANÁLISIS COMPLETO", 10, H - 10, 1, fg);
                PixelFont.DrawText(displayPixels, W, H, "Tejido: humano.", 12, 86, 1, fg);
                PixelFont.DrawText(displayPixels, W, H, "Estado: vivo.", 12, 68, 1, fg);
                PixelFont.DrawText(displayPixels, W, H, $"Coincidencias en el edificio: {Mathf.Max(2, matches)}", 12, 50, 1, fg);
                PixelFont.DrawText(displayPixels, W, H, "Salida autorizada.", 12, 24, 1, fg);
            }

            displayTex.SetPixels32(displayPixels);
            displayTex.Apply(updateMipmaps: false);
        }

        private static void FillRect(Color32[] px, int w, int h, int x, int y, int rw, int rh, Color32 c)
        {
            int x0 = Mathf.Clamp(x, 0, w), x1 = Mathf.Clamp(x + rw, 0, w);
            int y0 = Mathf.Clamp(y, 0, h), y1 = Mathf.Clamp(y + rh, 0, h);
            for (int py = y0; py < y1; py++)
            {
                int row = py * w;
                for (int pxX = x0; pxX < x1; pxX++) px[row + pxX] = c;
            }
        }

        public override string GetPrompt()
        {
            if (State == ScannerState.Completed) return OpenScreen == this ? "Cerrar pantalla" : "Leer resultado";
            if (State == ScannerState.Analyzing) return $"Analizando muestra... ({Mathf.RoundToInt(AnalysisProgress * 100f)}%)";
            if (LocalPlayerCarriesVial()) return "Analizar la muestra";
            return lockPrompt != null ? lockPrompt.GetLockedPrompt() : "Escáner de muestras";
        }

        private static bool LocalPlayerCarriesVial()
        {
            var network = NetworkManager.Singleton;
            var local = network != null && network.LocalClient != null ? network.LocalClient.PlayerObject : null;
            return local != null && local.TryGetComponent(out IMissionItemCarrier bag) && (bag.CarriedRoles & MissionItemRole.Vial) != 0;
        }

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (justUnlockedThisInteract) return InteractionResult.Ok;
            if (State == ScannerState.Analyzing) return InteractionResult.Busy;
            return InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            if (justUnlockedThisInteract)
            {
                justUnlockedThisInteract = false;
                startedByClientId = clientId;
                startedByDisplayName = ResolvePlayerName(clientId);
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, clientId, Config.ScanStartNoiseScale);
                return;
            }

            if (State == ScannerState.Completed)
                ToggleResultRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void ToggleResultRpc(RpcParams rpcParams)
        {
            OpenScreen = OpenScreen == this ? null : this;
            PlaySound(ProceduralSounds.Click, 0.55f);
        }

        private string ResolvePlayerName(ulong clientId)
        {
            if (NetworkManager != null && NetworkManager.ConnectedClients.TryGetValue(clientId, out var client)
                && client.PlayerObject != null && client.PlayerObject.TryGetComponent(out IPlayerDisplayName named)
                && !string.IsNullOrEmpty(named.DisplayName))
                return named.DisplayName;
            return $"Jugador {clientId + 1}";
        }

        private int CountPlayersInMatch()
        {
            if (NetworkManager == null) return 1;
            int count = 0;
            foreach (var c in NetworkManager.ConnectedClientsList)
                if (c.PlayerObject != null) count++;
            return Mathf.Max(1, count);
        }

        private void ServerFinishAnalysis()
        {
            if (!IsServer || State != ScannerState.Analyzing) return;
            buildingMatches.Value = ScannerAnalysisModel.ComputeBuildingMatches(CountPlayersInMatch());
            state.Value = (byte)ScannerState.Completed;
            StimulusService.TryEmit(StimulusType.Machinery, transform.position, startedByClientId, Config.ScanCompleteNoiseScale);
            if (!string.IsNullOrEmpty(startedByDisplayName))
                IncidentSignals.NotifyServerSampleAnalyzed(startedByDisplayName);
        }

        public void ServerSetLocked(bool locked)
        {
            if (!IsServer) return;
            if (locked)
            {
                justUnlockedThisInteract = false;
                startedByClientId = Stimulus.NoSource;
                startedByDisplayName = string.Empty;
                analysisStartedAt.Value = 0d;
                analysisEndsAt.Value = 0d;
                buildingMatches.Value = 0;
                state.Value = (byte)ScannerState.Waiting;
                return;
            }

            if (State == ScannerState.Waiting)
            {
                double now = NetworkManager != null ? NetworkManager.ServerTime.Time : Time.timeAsDouble;
                analysisStartedAt.Value = now;
                analysisEndsAt.Value = now + AnalysisDuration;
                state.Value = (byte)ScannerState.Analyzing;
                justUnlockedThisInteract = true;
            }
        }

        /// <summary>Solo host (pruebas que no evalúan el escáner): marca la muestra como ya analizada al instante.</summary>
        public void ServerForceScanned()
        {
            if (!IsServer) return;
            justUnlockedThisInteract = false;
            analysisStartedAt.Value = 0d;
            analysisEndsAt.Value = 0d;
            buildingMatches.Value = ScannerAnalysisModel.ComputeBuildingMatches(CountPlayersInMatch());
            state.Value = (byte)ScannerState.Completed;
        }

        /// <summary>Solo host (pruebas): sobrescribe temporalmente la duración del análisis.</summary>
        public void ServerSetAnalysisDurationForTests(float? seconds)
        {
            if (IsServer) testDurationOverride = seconds;
        }
    }
}
