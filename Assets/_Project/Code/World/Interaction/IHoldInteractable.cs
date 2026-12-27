namespace SomethingWaits.World
{
    /// <summary>Se empieza con Interactuar y hay que mantenerlo pulsado: al soltar o dejar de apuntar, el jugador local avisa al host.</summary>
    public interface IHoldInteractable
    {
        /// <summary>Llamado por el jugador local al soltar.</summary>
        void RequestRelease();
        string HoldTitle { get; }
        /// <summary>Cuánto lleva este jugador, de 0 a 1. 0 = no lo está haciendo.</summary>
        float HoldProgressOf(ulong clientId);
    }
}
