using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Misión sorpresa «Pedir auxilio» (bosque): encontrar las tres piezas de la radio, orientar la antena y transmitir mientras la línea
    /// se cae y alguien sube el interruptor que ha saltado. Es telegrafía: no suena ninguna voz.
    /// </summary>
    public sealed class DistressMission : SurpriseMission
    {
        [SerializeField] private SurpriseSettings settings;
        [SerializeField] private PieceSpot[] spots = Array.Empty<PieceSpot>();
        [SerializeField] private GameObject[] props = Array.Empty<GameObject>();
        [Header("Piezas puestas en la mesa")]
        [SerializeField] private GameObject crystal;
        [SerializeField] private GameObject tube;
        [SerializeField] private GameObject telegraph;
        [Header("Mesa de radio")]
        [SerializeField] private Renderer filament;
        [SerializeField] private Material filamentOn;
        [SerializeField] private Light tubeLight;
        [SerializeField] private Transform arm;
        [SerializeField] private Transform needle;
        [SerializeField] private Renderer onAir;
        [SerializeField] private Material onAirLit;
        [SerializeField] private AudioSource radioAudio, staticSource, morseSource;
        [Header("Antena")]
        [SerializeField] private Transform antenna;
        [SerializeField] private AudioSource antennaSource;

        private readonly NetworkVariable<ushort> mounted = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> signal = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> aligned = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> transmitting = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> percent = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<sbyte> tripped = new(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> sent = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly DistressModel model = new();
        private readonly List<MissionPieceId> missing = new(), unmounted = new();
        private Material filamentOff, onAirOff;
        private float nextNoise, needleAt;

        private SurpriseSettings Config => SurpriseSettings.Or(settings);

        public override SurpriseKind Kind => SurpriseKind.Distress;
        public override bool IsComplete => sent.Value;
        public override bool BlocksCall => true;
        public PieceSpot[] Spots => spots;
        /// <summary>1 = limpia.</summary>
        public float Signal => signal.Value / 255f;
        public bool IsAligned => aligned.Value;
        public bool IsTransmitting => transmitting.Value;
        public float Share => percent.Value / 100f;
        /// <summary>Interruptor que ha saltado (0 a 2), o −1.</summary>
        public int Tripped => tripped.Value;
        public DistressModel Model => model;
        public bool IsMounted(MissionPieceId piece) => (mounted.Value & SurpriseRules.Bit(piece)) != 0;

        public bool AllMounted
        {
            get
            {
                foreach (var p in Pieces) if (!IsMounted(p)) return false;
                return true;
            }
        }

        /// <summary>La siguiente pieza que se puede poner en la mesa, o ninguna.</summary>
        public MissionPieceId NextToMount
        {
            get
            {
                foreach (var p in Pieces) if (Has(p) && !IsMounted(p)) return p;
                return MissionPieceId.None;
            }
        }

        private int told = -1;
        private string objective;
        public override string Objective
        {
            get
            {
                int now = mounted.Value | (aligned.Value ? 1 << 16 : 0) | (transmitting.Value ? 1 << 17 : 0) | (tripped.Value >= 0 ? 1 << 18 : 0) | percent.Value << 19;
                foreach (var p in Pieces) if (Has(p)) now ^= 1 << ((int)p - (int)MissionPieceId.Crystal); // esos bits no los usa «mounted»
                if (objective != null && now == told) return objective;
                told = now;
                missing.Clear();
                unmounted.Clear();
                foreach (var p in Pieces)
                    if (!Has(p)) missing.Add(p);
                    else if (!IsMounted(p)) unmounted.Add(p);
                return objective = DistressModel.Describe(missing, unmounted, aligned.Value, transmitting.Value, tripped.Value >= 0, Share);
            }
        }

        private void Awake()
        {
            if (filament != null) filamentOff = filament.sharedMaterial;
            if (onAir != null) onAirOff = onAir.sharedMaterial;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            mounted.OnValueChanged += OnMounted;
            transmitting.OnValueChanged += OnTransmitting;
            tripped.OnValueChanged += OnTripped;
            sent.OnValueChanged += OnSent;
            Draw();
        }

        public override void OnNetworkDespawn()
        {
            mounted.OnValueChanged -= OnMounted;
            transmitting.OnValueChanged -= OnTransmitting;
            tripped.OnValueChanged -= OnTripped;
            sent.OnValueChanged -= OnSent;
            base.OnNetworkDespawn();
        }

        protected override void OnActivatedChanged(bool isActive) => Draw();
        protected override void OnWorldStateChanged() => Draw();

        protected override void OnServerActivate(int seed)
        {
            var level = Config.For(MatchSetup.Difficulty);
            model.Deal(seed, level.TransmitSeconds, level.LineDrops);
            mounted.Value = 0;
            percent.Value = 0;
            tripped.Value = -1;
            transmitting.Value = sent.Value = false;
            PublishSignal();
            ServerPlacePieces(spots, new[] { radioAudio != null ? radioAudio.transform.position : transform.position }, Config.MinPieceDistance, seed);
            Draw();
        }

        private void PublishSignal()
        {
            signal.Value = (byte)Mathf.RoundToInt(DistressModel.Signal(model.Heading, model.Target, Config.AntennaTolerance) * 255f);
            aligned.Value = model.IsAligned(Config.AntennaTolerance);
        }

        /// <summary>Solo host: pone en la mesa la siguiente pieza que tenga el equipo.</summary>
        public bool ServerMount(ulong clientId)
        {
            var piece = NextToMount;
            if (!IsServer || !IsActiveMission || IsComplete || piece == MissionPieceId.None) return false;
            mounted.Value |= SurpriseRules.Bit(piece);
            StimulusService.TryEmit(StimulusType.PickupItem, RadioAt, clientId);
            return true;
        }

        private Vector3 RadioAt => radioAudio != null ? radioAudio.transform.position : transform.position;

        /// <summary>Se puede mover la antena: todo montado, con luz y sin estar transmitiendo.</summary>
        public bool CanAim => IsActiveMission && !IsComplete && AllMounted && IsPowered && !transmitting.Value;

        /// <summary>Solo host: gira la antena mientras alguien mantiene un botón.</summary>
        public void ServerAim(int side, float dt)
        {
            if (!IsServer || !CanAim || !model.Turn(Mathf.Sign(side) * Config.AntennaSpeed * dt)) return;
            PublishSignal();
        }

        public bool CanTransmit => CanAim && aligned.Value;

        /// <summary>Solo host: empieza a transmitir. Ya no hace falta que nadie se quede en la radio.</summary>
        public bool ServerTransmit(ulong clientId)
        {
            if (!IsServer || !CanTransmit || !model.Begin(Config.AntennaTolerance)) return false;
            transmitting.Value = true;
            nextNoise = 0f;
            StimulusService.TryEmit(StimulusType.Switch, RadioAt, clientId);
            return true;
        }

        /// <summary>Solo host: sube un interruptor. Solo vale el que ha saltado.</summary>
        public bool ServerReset(int breaker)
        {
            if (!IsServer || !IsActiveMission || !model.Reset(breaker)) return false;
            tripped.Value = -1;
            return true;
        }

        public override void ServerForceComplete()
        {
            if (!IsServer) return;
            ServerFindAll(spots);
            ushort all = 0;
            foreach (var p in Pieces) all |= SurpriseRules.Bit(p);
            mounted.Value = all;
            model.ForceSent();
            PublishSignal();
            percent.Value = 100;
            tripped.Value = -1;
            transmitting.Value = false;
            sent.Value = true;
        }

        private void Update()
        {
            if (!IsSpawned || !IsActiveMission) return;
            if (IsServer && transmitting.Value) ServerTick(Time.deltaTime);
            bool live = IsPowered && IsMounted(MissionPieceId.Tube), tuning = CanAim, sending = transmitting.Value && tripped.Value < 0;

            // +50° nada; −50°, señal limpia. Con ruido, la aguja no se está quieta.
            float clean = live && AllMounted && tripped.Value < 0 && !IsComplete ? Signal : 0f;
            float wobble = clean > 0f ? (Mathf.PerlinNoise(Time.time * 5f, 1f) - 0.5f) * Mathf.Lerp(0.16f, 0.02f, clean) : 0f;
            needleAt = Mathf.Lerp(needleAt, Mathf.Clamp01(clean + wobble), 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (needle != null) needle.localRotation = Quaternion.Euler(0f, 0f, 50f - 100f * needleAt);

            SurpriseSounds.Loop(staticSource, SurpriseSounds.Static, tuning, Mathf.Lerp(0.55f, 0.06f, Signal));
            SurpriseSounds.Loop(morseSource, SurpriseSounds.Morse, sending, 0.5f);
            SurpriseSounds.Loop(antennaSource, SurpriseSounds.Antenna, sending, 0.8f);

            bool key = sending && Mathf.PerlinNoise(Time.time * 6.5f, 9f) > 0.48f;
            if (arm != null) arm.localRotation = Quaternion.Euler(key ? -4f : 0f, 0f, 0f);
            if (onAir != null)
            {
                var skin = sending || tuning && aligned.Value && Mathf.Repeat(Time.time, 1f) < 0.5f ? onAirLit : onAirOff;
                if (onAir.sharedMaterial != skin) onAir.sharedMaterial = skin;
            }
            if (tubeLight != null && tubeLight.enabled) tubeLight.intensity = key ? 1.3f : 0.9f;
        }

        private void ServerTick(float dt)
        {
            if (tripped.Value < 0 && Time.time >= nextNoise)
            {
                nextNoise = Time.time + Config.AntennaNoiseInterval;
                StimulusService.TryEmit(StimulusType.Machinery, antenna != null ? antenna.position : transform.position, Stimulus.NoSource, Config.AntennaNoiseScale);
            }
            var what = model.Tick(dt, ServerOnlyOneStanding());
            byte now = (byte)Mathf.FloorToInt(model.Sent / model.Seconds * 100f);
            if (percent.Value != now) percent.Value = now;
            if (what == DistressEvent.LineDropped)
            {
                tripped.Value = (sbyte)model.Tripped;
                if (DistressBreaker.At(this, model.Tripped) is { } breaker)
                    StimulusService.TryEmit(StimulusType.Machinery, breaker.transform.position, Stimulus.NoSource, Config.BreakerNoiseScale);
            }
            else if (what == DistressEvent.Sent)
            {
                transmitting.Value = false;
                sent.Value = true;
            }
        }

        private void OnMounted(ushort previous, ushort current)
        {
            if ((~previous & current) != 0) SurpriseSounds.Play(radioAudio, SurpriseSounds.Fit);
            Draw();
        }

        private void OnTransmitting(bool previous, bool current)
        {
            if (current) PlayerFeedback.ShowInfo("Transmitiendo: la antena hace ruido", NoticeTopic.Errand);
            Draw();
        }

        private void OnTripped(sbyte previous, sbyte current)
        {
            if (current >= 0) PlayerFeedback.ShowInfo("La línea se ha caído: ha saltado un interruptor", NoticeTopic.Errand);
            else if (previous >= 0 && !sent.Value) PlayerFeedback.ShowInfo("Hay línea: sigue transmitiendo", NoticeTopic.Errand);
            Draw();
        }

        private void OnSent(bool previous, bool current)
        {
            if (!current || previous) return;
            SurpriseSounds.Play(radioAudio, SurpriseSounds.Ready);
            PlayerFeedback.ShowInfo("Señal enviada: ya se puede abrir la barrera", NoticeTopic.Errand);
            Draw();
        }

        private void Draw()
        {
            ShowAll(props, IsActiveMission);
            if (!IsActiveMission)
            {
                foreach (var source in new[] { staticSource, morseSource, antennaSource }) if (source != null) source.Stop();
                return;
            }
            if (crystal != null) crystal.SetActive(IsMounted(MissionPieceId.Crystal));
            if (tube != null) tube.SetActive(IsMounted(MissionPieceId.Tube));
            if (telegraph != null) telegraph.SetActive(IsMounted(MissionPieceId.Telegraph));
            bool live = IsPowered && IsMounted(MissionPieceId.Tube);
            if (filament != null) filament.sharedMaterial = live ? filamentOn : filamentOff;
            if (tubeLight != null) tubeLight.enabled = live;
            if (IsComplete) SurpriseSounds.Loop(staticSource, SurpriseSounds.Static, false);
        }
    }
}
