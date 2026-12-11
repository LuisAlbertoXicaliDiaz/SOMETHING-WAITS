using UnityEngine;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Contrato para que la sesión obtenga puntos de aparición sin depender del módulo World
    /// (World depende de Net, no al revés). La implementación vive en SomethingWaits.World.
    /// </summary>
    public abstract class SpawnPointProvider : MonoBehaviour
    {
        public abstract bool TryGetSpawnPose(int slot, out Vector3 position, out Quaternion rotation);
    }
}
