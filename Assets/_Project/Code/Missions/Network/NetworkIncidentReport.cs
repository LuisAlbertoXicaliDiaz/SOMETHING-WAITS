using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Missions
{
    /// <summary>
    /// Recolector de red del informe de incidente.
    /// Solo el host acumula los datos durante la partida y los envía a los clientes ÚNICAMENTE al terminar
    /// (Completed o Failed) para no revelar información de criaturas durante la partida (D-07 y D-16).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkIncidentReport : NetworkBehaviour
    {
        [SerializeField] private IncidentReportSettings settings;

        private IncidentReportTracker tracker;
        private bool recording;
        private bool published;

        public static NetworkIncidentReport Instance { get; private set; }

        /// <summary>En todos los equipos: cierto solo cuando la partida ha terminado y llegó el informe final.</summary>
        public bool HasReport { get; private set; }
        /// <summary>Último informe recibido al terminar la partida.</summary>
        public IncidentReportData CurrentReport { get; private set; }

        /// <summary>Solo host (pruebas): acceso al acumulador interno.</summary>
        public IncidentReportTracker ServerTracker => IsServer ? tracker : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            tracker = new IncidentReportTracker(settings != null ? settings.ToRules() : IncidentReportRules.Default);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;
            HasReport = false;
            CurrentReport = default;

            if (!IsServer) return;
            tracker.SetRules(settings != null ? settings.ToRules() : IncidentReportRules.Default);
            ServerReset();

            StimulusService.Emitted += OnStimulus;
            IncidentSignals.ServerDowned += OnDowned;
            IncidentSignals.ServerRevived += OnRevived;
            IncidentSignals.ServerCreatureSampled += OnCreatureSample;
            IncidentSignals.ServerSampleAnalyzed += OnSampleAnalyzed;
            LabMission.StageChanged += OnStageChanged;

            if (LabMission.Instance != null) OnStageChanged(LabMission.Instance.Stage);
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
            {
                StimulusService.Emitted -= OnStimulus;
                IncidentSignals.ServerDowned -= OnDowned;
                IncidentSignals.ServerRevived -= OnRevived;
                IncidentSignals.ServerCreatureSampled -= OnCreatureSample;
                IncidentSignals.ServerSampleAnalyzed -= OnSampleAnalyzed;
                LabMission.StageChanged -= OnStageChanged;
            }
            if (Instance == this) Instance = null;
            base.OnNetworkDespawn();
        }

        /// <summary>Solo host: reinicia el informe para una nueva partida.</summary>
        public void ServerReset()
        {
            if (!IsServer) return;
            tracker.Reset();
            recording = false;
            published = false;
            HasReport = false;
            CurrentReport = default;
            if (IsSpawned) ClearReportRpc();
        }

        /// <summary>Solo host: activa la grabación manualmente (útil en pruebas sin LabMission).</summary>
        public void ServerSetRecording(bool active)
        {
            if (!IsServer) return;
            recording = active;
        }

        /// <summary>Solo host: cierra el conteo y envía el informe final a todos los equipos.</summary>
        public void ServerPublishNow()
        {
            if (!IsServer || published) return;
            recording = false;
            published = true;
            var snapshot = tracker.BuildSnapshot();
            PublishReportRpc(snapshot);
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || !recording) return;
            tracker.TickDuration(Time.deltaTime);
        }

        private void OnStageChanged(MissionStage stage)
        {
            if (!IsServer) return;
            if (stage == MissionStage.Briefing)
            {
                ServerReset();
                return;
            }
            if (stage is MissionStage.Completed or MissionStage.Failed)
            {
                ServerPublishNow();
                return;
            }
            if (!published) recording = true;
        }

        private void OnStimulus(Stimulus stimulus)
        {
            if (!recording) return;
            tracker.RecordStimulus(in stimulus);
        }

        private void OnDowned()
        {
            if (!recording) return;
            tracker.RecordDown();
        }

        private void OnRevived()
        {
            if (!recording) return;
            tracker.RecordRevive();
        }

        private void OnSampleAnalyzed(string playerName)
        {
            if (published) return;
            tracker.RecordSampleAnalyzed(playerName);
        }

        private void OnCreatureSample(ulong creatureId, Vector3 creaturePos, bool seesAnyone, bool isPresent)
        {
            if (!recording) return;
            double now = Time.timeAsDouble;
            var preys = PreyRegistry.All;
            for (int i = 0; i < preys.Count; i++)
            {
                var prey = preys[i];
                if (prey == null) continue;
                bool active = isPresent && prey.CanBeHunted;
                float dist = active ? Vector3.Distance(creaturePos, prey.Feet) : float.PositiveInfinity;
                tracker.EvaluateCloseEncounter(creatureId, prey.PreyId, dist, seesAnyone, active, now);
            }
        }

        [Rpc(SendTo.Everyone)]
        private void PublishReportRpc(IncidentReportData data)
        {
            CurrentReport = data;
            HasReport = true;
        }

        [Rpc(SendTo.Everyone)]
        private void ClearReportRpc()
        {
            CurrentReport = default;
            HasReport = false;
        }

        public void ConfigureForTest(IncidentReportSettings customSettings)
        {
            settings = customSettings;
            if (tracker != null && customSettings != null) tracker.SetRules(customSettings.ToRules());
        }
    }
}
