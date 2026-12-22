namespace SomethingWaits.Players
{
    /// <summary>
    /// Lógica pura de agacharse con un toque (Fase 1).
    /// - Apagada por defecto: usa pulsación mantenida normal.
    /// - Encendida: alterna con un toque; correr levanta al jugador; se limpia al derribo, escondite,
    ///   reaparición o menú; bajo techo bajo (<paramref name="canStandUp"/> = false) nunca te levanta.
    /// </summary>
    public struct CrouchToggleModel
    {
        public bool IsLatched { get; private set; }

        public void Clear() => IsLatched = false;

        public bool Resolve(
            bool toggleMode,
            bool crouchPressedThisFrame,
            bool crouchHeld,
            bool sprintRequested,
            bool blockedOrMenu,
            bool isDownedOrDead,
            bool isHidden,
            bool canStandUp)
        {
            if (!toggleMode)
            {
                IsLatched = false;
                return crouchHeld;
            }

            if (blockedOrMenu || isDownedOrDead || isHidden)
            {
                IsLatched = false;
                return false;
            }

            if (crouchPressedThisFrame)
            {
                if (!IsLatched) IsLatched = true;
                else if (canStandUp) IsLatched = false;
            }

            if (sprintRequested && IsLatched && canStandUp)
            {
                IsLatched = false;
            }

            return IsLatched;
        }
    }
}
