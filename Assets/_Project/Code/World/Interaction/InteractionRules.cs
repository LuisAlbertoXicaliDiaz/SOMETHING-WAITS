namespace SomethingWaits.World
{
    /// <summary>Datos que el host comprueba antes de aceptar una interacción.</summary>
    public struct InteractionCheck
    {
        public float Distance;
        public float MaxDistance;
        public float SecondsSinceLast;
        public float CooldownSeconds;
        public bool Locked;
        public bool Powered;
    }

    /// <summary>Reglas puras de validación (sin Unity) para poder probarlas en EditMode.</summary>
    public static class InteractionRules
    {
        public static InteractionResult Evaluate(in InteractionCheck c)
        {
            if (float.IsNaN(c.Distance) || c.Distance > c.MaxDistance) return InteractionResult.TooFar;
            if (c.SecondsSinceLast < c.CooldownSeconds) return InteractionResult.Busy;
            if (c.Locked) return InteractionResult.Locked;
            if (!c.Powered) return InteractionResult.NoPower;
            return InteractionResult.Ok;
        }
    }
}
