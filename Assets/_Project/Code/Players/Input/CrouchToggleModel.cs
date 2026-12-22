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
        private bool sprintBefore;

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
            // Solo levanta EMPEZAR a correr: quien ya corría y pulsa agacharse se agacha, igual que manteniendo la tecla.
            bool sprintStarted = sprintRequested && !sprintBefore;
            sprintBefore = sprintRequested && (canStandUp || sprintBefore); // bajo techo queda pendiente: se levanta al salir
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

            if (sprintStarted && !crouchPressedThisFrame && IsLatched && canStandUp)
            {
                IsLatched = false;
            }

            return IsLatched;
        }
    }
}
