namespace SomethingWaits.World
{
    /// <summary>
    /// Equipo con carga que se repone con un objeto del inventario (p. ej. la linterna con una batería).
    /// La recarga dura un tiempo (handoff 003: 3 s). Permite que Inventario recargue equipo
    /// sin depender del módulo que lo implementa.
    /// </summary>
    public interface IRechargeable
    {
        /// <summary>Carga actual, 0–1 (replicada; válida en todos los equipos).</summary>
        float Charge01 { get; }
        /// <summary>Hay una recarga en curso (replicado).</summary>
        bool IsRecharging { get; }
        /// <summary>Solo host: si tiene sentido gastar una recarga ahora.</summary>
        bool ServerCanRecharge { get; }
        /// <summary>Solo host: empieza una recarga temporizada que añadirá la carga indicada (0–1).</summary>
        bool ServerBeginRecharge(float amount01);
    }
}
