using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Quien acude a la sirena de comida del Bioterio (<see cref="FeedDispenser"/>). Solo host.</summary>
    public interface IFeedTarget
    {
        /// <summary>Va hasta <paramref name="trough"/> y se queda comiendo. Falso si ahora mismo no puede o no quiere.</summary>
        bool ServerCallToEat(Vector3 trough, Vector3 facing, float speed, float eatSeconds);
        /// <summary>Viene de camino o está comiendo.</summary>
        bool IsCalledToEat { get; }
        bool IsEating { get; }
    }
}
