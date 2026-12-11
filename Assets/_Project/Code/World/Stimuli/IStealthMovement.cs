namespace SomethingWaits.World
{
    /// <summary>
    /// Estado de movimiento sigiloso del jugador (agachado), legible en el host.
    /// Lo usan las acciones cuyo ruido depende de ir con cuidado (p. ej. abrir una puerta despacio).
    /// </summary>
    public interface IStealthMovement
    {
        bool IsSneaking { get; }
    }
}
