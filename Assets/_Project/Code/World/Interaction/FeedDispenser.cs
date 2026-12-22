using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Lógica pura de tiempos del dispensador de pienso (testeable en EditMode sin escena).</summary>
    public readonly struct FeedDispenserLogic
    {
        public static bool CanTrigger(float now, float activeUntil, float readyAt) =>
            now >= activeUntil && now >= readyAt;

        public static float ActiveRemaining(float now, float activeUntil) =>
            Mathf.Max(0f, activeUntil - now);

        public static float CooldownRemaining(float now, float activeUntil, float readyAt) =>
            now < activeUntil ? 0f : Mathf.Max(0f, readyAt - now);
    }

    /// <summary>
    /// Cebo fijo en los corrales del Bioterio (Parte 3): al accionarlo hace ruido unos segundos
    /// para atraer criaturas usando StimulusService y respeta un tiempo de espera entre usos.
    /// Host autoritativo; el estado se replica para que host y clientes vean lo mismo.
    /// </summary>
    public sealed class FeedDispenser : NetworkInteractable
    {
        public enum Phase : byte { Ready = 0, Dispensing = 1, Cooldown = 2 }

        [SerializeField] private FeedDispenserSettings settings;

        private readonly NetworkVariable<byte> phase = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> cooldownSecondsLeft = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private float activeUntil = float.NegativeInfinity;
        private float readyAt = float.NegativeInfinity;
        private float nextPulse = float.NegativeInfinity;
        private float nextLocalRattle;
        private int rattleStep;
        private ulong lastActor;

        public Phase CurrentPhase => (Phase)phase.Value;
        public bool IsDispensing => CurrentPhase == Phase.Dispensing;
        public int CooldownSecondsLeft => cooldownSecondsLeft.Value;
        public FeedDispenserSettings Settings => settings;

        private float NoiseDuration => settings != null ? settings.NoiseDurationSeconds : 5.5f;
        private float PulseInterval => settings != null ? settings.PulseIntervalSeconds : 1.4f;
        private float CooldownDuration => settings != null ? settings.CooldownSeconds : 25f;
        private StimulusType NoiseStimulus => settings != null ? settings.Stimulus : StimulusType.Machinery;
        private float Volume => settings != null ? settings.SoundVolume : 0.85f;

        public override bool IsAvailable => CurrentPhase == Phase.Ready;

        public override void OnNetworkSpawn()
        {
            phase.OnValueChanged += OnPhaseChanged;
        }

        public override void OnNetworkDespawn()
        {
            phase.OnValueChanged -= OnPhaseChanged;
        }

        private void OnPhaseChanged(byte previous, byte current)
        {
            if ((Phase)current == Phase.Dispensing)
            {
                nextLocalRattle = Time.time;
                rattleStep = 0;
                PlaySound(ProceduralSounds.Hatch, Volume);
            }
        }

        public override string GetPrompt() => CurrentPhase switch
        {
            Phase.Dispensing => "Dispensador de pienso en marcha...",
            Phase.Cooldown => $"Dispensador recargando ({Mathf.Max(1, cooldownSecondsLeft.Value)} s)",
            _ => "Activar dispensador de pienso (hace ruido)",
        };

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            FeedDispenserLogic.CanTrigger(Time.time, activeUntil, readyAt)
                ? InteractionResult.Ok
                : InteractionResult.Busy;

        protected override void ServerInteract(ulong clientId)
        {
            float now = Time.time;
            lastActor = clientId;
            activeUntil = now + NoiseDuration;
            readyAt = activeUntil + CooldownDuration;
            nextPulse = now + PulseInterval;
            phase.Value = (byte)Phase.Dispensing;
            cooldownSecondsLeft.Value = 0;
            StimulusService.TryEmit(NoiseStimulus, transform.position, clientId);
        }

        private void Update()
        {
            if (!IsSpawned) return;

            // Ruido mecánico continuo audible en host y clientes mientras el dispensador suelta pienso.
            if (CurrentPhase == Phase.Dispensing && Time.time >= nextLocalRattle)
            {
                nextLocalRattle = Time.time + 0.26f;
                rattleStep++;
                var clip = (rattleStep % 3) switch
                {
                    0 => ProceduralSounds.Hatch,
                    1 => ProceduralSounds.Thunk,
                    _ => ProceduralSounds.LampCut,
                };
                PlaySound(clip, Volume * (rattleStep % 2 == 0 ? 0.95f : 0.78f));
            }

            if (!IsServer) return;
            float now = Time.time;
            if (now < activeUntil)
            {
                if (now >= nextPulse)
                {
                    nextPulse = now + PulseInterval;
                    StimulusService.TryEmit(NoiseStimulus, transform.position, lastActor);
                }
                return;
            }

            float left = FeedDispenserLogic.CooldownRemaining(now, activeUntil, readyAt);
            if (left > 0f)
            {
                if (phase.Value != (byte)Phase.Cooldown) phase.Value = (byte)Phase.Cooldown;
                int rounded = Mathf.CeilToInt(left);
                if (cooldownSecondsLeft.Value != rounded) cooldownSecondsLeft.Value = rounded;
            }
            else if (phase.Value != (byte)Phase.Ready)
            {
                phase.Value = (byte)Phase.Ready;
                cooldownSecondsLeft.Value = 0;
            }
        }
    }
}
