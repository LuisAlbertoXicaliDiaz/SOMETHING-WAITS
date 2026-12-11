namespace SomethingWaits.Players
{
    public enum MovementMode
    {
        Idle,
        Walk,
        Run,
        Crouch,
    }

    /// <summary>Entrada de movimiento de un frame (independiente del dispositivo).</summary>
    public struct MovementIntent
    {
        public float MoveMagnitude; // 0..1
        public bool SprintHeld;
        public bool CrouchActive;
    }

    /// <summary>Reglas puras para elegir el modo y la velocidad objetivo.</summary>
    public static class MovementModel
    {
        public const float MoveDeadZone = 0.1f;

        public static MovementMode ResolveMode(MovementIntent intent, bool canSprint)
        {
            bool moving = intent.MoveMagnitude > MoveDeadZone;
            if (intent.CrouchActive) return moving ? MovementMode.Crouch : MovementMode.Idle;
            if (!moving) return MovementMode.Idle;
            if (intent.SprintHeld && canSprint) return MovementMode.Run;
            return MovementMode.Walk;
        }

        public static float TargetSpeed(MovementMode mode, MovementSettings settings)
        {
            switch (mode)
            {
                case MovementMode.Walk: return settings.WalkSpeed;
                case MovementMode.Run: return settings.RunSpeed;
                case MovementMode.Crouch: return settings.CrouchSpeed;
                default: return 0f;
            }
        }

        /// <summary>Velocidad máxima que un jugador puede alcanzar legítimamente.</summary>
        public static float MaxLegalSpeed(MovementSettings settings)
        {
            float max = settings.WalkSpeed;
            if (settings.RunSpeed > max) max = settings.RunSpeed;
            if (settings.CrouchSpeed > max) max = settings.CrouchSpeed;
            return max;
        }
    }
}
