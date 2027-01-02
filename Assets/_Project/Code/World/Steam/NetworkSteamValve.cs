using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Válvula de vapor interactuable en red. El cliente solicita abrirla; el host valida, activa la nube
    /// por tiempo replicado (visible igual en host, clientes y reconexiones) y emite ruido real de maquinaria.
    /// Corta la vista de las criaturas (en ambos sentidos, salvo muy cerca) y estorba al jugador sin cegarlo.
    /// Además (usuario, 2027-01-01) quema: la criatura que toca la nube cae al suelo unos segundos, y borra el rastro de quien pasa por ella.
    /// </summary>
    public sealed class NetworkSteamValve : NetworkInteractable, ISteamCloudSource
    {
        private const float DefaultCloudDuration = 7f;
        private const float DefaultCooldown = 22f;
        private const float DefaultCloudRadius = 2.6f;
        private const float DefaultClearSightDistance = 1.6f;
        private const float DefaultOpenNoiseScale = 0.85f;
        private const float DefaultHissPulseInterval = 2.5f;
        private const float DefaultHissPulseNoiseScale = 0.55f;
        private const float DefaultPlayerVeilMaxAlpha = 0.48f;

        [SerializeField] private SteamValveSettings settings;
        [Tooltip("Centro de la nube de vapor. Si se deja vacío, se usa la posición del objeto + 1,2 m en Y.")]
        [SerializeField] private Transform cloudOrigin;
        [Tooltip("Volante opcional de la válvula que gira al abrirla.")]
        [SerializeField] private Transform wheel;
        [Tooltip("Sistema de partículas de vapor (si está vacío, se crea uno básico en ejecución).")]
        [SerializeField] private ParticleSystem steamParticles;
        [Tooltip("Material URP para las partículas de vapor creadas por código (si falta, no se crean partículas).")]
        [SerializeField] private Material steamParticleMaterial;

        private readonly NetworkVariable<double> activeUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> cooldownUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private bool visualBlowing;
        private float nextSoundAt;
        private double nextHissPulseAt;
        private ulong lastActivator = Stimulus.NoSource;
        private float wheelSpin;
        private readonly System.Collections.Generic.HashSet<Transform> scalded = new(); // las que ya ha quemado esta apertura

        private static Texture2D veilTexture;
        private static int veilDrawnFrame = -1;
        private static float smoothedVeil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            veilTexture = null;
            veilDrawnFrame = -1;
            smoothedVeil = 0f;
        }

        public SteamValveSettings Settings => settings;
        public float CloudDuration => settings != null ? settings.CloudDurationSeconds : DefaultCloudDuration;
        public float ValveCooldown => settings != null ? settings.CooldownSeconds : DefaultCooldown;
        public float CloudRadius => settings != null ? settings.CloudRadius : DefaultCloudRadius;
        public float ClearSightDistance => settings != null ? settings.ClearSightDistance : DefaultClearSightDistance;
        public float OpenNoiseScale => settings != null ? settings.OpenNoiseScale : DefaultOpenNoiseScale;
        public float HissPulseInterval => settings != null ? settings.HissPulseInterval : DefaultHissPulseInterval;
        public float HissPulseNoiseScale => settings != null ? settings.HissPulseNoiseScale : DefaultHissPulseNoiseScale;
        public float ScaldSeconds => settings != null ? settings.ScaldSeconds : 5f;
        public float ScaldShare => settings != null ? settings.ScaldShare : 0.9f;
        public float PlayerVeilMaxAlpha => settings != null ? settings.PlayerVeilMaxAlpha : DefaultPlayerVeilMaxAlpha;

        public Vector3 CloudCenter => cloudOrigin != null ? cloudOrigin.position : transform.position + Vector3.up * 1.2f;
        private double Now => IsSpawned && NetworkManager != null ? NetworkManager.ServerTime.Time : Time.timeAsDouble;

        public SteamValveState State => SteamValveClock.Evaluate(Now, activeUntil.Value, cooldownUntil.Value);
        public bool IsCloudActive => SteamValveClock.IsCloudActive(Now, activeUntil.Value);
        public float RemainingCloudSeconds => SteamValveClock.RemainingCloud(Now, activeUntil.Value);
        public float RemainingCooldownSeconds => SteamValveClock.RemainingCooldown(Now, cooldownUntil.Value);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            SteamCloudRegistry.Register(this);
            EnsureParticles();
            SyncVisuals(force: true);
        }

        public override void OnNetworkDespawn()
        {
            SteamCloudRegistry.Unregister(this);
            if (steamParticles != null && steamParticles.isPlaying)
                steamParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            visualBlowing = false;
            base.OnNetworkDespawn();
        }

        private void OnDisable() => SteamCloudRegistry.Unregister(this);

        public bool TryGetActiveCloud(out SteamCloudVolume volume)
        {
            if (IsSpawned && IsCloudActive)
            {
                volume = new SteamCloudVolume(CloudCenter, CloudRadius, ClearSightDistance, PlayerVeilMaxAlpha);
                return true;
            }
            volume = default;
            return false;
        }

        public override string GetPrompt() => State switch
        {
            SteamValveState.Active => "Vapor activo",
            SteamValveState.Cooldown => $"Válvula enfriando ({Mathf.CeilToInt(RemainingCooldownSeconds)} s)",
            _ => "Abrir válvula: el vapor quema y borra tu rastro",
        };

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            return SteamValveClock.CanActivate(Now, activeUntil.Value, cooldownUntil.Value)
                ? InteractionResult.Ok
                : InteractionResult.Busy;
        }

        protected override void ServerInteract(ulong clientId)
        {
            double now = Now;
            double active = activeUntil.Value;
            double cd = cooldownUntil.Value;
            if (!SteamValveClock.TryActivate(now, CloudDuration, ValveCooldown, ref active, ref cd)) return;

            activeUntil.Value = active;
            cooldownUntil.Value = cd;
            lastActivator = clientId;
            scalded.Clear();
            var field = TrailService.Instance != null ? TrailService.Instance.Field : null;
            field?.Erase(CloudCenter, CloudRadius);
            nextHissPulseAt = HissPulseInterval > 0f ? now + HissPulseInterval : double.PositiveInfinity;

            StimulusService.TryEmit(StimulusType.Machinery, CloudCenter, clientId, OpenNoiseScale);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            SyncVisuals(force: false);

            if (IsServer && IsCloudActive && HissPulseInterval > 0f)
            {
                double now = Now;
                if (now >= nextHissPulseAt)
                {
                    nextHissPulseAt = now + HissPulseInterval;
                    StimulusService.TryEmit(StimulusType.Machinery, CloudCenter, lastActivator, HissPulseNoiseScale);
                }
            }

            if (IsServer && IsCloudActive) Scald();

            if (wheel != null && wheelSpin > 0f)
            {
                float step = Mathf.Min(wheelSpin, 320f * Time.deltaTime);
                wheel.Rotate(0f, 0f, step, Space.Self);
                wheelSpin -= step;
            }
        }

        /// <summary>Solo host: tumba a cada criatura que entra en la nube, una vez por apertura. Dentro de un conducto o de la pared no le llega.</summary>
        private void Scald()
        {
            if (ScaldSeconds <= 0f) return;
            var cloud = new SteamCloudVolume(CloudCenter, CloudRadius, ClearSightDistance);
            foreach (var body in CreaturePresenceRegistry.All)
            {
                if (body == null || scalded.Contains(body) || !SteamCloudGeometry.Inside(body.position, cloud, ScaldShare)) continue;
                var target = body.GetComponentInParent<IDartTarget>();
                if (target == null || !target.ServerStun(ScaldSeconds)) continue;
                scalded.Add(body);
                ScaldedRpc(body.position);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ScaldedRpc(Vector3 at)
        {
            PlaySound(ProceduralSounds.Steam, 0.9f);
            SoundSubtitles.ReportSpatial("El vapor quema a la criatura", at, audioSource != null ? audioSource.maxDistance : 24f);
        }

        private void SyncVisuals(bool force)
        {
            bool blowing = IsCloudActive;
            if (blowing != visualBlowing || force)
            {
                visualBlowing = blowing;
                if (blowing)
                {
                    wheelSpin = 360f;
                    if (steamParticles != null && !steamParticles.isPlaying) steamParticles.Play();
                    PlaySteamSound();
                }
                else
                {
                    if (steamParticles != null && steamParticles.isPlaying)
                        steamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
            else if (blowing && Time.time >= nextSoundAt)
            {
                PlaySteamSound();
            }
        }

        private void PlaySteamSound()
        {
            nextSoundAt = Time.time + 2.2f;
            PlaySound(ProceduralSounds.Steam, 0.55f * (1f - ThreatSense.Silence));
            SoundSubtitles.ReportSpatial("Escape de vapor", CloudCenter, audioSource != null ? audioSource.maxDistance : 24f);
        }

        private void EnsureParticles()
        {
            if (steamParticles != null) return;
            if (steamParticleMaterial == null)
            {
                Debug.LogWarning($"[{name}] Falta steamParticleMaterial en NetworkSteamValve; no se crean partículas por código para evitar material rosa en URP.", this);
                return;
            }
            var go = new GameObject("SteamCloudParticles");
            go.transform.SetParent(cloudOrigin != null ? cloudOrigin : transform, false);
            if (cloudOrigin == null) go.transform.localPosition = Vector3.up * 1.2f;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startColor = new Color(0.86f, 0.90f, 0.92f, 0.42f);
            main.maxParticles = 180;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 75f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(0.35f, CloudRadius * 0.45f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 2.2f));

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.75f, 0.18f),
                    new GradientAlphaKey(0.45f, 0.65f),
                    new GradientAlphaKey(0f, 1f),
                });
            color.color = grad;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = steamParticleMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            steamParticles = ps;
        }

        /// <summary>
        /// Dibuja el velo local de vapor cuando el jugador entra en una nube activa.
        /// Invocado desde ConnectionMenu.OnGUI en Repaint para evitar múltiples OnGUI activos en escena.
        /// </summary>
        public static void DrawSteamVeil()
        {
            if (Event.current.type != EventType.Repaint || veilDrawnFrame == Time.frameCount) return;
            veilDrawnFrame = Time.frameCount;

            if (SteamCloudRegistry.All.Count == 0 && smoothedVeil <= 0.005f) return;

            var cam = ActiveCameraCache.Get();
            float target = cam != null ? SteamCloudRegistry.PlayerObscurationAt(cam.transform.position) : 0f;
            smoothedVeil = Mathf.MoveTowards(smoothedVeil, target, Time.unscaledDeltaTime * (target > smoothedVeil ? 2.4f : 1.4f));
            if (smoothedVeil <= 0.005f) return;

            EnsureVeilTexture();
            var prev = GUI.color;
            GUI.color = new Color(0.84f, 0.88f, 0.90f, smoothedVeil);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), veilTexture);
            GUI.color = prev;
        }

        private static void EnsureVeilTexture()
        {
            if (veilTexture != null) return;
            const int size = 64;
            veilTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Más denso en los bordes y ligeramente más claro en el centro para no cegar del todo.
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float radial = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                    float a = Mathf.Lerp(0.68f, 1f, radial * radial);
                    veilTexture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            veilTexture.Apply(false);
        }

        /// <summary>Solo pruebas/editor: asigna los ajustes por código.</summary>
        public void ConfigureForTest(SteamValveSettings customSettings, Transform customCloudOrigin = null)
        {
            settings = customSettings;
            if (customCloudOrigin != null) cloudOrigin = customCloudOrigin;
        }
    }
}
