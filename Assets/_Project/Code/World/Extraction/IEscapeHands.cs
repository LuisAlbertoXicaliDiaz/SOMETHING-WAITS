using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Las manos con dedos de un personaje en la cinemática final. El esqueleto del juego acaba en la muñeca: para que una mano
    /// agarre de verdad (el volante, el borde de la batea) hay que girarla y cerrarle los dedos en el modelo.
    /// </summary>
    public interface IEscapeHands
    {
        /// <summary>Quien sigue moviendo la copia cuando se le borran los scripts; null si este cuerpo no es el que se ve.</summary>
        IEscapeHands Follower { get; }
        /// <param name="side">0 izquierda, 1 derecha.</param>
        /// <param name="point">Centro de lo que coge (mundo).</param>
        /// <param name="fingers">Hacia dónde salen los dedos de la palma (mundo).</param>
        /// <param name="palm">Hacia dónde mira la palma (mundo).</param>
        /// <param name="closed">0 mano relajada, 1 puño.</param>
        void Place(int side, Vector3 point, Vector3 fingers, Vector3 palm, float closed, float weight);
        void Release();
    }
}
