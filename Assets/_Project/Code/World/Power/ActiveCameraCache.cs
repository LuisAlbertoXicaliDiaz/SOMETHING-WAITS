using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Caché por fotograma de la cámara activa del equipo local, sin asignaciones.
    /// Prioriza cámaras de cinemática (escape/intro), luego la cámara principal en pantalla,
    /// y por último cualquier cámara activa (p. ej. con RenderTexture en pruebas).
    /// </summary>
    public static class ActiveCameraCache
    {
        private static Camera[] buffer = new Camera[8];
        private static Camera cached;
        private static int cachedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            cached = null;
            cachedFrame = -1;
            buffer = new Camera[8];
        }

        public static Camera Get()
        {
            int frame = Time.frameCount;
            if (cachedFrame == frame && cached != null && cached.isActiveAndEnabled)
                return cached;

            cachedFrame = frame;
            if (EscapeCamera.IsActive)
            {
                cached = EscapeCamera.ActiveCamera;
                return cached;
            }
            if (IntroCamera.IsActive)
            {
                cached = IntroCamera.ActiveCamera;
                return cached;
            }

            int count = Camera.allCamerasCount;
            if (count <= 0)
            {
                cached = null;
                return null;
            }
            if (count > buffer.Length) buffer = new Camera[count];
            int n = Camera.GetAllCameras(buffer);
            Camera fallback = null;
            Camera screen = null;
            for (int i = 0; i < n; i++)
            {
                var c = buffer[i];
                buffer[i] = null;
                if (c == null || !c.isActiveAndEnabled) continue;
                if (fallback == null) fallback = c;
                if (screen == null && c.targetTexture == null) screen = c;
            }
            cached = screen != null ? screen : fallback;
            return cached;
        }
    }
}
