using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Validación del host sobre el movimiento que reporta el propietario (lógica pura).
    /// Solo comprueba desplazamiento horizontal: la caída vertical está permitida.
    /// </summary>
    public static class MovementValidator
    {
        /// <summary>Margen absoluto (m) para absorber jitter de red e interpolación.</summary>
        public const float AbsoluteSlack = 0.35f;

        public static bool IsPlausible(Vector3 from, Vector3 to, float deltaTime, float maxSpeed, float tolerance)
        {
            if (deltaTime <= 0f) return true;
            Vector3 delta = to - from;
            delta.y = 0f;
            float allowed = maxSpeed * tolerance * deltaTime + AbsoluteSlack;
            return delta.magnitude <= allowed;
        }
    }
}
