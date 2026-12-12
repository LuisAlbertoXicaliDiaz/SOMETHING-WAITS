using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>Sitio donde puede dejarse ver El Huésped. Con <see cref="Side"/> distinto de 0 se asoma desde detrás de un marco.</summary>
    public sealed class GuestPost : MonoBehaviour
    {
        [Tooltip("-1 se asoma por su izquierda, 1 por su derecha, 0 de pie a la vista.")]
        [SerializeField] private int side;
        [Tooltip("Solo se asoma si esta puerta está abierta.")]
        [SerializeField] private NetworkDoor door;

        public int Side => side;
        public bool IsUsable => door == null || door.IsOpen;
    }
}
