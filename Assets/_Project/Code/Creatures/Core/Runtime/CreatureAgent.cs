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
        private const float SenseInterval = 0.1f;

        [SerializeField] private CreatureDefinition definition;
        [Tooltip("Punto desde el que ve y oye.")]
        [SerializeField] private Transform senseOrigin;

        private readonly NetworkVariable<CreatureState> state = new(CreatureState.Roam, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private static readonly List<CreatureAgent> Active = new();

        private NavMeshAgent nav;
        private CreatureSenses senses;
        private Percepts percepts;
        private IReadOnlyList<Vector3> territory = Array.Empty<Vector3>();
        private int seed;
        private float senseTimer;
        private Vector3 requestedGoal = Vector3.positiveInfinity;
        private float stuckFor;
        private NetworkDoor forcing;
        private float forceLeft;

        public static IReadOnlyList<CreatureAgent> All => Active;

        public CreatureState State => state.Value;
        public CreatureDefinition Definition => definition;
        /// <summary>Solo host (depuración y pruebas).</summary>
        public CreatureBrain Brain { get; private set; }
        public CreatureSenses Senses => senses;
        public Percepts LastPercepts => percepts;
        public bool IsForcingDoor => forcing != null;

        /// <summary>En todos los equipos, para animación y sonido.</summary>
        public event Action<CreatureAction> Acted;
        public event Action DoorHit;

        private void Awake()
        {
            nav = GetComponent<NavMeshAgent>();
            nav.enabled = false;
        }

        /// <summary>Solo host, antes de aparecer en la red.</summary>
        public void ServerSetup(IReadOnlyList<Vector3> roamPoints, int randomSeed)
        {
            territory = roamPoints;
            seed = randomSeed;
        }

        public override void OnNetworkSpawn()
        {
            Active.Add(this);
            if (!IsServer) return;
            nav.enabled = true;
            Brain = definition.CreateBrain(territory, seed);
            senses = new CreatureSenses(definition, transform, senseOrigin);
            StimulusService.Emitted += OnStimulus;
        }

        public override void OnNetworkDespawn()
        {
            Active.Remove(this);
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
            if (senseTimer >= SenseInterval)
            {
                percepts = senses.Sense(senseTimer, Brain, HasArrived(senseTimer));
                Brain.Tick(senseTimer, percepts);
                senseTimer = 0f;
                Perform(Brain.TakeAction());
                if (state.Value != Brain.State) state.Value = Brain.State;
            }
            Move(dt);
        }

        // ---------------- Movimiento ----------------

        private void Move(float dt)
        {
            if (UpdateDoor(dt))
            {
                nav.isStopped = true;
                nav.velocity = Vector3.zero;
                return;
            }

            nav.speed = Brain.Speed;
            nav.isStopped = Brain.Speed <= 0.01f;
            if (nav.isStopped) nav.velocity = Vector3.MoveTowards(nav.velocity, Vector3.zero, 14f * dt);
            if (!SameAsRequested())
            {
                requestedGoal = Brain.Goal;
                stuckFor = 0f;
                nav.SetDestination(NavMesh.SamplePosition(requestedGoal, out var hit, 3f, NavMesh.AllAreas) ? hit.position : requestedGoal);
            }
            if (Brain.Facing.HasValue)
            {
                Vector3 to = Brain.Facing.Value - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 320f * dt);
            }
        }

        private bool SameAsRequested() => (Brain.Goal - requestedGoal).sqrMagnitude <= 0.09f;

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
            if (action == CreatureAction.Strike) Brain.OnStrikeResolved(ResolveStrike());
            ActedRpc(action);
        }

        private bool ResolveStrike()
        {
            foreach (var prey in PreyRegistry.All)
            {
                if (prey.PreyId != Brain.TargetId) continue;
                Vector3 to = prey.Feet - transform.position;
                bool reaches = Mathf.Abs(to.y) < 1.5f && new Vector2(to.x, to.z).magnitude <= definition.StrikeReach && senses.CanSee(prey);
                return reaches && prey.ServerHit(transform.position);
            }
            return false;
        }

        [Rpc(SendTo.Everyone)]
        private void ActedRpc(CreatureAction action) => Acted?.Invoke(action);

        [Rpc(SendTo.Everyone)]
        private void DoorHitRpc() => DoorHit?.Invoke();
    }
}
