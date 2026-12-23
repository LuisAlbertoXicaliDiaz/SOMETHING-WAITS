using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Aspas de ventilación giratorias para ductos dinámicos del laboratorio, Bioterio, Muelle y Sótano.
    /// Solo presentación local; puede girar constante o a tirones (ventilador viejo/averiado).
    /// </summary>
    public sealed class VentFan : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.forward;
        [SerializeField] private float degreesPerSecond = 210f;
        [SerializeField] private bool stutter;
        [SerializeField] private float seed;

        private Vector3 cachedPos;
        private float nextDistCheck;
        private bool isFar;

        private void Awake() => cachedPos = transform.position;

        private void Update()
        {
            float now = Time.time;
            if (now >= nextDistCheck)
            {
                nextDistCheck = now + 0.35f;
                var cam = ActiveCameraCache.Get();
                isFar = cam != null && (cachedPos - cam.transform.position).sqrMagnitude > 32f * 32f;
            }
            if (isFar) return;

            float speed = degreesPerSecond;
            if (stutter)
            {
                float n = Mathf.PerlinNoise(now * 0.55f, seed);
                speed *= n < 0.28f ? 0.08f : n < 0.48f ? 0.45f : 1f;
            }
            transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
        }
    }
}
