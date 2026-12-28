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
    /// Sirena de comida de los corrales del Bioterio (usuario, 2026-12-24; antes solo hacía un ruido corto de metal que casi nadie oía).
    /// Todas las criaturas del mapa que tengan camino acuden y se quedan comiendo un rato: vacía el resto del laboratorio,
    /// pero las trae hasta aquí. Mientras comen solo las molesta quien se acerca mucho o las alumbra.
    /// Host autoritativo; el estado se replica para que todos vean y oigan lo mismo.
    /// </summary>
    public sealed class FeedDispenser : NetworkInteractable
    {
        public enum Phase : byte { Ready = 0, Dispensing = 1, Cooldown = 2, Feeding = 3 }

        [SerializeField] private FeedDispenserSettings settings;
        [Tooltip("Foco del rotativo: gira y luce mientras suena.")]
        [SerializeField] private Light beacon;
        [Tooltip("El pienso que cae a la bandeja. Opcional.")]
        [SerializeField] private KibbleFall kibble;

        private readonly NetworkVariable<byte> phase = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> cooldownSecondsLeft = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> eating = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private float activeUntil = float.NegativeInfinity;
        private float readyAt = float.NegativeInfinity;
        private float nextPulse = float.NegativeInfinity;
        private float beaconIntensity;
        private ulong lastActor;
        private int called;
        private AudioSource chewing;

        public Phase CurrentPhase => (Phase)phase.Value;
        public bool IsDispensing => CurrentPhase == Phase.Dispensing;
        /// <summary>Alguna criatura está comiendo ahora mismo. Igual en todos los equipos.</summary>
        public bool IsAnyoneEating => eating.Value;
        public int CooldownSecondsLeft => cooldownSecondsLeft.Value;
        public FeedDispenserSettings Settings => settings;
        public KibbleFall Kibble => kibble;

        private float NoiseDuration => settings != null ? settings.NoiseDurationSeconds : 6f;
        private float PulseInterval => settings != null ? settings.PulseIntervalSeconds : 1.4f;
        private float CooldownDuration => settings != null ? settings.CooldownSeconds : 60f;
        private StimulusType NoiseStimulus => settings != null ? settings.Stimulus : StimulusType.Machinery;
        private float Volume => settings != null ? settings.SoundVolume : 1f;
        private float EatSeconds => settings != null ? settings.EatSeconds : 16f;
        private float ComeSpeed => settings != null ? settings.ComeSpeed : 3.8f;

        public override bool IsAvailable => CurrentPhase == Phase.Ready;

        protected override void Awake()
        {
            base.Awake();
            if (beacon == null) return;
            beaconIntensity = beacon.intensity;
            beacon.enabled = false;
        }

        public override void OnNetworkSpawn() => phase.OnValueChanged += OnPhaseChanged;

        public override void OnNetworkDespawn() => phase.OnValueChanged -= OnPhaseChanged;

        private void OnPhaseChanged(byte previous, byte current)
        {
            if ((Phase)current != Phase.Dispensing) return;
            PlaySound(SoundFiles.Get("comedero_sirena"), Volume);
            if (kibble != null) kibble.Serve();
        }

        public override string GetPrompt() => CurrentPhase switch
        {
            Phase.Dispensing => "La sirena de comida está sonando...",
            Phase.Feeding => IsAnyoneEating ? "Están comiendo. No te acerques" : "Vienen a comer. Vete de aquí",
            Phase.Cooldown => $"El comedero se está llenando ({Mathf.Max(1, cooldownSecondsLeft.Value)} s)",
            _ => "Tocar la sirena de comida (las criaturas vendrán aquí)",
        };

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            FeedDispenserLogic.CanTrigger(Time.time, activeUntil, readyAt) && !AnyCalled(out _)
                ? InteractionResult.Ok
                : InteractionResult.Busy;

        protected override void ServerInteract(ulong clientId)
        {
            float now = Time.time;
            lastActor = clientId;
            called = 0;
            activeUntil = now + NoiseDuration;
            readyAt = activeUntil + CooldownDuration;
            nextPulse = now + PulseInterval;
            phase.Value = (byte)Phase.Dispensing;
            cooldownSecondsLeft.Value = 0;
            Call();
        }

        /// <summary>
        /// Llama a todas, estén donde estén. Se repite mientras suena, por si alguna iba por un conducto.
        /// El ruido va aparte: es lo único que nota la que vive en las paredes.
        /// </summary>
        private void Call()
        {
            foreach (var body in CreaturePresenceRegistry.All)
            {
                if (body == null || !body.TryGetComponent(out IFeedTarget guest) || guest.IsCalledToEat) continue;
                float side = (called + 1) / 2 * (called % 2 == 0 ? 1.3f : -1.3f); // cada una en su sitio delante del comedero
                if (guest.ServerCallToEat(transform.TransformPoint(new Vector3(side, 0f, -1.35f)), transform.position, ComeSpeed, EatSeconds)) called++;
            }
            StimulusService.TryEmit(NoiseStimulus, transform.position, lastActor);
        }

        private static bool AnyCalled(out bool anyEating)
        {
            bool any = anyEating = false;
            foreach (var body in CreaturePresenceRegistry.All)
            {
                if (body == null || !body.TryGetComponent(out IFeedTarget guest)) continue;
                any |= guest.IsCalledToEat;
                anyEating |= guest.IsEating;
            }
            return any;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            Present();
            if (!IsServer) return;

            float now = Time.time;
            bool coming = AnyCalled(out bool anyEating);
            if (eating.Value != anyEating) eating.Value = anyEating;
            if (now < activeUntil)
            {
                if (now < nextPulse) return;
                nextPulse = now + PulseInterval;
                Call();
                return;
            }

            float left = FeedDispenserLogic.CooldownRemaining(now, activeUntil, readyAt);
            byte next = (byte)(coming ? Phase.Feeding : left > 0f ? Phase.Cooldown : Phase.Ready);
            if (phase.Value != next) phase.Value = next;
            int rounded = Mathf.CeilToInt(left);
            if (cooldownSecondsLeft.Value != rounded) cooldownSecondsLeft.Value = rounded;
        }

        private void Present()
        {
            if (beacon != null)
            {
                bool on = IsDispensing;
                if (beacon.enabled != on) beacon.enabled = on;
                if (on)
                {
                    bool calm = AccessibilityPreferences.ReduceFlicker;
                    if (!calm) beacon.transform.localRotation = Quaternion.Euler(12f, Time.time * 300f % 360f, 0f);
                    beacon.intensity = beaconIntensity * (calm ? 0.6f : 1f);
                }
            }
            if (IsAnyoneEating && kibble != null) kibble.Eat(EatSeconds);
            if (IsAnyoneEating && chewing == null)
            {
                chewing = gameObject.AddComponent<AudioSource>();
                chewing.clip = SoundFiles.Get("comedero_comer");
                chewing.loop = true;
                chewing.playOnAwake = false;
                chewing.spatialBlend = 1f;
                chewing.dopplerLevel = 0f;
                chewing.rolloffMode = AudioRolloffMode.Linear;
                chewing.minDistance = 2f;
                chewing.maxDistance = 24f;
                chewing.volume = 0f;
            }
            if (chewing == null) return;
            chewing.volume = Mathf.MoveTowards(chewing.volume, IsAnyoneEating ? 0.9f : 0f, Time.deltaTime * 1.5f);
            if (chewing.volume > 0f && !chewing.isPlaying) chewing.Play();
            else if (chewing.volume <= 0f && chewing.isPlaying) chewing.Stop();
        }
    }
}
