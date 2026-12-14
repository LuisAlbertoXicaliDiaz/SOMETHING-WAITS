using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    public enum ElevatorState : byte
    {
        Away = 0,
        Arriving = 1,
        Open = 2,
        Closing = 3,
        Departed = 4,
    }

    /// <summary>
    /// Ascensor de extracción. Lo ordena la misión en el host; cada equipo anima las puertas a partir del estado.
    /// El host comprueba quién está dentro comparando la posición de cada jugador con el volumen de la cabina.
    /// </summary>
    public sealed class NetworkElevator : NetworkBehaviour
    {
        [SerializeField] private Transform leftLeaf;
        [SerializeField] private Transform rightLeaf;
        [SerializeField] private float slideDistance = 0.95f;
        [SerializeField, Min(0.1f)] private float doorSeconds = 1.6f;
        [SerializeField, Min(0f)] private float arrivalSeconds = 8f;
        [Tooltip("Intervalo de ruido de maquinaria mientras llega el ascensor para atraer criaturas cercanas.")]
        [SerializeField, Min(0.5f)] private float arrivalNoiseInterval = 2.5f;
        [Tooltip("Volumen interior de la cabina, en coordenadas locales.")]
        [SerializeField] private Bounds cabin = new Bounds(new Vector3(0f, 1.2f, 1.7f), new Vector3(3.2f, 2.8f, 2.8f));
        [SerializeField] private AudioSource audioSource;

        private readonly NetworkVariable<ElevatorState> state = new(ElevatorState.Away, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 leftClosed, rightClosed;
        private float openness;
        private float phaseEnds;
        private float nextArrivalNoise;

        public ElevatorState State => state.Value;
        public Bounds Cabin => cabin;
        public float ArrivalSeconds => arrivalSeconds;
        public float DoorSeconds => doorSeconds;

        private void Awake()
        {
            leftClosed = leftLeaf.localPosition;
            rightClosed = rightLeaf.localPosition;
        }

        public override void OnNetworkSpawn()
        {
            state.OnValueChanged += OnStateChanged;
            openness = state.Value == ElevatorState.Open ? 1f : 0f;
            ApplyDoors();
        }

        public override void OnNetworkDespawn() => state.OnValueChanged -= OnStateChanged;

        private void OnStateChanged(ElevatorState previous, ElevatorState current)
        {
            if (audioSource == null) return;
            var clip = current switch
            {
                ElevatorState.Arriving => ProceduralSounds.ElevatorRumble,
                ElevatorState.Open => ProceduralSounds.ElevatorBell,
                ElevatorState.Closing => ProceduralSounds.DoorSlide,
                ElevatorState.Departed => ProceduralSounds.ElevatorRumble,
                _ => null,
            };
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        public void ServerCall()
        {
            if (!IsServer || state.Value != ElevatorState.Away) return;
            state.Value = ElevatorState.Arriving;
            phaseEnds = Time.time + arrivalSeconds;
            nextArrivalNoise = Time.time + arrivalNoiseInterval;
            StimulusService.TryEmit(StimulusType.Machinery, transform.position);
        }

        public void ServerClose()
        {
            if (!IsServer || state.Value != ElevatorState.Open) return;
            state.Value = ElevatorState.Closing;
            phaseEnds = Time.time + doorSeconds;
        }

        public void ServerReopen()
        {
            if (IsServer && state.Value == ElevatorState.Closing) state.Value = ElevatorState.Open;
        }

        public void ServerDepart()
        {
            if (IsServer) state.Value = ElevatorState.Departed;
        }

        /// <summary>Solo host: las puertas ya han terminado de cerrarse.</summary>
        public bool ServerDoorsClosed => state.Value == ElevatorState.Closing && Time.time >= phaseEnds;

        /// <summary>Un punto del mundo (los pies del jugador) está dentro de la cabina.</summary>
        public bool Contains(Vector3 feet) => cabin.Contains(transform.InverseTransformPoint(feet + Vector3.up * 0.5f));

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && state.Value == ElevatorState.Arriving)
            {
                if (Time.time >= phaseEnds)
                {
                    state.Value = ElevatorState.Open;
                    StimulusService.TryEmit(StimulusType.Machinery, transform.position);
                }
                else if (Time.time >= nextArrivalNoise)
                {
                    nextArrivalNoise = Time.time + arrivalNoiseInterval;
                    StimulusService.TryEmit(StimulusType.Machinery, transform.position);
                }
            }

            float target = state.Value == ElevatorState.Open ? 1f : 0f;
            if (Mathf.Approximately(openness, target)) return;
            openness = Mathf.MoveTowards(openness, target, Time.deltaTime / doorSeconds);
            ApplyDoors();
        }

        private void ApplyDoors()
        {
            float offset = Mathf.SmoothStep(0f, slideDistance, openness);
            leftLeaf.localPosition = leftClosed + Vector3.left * offset;
            rightLeaf.localPosition = rightClosed + Vector3.right * offset;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(cabin.center, cabin.size);
        }
    }
}
