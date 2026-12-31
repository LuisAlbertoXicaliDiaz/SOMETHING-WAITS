namespace SomethingWaits.World
{
    /// <summary>
    /// Acciones físicas que producen ruido perceptible (GDD §8, regla 7).
    /// Deliberadamente NO hay tipos para chat de voz (C-06), pings de interfaz (C-04) ni frases rápidas
    /// (handoff 003): esos canales no producen estímulos para las criaturas.
    /// </summary>
    public enum StimulusType : byte
    {
        Walk = 1,
        Crouch = 2,
        Run = 3,
        DoorSlow = 4,
        DoorFast = 5,
        PickupItem = 6,
        StructureHit = 7,
        Machinery = 8,
        // Fuera de la tabla del handoff 003 (propuesta de Claude Code, provisional):
        DropItem = 9,
        Switch = 10,
        // Propuesta 001 §7.3, provisional: pisar cristales o latas.
        BrokenGlass = 11,
        LooseCans = 12,
        // Mono de cuerda con platillos (2026-12-15, provisional): ruido sin dueño mientras toca.
        Toy = 13,
        // Escopetazo (2026-12-31, provisional): lo más ruidoso que hay.
        Gunshot = 14,
    }
}
