using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Optimización local de alas grandes (Bioterio y Sótano): cuando la cámara activa está fuera de sus volúmenes
    /// apaga los Renderers y las luces fijas que cuelgan de este nodo. Al volver enciende solo lo que apagó.
    /// Las luces se funden: no tienen sombra, atraviesan paredes y suelos, y por eso usan volúmenes más ajustados.
    /// Nunca desactiva Colliders, NavMesh ni NetworkObjects.
    /// </summary>
    public sealed class WingVisibility : MonoBehaviour
    {
        [Tooltip("Desde dónde se puede ver el ala (mundo).")]
        [SerializeField] private Bounds[] volumes = System.Array.Empty<Bounds>();
        [Tooltip("Desde dónde lucen sus luces fijas (mundo). Vacío: los mismos volúmenes.")]
        [SerializeField] private Bounds[] lightVolumes = System.Array.Empty<Bounds>();
        [SerializeField, Min(0.05f)] private float checkInterval = 0.1f;
        [SerializeField, Min(0.01f)] private float lightFadeSeconds = 0.6f;

        private readonly List<Renderer> renderers = new();
        private readonly List<Renderer> hidden = new();
        private readonly List<(Light light, float intensity)> lights = new();
        private bool visible = true, lit = true;
        private float nextCheck, glow = 1f;

        public bool IsVisible => visible;
        /// <summary>Cuánto lucen ahora sus luces fijas, de 0 a 1.</summary>
        public float Glow => glow;

        private void Awake()
        {
            GetComponentsInChildren(true, renderers);
            foreach (var l in GetComponentsInChildren<Light>(true))
                // Las que dependen de la energía o parpadean ya las mueve su propio componente.
                if (l.enabled && l.GetComponentInParent<PoweredLights>() == null && l.GetComponentInParent<FlickerLight>() == null) lights.Add((l, l.intensity));
        }

        /// <summary>Suma un renderer de fuera del nodo (mallas de sombra) al apagado y encendido del ala.</summary>
        public void Follow(Renderer r)
        {
            renderers.Add(r);
            if (visible || !r.enabled) return;
            r.enabled = false;
            hidden.Add(r);
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + checkInterval;
                var cam = ActiveCamera();
                if (cam != null)
                {
                    Vector3 eye = cam.transform.position;
                    Show(Inside(volumes, eye));
                    lit = Inside(lightVolumes.Length > 0 ? lightVolumes : volumes, eye);
                }
            }
            float target = lit ? 1f : 0f;
            if (glow == target) return;
            glow = Mathf.MoveTowards(glow, target, Time.unscaledDeltaTime / lightFadeSeconds);
            foreach (var (light, intensity) in lights)
            {
                if (light == null) continue;
                light.intensity = intensity * glow;
                light.enabled = glow > 0f;
            }
        }

        private void Show(bool want)
        {
            if (want == visible) return;
            visible = want;
            if (want)
            {
                foreach (var r in hidden) if (r != null) r.enabled = true;
                hidden.Clear();
                return;
            }
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled) continue; // apagado a propósito: así se queda
                r.enabled = false;
                hidden.Add(r);
            }
        }

        private static bool Inside(Bounds[] where, Vector3 point)
        {
            foreach (var b in where) if (b.Contains(point)) return true;
            return false;
        }

        private static Camera ActiveCamera() => ActiveCameraCache.Get();
    }
}
