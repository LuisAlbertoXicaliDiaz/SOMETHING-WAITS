using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Net;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Missions
{
    /// <summary>
    /// Misión del laboratorio. Solo el host observa el mundo, sortea la semilla/distribución y decide la etapa;
    /// los clientes reciben el estado replicado y nunca sortean ubicaciones por su cuenta.
    /// Al autorizar la entrada la sesión pasa a "en partida" y ya no se aceptan jugadores (ADR-0005).
    /// </summary>
    public sealed class LabMission : NetworkBehaviour, IPowerSource
    {
        [SerializeField] private NetworkConsole entryConsole;
        [SerializeField] private NetworkDoor entryGate;
        [SerializeField] private NetworkGenerator generator;
        [Tooltip("Consolas que hay que activar, con energía, antes de poder llamar al ascensor (flujo clásico).")]
        [SerializeField] private NetworkConsole[] systems = Array.Empty<NetworkConsole>();
        [Header("Flujo variable (opcional)")]
        [Tooltip("Generadores candidatos del laboratorio. Si hay elementos, el host elige los activos con semilla y valida rutas.")]
        [SerializeField] private NetworkGenerator[] generatorCandidates = Array.Empty<NetworkGenerator>();
        [SerializeField, Min(1)] private int requiredGenerators = 3;
        [SerializeField] private NetworkConsole extractionConsole;
        [SerializeField] private NetworkElevator elevator;
        [Tooltip("D-20: escáner del vial. Sin muestra analizada no hay extracción. Vacío = no hace falta.")]
        [SerializeField] private NetworkScanner scanner;
        [Tooltip("Bosque: sitios donde puede haber una muestra del 07. Si hay alguno, la misión es juntarlas y, después, encender los generadores.")]
        [SerializeField] private NetworkSpecimen[] specimens = Array.Empty<NetworkSpecimen>();
        [Tooltip("Encargo que, completo, dice en qué edificio está cada muestra. Opcional.")]
        [SerializeField] private NetworkErrand signal;
        [Tooltip("Misiones sorpresa disponibles en esta escena. El host elige una con semilla sin repetir la anterior.")]
        [SerializeField] private SurpriseMission[] surprises = Array.Empty<SurpriseMission>();
        [Tooltip("Segundos que todos deben permanecer dentro antes de cerrar (prototipo, Claude Code).")]
        [SerializeField, Min(0f)] private float gatherSeconds = 3f;
        [Tooltip("Segundos con todos derribados antes de perder (prototipo, Claude Code).")]
        [SerializeField, Min(0f)] private float defeatSeconds = 2.5f;

        private readonly NetworkVariable<MissionStage> stage = new(MissionStage.Briefing, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> playersInside = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> playersTotal = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> elapsed = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> matchSeed = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> activeGeneratorMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> generatorsRunning = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> generatorsRequired = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> layoutValid = new(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> credentialsMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>Zonas (<see cref="SpecimenHunt.Areas"/>) cuya muestra ya tiene el equipo.</summary>
        private readonly NetworkVariable<byte> specimenMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>Lo que se sabe de la celda: la vio cualquiera, lo saben todos.</summary>
        private readonly NetworkVariable<CellClue> cell = new(CellClue.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>El equipo sigue en la sala previa, repartiéndose los personajes.</summary>
        private readonly NetworkVariable<bool> gathering = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private float startedAt;
        private float insideSince = -1f;
        /// <summary>Hora del servidor a la que se cerrarán las puertas si nadie sale (0 si no hay cuenta atrás).</summary>
        private readonly NetworkVariable<double> closesAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>Hora del servidor de la última vez que las puertas se volvieron a abrir porque alguien salió.</summary>
        private readonly NetworkVariable<double> reopenedAt = new(-100d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private bool escaped;
        private float allDownSince = -1f;
        private bool variableFlowActive;
        private bool fusePropagatedToGenerators;
        private bool redKeycardAcquired;
        private bool blackKeycardAcquired;
        private bool credentialAcquired;
        private string layoutErrorMessage = string.Empty;
        private IntroSequence intro;

        public static LabMission Instance { get; private set; }
        /// <summary>En todos los equipos: cambia la etapa.</summary>
        public static event Action<MissionStage> StageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            StageChanged = null;
        }

        public MissionStage Stage => stage.Value;
        public int PlayersInside => playersInside.Value;
        public int PlayersTotal => playersTotal.Value;

        /// <summary>Con todos dentro y las puertas abiertas: segundos hasta que empiecen a cerrarse; -1 si no hay cuenta atrás.</summary>
        public float SecondsUntilDoorsClose => IsSpawned && closesAt.Value > 0d ? Mathf.Max(0f, (float)(closesAt.Value - NetworkManager.ServerTime.Time)) : -1f;

        /// <summary>Segundos desde que las puertas se reabrieron porque alguien salió (muy grande si nunca).</summary>
        public float SecondsSinceReopened => IsSpawned ? (float)(NetworkManager.ServerTime.Time - reopenedAt.Value) : 999f;
        /// <summary>Duración final en segundos (válida al completar).</summary>
        public float ElapsedSeconds => elapsed.Value;
        /// <summary>Semilla elegida por el host para esta partida (reproducible para depuración).</summary>
        public int MatchSeed => matchSeed.Value;
        /// <summary>Máscara de bits (índices originales de <see cref="generatorCandidates"/>) de los generadores activos.</summary>
        public int ActiveGeneratorMask => activeGeneratorMask.Value;
        public int GeneratorsRunning => generatorsRunning.Value;
        public int GeneratorsRequired => generatorsRequired.Value;
        public bool LayoutValid => layoutValid.Value;
        public byte CredentialsMask => credentialsMask.Value;
        public CellClue Cell => cell.Value;
        public bool HuntsSpecimens => specimens != null && specimens.Length > 0;
        public NetworkSpecimen[] Specimens => specimens;
        public byte SpecimenMask => specimenMask.Value;
        /// <summary>La antena vuelve a oír: ya se sabe en qué edificio está cada muestra.</summary>
        public bool SignalFound => signal != null && signal.IsComplete;
        public string LayoutErrorMessage => layoutErrorMessage;

        public string Objective => stage.Value switch
        {
            MissionStage.RestoreSystems => MissionModel.DescribeSystems(
                systems.Count(s => s.IsActivated),
                systems.Length,
                string.Join(", ", systems.Where(s => !s.IsActivated).Select(s => s.DisplayName))),
            MissionStage.CollectSpecimens => SignalFound
                ? SpecimenHunt.DescribeExact(specimenMask.Value, specimens.Where(s => s != null && s.IsWaiting).OrderBy(s => s.Area).Select(s => s.Place))
                : SpecimenHunt.Describe(specimenMask.Value),
            MissionStage.FindCredentials => MissionModel.DescribeCredentials(credentialsMask.Value, cell.Value),
            MissionStage.ActivateGenerators when HuntsSpecimens => MissionModel.DescribeOutdoorGenerators(generatorsRunning.Value, generatorsRequired.Value,
                generatorCandidates.Where(g => g != null && g.IsCandidateActive && !g.IsPowered).Select(g => g.ZoneName).ToArray()),
            MissionStage.ActivateGenerators => MissionModel.DescribeGenerators(generatorsRunning.Value, generatorsRequired.Value),
            MissionStage.FindFuse or MissionStage.DeliverFuse when generator != null && generator.FusesRequired > 1 =>
                MissionModel.DescribeFuses(generator.FusesPlaced, generator.FusesRequired),
            MissionStage.ScanSample when scanner != null && scanner.IsAnalyzing => "Espera a que termine el análisis",
            MissionStage.Surprise when SurpriseMission.Active != null => SurpriseMission.Active.Objective,
            _ => MissionModel.Describe(stage.Value, playersInside.Value, playersTotal.Value),
        };

        public NetworkConsole[] Systems => systems;
        public NetworkGenerator[] GeneratorCandidates => generatorCandidates;

        /// <summary>IPowerSource para la consola de extracción y luces: solo responde con energía validada.</summary>
        public bool IsPowered => layoutValid.Value && stage.Value is MissionStage.Surprise or MissionStage.ScanSample or MissionStage.ActivateExtraction or MissionStage.WaitForElevator or MissionStage.Gather or MissionStage.Completed;
        public NetworkScanner Scanner => scanner;
        public event Action<bool> PowerChanged;
        public NetworkGenerator Generator => generator;
        public NetworkConsole EntryConsole => entryConsole;
        public NetworkConsole ExtractionConsole => extractionConsole;
        public NetworkElevator Elevator => elevator;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            stage.OnValueChanged += OnStage;
            matchSeed.OnValueChanged += OnSeed;
            SafeCombination.SetSeed(matchSeed.Value);
            gathering.OnValueChanged += OnGathering;
            if (IsServer) gathering.Value = TeamLobby.Enabled;
            TeamLobby.IsOpen = gathering.Value;
            // En el flujo variable la luz vuelve con los generadores: las consolas del flujo clásico no hacen nada.
            bool classic = generatorCandidates == null || generatorCandidates.Length == 0;
            foreach (var s in systems) if (s != null) s.OutOfService = !classic;
            // Igual en todos los equipos: la salida dice qué falta en vez de gastarse sin llamar a nadie.
            if (extractionConsole != null) extractionConsole.Refusal = () => SurpriseMission.IsPending && SurpriseMission.Active.BlocksCall ? SurpriseMission.Active.CallRefusal : null;
            if (!IsServer) return;

            InitializeServerLayout();
            FindCell();
            entryConsole.ServerActivated += OnStarted;
            extractionConsole.ServerActivated += OnExtractionRequested;
        }

        public override void OnNetworkDespawn()
        {
            stage.OnValueChanged -= OnStage;
            matchSeed.OnValueChanged -= OnSeed;
            gathering.OnValueChanged -= OnGathering;
            TeamLobby.IsOpen = false;
            if (entryConsole != null) entryConsole.ServerActivated -= OnStarted;
            if (extractionConsole != null) extractionConsole.ServerActivated -= OnExtractionRequested;
            if (intro != null) intro.ServerFinished -= Begin;
            foreach (var s in specimens) if (s != null) s.ServerTaken -= OnSpecimenTaken;
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Construye la lista de candidatos preservando el índice original del arreglo de Unity.
        /// Las entradas nulas se omiten del sorteo sin desplazar los bits de los demás generadores.
        /// </summary>
        public static List<GeneratorCandidateInfo> CollectGeneratorCandidates(IReadOnlyList<NetworkGenerator> candidates, out int nullCount)
        {
            nullCount = 0;
            var infos = new List<GeneratorCandidateInfo>();
            if (candidates == null) return infos;
            for (int i = 0; i < candidates.Count; i++)
            {
                var g = candidates[i];
                if (g == null)
                {
                    nullCount++;
                    continue;
                }
                string zone = string.IsNullOrEmpty(g.ZoneName) ? g.name : g.ZoneName;
                infos.Add(new GeneratorCandidateInfo(i, g.name, zone, g.FloorIndex, g.transform.position, g.RequiredAccess));
            }
            return infos;
        }

        /// <summary>
        /// Comprueba que todos los bits activos de la máscara apuntan a generadores no nulos dentro del arreglo original.
        /// </summary>
        public static bool MaskMatchesNonNullCandidates(IReadOnlyList<NetworkGenerator> candidates, int mask, int expectedCount)
        {
            if (candidates == null || expectedCount < 0) return false;
            int activeCount = 0;
            for (int bit = 0; bit < 31; bit++)
            {
                if ((mask & (1 << bit)) == 0) continue;
                if (bit >= candidates.Count || candidates[bit] == null) return false;
                activeCount++;
            }
            return activeCount == expectedCount;
        }

        private void InitializeServerLayout()
        {
            variableFlowActive = generatorCandidates != null && generatorCandidates.Length > 0;
            fusePropagatedToGenerators = false;
            redKeycardAcquired = false;
            blackKeycardAcquired = false;
            credentialAcquired = false;
            credentialsMask.Value = 0;
            layoutErrorMessage = string.Empty;

            var layoutProvider = FindLayoutProvider();
            if (HuntsSpecimens)
            {
                InitializeSpecimens(layoutProvider);
                return;
            }
            if (!variableFlowActive && (layoutProvider == null || !layoutProvider.UsesVariableLayout))
            {
                layoutValid.Value = true;
                activeGeneratorMask.Value = 0;
                generatorsRequired.Value = 0;
                generatorsRunning.Value = 0;
                if (layoutProvider != null)
                {
                    layoutProvider.ServerEnsureLayout(Array.Empty<GeneratorCandidateInfo>());
                    matchSeed.Value = layoutProvider.ActiveSeed;
                }
                return;
            }

            variableFlowActive = true;
            if (generator != null) generator.ServerSetFuseHubMode(true);
            var infos = CollectGeneratorCandidates(generatorCandidates, out int nullCount);
            if (nullCount > 0)
                Debug.LogWarning($"[LabMission] generatorCandidates contiene {nullCount} entrada(s) nula(s); se preservan los índices originales del arreglo.");

            if (generatorCandidates.Length > 31)
            {
                layoutValid.Value = false;
                activeGeneratorMask.Value = 0;
                generatorsRequired.Value = requiredGenerators;
                layoutErrorMessage = $"Demasiados generadores candidatos ({generatorCandidates.Length}): el máximo admitido por la máscara es 31.";
            }
            else if (layoutProvider != null)
            {
                bool ok = layoutProvider.ServerEnsureLayout(infos);
                matchSeed.Value = layoutProvider.ActiveSeed;
                SafeCombination.SetSeed(matchSeed.Value);
                if (generator != null) generator.ServerSetFusesRequired(layoutProvider.RequiredFuses);
                int expected = ok ? Math.Max(1, layoutProvider.RequiredGeneratorCount) : requiredGenerators;
                int mask = ok ? layoutProvider.ActiveGeneratorMask : 0;
                bool maskConsistent = ok && MaskMatchesNonNullCandidates(generatorCandidates, mask, expected);
                layoutValid.Value = maskConsistent;
                activeGeneratorMask.Value = maskConsistent ? mask : 0;
                generatorsRequired.Value = expected;
                layoutErrorMessage = maskConsistent
                    ? layoutProvider.LastLayoutError
                    : (!ok ? layoutProvider.LastLayoutError : "La máscara de generadores no coincide con índices válidos no nulos.");
                if (maskConsistent)
                {
                    var variations = FindVariationApplier();
                    variations?.ServerApplyVariations(matchSeed.Value);
                }
            }
            else
            {
                int seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
                matchSeed.Value = seed;
                var pickedOriginalIndices = PickGeneratorsFallback(infos, requiredGenerators, seed);
                int mask = 0;
                for (int i = 0; i < pickedOriginalIndices.Count; i++) mask |= 1 << pickedOriginalIndices[i];
                bool ok = pickedOriginalIndices.Count == requiredGenerators && MaskMatchesNonNullCandidates(generatorCandidates, mask, requiredGenerators);
                layoutValid.Value = ok;
                activeGeneratorMask.Value = ok ? mask : 0;
                generatorsRequired.Value = requiredGenerators;
                if (!ok) layoutErrorMessage = $"No hay suficientes generadores candidatos válidos ({infos.Count}/{requiredGenerators}).";
            }

            ApplyGeneratorMask();

            if (!layoutValid.Value)
            {
                Debug.LogError($"[LabMission] No se puede iniciar la partida: {layoutErrorMessage}");
                stage.Value = MissionStage.LayoutError;
            }
            InitializeSurprise();
        }

        /// <summary>Bosque: el reparto de llaves y herramientas de siempre y, con la misma semilla, una muestra en cada zona y qué generadores hay.</summary>
        private void InitializeSpecimens(IMissionLayoutProvider layoutProvider)
        {
            variableFlowActive = false;
            activeGeneratorMask.Value = generatorsRequired.Value = generatorsRunning.Value = 0;
            specimenMask.Value = 0;
            bool ok = layoutProvider == null || layoutProvider.ServerEnsureLayout(Array.Empty<GeneratorCandidateInfo>());
            matchSeed.Value = layoutProvider != null ? layoutProvider.ActiveSeed : UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            SafeCombination.SetSeed(matchSeed.Value);
            var chosen = SpecimenHunt.Pick(specimens.Select(s => (s.Area, s.Locked)).ToArray(), matchSeed.Value);
            for (int i = 0; i < specimens.Length; i++)
            {
                specimens[i].ServerSetPresent(chosen.Contains(i));
                specimens[i].ServerTaken += OnSpecimenTaken;
            }
            bool powered = true;
            if (generatorCandidates.Length > 0)
            {
                var picked = PickGeneratorsFallback(CollectGeneratorCandidates(generatorCandidates, out _), requiredGenerators, matchSeed.Value);
                int mask = picked.Aggregate(0, (m, i) => m | 1 << i);
                powered = picked.Count == requiredGenerators && MaskMatchesNonNullCandidates(generatorCandidates, mask, requiredGenerators);
                generatorsRequired.Value = requiredGenerators;
                activeGeneratorMask.Value = powered ? mask : 0;
            }
            layoutValid.Value = ok && powered && chosen.Count == SpecimenHunt.Required;
            ApplyGeneratorMask();
            InitializeSurprise();
            if (layoutValid.Value) return;
            layoutErrorMessage = !ok ? layoutProvider.LastLayoutError : powered ? "Alguna zona no tiene sitio para su muestra." : "No hay bastantes generadores.";
            Debug.LogError($"[LabMission] No se puede iniciar la partida: {layoutErrorMessage}");
            stage.Value = MissionStage.LayoutError;
        }

        private void InitializeSurprise()
        {
            if (surprises == null || surprises.Length == 0) return;
            if (!layoutValid.Value || !SurpriseMission.Enabled)
            {
                foreach (var s in surprises) if (s != null) s.ServerDeactivate();
                return;
            }
            var available = new List<SurpriseKind>(surprises.Length);
            for (int i = 0; i < surprises.Length; i++)
                if (surprises[i] != null && surprises[i].Kind != SurpriseKind.None)
                    available.Add(surprises[i].Kind);
            var forced = SurpriseMission.ForcedKind;
            var kind = forced != SurpriseKind.None && available.Contains(forced)
                ? forced
                : SurpriseRules.Pick(available, SurpriseHistoryStore.Last(MatchMaps.Current), matchSeed.Value);
            SurpriseMission chosen = null;
            for (int i = 0; i < surprises.Length; i++)
            {
                var s = surprises[i];
                if (s == null) continue;
                if (chosen == null && s.Kind == kind) chosen = s;
                else s.ServerDeactivate();
            }
            if (chosen == null) return;
            chosen.ServerActivate(matchSeed.Value);
            if (SurpriseMission.PersistHistory && forced == SurpriseKind.None)
                SurpriseHistoryStore.Record(MatchMaps.Current, chosen.Kind);
        }

        private void OnSpecimenTaken(NetworkSpecimen taken) => specimenMask.Value |= (byte)(1 << taken.Area);

        /// <summary>Solo pruebas en host (F6): completa las muestras o generadores/escáner para poder llamar a la extracción.</summary>
        public void ServerForceCompleteObjectives()
        {
            if (!IsServer) return;
            if (gathering.Value) ServerCloseLobby();
            if (entryConsole != null && !entryConsole.IsActivated) entryConsole.ServerTryInteract(NetworkManager.ServerClientId);
            if (HuntsSpecimens)
            {
                foreach (var s in specimens) if (s != null && s.IsWaiting) s.ServerSetPresent(false);
                specimenMask.Value = (byte)((1 << SpecimenHunt.Areas.Length) - 1);
                foreach (var g in generatorCandidates) if (g != null && g.IsCandidateActive && !g.IsPowered) g.ServerForcePowered();
            }
            else
            {
                if (scanner != null) scanner.ServerForceScanned();
                if (generator != null && !generator.IsPowered) generator.ServerForcePowered();
                if (generatorCandidates != null)
                    foreach (var g in generatorCandidates) if (g != null && g.IsCandidateActive && !g.IsPowered) g.ServerForcePowered();
                if (systems != null)
                    foreach (var s in systems) if (s != null && !s.OutOfService && !s.IsActivated) s.ServerTryInteract(NetworkManager.ServerClientId);
            }
            if (SurpriseMission.Active != null && SurpriseMission.Active.IsActiveMission)
                SurpriseMission.Active.ServerForceComplete();
        }

        /// <summary>Solo pruebas en host (F8): empieza la partida si hace falta y devuelve la luz, sin tocar la misión sorpresa.</summary>
        public void ServerForcePower()
        {
            if (!IsServer) return;
            if (gathering.Value) ServerCloseLobby();
            if (entryConsole != null) entryConsole.ServerForceActivated();
            if (HuntsSpecimens)
            {
                foreach (var s in specimens) if (s != null && s.IsWaiting) s.ServerSetPresent(false);
                specimenMask.Value = (byte)((1 << SpecimenHunt.Areas.Length) - 1);
            }
            else if (generator != null)
            {
                for (int i = 0; i < 4 && !generator.HasFuse; i++) generator.ServerInstallFuse();
                if (!generator.IsPowered) generator.ServerForcePowered();
            }
            if (generatorCandidates != null)
                foreach (var g in generatorCandidates) if (g != null && g.IsCandidateActive && !g.IsPowered) g.ServerForcePowered();
        }

        /// <summary>Solo pruebas en host (F7): completa la misión y lanza la cinemática final al instante.</summary>
        public void ServerForceEscape()
        {
            if (!IsServer || escaped) return;
            ServerForceCompleteObjectives();
            escaped = true;
            elapsed.Value = startedAt > 0f ? Time.time - startedAt : 1f;
            stage.Value = MissionStage.Completed;
            var escape = GetComponent<EscapeSequence>();
            if (escape != null && !escape.HasFinished && !EscapeSequence.IsPlaying)
                escape.ServerPlay(NetworkManager.ConnectedClientsIds);
        }

        private void ApplyGeneratorMask()
        {
            if (generatorCandidates == null) return;
            int mask = layoutValid.Value ? activeGeneratorMask.Value : 0;
            for (int i = 0; i < generatorCandidates.Length; i++)
            {
                var g = generatorCandidates[i];
                if (g == null) continue;
                bool active = (mask & (1 << i)) != 0;
                g.ServerSetCandidateActive(active);
            }
        }

        private static IMissionLayoutProvider FindLayoutProvider()
        {
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>())
                if (behaviour is IMissionLayoutProvider provider) return provider;
            return null;
        }

        private static IMatchVariationApplier FindVariationApplier()
        {
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>())
                if (behaviour is IMatchVariationApplier applier) return applier;
            return null;
        }

        private static List<int> PickGeneratorsFallback(List<GeneratorCandidateInfo> infos, int count, int seed)
        {
            var result = new List<int>();
            if (infos.Count < count || count <= 0) return result;
            var rng = new System.Random(seed);
            var pool = new List<int>(infos.Count);
            for (int i = 0; i < infos.Count; i++) pool.Add(infos[i].Index);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            for (int i = 0; i < count; i++) result.Add(pool[i]);
            return result;
        }

        private static void OnGathering(bool previous, bool current) => TeamLobby.IsOpen = current;

        /// <summary>Solo host: da la orden de bajar. Los personajes quedan fijados y todos aparecen en la esclusa.</summary>
        public void ServerCloseLobby()
        {
            if (IsServer && IsSpawned) gathering.Value = false;
        }

        private static void OnSeed(int previous, int current) => SafeCombination.SetSeed(current);

        private void OnStage(MissionStage previous, MissionStage current)
        {
            if (MissionModel.IsOver(current) && NetworkManager.TryGetComponent(out SessionService session)) session.EndMatch();
            StageChanged?.Invoke(current);
            PowerChanged?.Invoke(IsPowered);
        }

        private void OnStarted()
        {
            if (!layoutValid.Value) return;
            var session = NetworkManager.GetComponent<SessionService>();
            if (session != null) session.SetPhase(SessionPhase.InMatch);
            // Ya están todos y no entra nadie más: la introducción se ve a la vez y, al acabar, se abre la compuerta.
            if (IntroSequence.Enabled && TryGetComponent(out intro))
            {
                intro.ServerFinished += Begin;
                intro.ServerPlay();
            }
            else Begin();
        }

        private void Begin()
        {
            if (intro != null) intro.ServerFinished -= Begin;
            startedAt = Time.time;
            entryGate.ServerSetOpen(true);
        }

        private void OnExtractionRequested()
        {
            if (!IsPowered) return;
            elevator.ServerCall();
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || MissionModel.IsOver(stage.Value)) return;

            int present = 0, living = 0, inside = 0, standing = 0;
            bool fuse = false, cellKey = false, nearCell = false;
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
                if (client.PlayerObject.TryGetComponent(out IMissionItemCarrier missionCarrier))
                {
                    var roles = missionCarrier.CarriedRoles;
                    if ((roles & MissionItemRole.RedKeycard) != 0) redKeycardAcquired = true;
                    if ((roles & MissionItemRole.BlackKeycard) != 0) blackKeycardAcquired = true;
                    if ((roles & MissionItemRole.Credential) != 0) credentialAcquired = true;
                    if ((roles & MissionItemRole.Fuse) != 0) fuse = true;
                    if ((roles & MissionItemRole.CellKey) != 0) cellKey = true;
                }
                if (stage.Value == MissionStage.FindCredentials) nearCell |= SeesCell(client.PlayerObject.transform.position);
            }
            Set(playersTotal, living);
            Set(playersInside, inside);
            bool surprisePending = SurpriseMission.IsPending;
            UpdateElevator(MissionModel.EveryoneInside(inside, living) && !surprisePending);
            if (present == 0 || standing > 0) allDownSince = -1f;
            else if (allDownSince < 0f) allDownSince = Time.time;

            bool fuseInstalled = generator != null && generator.HasFuse;
            int runningCount = 0;
            if (HuntsSpecimens && generatorsRequired.Value > 0)
            {
                // Están precintados hasta que el equipo tiene las seis muestras: el ruido llega al final, cuando hay que irse.
                if (!fusePropagatedToGenerators && SpecimenHunt.Count(specimenMask.Value) >= SpecimenHunt.Required)
                {
                    fusePropagatedToGenerators = true;
                    PropagateFuseToActiveGenerators();
                }
                runningCount = CountRunningActiveGenerators(out _, out _, out _);
                Set(generatorsRunning, runningCount);
            }
            else if (variableFlowActive)
            {
                byte cMask = (byte)((blackKeycardAcquired ? 1 : 0) | (credentialAcquired ? 2 : 0));
                if (credentialsMask.Value != cMask) credentialsMask.Value = cMask;
                if (fuseInstalled && !fusePropagatedToGenerators)
                {
                    fusePropagatedToGenerators = true;
                    PropagateFuseToActiveGenerators();
                }
                var clue = guarded != null ? Clue(cell.Value, nearCell, cellKey, guarded.IsOpen) : CellClue.None;
                if (cell.Value != clue) cell.Value = clue;
                runningCount = CountRunningActiveGenerators(out _, out _, out _);
                Set(generatorsRunning, runningCount);
                if (fuseInstalled && generatorsRequired.Value > 0 && runningCount >= generatorsRequired.Value && generator != null && !generator.IsPowered)
                    generator.ServerForcePowered();
            }

            bool poweredNow = HuntsSpecimens
                ? runningCount >= generatorsRequired.Value
                : variableFlowActive
                    ? (fuseInstalled && generatorsRequired.Value > 0 && runningCount >= generatorsRequired.Value)
                    : (generator != null && generator.IsPowered);
            bool elevatorOpen = elevator != null && elevator.State is ElevatorState.Open or ElevatorState.Closing;
            if (SurpriseMission.Active != null && SurpriseMission.Active.IsActiveMission)
                SurpriseMission.Active.ServerSetWorldState(poweredNow, elevatorOpen);

            var next = MissionModel.Evaluate(new MissionFacts
            {
                Started = entryConsole.IsActivated && !IntroSequence.IsPlaying,
                FuseCarried = fuse,
                FuseInstalled = fuseInstalled,
                Powered = poweredNow,
                SystemsRestored = systems.All(s => s.IsActivated),
                ExtractionActivated = extractionConsole.IsActivated,
                ElevatorOpen = elevatorOpen,
                Escaped = escaped,
                EveryoneDowned = allDownSince >= 0f && Time.time - allDownSince >= defeatSeconds,
                UseVariableFlow = variableFlowActive,
                LayoutFailed = !layoutValid.Value,
                RedKeycardAcquired = redKeycardAcquired,
                BlackKeycardAcquired = blackKeycardAcquired,
                CredentialAcquired = credentialAcquired,
                ActiveGeneratorsRunning = runningCount,
                RequiredGenerators = generatorsRequired.Value,
                SpecimensRequired = HuntsSpecimens ? SpecimenHunt.Required : 0,
                SpecimensFound = SpecimenHunt.Count(specimenMask.Value),
                SampleMissing = scanner != null && !scanner.IsScanned,
                SurprisePending = surprisePending,
            });
            if (next == stage.Value) return;
            if (MissionModel.IsOver(next)) elapsed.Value = Time.time - startedAt;
            stage.Value = next;
        }

        private void PropagateFuseToActiveGenerators()
        {
            if (generatorCandidates == null) return;
            int mask = activeGeneratorMask.Value;
            for (int i = 0; i < generatorCandidates.Length; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                var g = generatorCandidates[i];
                if (g != null) g.ServerEnableByExternalFuse();
            }
        }

        private int CountRunningActiveGenerators(out int pendingPb, out int pendingP1, out int pendingBasement)
        {
            pendingPb = 0;
            pendingP1 = 0;
            pendingBasement = 0;
            if (generatorCandidates == null) return 0;
            int mask = activeGeneratorMask.Value;
            int count = 0;
            for (int i = 0; i < generatorCandidates.Length; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                var g = generatorCandidates[i];
                if (g == null || !g.IsCandidateActive) continue;
                if (g.IsPowered) count++;
                else if (g.FloorIndex < 0) pendingBasement++;
                else if (g.FloorIndex == 0) pendingPb++;
                else pendingP1++;
            }
            return count;
        }

        /// <summary>Cierra con todos dentro; si alguien sale mientras se cierran las puertas, las vuelve a abrir.</summary>
        private const float CellSight = 4.5f;
        private IGuardedCell guarded;

        private void FindCell()
        {
            foreach (var behaviour in FindObjectsByType<NetworkInteractable>(FindObjectsInactive.Exclude))
                if (behaviour is IGuardedCell found) { guarded = found; return; }
        }

        /// <summary>Está delante del candado, sin una pared por medio.</summary>
        private bool SeesCell(Vector3 feet)
        {
            if (guarded is not Component padlock || cell.Value != CellClue.None) return false;
            Vector3 eyes = feet + Vector3.up * 1.6f, at = padlock.transform.position;
            float far = Vector3.Distance(eyes, at);
            return far <= CellSight && (!Physics.Linecast(eyes, at, out var hit, ~0, QueryTriggerInteraction.Ignore) || far - hit.distance < 0.7f || hit.collider.GetComponentInParent<IVitals>() != null);
        }

        /// <summary>Una vez encontrada no se olvida; la llave puede volver al suelo.</summary>
        internal static CellClue Clue(CellClue known, bool near, bool key, bool open) =>
            open ? CellClue.Open : known == CellClue.None && !near ? CellClue.None : key ? CellClue.KeyInHand : CellClue.Found;

        private void UpdateElevator(bool everyoneInside)
        {
            if (elevator.State == ElevatorState.Open)
            {
                if (!everyoneInside) insideSince = -1f;
                else if (insideSince < 0f)
                {
                    insideSince = Time.time;
                    closesAt.Value = NetworkManager.ServerTime.Time + gatherSeconds;
                }
                else if (Time.time - insideSince >= gatherSeconds)
                {
                    elevator.ServerClose();
                    closesAt.Value = 0d;
                }
                if (insideSince < 0f && closesAt.Value != 0d) closesAt.Value = 0d;
            }
            else if (elevator.State == ElevatorState.Closing)
            {
                if (closesAt.Value != 0d) closesAt.Value = 0d;
                if (!everyoneInside)
                {
                    insideSince = -1f;
                    reopenedAt.Value = NetworkManager.ServerTime.Time;
                    elevator.ServerReopen();
                }
                else if (elevator.ServerDoorsClosed)
                {
                    escaped = true;
                    elevator.ServerDepart();
                    // D-20: cinemática final con quienes iban dentro.
                    if (TryGetComponent(out EscapeSequence escape))
                    {
                        var inside = new System.Collections.Generic.List<ulong>();
                        foreach (var client in NetworkManager.ConnectedClientsList)
                            if (client.PlayerObject != null && elevator.Contains(client.PlayerObject.transform.position)) inside.Add(client.ClientId);
                        escape.ServerPlay(inside);
                    }
                }
            }
        }

        private static void Set(NetworkVariable<int> variable, int value)
        {
            if (variable.Value != value) variable.Value = value;
        }
    }
}
