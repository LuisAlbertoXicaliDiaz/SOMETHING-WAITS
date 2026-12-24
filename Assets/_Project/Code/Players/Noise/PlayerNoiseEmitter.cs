using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Solo en el host: genera estímulos de pasos (caminar, agachado, correr) para cada jugador
    /// a partir de su movimiento observado (posición replicada y estado de agachado).
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerNoiseEmitter : NetworkBehaviour
    {
        private const float SpeedSmoothing = 10f;

        private PlayerMotor motor;
        private Vector3 lastPosition;
        private float smoothedSpeed;
        private float stepTimer;

        /// <summary>Velocidad horizontal que observa el host (depuración y pruebas).</summary>
        public float ObservedSpeed => smoothedSpeed;
        public StimulusType? CurrentStep { get; private set; }

        private void Awake() => motor = GetComponent<PlayerMotor>();

        public override void OnNetworkSpawn()
        {
            lastPosition = transform.position;
            smoothedSpeed = 0f;
            stepTimer = 0f;
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            delta.y = 0f;
            float instant = delta.magnitude / dt;
            // Los saltos imposibles los corrige ServerMovementGuard; aquí no cuentan como pasos.
            if (instant > MovementModel.MaxLegalSpeed(motor.Settings) * 3f) instant = 0f;
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, instant, 1f - Mathf.Exp(-SpeedSmoothing * dt));

            var service = StimulusService.Instance;
            if (service == null || service.Settings == null) return;

            CurrentStep = FootstepClassifier.Classify(smoothedSpeed, motor.IsCrouching, motor.Settings, service.Settings);
            if (CurrentStep == null)
            {
                stepTimer = 0f;
                return;
            }

            stepTimer += dt;
            float interval = FootstepClassifier.IntervalOf(CurrentStep.Value, service.Settings);
            if (stepTimer >= interval)
            {
                stepTimer -= interval;
                // Sobre agua inundada (Parte 4): andar hace más ruido y correr mucho más; agachado, poco.
                float waterFactor = 1f;
                bool inWater = FloodedWaterZone.TryGetStepFactor(transform.position, CurrentStep.Value, out waterFactor);
                // Sobre cristales o latas se oye lo más fuerte de los dos: el paso o los restos.
                float quiet = RoleTraits.Of(this).StepNoise;
                var debris = NoisyGround.At(transform.position);
                float factor = service.Settings.DebrisFactor(CurrentStep.Value);
                if (debris != null && service.IntensityOf(debris.Stimulus) * factor > service.IntensityOf(CurrentStep.Value) * waterFactor * quiet)
                    StimulusService.TryEmit(debris.Stimulus, transform.position, OwnerClientId, factor);
                else if (inWater)
                    StimulusService.TryEmit(CurrentStep.Value, transform.position, OwnerClientId, waterFactor * quiet);
                else
                    StimulusService.TryEmit(CurrentStep.Value, transform.position, OwnerClientId, quiet);
            }
        }
    }
}
