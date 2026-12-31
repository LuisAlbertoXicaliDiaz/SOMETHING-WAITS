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
    public sealed class CreatureAgent : NetworkBehaviour, IBlocksDoors, IDartTarget, IFeedTarget, ICreatureIdentity
    {
        private const float SenseInterval = 0.1f, StrikeInterval = 0.02f; // al atacar cuenta cada centésima
        /// <summary>Altura máxima de los sentidos al gatear dentro de un conducto (techo a 1,25 m).</summary>
        public const float CrawlSenseHeight = 0.85f;
        private const float CrawlSenseBlend = 0.35f;

        [SerializeField] private CreatureDefinition definition;
        [Tooltip("Punto desde el que ve y oye.")]
        [SerializeField] private Transform senseOrigin;
        [Tooltip("Solo desarrollo: registra cambios discretos de adaptación (nunca por frame).")]
        [SerializeField] private bool logAdaptationEvents;

        /// <summary>Solo desarrollo/pruebas: activa registros discretos de adaptación en todos los agentes.</summary>
        public static bool LogAdaptationDebug { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDebugFlags()
        {
            LogAdaptationDebug = false;
            Active.Clear();
        }

        private readonly NetworkVariable<CreatureState> state = new(CreatureState.Roam, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<bool> inDuct = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Aturdida por un dardo, para el dibujo en todos los equipos: x, y = de dónde vino (horizontal); z, w = inicio y fin (hora del servidor).</summary>
        private readonly NetworkVariable<Vector4> stun = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<Vector4> lair = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private static readonly List<CreatureAgent> Active = new();

        private NavMeshAgent nav;
        private CreatureSenses senses;
        private Percepts percepts;
        private CreatureHabitat habitat = new(null);
        private int seed;
        private float senseTimer;
        private Vector3 restSenseLocalPos;
        private float senseCrawl;
        private Vector3 requestedGoal = Vector3.positiveInfinity;
        private float stuckFor;
        private NetworkDoor forcing;
        private float forceLeft;
        private Renderer[] skin;
        private Collider[] bodies;
        private NetworkGenerator power;
        private bool blocked, doorInWay;
        private IWallDweller wall;
        private float swerve = 1f;
        private float speedScale = 1f;
        private MatchDifficultySettings.Level? difficulty;
        private bool fullStrength;
        private string creatureId;
        private bool unreachableGoal;
        private NavMeshPath interceptProbePath;
        private int lastLoggedLoopCount;
        private int lastLoggedInterceptCount;

        public static IReadOnlyList<CreatureAgent> All => Active;

        public CreatureState State => state.Value;
        /// <summary>Solo host: nota que ha vuelto la luz (pruebas).</summary>
        public bool NoticesPower => percepts.Powered;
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

        /// <summary>Dentro de un conducto agachado (o entrando): va más lenta y repta. Lo calcula cada equipo con el mapa.</summary>
        public bool IsCrawling => MetalCrawlway.Covers(transform.position) || MetalCrawlway.Covers(transform.position + transform.forward * 0.7f);
        /// <summary>Velocidad dentro de un conducto agachado respecto a la normal.</summary>
        public const float CrawlSpeed = 0.55f;

        /// <summary>Zona que ocupa: centro y radio (w). Igual en todos los equipos, para dibujar lo que crece en ella.</summary>
        public Vector4 Lair => lair.Value;

        private void Awake()
        {
            nav = GetComponent<NavMeshAgent>();
            nav.enabled = false;
            interceptProbePath = new NavMeshPath();
            skin = GetComponentsInChildren<Renderer>(true);
            wall = GetComponent<IWallDweller>();
            // Conductos agachados: puede entrar, pero no los toma de paso sin motivo, y dentro repta.
            if (GetComponent<CreatureBodyPose>() == null) gameObject.AddComponent<CreatureBodyPose>();
            bodies = GetComponentsInChildren<Collider>(true);
            if (senseOrigin != null) restSenseLocalPos = senseOrigin.localPosition;
        }

        /// <summary>Solo host: identificador de esta criatura en MatchSetup.Creatures.</summary>
        public void ServerSetCreatureId(string id) => creatureId = id;
        public string CreatureId => creatureId;

        /// <summary>Solo host, antes de aparecer en la red.</summary>
        /// <param name="speedScale">De la dificultad de la partida (1 = normal).</param>
        public void ServerSetup(CreatureHabitat known, int randomSeed, float speedScale = 1f, bool fullStrength = false, MatchDifficultySettings.Level? difficulty = null)
        {
            this.fullStrength = fullStrength;
            habitat = known;
            seed = randomSeed;
            this.speedScale = speedScale;
            this.difficulty = difficulty;
        }

        public override void OnNetworkSpawn()
        {
            Active.Add(this);
            CreaturePresenceRegistry.Add(transform);
            inDuct.OnValueChanged += OnDuct;
            OnDuct(false, inDuct.Value);
            if (!IsServer) return;
            senseCrawl = IsCrawling && !inDuct.Value ? 1f : 0f;
            UpdateSenseHeight(0f);
            nav.enabled = true;
            nav.SetAreaCost(MetalCrawlway.NavArea, MetalCrawlway.NavCost);
            if (InWalls) nav.areaMask &= ~(1 << MetalCrawlway.NavArea); // de los conductos se encarga la pared
            Brain = definition.CreateBrain(habitat, seed);
            if (fullStrength) Brain.StartAtFullStrength();
            if (difficulty.HasValue) Brain.SetDifficulty(difficulty.Value);
            lastLoggedLoopCount = 0;
            lastLoggedInterceptCount = 0;
            senses = new CreatureSenses(definition, transform, senseOrigin);
            StimulusService.Emitted += OnStimulus;
        }

        public override void OnNetworkDespawn()
        {
            Active.Remove(this);
            CreaturePresenceRegistry.Remove(transform);
            inDuct.OnValueChanged -= OnDuct;
            StimulusService.Emitted -= OnStimulus;
            nav.enabled = false;
        }

        private void OnStimulus(Stimulus s)
        {
            if (StimulusService.Instance != null) senses.Hear(s, StimulusService.Instance.Attenuation);
        }

        /// <summary>Vive en la pared y ahora mismo está en ella (D-22).</summary>
        private bool InWalls => wall != null && wall.Active && !wall.IsLoose;

        private float dartedUntil;

        /// <summary>Dormida por un dardo (solo host).</summary>
        public bool IsDarted => Time.time < dartedUntil;

        /// <summary>Un dardo la deja quieta unos segundos: ni piensa, ni anda, ni ataca. Dentro de un conducto no le llega.</summary>
        public bool ServerDart(DartSettings settings)
        {
            if (!ServerStun(settings != null ? settings.CreatureSeconds : 0f)) return false;
            hasDart.Value = true;
            return true;
        }

        // Aturdida por un dardo lo lleva clavado; por un escopetazo, un cepo o una descarga, no.
        private readonly NetworkVariable<bool> hasDart = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public bool HasDart => hasDart.Value;

        /// <summary>La deja quieta <paramref name="seconds"/> segundos (dardo, cortocircuito o cepo). Dentro de un conducto o pared no le llega.</summary>
        public bool ServerStun(float seconds)
        {
            if (!IsServer || seconds <= 0f || inDuct.Value || (InWalls && wall.IsInside)) return false;
            dartedUntil = Mathf.Max(dartedUntil, Time.time + seconds);
            float now = NetworkManager.ServerTime.TimeAsFloat;
            Vector4 was = stun.Value;
            bool still = now < was.w;
            if (!still) hasDart.Value = false;
            Vector3 from = DartComesFrom();
            stun.Value = new Vector4(still ? was.x : from.x, still ? was.y : from.z, still ? was.z : now, Mathf.Max(was.w, now + seconds));
            if (nav.isOnNavMesh) nav.ResetPath();
            nav.velocity = Vector3.zero;
            // Revisión de Antigravity (2026-12-15, punto 3): suelta la puerta que forzaba y olvida el destino pedido,
            // para que al despertar vuelva a calcular el camino en vez de quedarse parada.
            forcing = null;
            forceLeft = 0f;
            requestedGoal = Vector3.positiveInfinity;
            Brain?.OnStunned();
            state.Value = CreatureState.Recover;
            return true;
        }

        public bool IsCalledToEat => IsServer && Brain != null && Brain.IsCalledToEat;
        public bool IsEating => IsCalledToEat && Brain.State == CreatureState.Feed;

        /// <summary>Sirena de comida del Bioterio. No la oye dentro de un conducto o de una pared, ni acude si no hay camino.</summary>
        public bool ServerCallToEat(Vector3 trough, Vector3 facing, float speed, float eatSeconds)
        {
            if (!IsServer || !IsSpawned || Brain == null || inDuct.Value || InWalls || IsDarted || !nav.isOnNavMesh) return false;
            if (!NavMesh.SamplePosition(trough, out var hit, 1.5f, NavMesh.AllAreas) || !nav.CalculatePath(hit.position, interceptProbePath)
                || interceptProbePath.status != NavMeshPathStatus.PathComplete) return false;
            float way = 0f;
            var corners = interceptProbePath.corners;
            for (int i = 1; i < corners.Length; i++) way += Vector3.Distance(corners[i - 1], corners[i]);
            // De sobra para el camino, con sus puertas por forzar.
            if (!Brain.CallToEat(hit.position, facing, speed, eatSeconds, way / (speed * speedScale) * 1.5f + 15f, percepts)) return false;
            forcing = null;
            forceLeft = 0f;
            requestedGoal = Vector3.positiveInfinity;
            return true;
        }

        /// <summary>
        /// Solo dibujo: hacia dónde queda clavado el dardo. Lo más probable es que venga de quien tiene más cerca de frente;
        /// no lo usa ninguna decisión.
        /// </summary>
        private Vector3 DartComesFrom()
        {
            Vector3 best = transform.forward;
            float near = float.PositiveInfinity;
            foreach (var prey in PreyRegistry.All)
            {
                Vector3 to = prey.Feet - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude >= near || to.sqrMagnitude < 0.01f) continue;
                near = to.sqrMagnitude;
                best = to.normalized;
            }
            return best;
        }

        /// <summary>
        /// En todos los equipos: si está aturdida, cuánto lleva, cuánto le queda y de dónde vino el dardo (horizontal).
        /// </summary>
        public bool TryGetStun(out float elapsed, out float left, out Vector3 from)
        {
            Vector4 s = stun.Value;
            float now = IsSpawned ? NetworkManager.ServerTime.TimeAsFloat : 0f;
            elapsed = now - s.z;
            left = s.w - now;
            from = new Vector3(s.x, 0f, s.y);
            return IsSpawned && left > 0f && s.w > 0f;
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || !nav.isOnNavMesh) return;
            float dt = Time.deltaTime;
            UpdateSenseHeight(dt);
            if (IsDarted)
            {
                if (nav.hasPath) nav.ResetPath();
                nav.velocity = Vector3.zero;
                if (state.Value != CreatureState.Recover) state.Value = CreatureState.Recover;
                return;
            }

            senseTimer += dt;
            // Que la miren se comprueba en cada fotograma: reacciona al instante, no en el siguiente turno de pensar.
            bool observed = senses.IsObserved(Brain.IsVeiled, out float observer, out var observerAt);
            bool striking = Brain.State is CreatureState.Attack or CreatureState.Pounce;
            if (striking) Brain.LatencyGrace = Mathf.Min(definition.MaxLatencyGrace, RoundTrip(Brain.TargetId));
            if (senseTimer >= (striking ? StrikeInterval : SenseInterval) || observed != percepts.Observed)
            {
                percepts = inDuct.Value ? senses.Blind() : senses.Sense(senseTimer, Brain, HasArrived(senseTimer), InWalls);
                IncidentSignals.NotifyServerCreatureSample(NetworkObjectId, transform.position, percepts.SeesPrey, !inDuct.Value);
                percepts.Observed = observed;
                percepts.ObserverDistance = observer;
                percepts.ObserverPosition = observerAt;
                percepts.Blocked = blocked;
                percepts.DoorInWay = doorInWay;
                percepts.InWalls = InWalls;
                percepts.WallReach = percepts.InWalls && percepts.SeesPrey && wall.CanReach(percepts.PreyPosition);
                percepts.WallDoor = wall != null && wall.Active && wall.TryGetDoor(out Vector3 door) ? door : null;
                percepts.LaneBlocked = percepts.SeesPrey && IsLaneBlocked(percepts.PreyPosition);
                percepts.PreyBehindDoor = percepts.SeesPrey && IsBehindDoor(percepts.PreyPosition);
                if (power == null || !power.IsFuseHub) power = NetworkGenerator.FindMain(); // la misión puede elegir el panel después
                percepts.Powered = power != null && power.IsPowered;
                Brain.Tick(senseTimer, percepts);
                LogDiscreteAdaptationTransitions();
                senseTimer = 0f;
                Perform(Brain.TakeAction());
                LeavePrints();
                if (state.Value != Brain.State)
                {
                    state.Value = Brain.State;
                    if (Brain.State is CreatureState.Chase or CreatureState.Attack or CreatureState.Pounce)
                        EscapeCreatureTracker.ReportChased(creatureId);
                }
                var zone = Brain.Lair;
                if ((Vector3)zone != (Vector3)lair.Value || Mathf.Abs(zone.w - lair.Value.w) > 0.5f) lair.Value = zone;
            }
            if (!inDuct.Value) Move(dt);
        }

        /// <summary>
        /// Solo host: al gatear en un conducto agachado (techo a 1,25 m), baja el punto desde el que ve y oye
        /// para que los rayos no tropiecen con el techo. Al salir devuelve su altura original guardada en Awake.
        /// No afecta a los clientes porque senseOrigin es un punto lógico usado solo por CreatureSenses en el servidor.
        /// </summary>
        private void UpdateSenseHeight(float dt)
        {
            if (senseOrigin == null) return;
            bool crawling = IsCrawling && !inDuct.Value;
            senseCrawl = Mathf.MoveTowards(senseCrawl, crawling ? 1f : 0f, dt / CrawlSenseBlend);
            float w = Mathf.SmoothStep(0f, 1f, senseCrawl);
            if (senseOrigin.parent == transform)
            {
                Vector3 pos = restSenseLocalPos;
                pos.y = Mathf.Lerp(restSenseLocalPos.y, Mathf.Min(restSenseLocalPos.y, CrawlSenseHeight), w);
                senseOrigin.localPosition = pos;
                return;
            }
            // Trepador: Senses cuelga de ClimberBody.lift; conserva su posición relativa, pero nunca por encima del techo al gatear.
            senseOrigin.localPosition = restSenseLocalPos;
            if (w <= 0f) return;
            float maxWorldY = transform.position.y + CrawlSenseHeight;
            if (senseOrigin.position.y > maxWorldY)
            {
                Vector3 world = senseOrigin.position;
                world.y = Mathf.Lerp(world.y, maxWorldY, w);
                senseOrigin.position = world;
            }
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
            EvictFromBlockedDoorway();
            if (Brain.Rush.HasValue)
            {
                RunStraight(Brain.Rush.Value, dt);
                return;
            }
            blocked = false;
            // Quien no abre puertas y ya va a otro sitio deja el camino viejo: si no, la puerta de antes lo seguiría parando.
            if (!definition.OpensDoors && Brain.State == CreatureState.Retreat && !SameAsRequested()) nav.ResetPath();
            if (UpdateDoor(dt))
            {
                nav.isStopped = true;
                nav.velocity = Vector3.zero;
                return;
            }

            nav.speed = Brain.Speed * speedScale * (IsCrawling ? CrawlSpeed : 1f);
            nav.acceleration = Brain.Acceleration;
            nav.isStopped = Brain.Speed <= 0.01f;
            if (nav.isStopped) nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, Brain.Braking * dt);

            bool patrolLike = Brain.State is CreatureState.Roam or CreatureState.Search or CreatureState.Retreat;
            if (!SameAsRequested())
            {
                requestedGoal = Brain.Goal;
                stuckFor = 0f;
                unreachableGoal = false;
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
                else if (patrolLike)
                {
                    // Si el destino de ronda/búsqueda queda tras una puerta bloqueada (con llave/tarjeta o sin energía),
                    // no camina hasta quedarse pegada a la puerta: descarta el punto y elige otro accesible.
                    bool reachable = sampled &&
                                     nav.CalculatePath(targetPos, interceptProbePath) &&
                                     interceptProbePath.status == NavMeshPathStatus.PathComplete;
                    // Al retirarse no vale quedarse quieta: estaría encima de quien acaba de derribar (D-08).
                    if (!reachable && Brain.State == CreatureState.Retreat) reachable = TryFindRetreat(requestedGoal, out targetPos);
                    if (!reachable)
                    {
                        unreachableGoal = true;
                        nav.ResetPath();
                        return;
                    }
                }

                nav.SetDestination(targetPos);
            }
            else if (patrolLike && !unreachableGoal && !nav.pathPending && nav.hasPath && nav.pathStatus != NavMeshPathStatus.PathComplete)
            {
                // Una puerta se bloqueó mientras iba en camino: recalcula hacia el lado accesible.
                nav.ResetPath();
                if (Brain.State == CreatureState.Retreat) requestedGoal = Vector3.positiveInfinity; // en el siguiente fotograma busca otra salida
                else unreachableGoal = true;
            }

            if (Brain.Facing.HasValue)
            {
                Vector3 to = Brain.Facing.Value - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 320f * dt);
            }
        }

        /// <summary>
        /// La sala a la que quería huir está cerrada: de los puntos de ronda a los que sí puede llegar, el más cercano a esa sala
        /// que la aleje de aquí. Si ninguno la aleja lo bastante, el más lejano.
        /// </summary>
        private bool TryFindRetreat(Vector3 wanted, out Vector3 found)
        {
            const float Away = 10f;
            found = default;
            float best = float.PositiveInfinity;
            foreach (var round in habitat.Rounds)
            {
                float away = Vector3.Distance(round, transform.position);
                float score = away >= Away ? Vector3.Distance(round, wanted) : 1000f - away;
                if (score >= best || !NavMesh.SamplePosition(round, out var hit, 2.5f, NavMesh.AllAreas)) continue;
                if (!nav.CalculatePath(hit.position, interceptProbePath) || interceptProbePath.status != NavMeshPathStatus.PathComplete) continue;
                best = score;
                found = hit.position;
            }
            return !float.IsPositiveInfinity(best);
        }

        /// <summary>
        /// Si una puerta cerrada e infranqueable (tarjeta/herramienta/sin energía) talla el NavMesh sobre el agente,
        /// lo retira suavemente hacia su propio lado accesible sin cruzar nunca la puerta bloqueada.
        /// </summary>
        private void EvictFromBlockedDoorway()
        {
            var doors = NetworkDoor.All;
            for (int i = 0; i < doors.Count; i++)
            {
                var door = doors[i];
                if (door == null || door.IsOpen || door.CreatureCanPass) continue;
                Vector3 local = door.transform.InverseTransformPoint(transform.position);
                if (local.y is < -0.6f or > 2.4f) continue;
                if (local.x < -0.35f || local.x > door.DoorSize.x + 0.35f) continue;
                if (Mathf.Abs(local.z) >= 0.52f) continue;

                float side = Mathf.Abs(local.z) > 0.001f
                    ? Mathf.Sign(local.z)
                    : (Vector3.Dot(transform.forward, door.transform.forward) >= 0f ? -1f : 1f);
                Vector3 doorBase = door.DoorwayCenter;
                doorBase.y = transform.position.y;
                Vector3 desired = doorBase + door.transform.forward * (side * 0.95f);
                if (NavMesh.SamplePosition(desired, out var hit, 1.4f, NavMesh.AllAreas))
                {
                    Vector3 hitLocal = door.transform.InverseTransformPoint(hit.position);
                    if (hitLocal.z * side > 0.25f)
                    {
                        nav.Warp(hit.position);
                        nav.ResetPath();
                        requestedGoal = Vector3.positiveInfinity;
                        unreachableGoal = true;
                    }
                }
            }
        }

        /// <summary>¿Hay algo en el suelo entre ella y ese punto? A una presa arrimada a un mueble se la considera alcanzable.</summary>
        private bool IsLaneBlocked(Vector3 to)
        {
            Vector3 from = transform.position;
            if (NavMesh.SamplePosition(to, out var near, 1.2f, NavMesh.AllAreas)) to = near.position;
            if (NavMesh.Raycast(from, to, out var hit, NavMesh.AllAreas) && Vector3.Distance(hit.position, to) > 1f) return true;
            Vector3 line = to - from;
            line.y = 0f;
            float length = line.magnitude;
            return length > 0.1f && ClosedDoorAhead(from, line / length, length) != null;
        }

        private bool IsBehindDoor(Vector3 to)
        {
            Vector3 line = to - transform.position;
            line.y = 0f;
            float length = line.magnitude;
            return length > 0.1f && ClosedDoorAhead(transform.position, line / length, length) != null;
        }

        private static NetworkDoor ClosedDoorAhead(Vector3 from, Vector3 direction, float reach)
        {
            foreach (var door in NetworkDoor.All)
            {
                if (door == null || door.IsOpen) continue;
                Vector3 to = door.DoorwayCenter - from;
                if (to.y is < -0.5f or > 2.5f) continue;
                to.y = 0f;
                float along = Vector3.Dot(to, direction);
                if (along >= -0.1f && along <= reach && (to - direction * along).magnitude <= door.DoorSize.x * 0.5f + 0.15f) return door;
            }
            return null;
        }

        /// <summary>
        /// Esquiva lo que se pueda rodear sin dejar la embestida (un mueble, una esquina, el roce con una pared): el menor giro
        /// tras el que puede volver a su rumbo. Ante una pared de frente no hay giro que valga y devuelve el rumbo original.
        /// </summary>
        private Vector3 SteerAround(Vector3 from, Vector3 direction)
        {
            const float Look = 1.8f;
            if (!NavMesh.Raycast(from, from + direction * Look, out _, NavMesh.AllAreas)) return direction;
            for (int degrees = 12; degrees <= 60; degrees += 12)
                for (int i = 0; i < 2; i++)
                {
                    float sign = i == 0 ? swerve : -swerve;
                    Vector3 turned = Quaternion.Euler(0f, degrees * sign, 0f) * direction, beside = from + turned * Look;
                    if (NavMesh.Raycast(from, beside, out _, NavMesh.AllAreas) || NavMesh.Raycast(beside, beside + direction, out _, NavMesh.AllAreas)) continue;
                    swerve = sign;
                    return turned;
                }
            return direction;
        }

        /// <summary>Embestida: rodea lo pequeño y frena ante una pared. Contra una puerta cerrada la abre de golpe, pero se queda ahí.</summary>
        private void RunStraight(Vector3 direction, float dt)
        {
            direction.y = 0f;
            direction.Normalize();
            forcing = null;
            nav.isStopped = true;
            nav.velocity = Vector3.zero;
            requestedGoal = Vector3.positiveInfinity;
            if (blocked) return; // ya se ha parado: falta que el cerebro se entere
            Vector3 from = transform.position;
            direction = SteerAround(from, direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 500f * dt);
            // Ve venir la pared y frena, en vez de estamparse.
            const float Braking = 1.5f;
            float speed = Brain.Speed * speedScale;
            if (NavMesh.Raycast(from, from + direction * Braking, out var wall, NavMesh.AllAreas)) speed *= Mathf.Clamp(wall.distance / Braking, 0.3f, 1f);
            blocked = NavMesh.Raycast(from, from + direction * (0.2f + speed * dt), out _, NavMesh.AllAreas);
            var door = ClosedDoorAhead(from, direction, 0.75f);
            if (door != null)
            {
                blocked = true;
                DoorHitRpc();
                if (door.CreatureCanPass && definition.OpensDoors) door.ServerSetOpen(true);
            }
            if (!blocked) nav.Move(direction * (speed * dt));
        }

        /// <summary>Cierra de golpe las puertas cercanas. Nunca sobre alguien: se pueden volver a abrir con normalidad.</summary>
        private void SealDoors()
        {
            foreach (var door in NetworkDoor.All)
            {
                if (door == null) continue;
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
            if (unreachableGoal) return true;
            if (nav.remainingDistance <= 0.7f) return true;
            // Camino imposible (puerta que se cerró, objetivo inalcanzable): cuenta como llegada para no quedarse clavada.
            stuckFor = !nav.isStopped && forcing == null && nav.velocity.magnitude < 0.15f ? stuckFor + dt : 0f;
            return stuckFor > 1.2f;
        }

        /// <summary>Puertas cerradas: se detiene, las golpea y las fuerza. Es la ventaja de cerrar al huir.</summary>
        private float forcedWedge;

        private bool UpdateDoor(float dt)
        {
            doorInWay = false;
            if (InWalls) return false; // pasa por la pared, no por la puerta
            if (forcing != null)
            {
                if (Brain.State == CreatureState.Frozen) return true;
                if (forcing.IsOpen || !forcing.CreatureCanPass)
                {
                    forcing = null;
                    return false;
                }
                // La cuña se puede poner o quitar mientras ya empuja: cuenta la que hay ahora, no la que había al empezar.
                if (forcedWedge != forcing.WedgeExtraSeconds)
                {
                    forceLeft += forcing.WedgeExtraSeconds - forcedWedge;
                    forcedWedge = forcing.WedgeExtraSeconds;
                }
                float before = forceLeft;
                forceLeft -= dt;
                if (Mathf.FloorToInt(before / 0.65f) != Mathf.FloorToInt(forceLeft / 0.65f)) DoorHitRpc();
                if (forceLeft > 0f) return true;
                forcing.ServerSetOpen(true);
                forcing = null;
                requestedGoal = Vector3.positiveInfinity; // el camino se calculó con la puerta cerrada
                return false;
            }

            if (Brain.Speed <= 0.01f || !nav.hasPath) return false;
            Vector3 heading = nav.steeringTarget - transform.position;
            heading.y = 0f;
            if (heading.sqrMagnitude < 0.0025f) return false;
            heading.Normalize();
            foreach (var door in NetworkDoor.All)
            {
                if (door == null || door.IsOpen || !door.CreatureCanPass) continue;
                Vector3 to = door.DoorwayCenter - transform.position;
                if (to.y is < -0.5f or > 2.5f) continue; // en otra planta
                to.y = 0f;
                float ahead = Vector3.Dot(to, heading);
                if (ahead < -0.1f || ahead > 1.35f || (to - heading * ahead).magnitude > door.DoorSize.x * 0.5f + 0.1f) continue;
                if (!definition.OpensDoors)
                {
                    doorInWay = true;
                    return true;
                }
                forcing = door;
                bool chasing = Brain.State is CreatureState.Chase or CreatureState.Track;
                // Al retirarse las atraviesa casi sin pararse: no debe quedarse junto a quien acaba de derribar.
                forceLeft = (Brain.State == CreatureState.Retreat ? definition.DoorSecondsRetreating : chasing ? definition.DoorSecondsChasing : definition.DoorSecondsCalm) + door.WedgeExtraSeconds;
                forcedWedge = door.WedgeExtraSeconds;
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
            if (action == CreatureAction.Scratch) ScratchHideout();
            if (action == CreatureAction.Strike) Brain.OnStrikeResolved(ResolveStrike());
            ActedRpc(action);
        }

        /// <summary>El arañazo queda en el mueble, para todos y toda la partida.</summary>
        private void ScratchHideout()
        {
            HidingSpot spot = null;
            float near = 1.5f;
            foreach (var s in HidingSpot.All)
            {
                float away = Vector3.Distance(s.ExitPosition, Brain.MarkAt);
                if (away >= near) continue;
                near = away;
                spot = s;
            }
            if (spot == null) return;
            spot.ServerScratch();
            Brain.FaceHideout(spot.transform.position);
        }

        private const float PrintSpacing = 0.6f, PrintReach = 10f;
        private Vector3 lastPrint;

        /// <summary>Camino de una emboscada deja huellas a la vista: es lo que la delata.</summary>
        private void LeavePrints()
        {
            if (!Brain.LeavesPrints || inDuct.Value || InWalls) return;
            Vector3 at = transform.position, step = at - lastPrint, left = Brain.Patterns.AmbushAt - at;
            step.y = left.y = 0f;
            if (left.magnitude > PrintReach || step.magnitude < PrintSpacing) return;
            lastPrint = at;
            byte kind = byte.MaxValue;
            for (int i = 0; i < MatchSetup.Creatures.Length; i++)
                if (string.Equals(MatchSetup.Creatures[i].Id, creatureId, StringComparison.OrdinalIgnoreCase)) kind = (byte)i;
            PrintRpc(at, transform.eulerAngles.y, kind);
        }

        [Rpc(SendTo.Everyone)]
        private void PrintRpc(Vector3 at, float yaw, byte kind) => CreatureMarks.LeavePrint(at, yaw, kind);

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
                bool reaches = Mathf.Abs(to.y) < 1.5f && (InWalls ? wall.Hits(prey.Feet) : new Vector2(to.x, to.z).magnitude <= definition.StrikeReach) && (Brain.Unmasked == prey.PreyId || senses.CanSee(prey));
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
