using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Misión sorpresa «Presión en Criogenia» (laboratorio): encontrar dos volantes y, entre tres salas, dejar la aguja en lo verde.
    /// El host lleva las válvulas y la presión; cada equipo dibuja el manómetro, los índices y las luces a partir de lo replicado.
    /// </summary>
    public sealed class PressureMission : SurpriseMission
    {
        public const int Contencion = 0, Laboratorio = 1, Bombas = 2;
        private static readonly string[] Rooms = { "Contención", "Laboratorio", "Sala de bombas" };

        [SerializeField] private SurpriseSettings settings;
        [SerializeField] private PieceSpot[] spots = Array.Empty<PieceSpot>();
        [Tooltip("Manómetro, avisadores y válvulas: solo están cuando toca esta misión.")]
        [SerializeField] private GameObject[] props = Array.Empty<GameObject>();
        [SerializeField] private Transform needle;
        [Tooltip("Franja verde por dificultad: fácil, normal, difícil y pesadilla.")]
        [SerializeField] private Transform[] greens = Array.Empty<Transform>();
        [SerializeField] private AudioSource gaugeAudio;
        [Header("Válvulas: Contención, Laboratorio y Sala de bombas")]
        [SerializeField] private GameObject[] wheels = Array.Empty<GameObject>();
        [SerializeField] private Transform[] pointers = Array.Empty<Transform>();
        [SerializeField] private AudioSource[] valveAudio = Array.Empty<AudioSource>();
        [Tooltip("Luces de más, quieta y menos: las del avisador y las de la válvula, seis por sala.")]
        [SerializeField] private Renderer[] lamps = Array.Empty<Renderer>();
        [SerializeField] private Material lampOff, lampMore, lampHold, lampLess;
        [Tooltip("Luz junto a cada válvula, del color del aviso.")]
        [SerializeField] private Light[] glow = Array.Empty<Light>();

        private readonly NetworkVariable<ushort> positions = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server); // 3 bits por válvula
        private readonly NetworkVariable<byte> signals = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);    // 2 bits por válvula
        private readonly NetworkVariable<byte> mounted = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> pressure = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> target = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> level = new(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> stable = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly PressureModel model = new();
        private readonly float[] spin = new float[PressureModel.Valves];
        private float shown, askAt;

        private SurpriseSettings Config => SurpriseSettings.Or(settings);
        private SurpriseSettings.Level Level => Config.For((MatchDifficulty)level.Value);

        public override SurpriseKind Kind => SurpriseKind.Pressure;
        public override bool IsComplete => stable.Value;
        public override bool BlocksCall => true;
        public PieceSpot[] Spots => spots;
        public int Pressure => pressure.Value;
        public int Target => target.Value;
        public int PositionOf(int valve) => (positions.Value >> (valve * 3)) & 7;
        public ValveSignal SignalOf(int valve) => (ValveSignal)((signals.Value >> (valve * 2)) & 3);
        public bool HasWheel(int valve) => valve == Contencion || (mounted.Value & (1 << valve)) != 0;
        public int WheelsInHand => PiecesFound - Mounted;
        public static string RoomOf(int valve) => Rooms[Mathf.Clamp(valve, 0, Rooms.Length - 1)];
        /// <summary>Solo host y pruebas.</summary>
        public PressureModel Model => model;
        private int Mounted => ((mounted.Value >> Laboratorio) & 1) + ((mounted.Value >> Bombas) & 1);

        private (int, int, bool) told = (-1, -1, false);
        private string objective;
        public override string Objective
        {
            get
            {
                var now = (Pieces.Length - PiecesFound, WheelsInHand, Mathf.Abs(Pressure - Target) <= Level.PressureTolerance);
                if (objective != null && now == told) return objective;
                told = now;
                return objective = PressureModel.Describe(now.Item1, now.Item2, now.Item3);
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            positions.OnValueChanged += OnTurned;
            signals.OnValueChanged += OnSignal;
            mounted.OnValueChanged += OnMounted;
            stable.OnValueChanged += OnStable;
            shown = pressure.Value;
            Draw();
        }

        public override void OnNetworkDespawn()
        {
            positions.OnValueChanged -= OnTurned;
            signals.OnValueChanged -= OnSignal;
            mounted.OnValueChanged -= OnMounted;
            stable.OnValueChanged -= OnStable;
            base.OnNetworkDespawn();
        }

        protected override void OnActivatedChanged(bool isActive) => Draw();
        protected override void OnWorldStateChanged() => Draw();

        protected override void OnServerActivate(int seed)
        {
            level.Value = (byte)MatchSetup.Difficulty;
            model.Deal(seed);
            target.Value = (byte)model.Target;
            positions.Value = 0;
            signals.Value = mounted.Value = pressure.Value = 0;
            stable.Value = false;
            // A más de 20 m de las dos válvulas que los necesitan.
            ServerPlacePieces(spots, new[] { At(Laboratorio), At(Bombas) }, Config.MinPieceDistance, seed);
            Draw();
        }

        private Vector3 At(int valve) => valve < valveAudio.Length && valveAudio[valve] != null ? valveAudio[valve].transform.position : transform.position;

        /// <summary>Solo host: coloca un volante encontrado. No hace falta que haya luz.</summary>
        public bool ServerMountWheel(int valve, ulong clientId)
        {
            if (!IsServer || !IsActiveMission || IsComplete || HasWheel(valve) || WheelsInHand <= 0) return false;
            mounted.Value |= (byte)(1 << valve);
            StimulusService.TryEmit(StimulusType.DoorSlow, At(valve), clientId, Config.ValveNoiseScale);
            return true;
        }

        /// <summary>Solo host: abre (+1) o cierra (−1).</summary>
        public bool ServerTurn(int valve, int step, ulong clientId)
        {
            if (!IsServer || !IsActiveMission || !IsPowered || !HasWheel(valve) || !model.Turn(valve, step)) return false;
            Publish();
            StimulusService.TryEmit(StimulusType.DoorSlow, At(valve), clientId, Config.ValveNoiseScale);
            return true;
        }

        /// <summary>Solo host: cambia lo que dice la luz de esa válvula.</summary>
        public bool ServerSignal(int valve)
        {
            if (!IsServer || !IsActiveMission || !IsPowered || IsComplete) return false;
            SetSignal(valve, PressureModel.Next(SignalOf(valve)));
            return true;
        }

        private void SetSignal(int valve, ValveSignal to)
        {
            byte now = (byte)((signals.Value & ~(3 << (valve * 2))) | ((int)to << (valve * 2)));
            if (signals.Value != now) signals.Value = now;
        }

        private void Publish()
        {
            int all = 0;
            for (int i = 0; i < PressureModel.Valves; i++) all |= model.PositionOf(i) << (i * 3);
            if (positions.Value != all) positions.Value = (ushort)all;
            if (pressure.Value != model.Pressure) pressure.Value = (byte)model.Pressure;
        }

        public override void ServerForceComplete()
        {
            if (!IsServer) return;
            ServerFindAll(spots);
            mounted.Value = (1 << Laboratorio) | (1 << Bombas);
            model.ForceStable();
            Publish();
            signals.Value = 0;
            stable.Value = true;
        }

        private void Update()
        {
            if (!IsSpawned || !IsActiveMission) return;
            if (IsServer && IsPowered && !IsComplete) ServerTick(Time.deltaTime);

            // La aguja tiembla más cuanto más cerca está de reventar.
            float to = IsPowered ? pressure.Value : 0f;
            shown = Mathf.Lerp(shown, to, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
            float red = IsPowered ? Mathf.Clamp01((shown - target.Value - Config.PressureRedFrom + 4f) / 8f) : 0f;
            float shake = IsPowered ? (Mathf.PerlinNoise(Time.time * 7f, 3f) - 0.5f) * Mathf.Lerp(0.5f, 5f, red) : 0f;
            if (needle != null) needle.localRotation = Dial(Mathf.Clamp(shown + shake, 0f, PressureModel.FullScale));
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null) continue;
                float turn = PositionOf(i) * 150f; // a la izquierda abre
                if (Mathf.Approximately(spin[i], turn)) continue;
                spin[i] = Mathf.MoveTowards(spin[i], turn, 260f * Time.deltaTime);
                wheels[i].transform.localRotation = Quaternion.Euler(0f, 0f, spin[i]);
            }
        }

        private static Quaternion Dial(float value) => Quaternion.Euler(0f, 0f, 120f - 2.6667f * value);

        private void ServerTick(float dt)
        {
            var now = Level;
            switch (model.Tick(dt, now.PressureTolerance, Config.PressureHoldSeconds, Config.PressureRedFrom, now.PressureRedSeconds))
            {
                case PressureEvent.Stable:
                    signals.Value = 0;
                    stable.Value = true;
                    return;
                case PressureEvent.Burst:
                    Publish();
                    signals.Value = 0;
                    for (int i = 0; i < PressureModel.Valves; i++) StimulusService.TryEmit(StimulusType.Machinery, At(i), Stimulus.NoSource, Config.BurstNoiseScale);
                    BurstRpc();
                    return;
            }
            if (Time.time < askAt) return;
            askAt = Time.time + 0.4f;
            if (!ServerOnlyOneStanding()) return;
            for (int i = 0; i < PressureModel.Valves; i++) SetSignal(i, model.Ask(i, now.PressureTolerance));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BurstRpc()
        {
            for (int i = 0; i < valveAudio.Length; i++) SurpriseSounds.Play(valveAudio[i], SurpriseSounds.Burst);
            SurpriseSounds.Play(gaugeAudio, SurpriseSounds.Burst);
            PlayerFeedback.ShowInfo("La línea ha reventado: las válvulas vuelven a cero", NoticeTopic.Errand);
            if (gaugeAudio != null) SoundSubtitles.ReportSpatial("Vapor a presión", gaugeAudio.transform.position, gaugeAudio.maxDistance);
        }

        private void OnTurned(ushort previous, ushort current)
        {
            for (int i = 0; i < PressureModel.Valves; i++)
            {
                int was = (previous >> (i * 3)) & 7, now = (current >> (i * 3)) & 7;
                if (was == now || now == 0 && was > 1 || i >= valveAudio.Length) continue; // de golpe a cero: ha reventado
                SurpriseSounds.Play(valveAudio[i], SurpriseSounds.Valve);
            }
            Draw();
        }

        private void OnSignal(byte previous, byte current)
        {
            for (int i = 0; i < PressureModel.Valves; i++)
                if (((previous ^ current) >> (i * 2) & 3) != 0 && SignalOf(i) != ValveSignal.None && i < valveAudio.Length)
                {
                    SurpriseSounds.Play(valveAudio[i], SurpriseSounds.Signal, 0.7f);
                    SurpriseSounds.Play(gaugeAudio, SurpriseSounds.Signal, 0.5f);
                }
            Draw();
        }

        private void OnMounted(byte previous, byte current)
        {
            for (int i = 0; i < PressureModel.Valves; i++)
                if ((~previous & current & (1 << i)) != 0 && i < valveAudio.Length) SurpriseSounds.Play(valveAudio[i], SurpriseSounds.Fit);
            Draw();
        }

        private void OnStable(bool previous, bool current)
        {
            if (!current || previous) return;
            SurpriseSounds.Play(gaugeAudio, SurpriseSounds.Ready);
            PlayerFeedback.ShowInfo("Presión estable", NoticeTopic.Errand);
            Draw();
        }

        private void Draw()
        {
            bool on = IsActiveMission;
            ShowAll(props, on);
            if (!on) return;
            for (int i = 0; i < greens.Length; i++)
            {
                if (greens[i] == null) continue;
                greens[i].gameObject.SetActive(i == level.Value);
                greens[i].localRotation = Dial(target.Value);
            }
            for (int i = 0; i < PressureModel.Valves; i++)
            {
                if (i < wheels.Length && wheels[i] != null) wheels[i].SetActive(HasWheel(i));
                if (i < pointers.Length && pointers[i] != null)
                {
                    var p = pointers[i].localPosition;
                    pointers[i].localPosition = new Vector3(-0.08f + 0.04f * PositionOf(i), p.y, p.z);
                }
                var says = IsPowered ? SignalOf(i) : ValveSignal.None;
                for (int k = 0; k < 6; k++)
                {
                    int at = i * 6 + k;
                    if (at >= lamps.Length || lamps[at] == null) continue;
                    lamps[at].sharedMaterial = (k % 3, says) switch
                    {
                        (0, ValveSignal.More) => lampMore,
                        (1, ValveSignal.Hold) => lampHold,
                        (2, ValveSignal.Less) => lampLess,
                        _ => lampOff,
                    };
                }
                if (i >= glow.Length || glow[i] == null) continue;
                glow[i].enabled = says != ValveSignal.None;
                glow[i].color = says == ValveSignal.More ? new Color(0.3f, 1f, 0.4f) : says == ValveSignal.Less ? new Color(1f, 0.22f, 0.14f) : new Color(1f, 0.66f, 0.2f);
            }
        }
    }
}
