using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SomethingWaits.World
{
    /// <summary>
    /// La pantalla durante una cinemática: solo dibuja la cámara de cine. La del jugador seguía dibujando debajo y cada fotograma costaba
    /// casi el doble (usuario, 2026-12-28: 10-20 FPS en su i3). Solo para su imagen: el AudioListener y el objeto siguen como estaban.
    /// </summary>
    public static class FilmScreen
    {
        private static readonly List<Camera> held = new();
        private static Camera[] buffer = new Camera[8];
        private static Camera film;

        /// <summary>Falso = como antes, para comparar en las mediciones.</summary>
        public static bool Enabled { get; set; } = true;
        /// <summary>Hay una cinemática en pantalla en este equipo.</summary>
        public static bool Playing => Enabled && film != null && film.isActiveAndEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            held.Clear();
            film = null;
            Enabled = true;
        }

        /// <summary>Cada fotograma de la cinemática: apaga lo que dibujaría debajo de <paramref name="camera"/>.</summary>
        public static void Hold(Camera camera)
        {
            if (!Enabled) { Release(camera); return; }
            film = camera;
            int count = Camera.allCamerasCount;
            if (count > buffer.Length) buffer = new Camera[count];
            int n = Camera.GetAllCameras(buffer);
            for (int i = 0; i < n; i++)
            {
                var other = buffer[i];
                buffer[i] = null;
                if (other == null || other == camera || other.targetTexture != null || other.depth >= camera.depth) continue;
                Match(camera, other);
                other.enabled = false;
                held.Add(other);
            }
        }

        /// <summary>Se acabó, se omitió o se ha ido la cámara de cine: cada cámara vuelve a como estaba.</summary>
        public static void Release(Camera camera)
        {
            if (film != camera) return;
            film = null;
            foreach (var c in held) if (c != null) c.enabled = true;
            held.Clear();
        }

        /// <summary>El suavizado de bordes que ha elegido cada uno; a una cámara sin él no se le pone.</summary>
        private static void Match(Camera camera, Camera player)
        {
            var mine = camera.GetUniversalAdditionalCameraData();
            if (mine.antialiasing == AntialiasingMode.None) return;
            var theirs = player.GetUniversalAdditionalCameraData();
            (mine.antialiasing, mine.antialiasingQuality) = (theirs.antialiasing, theirs.antialiasingQuality);
        }
    }
}
