using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cámara de la escena usada mientras no hay jugador local (menú, desconexión).
    /// El jugador local la desactiva al aparecer y la reactiva al desaparecer.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class OverviewCamera : MonoBehaviour
    {
        private static OverviewCamera active;

        [Tooltip("Vaivén lento, en grados: el fondo del menú respira.")]
        [SerializeField, Min(0f)] private float sway;

        private Quaternion start;

        private void Awake() => start = transform.rotation;

        private void Update()
        {
            if (sway <= 0f) return;
            if (AccessibilityPreferences.ReduceCameraMotion)
            {
                transform.rotation = start;
                return;
            }
            float t = Time.unscaledTime;
            transform.rotation = start * Quaternion.Euler(Mathf.Sin(t * 0.21f) * sway * 0.35f, Mathf.Sin(t * 0.13f) * sway, Mathf.Sin(t * 0.17f + 1f) * sway * 0.15f);
        }

        private void OnEnable() => active = this;

        private void OnDisable()
        {
            if (active == this) active = null;
        }

        private void OnDestroy()
        {
            if (active == this) active = null;
        }

        /// <summary>Activa o desactiva la cámara de vista general de la escena, si existe.</summary>
        public static void SetVisible(bool visible)
        {
            var instance = active != null ? active : FindAnyObjectByType<OverviewCamera>(FindObjectsInactive.Include);
            if (instance == null) return;
            instance.gameObject.SetActive(visible);
            if (visible) active = instance;
        }
    }
}
