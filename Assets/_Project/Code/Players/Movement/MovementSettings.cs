using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Parámetros de movimiento del jugador. Valores PROVISIONALES de prototipo (Fase 1),
    /// no decisiones de v1.0. Se ajustan en pruebas sin tocar la lógica.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Players/Movement Settings", fileName = "MovementSettings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Velocidades (m/s)")]
        [Min(0f)] public float WalkSpeed = 3.2f;
        [Min(0f)] public float RunSpeed = 5.2f;
        [Min(0f)] public float CrouchSpeed = 1.8f;
        [Tooltip("Aceleración hacia la velocidad objetivo (m/s²). Suaviza arranques y paradas.")]
        [Min(0.1f)] public float Acceleration = 14f;

        [Header("Resistencia")]
        [Tooltip("Segundos de carrera continua que vacían la resistencia completa.")]
        [Min(0.1f)] public float StaminaRunSeconds = 7f;
        [Tooltip("Segundos para recuperar la resistencia desde 0 hasta llena.")]
        [Min(0.1f)] public float StaminaFullRecoverySeconds = 8f;
        [Tooltip("Tras agotarse, fracción mínima de resistencia para volver a correr.")]
        [Range(0f, 1f)] public float SprintResumeThreshold = 0.2f;

        [Header("Agacharse")]
        [Min(0.5f)] public float StandingHeight = 1.8f;
        [Min(0.5f)] public float CrouchHeight = 1.1f;
        [Min(0f)] public float EyeOffsetFromTop = 0.15f;
        [Tooltip("Segundos de transición de altura al agacharse o levantarse.")]
        [Min(0.01f)] public float CrouchTransitionSeconds = 0.15f;

        [Header("Saltar")]
        [Tooltip("Altura del salto (m). Por debajo de las barandillas (0,96 la más baja): sirve para subirse a una caja, no para salirse del sitio.")]
        [Range(0f, 0.65f)] public float JumpHeight = 0.55f;
        [Tooltip("Parte del aliento que gasta cada salto.")]
        [Range(0f, 1f)] public float JumpStamina = 0.10f;
        [Tooltip("Descanso tras caer antes de poder saltar otra vez (s).")]
        [Min(0f)] public float JumpRestSeconds = 0.22f;
        [Tooltip("Cuánto se puede cambiar de dirección en el aire, respecto al suelo.")]
        [Range(0f, 1f)] public float AirControl = 0.35f;
        [Tooltip("Ruido al caer, respecto a un paso corriendo. Lo oyen las criaturas.")]
        [Min(0f)] public float LandingNoise = 1.15f;

        /// <summary>Lo que dura en el aire un salto en llano (s).</summary>
        public float JumpSeconds => Mathf.Max(0.1f, 2f * JumpModel.LaunchSpeed(JumpHeight, Gravity) / Mathf.Max(0.1f, -Gravity));

        [Header("Cámara")]
        [Min(0f)] public float LookSensitivity = 0.08f;
        [Range(10f, 89f)] public float MaxPitch = 80f;

        [Header("Física")]
        public float Gravity = -20f;

        [Header("Validación en el host")]
        [Tooltip("Margen sobre la velocidad máxima antes de considerar un movimiento inválido.")]
        [Min(1f)] public float ServerSpeedTolerance = 1.35f;
        [Tooltip("Intervalo de comprobación del host (s).")]
        [Min(0.05f)] public float ServerCheckInterval = 0.25f;
    }
}
