using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Cuerpo que vive dentro de la pared (D-22): anda por el NavMesh como las demás, pero lo que existe para los jugadores
    /// es un punto de la pared más cercana. Las consultas de alcance las usa solo el host.
    /// </summary>
    public interface IWallDweller
    {
        /// <summary>Este mapa tiene paredes preparadas para él.</summary>
        bool Active { get; }
        /// <summary>Entero dentro: ni se le toca ni se le puede dar.</summary>
        bool IsInside { get; }
        /// <summary>Ha salido entera y anda por los pasillos como las demás.</summary>
        bool IsLoose { get; }
        /// <summary>Por dónde podría salir de la pared o volver a ella ahora mismo: el suelo que queda delante.</summary>
        bool TryGetDoor(out Vector3 at);
        /// <summary>Desde donde está ahora llegaría con el brazo a ese punto.</summary>
        bool CanReach(Vector3 feet);
        /// <summary>El brazo, que ya no corrige, alcanza ese punto.</summary>
        bool Hits(Vector3 feet);
    }
}
