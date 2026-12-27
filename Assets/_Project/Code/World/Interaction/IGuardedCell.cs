namespace SomethingWaits.World
{
    /// <summary>La celda que guarda Dogdi. Lo implementa el candado, para que las criaturas no dependan de Inventario. Solo host.</summary>
    public interface IGuardedCell
    {
        bool IsOpen { get; }
        /// <summary>Ya se han llevado lo que había dentro.</summary>
        bool IsLooted { get; }
    }
}
