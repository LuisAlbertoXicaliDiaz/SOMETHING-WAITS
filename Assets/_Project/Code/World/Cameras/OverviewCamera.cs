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
