using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Ambiente de color de una sala: su volumen pesa más cuanto más dentro de la caja está la cámara activa.
    /// Sin colisionadores, para no estorbar a los rayos de las criaturas ni a los disparadores. Solo estética, en cada equipo.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public sealed class ZoneGrade : MonoBehaviour
    {
        [SerializeField] private Vector3 size = new(8f, 4f, 8f);
        [SerializeField, Min(0.1f)] private float feather = 2.5f;

        private Volume volume;

        private void Awake()
        {
            volume = GetComponent<Volume>();
            volume.isGlobal = true;
            volume.weight = 0f;
        }

        private void LateUpdate()
        {
            var view = ActiveCameraCache.Get();
            volume.weight = view == null ? 0f : Weight(view.transform.position);
        }

        /// <summary>1 dentro de la caja; baja a 0 a lo largo de <see cref="feather"/> metros fuera de ella.</summary>
        public float Weight(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            Vector3 half = size * 0.5f;
            float dx = Mathf.Max(0f, Mathf.Abs(local.x) - half.x);
            float dy = Mathf.Max(0f, Mathf.Abs(local.y) - half.y);
            float dz = Mathf.Max(0f, Mathf.Abs(local.z) - half.z);
            float outside = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            return Mathf.Clamp01(1f - outside / feather);
        }
    }
}
