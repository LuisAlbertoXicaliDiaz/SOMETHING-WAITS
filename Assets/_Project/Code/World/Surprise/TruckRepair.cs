using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Misión sorpresa «La camioneta no arranca» (bosque): repartir batería, manguera y bidón,
    /// cargar la batería cuando vuelva la luz y montarlo todo en la camioneta antes de salir.
    /// </summary>
    public sealed class TruckRepair : SurpriseMission
    {
        private const byte BatteryBit = 1 << ((int)MissionPieceId.Battery - 1);
        private const byte HoseBit = 1 << ((int)MissionPieceId.Hose - 1);
        private const byte JerrycanBit = 1 << ((int)MissionPieceId.Jerrycan - 1);
        private const byte AllMountedBits = BatteryBit | HoseBit | JerrycanBit;
        private static readonly Quaternion HoodOpenRotation = Quaternion.Euler(-52f, 0f, 0f);

        [SerializeField] private SurpriseSettings settings;
        [SerializeField] private PieceSpot[] spots = Array.Empty<PieceSpot>();
        [SerializeField] private Transform truckOrigin;
        [SerializeField] private Transform hood;
        [SerializeField] private GameObject mountedBattery;
        [SerializeField] private GameObject mountedHose;
        [SerializeField] private GameObject mountedJerrycan;
        [SerializeField] private GameObject[] headlights = Array.Empty<GameObject>();
        [SerializeField] private AudioSource truckAudio;

        private readonly NetworkVariable<byte> mountedMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> chargeState = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<double> chargeStartTime = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> chargeDuration = new(25f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> introDone = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly TruckRepairModel model = new();
        private bool wasComplete;

        public override SurpriseKind Kind => SurpriseKind.Truck;
        public override bool IsComplete => (mountedMask.Value & AllMountedBits) == AllMountedBits;
        public override bool BlocksCall => false;

        public PieceSpot[] Spots => spots;
        public Transform Hood => hood;
        public GameObject[] Headlights => headlights;
        public float MountSeconds => settings != null ? settings.MountSeconds : 4f;
        public float ChargeSeconds => settings != null ? settings.ChargeSeconds : 25f;
        public float ChargerNoiseInterval => settings != null ? settings.ChargerNoiseInterval : 5f;
        public float ChargerNoiseScale => settings != null ? settings.ChargerNoiseScale : 0.35f;
        public float MountNoiseInterval => settings != null ? settings.MountNoiseInterval : 1f;
        public float MountNoiseScale => settings != null ? settings.MountNoiseScale : 0.35f;
        public float MinPieceDistance => settings != null ? settings.MinPieceDistance : 20f;

        public TruckChargeState ChargeState => (TruckChargeState)chargeState.Value;
        public bool IsHoodOpen => IsActiveMission && introDone.Value && !IsComplete;
        public bool HeadlightsOn => IsActiveMission && IsComplete;

        private double Now => IsSpawned && NetworkManager != null ? NetworkManager.ServerTime.Time : 0d;

        public float ChargeProgress
        {
            get
            {
                SyncModel();
                return model.Charge(Now);
            }
        }

        public MissionPieceId NextToMount
        {
            get
            {
                SyncModel();
                return model.NextToMount;
            }
        }

        public bool IsMounted(MissionPieceId piece)
        {
            if (piece == MissionPieceId.None) return false;
            return (mountedMask.Value & Bit(piece)) != 0;
        }

        public string MissingPrompt
        {
            get
            {
                SyncModel();
                return model.MissingShortList();
            }
        }

        public override string Objective
        {
            get
            {
                SyncModel();
                return model.Describe(Now, IsBarrierOpen);
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            mountedMask.OnValueChanged += OnMountedChanged;
            chargeState.OnValueChanged += OnChargeChanged;
            introDone.OnValueChanged += OnIntroDoneChanged;
            wasComplete = IsComplete;
            SyncModel();
            ApplyVisuals(snapHood: true);
        }

        public override void OnNetworkDespawn()
        {
            mountedMask.OnValueChanged -= OnMountedChanged;
            chargeState.OnValueChanged -= OnChargeChanged;
            introDone.OnValueChanged -= OnIntroDoneChanged;
            base.OnNetworkDespawn();
        }

        protected override void OnActivatedChanged(bool isActive)
        {
            wasComplete = IsComplete;
            ApplyVisuals(snapHood: true);
        }

        private void OnMountedChanged(byte previous, byte current)
        {
            SyncModel();
            bool nowComplete = IsComplete;
            ApplyVisuals(snapHood: false);
            if (!wasComplete && nowComplete)
            {
                wasComplete = true;
                var clip = SoundFiles.Get("capo_cerrar");
                if (truckAudio != null && clip != null) truckAudio.PlayOneShot(clip);
                SoundSubtitles.ReportSpatial("Capó cerrándose", truckOrigin != null ? truckOrigin.position : transform.position, truckAudio != null ? truckAudio.maxDistance : 22f);
            }
        }

        private void OnChargeChanged(byte previous, byte current) => SyncModel();
        private void OnIntroDoneChanged(bool previous, bool current) => ApplyVisuals(snapHood: false);

        protected override void OnServerActivate(int seed)
        {
            mountedMask.Value = 0;
            chargeState.Value = (byte)TruckChargeState.None;
            chargeStartTime.Value = 0d;
            chargeDuration.Value = ChargeSeconds;
            introDone.Value = false;
            wasComplete = false;
            model.Reset();
            PlacePieces(seed);
            ApplyVisuals(snapHood: true);
        }

        protected override void OnServerPieceTaken(MissionPieceId piece)
        {
            SyncModel();
            model.Found(piece);
        }

        private void PlacePieces(int seed)
        {
            foreach (var s in spots) if (s != null) s.ServerSet(MissionPieceId.None);
            var validSpots = new System.Collections.Generic.List<PieceSpot>(spots.Length);
            var entries = new System.Collections.Generic.List<(string Zone, Vector3 Position)>(spots.Length);
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                if (s == null) continue;
                validSpots.Add(s);
                entries.Add((s.Zone, s.transform.position));
            }
            var pieces = Pieces;
            Vector3 away = truckOrigin != null ? truckOrigin.position : transform.position;
            var chosen = PiecePlan.Choose(entries, pieces.Length, away, MinPieceDistance, seed);
            if (chosen.Length != pieces.Length)
            {
                Debug.LogError($"[TruckRepair] No hay bastantes sitios válidos para repartir las {pieces.Length} piezas (encontrados: {entries.Count}, distancia mínima: {MinPieceDistance} m).");
                return;
            }
            for (int i = 0; i < pieces.Length; i++)
                validSpots[chosen[i]].ServerSet(pieces[i]);
        }

        /// <summary>Solo host: pone la batería a cargar.</summary>
        public bool ServerBeginCharge()
        {
            if (!IsServer || !IsActiveMission) return false;
            SyncModel();
            double now = Now;
            float duration = ChargeSeconds;
            if (!model.BeginCharge(IsPowered, now, duration)) return false;
            chargeStartTime.Value = now;
            chargeDuration.Value = duration;
            chargeState.Value = (byte)TruckChargeState.Charging;
            return true;
        }

        /// <summary>Solo host: recoge la batería ya cargada del cargador.</summary>
        public bool ServerTakeCharged()
        {
            if (!IsServer || !IsActiveMission) return false;
            SyncModel();
            if (!model.TakeCharged(Now)) return false;
            chargeState.Value = (byte)TruckChargeState.Charged;
            return true;
        }

        /// <summary>Solo host: monta la pieza indicada en la camioneta.</summary>
        public bool ServerMount(MissionPieceId piece)
        {
            if (!IsServer || !IsActiveMission) return false;
            SyncModel();
            if (!model.Mount(piece)) return false;
            mountedMask.Value |= Bit(piece);
            return true;
        }

        public override void ServerForceComplete()
        {
            if (!IsServer) return;
            foreach (var s in spots) if (s != null) s.ServerSet(MissionPieceId.None);
            ServerSetFoundMask(AllMountedBits);
            chargeState.Value = (byte)TruckChargeState.Charged;
            mountedMask.Value = AllMountedBits;
            introDone.Value = true;
            SyncModel();
            ApplyVisuals(snapHood: true);
        }

        /// <summary>Solo pruebas en host: abre el capó como al acabar la introducción.</summary>
        public void ServerMarkIntroDone()
        {
            if (IsServer) introDone.Value = true;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && IsActiveMission && !introDone.Value && !IntroSequence.IsPlaying)
            {
                var console = GameObject.Find("Consola_Entrada")?.GetComponent<NetworkInteractable>();
                if (console == null || !console.IsAvailable) introDone.Value = true;
            }
            if (hood != null)
            {
                var target = IsHoodOpen ? HoodOpenRotation : Quaternion.identity;
                if (Quaternion.Angle(hood.localRotation, target) > 0.1f)
                    hood.localRotation = Quaternion.RotateTowards(hood.localRotation, target, 110f * Time.deltaTime);
            }
        }

        private void SyncModel()
        {
            byte found = 0;
            if (Has(MissionPieceId.Battery)) found |= BatteryBit;
            if (Has(MissionPieceId.Hose)) found |= HoseBit;
            if (Has(MissionPieceId.Jerrycan)) found |= JerrycanBit;
            model.Sync(found, mountedMask.Value, (TruckChargeState)chargeState.Value, chargeStartTime.Value, chargeDuration.Value);
        }

        private void ApplyVisuals(bool snapHood)
        {
            bool active = IsActiveMission;
            if (mountedBattery != null) mountedBattery.SetActive(active && IsMounted(MissionPieceId.Battery));
            if (mountedHose != null) mountedHose.SetActive(active && IsMounted(MissionPieceId.Hose));
            if (mountedJerrycan != null) mountedJerrycan.SetActive(active && IsMounted(MissionPieceId.Jerrycan));
            bool lights = HeadlightsOn;
            for (int i = 0; i < headlights.Length; i++)
                if (headlights[i] != null && headlights[i].activeSelf != lights)
                    headlights[i].SetActive(lights);
            if (snapHood && hood != null)
                hood.localRotation = IsHoodOpen ? HoodOpenRotation : Quaternion.identity;
        }

        private static byte Bit(MissionPieceId piece) => (byte)(1 << ((int)piece - 1));
    }
}
