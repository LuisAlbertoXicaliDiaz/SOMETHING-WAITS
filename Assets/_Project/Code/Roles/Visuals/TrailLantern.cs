using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Roles
{
    /// <summary>
    /// Un farol encendido. La llama tiembla un poco y su resplandor crece con la distancia: entre la niebla se sigue
    /// viendo un punto de luz. Solo presentación. Lo usan los que deja el Guardabosques.
    /// </summary>
    public sealed class TrailLantern : MonoBehaviour
    {
        [SerializeField] private Light flame;
        [SerializeField] private Transform halo;
        [Tooltip("Tamaño del resplandor de cerca (m).")]
        [SerializeField, Min(0.1f)] private float haloSize = 0.8f;
        [Tooltip("Cuánto crece por metro de distancia.")]
        [SerializeField, Min(0f)] private float haloGrowth = 0.045f;

        private float intensity, seed;

        private void Awake()
        {
            seed = transform.position.x * 3.7f + transform.position.z * 5.3f;
            if (flame != null) intensity = flame.intensity;
        }

        private void LateUpdate()
        {
            if (flame != null)
                flame.intensity = intensity * (AccessibilityPreferences.ReduceFlicker ? 1f : 0.86f + 0.28f * Mathf.PerlinNoise(Time.time * 3.1f, seed));
            var cam = ActiveCameraCache.Get();
            if (halo == null || cam == null) return;
            Vector3 to = halo.position - cam.transform.position;
            halo.rotation = Quaternion.LookRotation(to.sqrMagnitude > 0.0001f ? to : Vector3.forward);
            halo.localScale = Vector3.one * (haloSize + to.magnitude * haloGrowth);
        }
    }
}
