namespace SomethingWaits.World
{
    /// <summary>La celda que guarda Dogdi. Lo implementa el candado, para que las criaturas y la misión no dependan de Inventario. Solo host.</summary>
    public interface IGuardedCell
    {
        bool IsOpen { get; }
        /// <summary>Ya se han llevado lo que había dentro.</summary>
        bool IsLooted { get; }
    }

    /// <summary>Lo que el equipo sabe de la celda. Hasta que alguien da con ella, la misión no la nombra (usuario, 2026-12-27).</summary>
    public enum CellClue : byte { None = 0, Found = 1, KeyInHand = 2, Open = 3 }
}
