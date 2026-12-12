using System;
using System.Linq;
using SomethingWaits.Net;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Missions
{
    /// <summary>
    /// Misión del laboratorio. Solo el host observa el mundo y decide la etapa; los clientes la leen.
    /// Al autorizar la entrada la sesión pasa a "en partida" y ya no se aceptan jugadores (ADR-0005).
    /// </summary>
    public sealed class LabMission : NetworkBehaviour, IPowerSource
    {
        [SerializeField] private NetworkConsole entryConsole;
        [SerializeField] private NetworkDoor entryGate;
        [SerializeField] private NetworkGenerator generator;
        [Tooltip("Consolas que hay que activar, con energía, antes de poder llamar al ascensor.")]
        [SerializeField] private NetworkConsole[] systems = Array.Empty<NetworkConsole>();
        [SerializeField] private NetworkConsole extractionConsole;
        [SerializeField] private NetworkElevator elevator;
        [Tooltip("Segundos que todos deben permanecer dentro antes de cerrar (prototipo, Claude Code).")]
        [SerializeField, Min(0f)] private float gatherSeconds = 3f;
        [Tooltip("Segundos con todos derribados antes de perder (prototipo, Claude Code).")]
        [SerializeField, Min(0f)] private float defeatSeconds = 2.5f;

        private readonly NetworkVariable<MissionStage> stage = new(MissionStage.Briefing, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> playersInside = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> playersTotal = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> elapsed = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private float startedAt;
        private float insideSince = -1f;
        private bool escaped;
        private float allDownSince = -1f;

        public static LabMission Instance { get; private set; }
        /// <summary>En todos los equipos: cambia la etapa.</summary>
        public static event Action<MissionStage> StageChanged;

        public MissionStage Stage => stage.Value;
        public int PlayersInside => playersInside.Value;
        public int PlayersTotal => playersTotal.Value;
        /// <summary>Duración final en segundos (válida al completar).</summary>
        public float ElapsedSeconds => elapsed.Value;
        public string Objective => stage.Value == MissionStage.RestoreSystems
            ? MissionModel.DescribeSystems(systems.Count(s => s.IsActivated), systems.Length, string.Join(", ", systems.Where(s => !s.IsActivated).Select(s => s.DisplayName)))
            : MissionModel.Describe(stage.Value, playersInside.Value, playersTotal.Value);
        public NetworkConsole[] Systems => systems;

        /// <summary>IPowerSource para la consola de extracción: solo responde con los sistemas en marcha.</summary>
        public bool IsPowered => stage.Value is MissionStage.ActivateExtraction or MissionStage.WaitForElevator or MissionStage.Gather or MissionStage.Completed;
        public event Action<bool> PowerChanged;
        public NetworkGenerator Generator => generator;
        public NetworkConsole EntryConsole => entryConsole;
        public NetworkConsole ExtractionConsole => extractionConsole;
        public NetworkElevator Elevator => elevator;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            stage.OnValueChanged += OnStage;
            if (!IsServer) return;
            entryConsole.ServerActivated += OnStarted;
            extractionConsole.ServerActivated += elevator.ServerCall;
        }

        public override void OnNetworkDespawn()
        {
            stage.OnValueChanged -= OnStage;
            entryConsole.ServerActivated -= OnStarted;
            extractionConsole.ServerActivated -= elevator.ServerCall;
            if (Instance == this) Instance = null;
        }

        private void OnStage(MissionStage previous, MissionStage current)
        {
            StageChanged?.Invoke(current);
            PowerChanged?.Invoke(IsPowered);
        }

        private void OnStarted()
        {
            startedAt = Time.time;
            entryGate.ServerSetOpen(true);
            var session = NetworkManager.GetComponent<SessionService>();
            if (session != null) session.SetPhase(SessionPhase.InMatch);
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || MissionModel.IsOver(stage.Value)) return;

            int present = 0, living = 0, inside = 0, standing = 0;
            bool fuse = false;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                present++;
                bool known = client.PlayerObject.TryGetComponent(out IVitals vitals);
                if (known && vitals.IsDead) continue; // D-09: el resto sigue sin él
                living++;
                if (!known || !vitals.IsDowned || vitals.WillRecover) standing++;
                if (elevator.Contains(client.PlayerObject.transform.position)) inside++;
                if (client.PlayerObject.TryGetComponent(out ICarriesObjective carrier) && carrier.CarriesObjective) fuse = true;
            }
            Set(playersTotal, living);
            Set(playersInside, inside);
            UpdateElevator(MissionModel.EveryoneInside(inside, living));
            if (present == 0 || standing > 0) allDownSince = -1f;
            else if (allDownSince < 0f) allDownSince = Time.time;

            var next = MissionModel.Evaluate(new MissionFacts
            {
                Started = entryConsole.IsActivated,
                FuseCarried = fuse,
                FuseInstalled = generator.HasFuse,
                Powered = generator.IsPowered,
                SystemsRestored = systems.All(s => s.IsActivated),
                ExtractionActivated = extractionConsole.IsActivated,
                ElevatorOpen = elevator.State is ElevatorState.Open or ElevatorState.Closing,
                Escaped = escaped,
                EveryoneDowned = allDownSince >= 0f && Time.time - allDownSince >= defeatSeconds,
            });
            if (next == stage.Value) return;
            if (MissionModel.IsOver(next)) elapsed.Value = Time.time - startedAt;
            stage.Value = next;
        }

        /// <summary>Cierra con todos dentro; si alguien sale mientras se cierran las puertas, las vuelve a abrir.</summary>
        private void UpdateElevator(bool everyoneInside)
        {
            if (elevator.State == ElevatorState.Open)
            {
                if (!everyoneInside) insideSince = -1f;
                else if (insideSince < 0f) insideSince = Time.time;
                else if (Time.time - insideSince >= gatherSeconds) elevator.ServerClose();
            }
            else if (elevator.State == ElevatorState.Closing)
            {
                if (!everyoneInside)
                {
                    insideSince = -1f;
                    elevator.ServerReopen();
                }
                else if (elevator.ServerDoorsClosed)
                {
                    escaped = true;
                    elevator.ServerDepart();
                }
            }
        }

        private static void Set(NetworkVariable<int> variable, int value)
        {
            if (variable.Value != value) variable.Value = value;
        }
    }
}
