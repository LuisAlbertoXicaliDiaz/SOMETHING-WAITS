using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sensor de movimiento viejo: aparato visible con luz de aviso que dispara una alarma corta
    /// si un jugador cruza su zona andando de pie o corriendo (agachado, no). Solo el host evalúa
    /// postura y velocidad y emite el estímulo; las criaturas nunca lo activan.
    /// Se desactiva para el resto de la partida con el destornillador mediante <see cref="ILockable"/> y <c>KeyLock</c>.
    /// </summary>
    public sealed class NetworkMotionSensor : NetworkInteractable, ILockable
    {
        private const float DefaultMinTriggerSpeed = 0.5f;
        private const float DefaultMaxPlausibleSpeed = 18f;
        private const float DefaultAlarmDuration = 2.2f;
        private const float DefaultCooldown = 12f;
        private const float DefaultAlarmNoiseScale = 1.1f;
        private const float SpeedSmoothing = 10f;

        [SerializeField] private MotionSensorSettings settings;
        [Header("Zona de detección (espacio local)")]
        [SerializeField] private Vector3 zoneOffset = new Vector3(0f, 1.0f, 2.0f);
        [SerializeField] private Vector3 zoneHalfExtents = new Vector3(1.4f, 1.2f, 1.8f);
        [Header("Cerradura de herramienta")]
        [Tooltip("Arranca bloqueado para exigir el Desarmador (KeyLock con consumeKey = false).")]
        [SerializeField] private bool startLocked = true;
        [Header("Señalización visible")]
        [SerializeField] private Light indicatorLight;
        [SerializeField] private Renderer indicatorLens;

        private readonly NetworkVariable<bool> isLocked = new(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> isDisabled = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> alarmUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> cooldownUntil = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly Dictionary<ulong, Vector3> lastPositions = new();
        private readonly Dictionary<ulong, float> smoothedSpeeds = new();
        private readonly List<ulong> staleClients = new();
        private ILockPromptProvider lockPrompt;
        private MaterialPropertyBlock lensBlock;
        private MotionSensorState lastVisualState = (MotionSensorState)255;

        private static AudioClip alarmClip;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => alarmClip = null;

        public MotionSensorSettings Settings => settings;
        public Vector3 ZoneOffset => zoneOffset;
        public Vector3 ZoneHalfExtents => zoneHalfExtents;
        public override bool IsLocked => isLocked.Value;
        public override bool IsAvailable => !isDisabled.Value;
        public bool IsDisabled => isDisabled.Value;
        public int TriggerCount { get; private set; }

        private double Now => IsSpawned && NetworkManager != null ? NetworkManager.ServerTime.Time : Time.timeAsDouble;
        public MotionSensorState State => MotionSensorModel.EvaluateState(isDisabled.Value, Now, alarmUntil.Value, cooldownUntil.Value);

        public float MinTriggerSpeed => settings != null ? settings.MinTriggerSpeed : DefaultMinTriggerSpeed;
        public float MaxPlausibleSpeed => settings != null ? settings.MaxPlausibleSpeed : DefaultMaxPlausibleSpeed;
        public float AlarmDuration => settings != null ? settings.AlarmDurationSeconds : DefaultAlarmDuration;
        public float SensorCooldown => settings != null ? settings.CooldownSeconds : DefaultCooldown;
        public StimulusType AlarmStimulus => settings != null ? settings.AlarmStimulus : StimulusType.Machinery;
        public float AlarmNoiseScale => settings != null ? settings.AlarmNoiseScale : DefaultAlarmNoiseScale;

        protected override void Awake()
        {
            base.Awake();
            lockPrompt = GetComponent<ILockPromptProvider>();
            lensBlock = new MaterialPropertyBlock();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                isLocked.Value = startLocked;
                isDisabled.Value = false;
                alarmUntil.Value = 0d;
                cooldownUntil.Value = 0d;
                lastPositions.Clear();
                smoothedSpeeds.Clear();
            }
            isDisabled.OnValueChanged += OnDisabledChanged;
            ApplyIndicator(force: true);
        }

        public override void OnNetworkDespawn()
        {
            isDisabled.OnValueChanged -= OnDisabledChanged;
            lastPositions.Clear();
            smoothedSpeeds.Clear();
            base.OnNetworkDespawn();
        }

        public void ServerSetLocked(bool locked)
        {
            if (IsServer) isLocked.Value = locked;
        }

        public override string GetPrompt()
        {
            if (isDisabled.Value) return "Sensor desactivado";
            if (isLocked.Value) return lockPrompt != null ? lockPrompt.GetLockedPrompt() : "Requiere: Desarmador";
            return "Desactivar sensor";
        }

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            return isDisabled.Value ? InteractionResult.NotAllowed : InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            if (isDisabled.Value) return;
            isDisabled.Value = true;
            alarmUntil.Value = 0d;
            cooldownUntil.Value = 0d;
            StimulusService.TryEmit(StimulusType.Switch, transform.position, clientId);
        }

        private void OnDisabledChanged(bool previous, bool current)
        {
            if (current) PlaySound(ProceduralSounds.Click, 0.8f);
            ApplyIndicator(force: true);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && !isDisabled.Value) ServerEvaluatePlayers(Time.deltaTime);
            ApplyIndicator(force: false);
        }

        private void ServerEvaluatePlayers(float dt)
        {
            if (dt <= 0f || NetworkManager == null) return;
            var clients = NetworkManager.ConnectedClients;

            // Limpia clientes desconectados del caché de velocidades.
            if (lastPositions.Count > clients.Count)
            {
                staleClients.Clear();
                foreach (ulong id in lastPositions.Keys)
                    if (!clients.ContainsKey(id)) staleClients.Add(id);
                for (int i = 0; i < staleClients.Count; i++)
                {
                    lastPositions.Remove(staleClients[i]);
                    smoothedSpeeds.Remove(staleClients[i]);
                }
            }

            double now = Now;
            foreach (var kv in clients)
            {
                ulong clientId = kv.Key;
                var playerObj = kv.Value.PlayerObject;
                if (playerObj == null) continue;

                Vector3 worldPos = playerObj.transform.position;
                float speed = 0f;
                if (lastPositions.TryGetValue(clientId, out Vector3 prev))
                {
                    float instant = MotionSensorModel.ComputeHorizontalSpeed(prev, worldPos, dt, MaxPlausibleSpeed);
                    float prevSmoothed = smoothedSpeeds.TryGetValue(clientId, out float s) ? s : 0f;
                    speed = Mathf.Lerp(prevSmoothed, instant, 1f - Mathf.Exp(-SpeedSmoothing * dt));
                }
                lastPositions[clientId] = worldPos;
                smoothedSpeeds[clientId] = speed;

                Vector3 samplePoint = worldPos + Vector3.up * 0.9f;
                Vector3 localPoint = transform.InverseTransformPoint(samplePoint);
                bool inside = MotionSensorModel.IsInsideLocalBox(localPoint, zoneOffset, zoneHalfExtents);
                if (!inside) continue;

                bool sneaking = playerObj.TryGetComponent(out IStealthMovement stealth) && stealth.IsSneaking;
                bool downedOrDead = playerObj.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDead);
                bool hidden = HidingSpot.Of(clientId) != null;

                var sample = new MotionSensorSample(inside, speed, sneaking, downedOrDead, hidden);
                double alarm = alarmUntil.Value;
                double cd = cooldownUntil.Value;
                if (MotionSensorModel.TryTrigger(in sample, isDisabled.Value, now, MinTriggerSpeed, AlarmDuration, SensorCooldown, ref alarm, ref cd))
                {
                    alarmUntil.Value = alarm;
                    cooldownUntil.Value = cd;
                    TriggerCount++;
                    StimulusService.TryEmit(AlarmStimulus, transform.position, clientId, AlarmNoiseScale);
                    PlayAlarmRpc();
                    return;
                }
            }
        }

        [Rpc(SendTo.Everyone)]
        private void PlayAlarmRpc()
        {
            PlaySound(AlarmClip, 0.85f);
            SoundSubtitles.ReportSpatial("Alarma de sensor", transform.position, audioSource != null ? audioSource.maxDistance : 30f);
        }

        private void ApplyIndicator(bool force)
        {
            var state = State;
            bool animated = state is MotionSensorState.Alarm or MotionSensorState.Cooldown;
            if (!force && !animated && state == lastVisualState) return;
            lastVisualState = state;

            Color armedColor = settings != null ? settings.ArmedLightColor : new Color(1f, 0.55f, 0.14f, 1f);
            Color alarmColor = settings != null ? settings.AlarmLightColor : new Color(1f, 0.12f, 0.10f, 1f);
            Color cdColor = settings != null ? settings.CooldownLightColor : new Color(0.55f, 0.35f, 0.12f, 1f);
            float armedInt = settings != null ? settings.ArmedLightIntensity : 1.4f;
            float alarmInt = settings != null ? settings.AlarmLightIntensity : 3.2f;
            float cdInt = settings != null ? settings.CooldownLightIntensity : 0.45f;

            Color color;
            float intensity;
            switch (state)
            {
                case MotionSensorState.Alarm:
                    float flash = AccessibilityPreferences.ReduceFlicker
                        ? 0.75f + 0.25f * Mathf.Sin(Time.time * 2.4f)
                        : Mathf.Sin(Time.time * 28f) > 0f ? 1f : 0.15f;
                    color = alarmColor;
                    intensity = alarmInt * flash;
                    break;
                case MotionSensorState.Cooldown:
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 2.5f);
                    color = cdColor;
                    intensity = cdInt * pulse;
                    break;
                case MotionSensorState.Armed:
                    color = armedColor;
                    intensity = armedInt;
                    break;
                default:
                    color = Color.black;
                    intensity = 0f;
                    break;
            }

            if (indicatorLight != null)
            {
                indicatorLight.enabled = intensity > 0.01f;
                indicatorLight.color = color;
                indicatorLight.intensity = intensity;
            }
            if (indicatorLens != null)
            {
                indicatorLens.GetPropertyBlock(lensBlock);
                lensBlock.SetColor(BaseColorId, state == MotionSensorState.Disabled ? new Color(0.12f, 0.12f, 0.12f, 1f) : color);
                lensBlock.SetColor(EmissionColorId, color * (intensity * 1.4f));
                indicatorLens.SetPropertyBlock(lensBlock);
            }
        }

        private static AudioClip AlarmClip => ProceduralSounds.Ensure(ref alarmClip, () =>
            ProceduralSounds.Soft("motion_sensor_alarm", 1.15f, 0.78f, 4800f, (t, i) =>
            {
                // Cuatro pitidos cortos e industriales de sensor viejo.
                float cycle = Mathf.Repeat(t, 0.28f);
                if (cycle > 0.17f) return 0f;
                float env = Mathf.Sin(Mathf.PI * (cycle / 0.17f));
                float freq = t < 0.56f ? 1480f : 1620f;
                return (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.72f
                      + Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.28f) * env;
            }, 0.004f));

        /// <summary>Solo pruebas/editor: configura zona y ajustes por código.</summary>
        public void ConfigureForTest(MotionSensorSettings customSettings, Vector3 offset, Vector3 halfExtents, bool locked = true)
        {
            settings = customSettings;
            zoneOffset = offset;
            zoneHalfExtents = halfExtents;
            startLocked = locked;
        }
    }
}
