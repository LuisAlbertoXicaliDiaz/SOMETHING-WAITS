using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>El volante de la caja fuerte gira al abrirla y vuelve al cerrarla. Solo dibujo, en cada equipo.</summary>
    public sealed class SafeWheel : MonoBehaviour
    {
        [SerializeField] private NetworkContainer safe;
        [SerializeField] private Transform wheel;
        [SerializeField, Min(1f)] private float degreesPerSecond = 620f;

        private float angle;

        private void Update()
        {
            if (safe == null || wheel == null || !safe.IsSpawned) return;
            float target = safe.IsOpen ? 270f : 0f;
            if (Mathf.Approximately(angle, target)) return;
            angle = Mathf.MoveTowards(angle, target, degreesPerSecond * Time.deltaTime);
            wheel.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
