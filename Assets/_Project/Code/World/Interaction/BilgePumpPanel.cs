using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Lógica pura del nivel de agua del sótano y su efecto en el ruido de pasos (testeable en EditMode).</summary>
    public static class BasementWaterLogic
    {
        public const float DryThreshold = 0.02f;

        public static bool IsFlooded(float level01) => level01 > DryThreshold;

        public static float AdvanceDrain(float currentLevel01, float dt, float drainDurationSeconds)
        {
            if (drainDurationSeconds <= 0.001f) return 0f;
            return Mathf.Clamp01(currentLevel01 - Mathf.Max(0f, dt) / drainDurationSeconds);
        }

        public static float WaterSurfaceY(float floorY, float floodedHeight, float level01) =>
            Mathf.Lerp(floorY - 0.04f, floorY + floodedHeight, Mathf.Clamp01(level01));

        public static float StepNoiseFactor(StimulusType step, bool flooded, float walkFactor, float runFactor, float crouchFactor)
        {
            if (!flooded) return 1f;
            return step switch
            {
                StimulusType.Run => runFactor,
                StimulusType.Crouch => crouchFactor,
                StimulusType.Walk => walkFactor,
                _ => 1f,
            };
        }
    }

    /// <summary>
    /// Panel de achique del sótano (Parte 4): vacía el agua en ~40 s haciendo ruido fuerte que atrae criaturas.
    /// Requiere herramienta (<see cref="ILockable"/>) para abrir el cuadro y activarlo; sigue siendo opcional para la misión.
    /// Host autoritativo; el nivel y el bloqueo se replican a todos los clientes.
    /// </summary>
    public sealed class BilgePumpPanel : NetworkInteractable, ILockable
    {
        [SerializeField] private BasementWaterSettings settings;
        [SerializeField] private FloodedWaterZone waterZone;
        [SerializeField] private Transform waterSurface;
        [SerializeField] private float floorY = -4f;
        [SerializeField] private bool startLocked;

        private readonly NetworkVariable<float> waterLevel01 = new(1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> isDraining = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> isLocked = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private AudioSource loopSource;
        private ILockPromptProvider lockPrompt;
        private float nextPulse;
        private ulong lastActor;

        public float WaterLevel01 => waterLevel01.Value;
        public bool IsDraining => isDraining.Value;
        public bool IsDry => !BasementWaterLogic.IsFlooded(waterLevel01.Value);
        public override bool IsLocked => isLocked.Value;
        public BasementWaterSettings Settings => settings;

        private float DrainDuration => settings != null ? settings.DrainDurationSeconds : 40f;
        private float PulseInterval => settings != null ? settings.PumpPulseIntervalSeconds : 2.0f;
        private float FloodedHeight => settings != null ? settings.FloodedHeight : 0.15f;
        private float Volume => settings != null ? settings.PumpSoundVolume : 1f;

        public override bool IsAvailable => !isDraining.Value && !IsDry;

        protected override void Awake()
        {
            base.Awake();
            lockPrompt = GetComponent<ILockPromptProvider>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) isLocked.Value = startLocked;
            waterLevel01.OnValueChanged += OnWaterLevelChanged;
            isDraining.OnValueChanged += OnDrainingChanged;
            ApplyWaterLevel(waterLevel01.Value);
            UpdatePumpLoop(isDraining.Value);
        }

        public void ServerSetLocked(bool locked)
        {
            if (IsServer) isLocked.Value = locked;
        }

        public override void OnNetworkDespawn()
        {
            waterLevel01.OnValueChanged -= OnWaterLevelChanged;
            isDraining.OnValueChanged -= OnDrainingChanged;
            UpdatePumpLoop(false);
        }

        private void OnWaterLevelChanged(float previous, float current) => ApplyWaterLevel(current);

        private void OnDrainingChanged(bool previous, bool current)
        {
            if (current) PlaySound(ProceduralSounds.Hatch, Volume);
            UpdatePumpLoop(current, fromStart: true);
        }

        /// <summary>
        /// La máquina: arranque, marcha sin corte y parada (Tools/audio/make_pump_sounds.py). Se oye desde toda la planta y por la escalera.
        /// Quien entra con la bomba ya en marcha oye directamente la marcha.
        /// </summary>
        private void UpdatePumpLoop(bool running, bool fromStart = false)
        {
            if (running)
            {
                if (loopSource == null)
                {
                    loopSource = gameObject.AddComponent<AudioSource>();
                    loopSource.spatialBlend = 1f;
                    loopSource.dopplerLevel = 0f;
                    loopSource.minDistance = 6f;
                    loopSource.maxDistance = 48f;
                    loopSource.loop = true;
                    loopSource.playOnAwake = false;
                }
                loopSource.clip = SoundFiles.Get("achique_marcha");
                loopSource.volume = Volume;
                if (loopSource.isPlaying) return;
                var start = fromStart ? SoundFiles.Get("achique_arranque") : null;
                if (start != null)
                {
                    loopSource.PlayOneShot(start);
                    loopSource.PlayDelayed(start.length - 0.05f);
                }
                else loopSource.Play();
            }
            else if (loopSource != null && loopSource.isPlaying)
            {
                loopSource.Stop();
                if (IsSpawned) loopSource.PlayOneShot(SoundFiles.Get("achique_parada"));
            }
        }

        private void ApplyWaterLevel(float level)
        {
            if (waterZone != null) waterZone.SetWaterLevel(level);
            if (waterSurface == null) return;
            var p = waterSurface.position;
            p.y = BasementWaterLogic.WaterSurfaceY(floorY, FloodedHeight, level);
            waterSurface.position = p;
            bool show = BasementWaterLogic.IsFlooded(level);
            if (waterSurface.gameObject.activeSelf != show) waterSurface.gameObject.SetActive(show);
        }

        public override string GetPrompt()
        {
            if (IsDry) return "Sótano drenado";
            if (isDraining.Value) return $"Bombas de achique en marcha ({Mathf.RoundToInt(waterLevel01.Value * 100f)} % agua)";
            if (IsLocked) return lockPrompt != null ? $"{lockPrompt.GetLockedPrompt()} (activar bombas de achique)" : "Panel de achique cerrado";
            return "Activar bombas de achique (vacía el sótano y suelta la compuerta · mucho ruido)";
        }

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            IsAvailable ? InteractionResult.Ok : InteractionResult.Busy;

        protected override void ServerInteract(ulong clientId)
        {
            lastActor = clientId;
            isDraining.Value = true;
            nextPulse = Time.time + PulseInterval;
            StimulusService.TryEmit(StimulusType.Machinery, transform.position, clientId, 1.25f);
        }

        /// <summary>Solo host (pruebas): ajusta el nivel directamente.</summary>
        public void ServerSetWaterLevel(float level01)
        {
            if (!IsServer) return;
            waterLevel01.Value = Mathf.Clamp01(level01);
            if (IsDry) isDraining.Value = false;
        }

        private void Update()
        {
            if (!IsSpawned || !isDraining.Value) return;
            if (!IsServer) return;
            float next = BasementWaterLogic.AdvanceDrain(waterLevel01.Value, Time.deltaTime, DrainDuration);
            waterLevel01.Value = next;
            if (Time.time >= nextPulse)
            {
                nextPulse = Time.time + PulseInterval;
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, lastActor, 1.25f);
            }
            if (!BasementWaterLogic.IsFlooded(next))
            {
                waterLevel01.Value = 0f;
                isDraining.Value = false;
            }
        }
    }
}
