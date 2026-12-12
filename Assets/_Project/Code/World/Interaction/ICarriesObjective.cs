namespace SomethingWaits.World
{
    /// <summary>
    /// Un jugador que puede llevar el objeto de la misión. Lo implementa Inventario;
    /// permite que Misiones lo sepa sin depender de ese módulo.
    /// </summary>
    public interface ICarriesObjective
    {
        bool CarriesObjective { get; }
    }
}
