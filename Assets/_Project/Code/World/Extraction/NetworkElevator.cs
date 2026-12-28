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
    /// La salida. En el laboratorio, un ascensor. En el bosque (usuario, 2026-12-26: «que no sea escapar en un ascensor»), la camioneta en la que
    /// llegó el equipo: con las mismas fases, en vez de llegar una cabina se levanta la barrera de la carretera, y «dentro» es estar junto a ella.
    /// Lo ordena la misión en el host; cada equipo anima las puertas o la barrera a partir del estado.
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
        [Header("Aviso de huida (propuesta 001 §7.3)")]
        [SerializeField] private Light[] beacons = System.Array.Empty<Light>();
        [SerializeField] private AudioSource siren;
        [Header("Salida por carretera (bosque)")]
        [Tooltip("Pluma de la barrera, con el origen en su eje. Si la hay, no hay puertas: se levanta mientras «llega».")]
        [SerializeField] private Transform barrier;
        [SerializeField, Range(0f, 90f)] private float barrierAngle = 80f;

        private readonly NetworkVariable<ElevatorState> state = new(ElevatorState.Away, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>Hora del servidor a la que acaba la fase en curso (llegada o cierre de puertas): para la cuenta atrás de todos.</summary>
        private readonly NetworkVariable<double> phaseEndsAt = new(0d, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 leftClosed, rightClosed;
        private Quaternion barrierRest;
        private float openness;
        private float phaseEnds;
        private float nextArrivalNoise;

        public ElevatorState State => state.Value;
        /// <summary>Se sale por la carretera, no en una cabina.</summary>
        public bool ByRoad => barrier != null;
        public Bounds Cabin => cabin;
        public float ArrivalSeconds => arrivalSeconds;
        public float DoorSeconds => doorSeconds;

        /// <summary>Segundos que faltan para que llegue (Arriving) o para que acaben de cerrarse las puertas (Closing); 0 en otro caso.</summary>
        public float SecondsLeft
        {
            get
            {
                if (!IsSpawned || state.Value is not (ElevatorState.Arriving or ElevatorState.Closing)) return 0f;
                return Mathf.Max(0f, (float)(phaseEndsAt.Value - NetworkManager.ServerTime.Time));
            }
        }
        /// <summary>En este equipo suena la sirena y giran las balizas.</summary>
        public bool AlarmOn { get; private set; }
        private float beaconFull;

        private void Awake()
        {
            if (leftLeaf != null) leftClosed = leftLeaf.localPosition;
            if (rightLeaf != null) rightClosed = rightLeaf.localPosition;
            if (barrier != null) barrierRest = barrier.localRotation;
            if (beacons.Length > 0 && beacons[0] != null) beaconFull = beacons[0].intensity;
        }

        public override void OnNetworkSpawn()
        {
            state.OnValueChanged += OnStateChanged;
            openness = Openness;
            ApplyDoors();
        }

        public override void OnNetworkDespawn() => state.OnValueChanged -= OnStateChanged;

        private void OnStateChanged(ElevatorState previous, ElevatorState current)
        {
            if (audioSource == null) return;
            var clip = ByRoad ? current switch
            {
                ElevatorState.Arriving => ProceduralSounds.Thunk,
                ElevatorState.Open when previous == ElevatorState.Arriving => ProceduralSounds.MetalPanelHit,
                ElevatorState.Closing => SoundFiles.Get("camioneta_intento"),
                _ => null,
            } : current switch
            {
                ElevatorState.Arriving => SoundFiles.Get("ascensor_llega"), // 20 s: frena justo al abrir
                ElevatorState.Open => SoundFiles.Get("ascensor_puertas"),
                ElevatorState.Closing => SoundFiles.Get("ascensor_puertas"),
                ElevatorState.Departed => SoundFiles.Get("ascensor_sube"),
                _ => null,
            };
            if (clip != null) audioSource.PlayOneShot(clip);
            if (!ByRoad && current == ElevatorState.Open) audioSource.PlayOneShot(SoundFiles.Get("ascensor_campana"));
            string subtitle = ByRoad ? current switch
            {
                ElevatorState.Arriving => "Timbre de la barrera",
                ElevatorState.Open when previous == ElevatorState.Arriving => "Barrera levantada",
                ElevatorState.Closing => "La camioneta no termina de arrancar",
                _ => null,
            } : current switch
            {
                ElevatorState.Arriving => "Ascensor en marcha",
                ElevatorState.Open => "Campana del ascensor",
                ElevatorState.Closing => "Puertas del ascensor",
                ElevatorState.Departed => "Ascensor en marcha",
                _ => null,
            };
            if (subtitle != null) SoundSubtitles.ReportSpatial(subtitle, transform.position, audioSource != null ? audioSource.maxDistance : 28f);
        }

        public void ServerCall()
        {
            if (!IsServer || state.Value != ElevatorState.Away) return;
            state.Value = ElevatorState.Arriving;
            phaseEnds = Time.time + arrivalSeconds;
            phaseEndsAt.Value = NetworkManager.ServerTime.Time + arrivalSeconds;
            nextArrivalNoise = Time.time + arrivalNoiseInterval;
            StimulusService.TryEmit(StimulusType.Machinery, transform.position);
        }

        public void ServerClose()
        {
            if (!IsServer || state.Value != ElevatorState.Open) return;
            state.Value = ElevatorState.Closing;
            phaseEnds = Time.time + doorSeconds;
            phaseEndsAt.Value = NetworkManager.ServerTime.Time + doorSeconds;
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

            UpdateAlarm();
            float target = Openness;
            if (Mathf.Approximately(openness, target)) return;
            openness = Mathf.MoveTowards(openness, target, Time.deltaTime / doorSeconds);
            ApplyDoors();
        }

        /// <summary>Cuánto deberían estar abiertas las puertas, o levantada la barrera, que sube despacio mientras suena el timbre.</summary>
        private float Openness => !ByRoad ? state.Value == ElevatorState.Open ? 1f : 0f
            : state.Value == ElevatorState.Away ? 0f
            : state.Value == ElevatorState.Arriving ? Mathf.InverseLerp(arrivalSeconds * 0.8f, 0f, SecondsLeft)
            : 1f;

        /// <summary>Solo presentación, en todos los equipos. El ruido que oyen las criaturas es el de la maquinaria, aparte.</summary>
        private void UpdateAlarm()
        {
            bool coming = state.Value == ElevatorState.Arriving, flashing = coming || state.Value is ElevatorState.Open or ElevatorState.Closing;
            AlarmOn = coming;
            if (siren != null && siren.isPlaying != coming)
            {
                if (!coming) siren.Stop();
                else
                {
                    siren.clip = ByRoad ? SoundFiles.Get("barrera_timbre") : ProceduralSounds.Siren;
                    siren.Play();
                }
            }
            for (int i = 0; i < beacons.Length; i++)
            {
                if (beacons[i] == null) continue;
                if (beacons[i].gameObject.activeSelf != flashing) beacons[i].gameObject.SetActive(flashing);
                if (flashing) beacons[i].intensity = beaconFull * (0.15f + 0.85f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * 5f + i * Mathf.PI), 2f)); // menos de una vuelta por segundo
            }
        }

        private void ApplyDoors()
        {
            if (barrier != null) barrier.localRotation = barrierRest * Quaternion.Euler(0f, 0f, -barrierAngle * Mathf.SmoothStep(0f, 1f, openness));
            float offset = Mathf.SmoothStep(0f, slideDistance, openness);
            if (leftLeaf == null || rightLeaf == null) return;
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
