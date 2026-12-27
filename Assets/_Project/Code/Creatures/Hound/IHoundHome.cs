using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>Lo que Dogdi sabe de su casa: dónde esconderse, hasta dónde llega y qué guarda.</summary>
    public interface IHoundHome
    {
        IReadOnlyList<Vector3> Dens { get; }
        /// <summary>Su lámpara está apagada o rota.</summary>
        bool IsDark(int den);
        /// <summary>Nunca sale de aquí.</summary>
        Bounds Territory { get; }
        /// <summary>Dentro no muerde.</summary>
        Bounds Cell { get; }
        Vector3 CellDoor { get; }
        /// <summary>Desde dónde vigila la celda, a unos 6 m y sin tapar la salida.</summary>
        Vector3 GuardPost { get; }
        /// <summary>Ya se han llevado lo que guardaba.</summary>
        bool CellLooted { get; }
    }
}
