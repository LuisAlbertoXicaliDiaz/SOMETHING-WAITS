using System;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Cuándo se puede saltar (lógica pura). Perdona una décima: vale pulsar justo antes de tocar suelo o justo después de dejar un borde.
    /// </summary>
    public struct JumpModel
    {
        public const float EarlySeconds = 0.12f, LateSeconds = 0.10f;
        private float asked, offGround, rest;

        /// <summary>En el aire por un salto (no por bajar un escalón).</summary>
        public bool InAir { get; private set; }

        /// <summary>Velocidad de salida (m/s) para subir esa altura.</summary>
        public static float LaunchSpeed(float height, float gravity) => (float)Math.Sqrt(2.0 * Math.Max(0f, height) * Math.Abs(gravity));

        /// <summary>Avanza un paso. Devuelve true en el que hay que despegar.</summary>
        /// <param name="free">Nada se lo impide: ni agachado, ni derribado, ni dormido, ni sin aliento.</param>
        /// <param name="landed">Acaba de caer de un salto.</param>
        public bool Tick(float dt, bool pressed, bool grounded, bool free, float restSeconds, out bool landed)
        {
            landed = InAir && grounded;
            if (landed) { InAir = false; rest = restSeconds; }
            else rest = Math.Max(0f, rest - dt);
            offGround = grounded ? 0f : offGround + dt;
            asked = pressed ? EarlySeconds : Math.Max(0f, asked - dt);
            if (!free) asked = 0f;
            if (asked <= 0f || InAir || rest > 0f || offGround > LateSeconds) return false;
            asked = 0f;
            InAir = true;
            return true;
        }

        public void Clear() => this = default;
    }
}
