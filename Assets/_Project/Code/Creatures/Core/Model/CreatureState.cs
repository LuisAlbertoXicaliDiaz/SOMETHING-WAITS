namespace SomethingWaits.Creatures.Core
{
    /// <summary>Estados comunes de una criatura. Se replican solo para presentarla (animación y sonido).</summary>
    public enum CreatureState : byte
    {
        Roam = 0,
        Investigate = 1,
        Track = 2,
        Alert = 3,
        Chase = 4,
        Attack = 5,
        Recover = 6,
        Search = 7,
        Retreat = 8,
    }

    public enum CreatureAction : byte
    {
        None = 0,
        /// <summary>Aviso audible antes de perseguir.</summary>
        Screech = 1,
        /// <summary>Empieza el gesto de ataque.</summary>
        WindUp = 2,
        /// <summary>Momento del golpe: el host comprueba si alcanza.</summary>
        Strike = 3,
    }
}
