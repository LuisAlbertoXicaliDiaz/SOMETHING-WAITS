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

        private void Update()
        {
            float speed = degreesPerSecond;
            if (stutter)
            {
                float n = Mathf.PerlinNoise(Time.time * 0.55f, seed);
                speed *= n < 0.28f ? 0.08f : n < 0.48f ? 0.45f : 1f;
            }
            transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
        }
    }
}
