using System;
using UnityEngine;

namespace SomethingWaits.World
{
    public enum TextSizeOption : byte
    {
        Normal = 0,
        Grande = 1,
        MuyGrande = 2,
    }

    /// <summary>
    /// Preferencias locales de accesibilidad y comodidad (se guardan en PlayerPrefs de cada equipo).
    /// Vive en World para que tanto World (luces, cámaras, audio), Players, Creatures.Core (sustos) como UI
    /// puedan leerlas sin crear dependencias entre módulos.
    /// </summary>
    public static class AccessibilityPreferences
    {
        private const string ReduceMotionKey = "sw.reduceCameraMotion";
        private const string ReduceFlickerKey = "sw.reduceFlicker";
        private const string TextSizeKey = "sw.textSize";
        private const string SoundSubtitlesKey = "sw.soundSubtitles";

        private static bool? reduceCameraMotion;
        private static bool? reduceFlicker;
        private static TextSizeOption? textSize;
        private static bool? soundSubtitles;

        public static event Action Changed;

        public static bool ReduceCameraMotion
        {
            get => reduceCameraMotion ??= PlayerPrefs.GetInt(ReduceMotionKey, 0) != 0;
            set
            {
                if (ReduceCameraMotion == value) return;
                reduceCameraMotion = value;
                PlayerPrefs.SetInt(ReduceMotionKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        public static bool ReduceFlicker
        {
            get => reduceFlicker ??= PlayerPrefs.GetInt(ReduceFlickerKey, 0) != 0;
            set
            {
                if (ReduceFlicker == value) return;
                reduceFlicker = value;
                PlayerPrefs.SetInt(ReduceFlickerKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        public static TextSizeOption TextSize
        {
            get => textSize ??= (TextSizeOption)Mathf.Clamp(PlayerPrefs.GetInt(TextSizeKey, 0), 0, 2);
            set
            {
                var clamped = (TextSizeOption)Mathf.Clamp((int)value, 0, 2);
                if (TextSize == clamped) return;
                textSize = clamped;
                PlayerPrefs.SetInt(TextSizeKey, (int)clamped);
                Changed?.Invoke();
            }
        }

        public static bool SoundSubtitles
        {
            get => soundSubtitles ??= PlayerPrefs.GetInt(SoundSubtitlesKey, 0) != 0;
            set
            {
                if (SoundSubtitles == value) return;
                soundSubtitles = value;
                PlayerPrefs.SetInt(SoundSubtitlesKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>0 cuando se reduce el movimiento de cámara; 1 en modo normal.</summary>
        public static float MotionScale => ReduceCameraMotion ? 0f : 1f;

        /// <summary>Multiplicador de tamaño de texto del HUD.</summary>
        public static float TextSizeMultiplier => TextSizeMultiplierOf(TextSize);

        public static float TextSizeMultiplierOf(TextSizeOption option) => option switch
        {
            TextSizeOption.Grande => 1.18f,
            TextSizeOption.MuyGrande => 1.34f,
            _ => 1f,
        };

        public static void ResetToDefaults()
        {
            ReduceCameraMotion = false;
            ReduceFlicker = false;
            TextSize = TextSizeOption.Normal;
            SoundSubtitles = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCached()
        {
            reduceCameraMotion = null;
            reduceFlicker = null;
            textSize = null;
            soundSubtitles = null;
            Changed = null;
        }
    }
}
