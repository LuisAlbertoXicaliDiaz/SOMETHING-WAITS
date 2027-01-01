namespace SomethingWaits.World
{
    /// <summary>Resultado de una solicitud de interacción validada por el host.</summary>
    public enum InteractionResult : byte
    {
        Ok = 0,
        TooFar = 1,
        Busy = 2,      // enfriamiento o acción en curso: se ignora sin avisar
        Locked = 3,
        NoPower = 4,
        Blocked = 5,
        NotAllowed = 6,
        InventoryFull = 7,
        MissingFuse = 8,
        RemoteControlled = 9,
        HandsFull = 10, // lleva la cápsula con las dos manos
    }

    public static class InteractionText
    {
        /// <summary>Texto para el jugador cuando el host rechaza su acción (null si no hay que avisar).</summary>
        public static string Describe(InteractionResult result) => result switch
        {
            InteractionResult.TooFar => "Demasiado lejos",
            InteractionResult.Locked => "Cerrada con llave",
            InteractionResult.NoPower => "Sin energía",
            InteractionResult.Blocked => "Algo bloquea el paso",
            InteractionResult.NotAllowed => "No puedes hacer eso ahora",
            InteractionResult.InventoryFull => "Inventario lleno",
            InteractionResult.MissingFuse => "Falta el fusible",
            InteractionResult.RemoteControlled => "Se abre desde la consola",
            InteractionResult.HandsFull => "Tienes las dos manos ocupadas",
            _ => null,
        };
    }
}
