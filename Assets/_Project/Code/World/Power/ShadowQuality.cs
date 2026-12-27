using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sombras de este equipo (0 bajas, 1 medias, 2 altas). Lo fija la interfaz de opciones;
    /// lo leen los componentes del mundo. Solo presentación.
    /// </summary>
    public static class ShadowQuality
    {
        private static int level = 2;

        /// <summary>Copia de URP de este equipo, sobre la que el mundo puede escribir. Nunca el asset del proyecto.</summary>
        public static UniversalRenderPipelineAsset Asset { get; set; }

        public static int Level
        {
            get => level;
            set => level = Math.Clamp(value, 0, 2);
        }

        /// <summary>Distancia máxima de las sombras en este nivel, en metros.</summary>
        public static float MaxDistance => level switch { 0 => 35f, 1 => 45f, _ => 50f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Asset = null;
            level = 2;
        }
    }
}
