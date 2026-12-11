using System;

namespace SomethingWaits.World
{
    /// <summary>
    /// Fuente de energía (interruptor, generador). Su estado viene de variables replicadas,
    /// así que <see cref="PowerChanged"/> se dispara igual en el host y en todos los clientes.
    /// </summary>
    public interface IPowerSource
    {
        bool IsPowered { get; }
        event Action<bool> PowerChanged;
    }
}
