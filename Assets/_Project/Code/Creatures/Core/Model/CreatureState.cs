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
        /// <summary>Ha visto a alguien y se acerca en silencio, sin avisar todavía.</summary>
        Stalk = 9,
        /// <summary>Se encoge y salta en línea recta: apartarse a un lado lo evita.</summary>
        Pounce = 10,
        /// <summary>Se planta delante de un escondite y olfatea.</summary>
        Inspect = 11,
        /// <summary>Va a una rejilla y viaja por los conductos.</summary>
        Duct = 12,
        /// <summary>Se sabe observada: no mueve ni un dedo.</summary>
        Frozen = 13,
        /// <summary>Quieta, escuchando.</summary>
        Listen = 14,
        /// <summary>Agachada, comiendo: nota menos lo que pasa alrededor.</summary>
        Feed = 15,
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
        /// <summary>Las luces de alrededor ceden unos segundos.</summary>
        Smother = 4,
        EnterDuct = 5,
        ExitDuct = 6,
        /// <summary>Se encoge antes de saltar.</summary>
        Coil = 7,
        Leap = 8,
        /// <summary>Ruido en la rejilla por la que va a salir.</summary>
        DuctNoise = 9,
        /// <summary>Cierra de golpe las puertas de alrededor.</summary>
        SealDoors = 10,
        /// <summary>Se estrella contra algo y queda aturdida.</summary>
        Crash = 11,
        /// <summary>Gruñe y ladra para echar a alguien, sin atacar.</summary>
        Growl = 12,
        /// <summary>Aúlla: le han quitado lo que guardaba.</summary>
        Howl = 13,
        /// <summary>Araña un escondite que ya les ha visto usar: el aviso de que lo conoce.</summary>
        Scratch = 14,
    }
}
