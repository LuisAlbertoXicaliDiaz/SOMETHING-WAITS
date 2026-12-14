using System;
using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Cuerpo de una criatura en la partida. Solo el host percibe, decide y mueve; los clientes reciben posición
    /// (NetworkTransform) y estado, y con eso la dibujan. Ningún cliente puede ordenarle nada.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CreatureAgent : NetworkBehaviour, IBlocksDoors
    {
        private const float SenseInterval = 0.1f, StrikeInterval = 0.02f; // al atacar cuenta cada centésima

        [SerializeField] private CreatureDefinition definition;
        [Tooltip("Punto desde el que ve y oye.")]
        [SerializeField] private Transform senseOrigin;
        [Tooltip("Solo desarrollo: registra cambios discretos de adaptación (nunca por frame).")]
        [SerializeField] private bool logAdaptationEvents;

        /// <summary>Solo desarrollo/pruebas: activa registros discretos de adaptación en todos los agentes.</summary>
        public static bool LogAdaptationDebug { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDebugFlags() => LogAdaptationDebug = false;

        private readonly NetworkVariable<CreatureState> state = new(CreatureState.Roam, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<bool> inDuct = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<Vector4> lair = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private static readonly List<CreatureAgent> Active = new();

        private NavMeshAgent nav;
        private CreatureSenses senses;
        private Percepts percepts;
        private CreatureHabitat habitat = new(null);
        private int seed;
        private float senseTimer;
        private Vector3 requestedGoal = Vector3.positiveInfinity;
        private float stuckFor;
        private NetworkDoor forcing;
        private float forceLeft;
        private Renderer[] skin;
        private Collider[] bodies;
        private NetworkGenerator power;
        private bool blocked;
        private NavMeshPath interceptProbePath;
        private int lastLoggedLoopCount;
        private int lastLoggedInterceptCount;

        public static IReadOnlyList<CreatureAgent> All => Active;

        public CreatureState State => state.Value;
        public CreatureDefinition Definition => definition;
        /// <summary>Solo host (depuración y pruebas).</summary>
        public CreatureBrain Brain { get; private set; }
        public CreatureSenses Senses => senses;
        public Percepts LastPercepts => percepts;
        /// <summary>Solo host, en pruebas: lo que notaría ahora mismo.</summary>
        public bool IsObservedNow => senses.IsObserved(Brain.IsVeiled, out _);
        public bool IsForcingDoor => forcing != null;
        /// <summary>Solo host (depuración y pruebas): estado actual de adaptación y aceptación en NavMesh.</summary>
        public AdaptationTelemetry AdaptationStatus => Brain?.Adaptation != null ? Brain.Adaptation.GetTelemetry() : default;

        /// <summary>En todos los equipos, para animación y sonido.</summary>
        public event Action<CreatureAction> Acted;
        public event Action DoorHit;
        /// <summary>Se la oye dentro de los conductos, en este punto.</summary>
        public event Action<Vector3> DuctNoise;
        /// <summary>Viaja por los conductos: no se la ve ni se la puede tocar. Igual en todos los equipos.</summary>
        public bool IsInDuct => inDuct.Value;

        /// <summary>Zona que ocupa: centro y radio (w). Igual en todos los equipos, para dibujar lo que crece en ella.</summary>
        public Vector4 Lair => lair.Value;

        private void Awake()
        {
            nav = GetComponent<NavMeshAgent>();
            nav.enabled = false;
            interceptProbePath = new NavMeshPath();
            skin = GetComponentsInChildren<Renderer>(true);
            bodies = GetComponentsInChildren<Collider>(true);
        }

        /// <summary>Solo host, antes de aparecer en la red.</summary>
        public void ServerSetup(CreatureHabitat known, int randomSeed)
        {
            habitat = known;
            seed = randomSeed;
        }

        public override void OnNetworkSpawn()
        {
            Active.Add(this);
            inDuct.OnValueChanged += OnDuct;
            OnDuct(false, inDuct.Value);
            if (!IsServer) return;
            nav.enabled = true;
            Brain = definition.CreateBrain(habitat, seed);
            lastLoggedLoopCount = 0;
            lastLoggedInterceptCount = 0;
            senses = new CreatureSenses(definition, transform, senseOrigin);
            power = FindAnyObjectByType<NetworkGenerator>();
            StimulusService.Emitted += OnStimulus;
        }

        public override void OnNetworkDespawn()
        {
            Active.Remove(this);
            inDuct.OnValueChanged -= OnDuct;
            StimulusService.Emitted -= OnStimulus;
            nav.enabled = false;
        }

        private void OnStimulus(Stimulus s)
        {
            if (StimulusService.Instance != null) senses.Hear(s, StimulusService.Instance.Attenuation);
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || !nav.isOnNavMesh) return;
            float dt = Time.deltaTime;

            senseTimer += dt;
            // Que la miren se comprueba en cada fotograma: reacciona al instante, no en el siguiente turno de pensar.
            bool observed = senses.IsObserved(Brain.IsVeiled, out float observer);
            bool striking = Brain.State is CreatureState.Attack or CreatureState.Pounce;
            if (striking) Brain.LatencyGrace = Mathf.Min(definition.MaxLatencyGrace, RoundTrip(Brain.TargetId));
            if (senseTimer >= (striking ? StrikeInterval : SenseInterval) || observed != percepts.Observed)
            {
                percepts = inDuct.Value ? senses.Blind() : senses.Sense(senseTimer, Brain, HasArrived(senseTimer));
                percepts.Observed = observed;
                percepts.ObserverDistance = observer;
                percepts.Blocked = blocked;
                percepts.Powered = power != null && power.IsPowered;
                Brain.Tick(senseTimer, percepts);
                LogDiscreteAdaptationTransitions();
                senseTimer = 0f;
                Perform(Brain.TakeAction());
                if (state.Value != Brain.State) state.Value = Brain.State;
                var zone = Brain.Lair;
                if ((Vector3)zone != (Vector3)lair.Value || Mathf.Abs(zone.w - lair.Value.w) > 0.5f) lair.Value = zone;
            }
            if (!inDuct.Value) Move(dt);
        }

        private void OnDuct(bool previous, bool current)
        {
            foreach (var r in skin) if (r != null) r.forceRenderingOff = current;
            foreach (var c in bodies) if (c != null) c.enabled = !current;
        }

        /// <summary>Dentro: se queda donde entró, invisible. Fuera: aparece en la rejilla elegida.</summary>
        private void Travel(bool entering)
        {
            if (!entering)
            {
                nav.Warp(NavMesh.SamplePosition(Brain.DuctExit, out var hit, 2f, NavMesh.AllAreas) ? hit.position : Brain.DuctExit);
                GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(transform.position, transform.rotation, transform.localScale);
                requestedGoal = Vector3.positiveInfinity;
            }
            nav.isStopped = true;
            nav.velocity = Vector3.zero;
            inDuct.Value = entering;
        }

        // ---------------- Movimiento ----------------

        private void Move(float dt)
        {
            if (Brain.Rush.HasValue)
            {
                RunStraight(Brain.Rush.Value, dt);
                return;
            }
            blocked = false;
            if (UpdateDoor(dt))
            {
                nav.isStopped = true;
                nav.velocity = Vector3.zero;
                return;
            }

            nav.speed = Brain.Speed;
            nav.acceleration = Brain.Acceleration;
            nav.isStopped = Brain.Speed <= 0.01f;
            if (nav.isStopped) nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, Brain.Braking * dt);
            if (!SameAsRequested())
            {
                requestedGoal = Brain.Goal;
                stuckFor = 0f;
                bool sampled = NavMesh.SamplePosition(requestedGoal, out var hit, 2.5f, NavMesh.AllAreas);
                Vector3 targetPos = sampled ? hit.position : requestedGoal;

                if (Brain.Adaptation != null && Brain.Adaptation.IsIntercepting)
                {
                    bool pathOk = sampled &&
                                  nav.CalculatePath(targetPos, interceptProbePath) &&
                                  interceptProbePath.status == NavMeshPathStatus.PathComplete;
                    Brain.Adaptation.ReportInterceptNavigation(targetPos, pathOk);
                    if (LogAdaptationDebug || logAdaptationEvents)
                    {
                        var t = Brain.Adaptation.GetTelemetry();
                        Debug.Log($"[Adaptation:{name}] Corte destino={targetPos} aceptado={pathOk} vueltas={t.ObservedLoops} conf={t.LoopConfidence:0.00}");
                    }
                    if (!pathOk)
                    {
                        // Si el destino de corte no es alcanzable por NavMesh, evita bloquear al agente.
                        requestedGoal = Vector3.positiveInfinity;
                        return;
                    }
                }

                nav.SetDestination(targetPos);
            }
            if (Brain.Facing.HasValue)
            {
                Vector3 to = Brain.Facing.Value - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 320f * dt);
            }
        }

        /// <summary>Embestida: no rodea nada. Contra una puerta cerrada la abre de golpe, pero se queda ahí.</summary>
        private void RunStraight(Vector3 direction, float dt)
        {
            direction.y = 0f;
            direction.Normalize();
            forcing = null;
            nav.isStopped = true;
            nav.velocity = Vector3.zero;
            requestedGoal = Vector3.positiveInfinity;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 500f * dt);
            if (blocked) return; // ya ha chocado: falta que el cerebro se entere
            Vector3 from = transform.position, ahead = from + direction * (0.35f + Brain.Speed * dt);
            blocked = NavMesh.Raycast(from, ahead, out _, NavMesh.AllAreas);
            foreach (var door in NetworkDoor.All)
            {
                if (door.IsOpen) continue;
                Vector3 to = door.DoorwayCenter - from;
                if (to.y is < -0.5f or > 2.5f) continue;
                to.y = 0f;
                float along = Vector3.Dot(to, direction);
                if (along < -0.1f || along > 0.75f || (to - direction * along).magnitude > door.DoorSize.x * 0.5f + 0.15f) continue;
                blocked = true;
                DoorHitRpc();
                if (door.CreatureCanPass) door.ServerSetOpen(true);
            }
            if (!blocked) nav.Move(direction * (Brain.Speed * dt));
        }

        /// <summary>Cierra de golpe las puertas cercanas. Nunca sobre alguien: se pueden volver a abrir con normalidad.</summary>
        private void SealDoors()
        {
            foreach (var door in NetworkDoor.All)
            {
                Vector3 to = door.DoorwayCenter - transform.position;
                if (!door.IsOpen || !door.CreatureCanClose || Mathf.Abs(to.y) > 2.5f || new Vector2(to.x, to.z).magnitude > definition.SealRadius || door.IsDoorwayOccupied()) continue;
                door.ServerSetOpen(false);
            }
        }

        private bool SameAsRequested() => (Brain.Goal - requestedGoal).sqrMagnitude <= 0.09f;

        private void LogDiscreteAdaptationTransitions()
        {
            if ((!LogAdaptationDebug && !logAdaptationEvents) || Brain?.Adaptation == null) return;
            var a = Brain.Adaptation;
            if (a.ObservedLoopCount != lastLoggedLoopCount)
            {
                lastLoggedLoopCount = a.ObservedLoopCount;
                Debug.Log($"[Adaptation:{name}] Circuito detectado #{a.ObservedLoopCount} conf={a.LoopConfidence:0.00} centro={a.LoopCenter} radio={a.LoopRadius:0.0}m");
            }
            if (a.InterceptActivations != lastLoggedInterceptCount)
            {
                lastLoggedInterceptCount = a.InterceptActivations;
                Debug.Log($"[Adaptation:{name}] Intento de corte #{a.InterceptActivations} destino={a.ActiveInterceptGoal} ({a.LastEvent})");
            }
        }

        private bool HasArrived(float dt)
        {
            if (!SameAsRequested() || nav.pathPending) return false;
            if (nav.remainingDistance <= 0.7f) return true;
            // Camino imposible (puerta que se cerró, objetivo inalcanzable): cuenta como llegada para no quedarse clavada.
            stuckFor = !nav.isStopped && forcing == null && nav.velocity.magnitude < 0.15f ? stuckFor + dt : 0f;
            return stuckFor > 1.2f;
        }

        /// <summary>Puertas cerradas: se detiene, las golpea y las fuerza. Es la ventaja de cerrar al huir.</summary>
        private bool UpdateDoor(float dt)
        {
            if (forcing != null)
            {
                if (Brain.State == CreatureState.Frozen) return true;
                if (forcing.IsOpen || !forcing.CreatureCanPass)
                {
                    forcing = null;
                    return false;
                }
                float before = forceLeft;
                forceLeft -= dt;
                if (Mathf.FloorToInt(before / 0.65f) != Mathf.FloorToInt(forceLeft / 0.65f)) DoorHitRpc();
                if (forceLeft > 0f) return true;
                forcing.ServerSetOpen(true);
                forcing = null;
                return false;
            }

            if (Brain.Speed <= 0.01f || !nav.hasPath) return false;
            Vector3 heading = nav.steeringTarget - transform.position;
            heading.y = 0f;
            if (heading.sqrMagnitude < 0.0025f) return false;
            heading.Normalize();
            foreach (var door in NetworkDoor.All)
            {
                if (door.IsOpen || !door.CreatureCanPass) continue;
                Vector3 to = door.DoorwayCenter - transform.position;
                if (to.y is < -0.5f or > 2.5f) continue; // en otra planta
                to.y = 0f;
                float ahead = Vector3.Dot(to, heading);
                if (ahead < -0.1f || ahead > 1.35f || (to - heading * ahead).magnitude > door.DoorSize.x * 0.5f + 0.1f) continue;
                forcing = door;
                bool chasing = Brain.State is CreatureState.Chase or CreatureState.Track;
                // Al retirarse las atraviesa casi sin pararse: no debe quedarse junto a quien acaba de derribar.
                forceLeft = Brain.State == CreatureState.Retreat ? definition.DoorSecondsRetreating : chasing ? definition.DoorSecondsChasing : definition.DoorSecondsCalm;
                DoorHitRpc();
                return true;
            }
            return false;
        }

        // ---------------- Acciones ----------------

        private void Perform(CreatureAction action)
        {
            if (action == CreatureAction.None) return;
            if (action is CreatureAction.EnterDuct or CreatureAction.ExitDuct) Travel(action == CreatureAction.EnterDuct);
            if (action == CreatureAction.DuctNoise)
            {
                DuctNoiseRpc(Brain.DuctExit);
                return;
            }
            if (action == CreatureAction.SealDoors) SealDoors();
            if (action == CreatureAction.Strike) Brain.OnStrikeResolved(ResolveStrike());
            ActedRpc(action);
        }

        /// <summary>Ida y vuelta hasta esa persona, en segundos. El propio host no tiene.</summary>
        private float RoundTrip(ulong client)
        {
            if (client == NetworkManager.ServerClientId || !NetworkManager.ConnectedClients.ContainsKey(client)) return 0f;
            return NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(client) / 1000f;
        }

        private bool ResolveStrike()
        {
            foreach (var prey in PreyRegistry.All)
            {
                if (prey.PreyId != Brain.TargetId) continue;
                Vector3 to = prey.Feet - transform.position;
                bool reaches = Mathf.Abs(to.y) < 1.5f && new Vector2(to.x, to.z).magnitude <= definition.StrikeReach && (Brain.Unmasked == prey.PreyId || senses.CanSee(prey));
                return reaches && prey.ServerHit(transform.position);
            }
            return false;
        }

        [Rpc(SendTo.Everyone)]
        private void ActedRpc(CreatureAction action) => Acted?.Invoke(action);

        [Rpc(SendTo.Everyone)]
        private void DuctNoiseRpc(Vector3 at) => DuctNoise?.Invoke(at);

        [Rpc(SendTo.Everyone)]
        private void DoorHitRpc() => DoorHit?.Invoke();
    }
}
