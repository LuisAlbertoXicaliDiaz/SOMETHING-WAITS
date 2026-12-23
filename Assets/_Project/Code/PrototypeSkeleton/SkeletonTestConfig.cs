using UnityEngine;

namespace SomethingWaits.PrototypeSkeleton
{
    /// <summary>Referencias de la escena de prueba. Solo existe en Prueba_Esqueletos.</summary>
    public sealed class SkeletonTestConfig : MonoBehaviour
    {
        [Tooltip("0 hombre, 1 mujer, 2 hombre exportado en pose T, 3 hombre de 25.000 triángulos con LOD.")]
        public GameObject[] Mannequins;
        public static SkeletonTestConfig Instance { get; private set; }
        private void Awake() => Instance = this;
    }
}
