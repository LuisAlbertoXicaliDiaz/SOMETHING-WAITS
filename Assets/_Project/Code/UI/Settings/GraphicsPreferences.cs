using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SomethingWaits.UI
{
    public enum GraphicsLevel { Low, Medium, High, Custom }

    /// <summary>
    /// Ajustes gráficos de cada persona, guardados en su equipo. Nunca modifica los assets del proyecto:
    /// trabaja sobre una copia del perfil de URP que se descarta al salir.
    /// </summary>
    public static class GraphicsPreferences
    {
        private const string Prefix = "sw.gfx.";
        public static readonly int[] FrameLimits = { 0, 30, 60, 90, 120, 144, 165, 240 };
        private static readonly int[] ShadowSizes = { 512, 1024, 2048 };

        private static RenderPipelineAsset original;
        private static UniversalRenderPipelineAsset copy;
        private static ColorAdjustments exposure;
        private static bool loaded;

        private static float renderScale = 1f, brightness;
        private static int shadows = 2, antialiasing = 1, frameLimit;
        private static bool vsync = true, showFps;

        /// <summary>Nitidez: parte de la resolución a la que se dibuja la escena.</summary>
        public static float RenderScale { get { Load(); return renderScale; } set => Store(ref renderScale, Mathf.Round(Mathf.Clamp(value, 0.5f, 1f) * 20f) / 20f, "scale"); }
        /// <summary>0–1. No hay "sin sombras": sin ellas las linternas atravesarían las paredes.</summary>
        public static int Shadows { get { Load(); return shadows; } set => Store(ref shadows, Mathf.Clamp(value, 0, 2), "shadows"); }
        /// <summary>0 = no, 1 = FXAA, 2 = SMAA.</summary>
        public static int Antialiasing { get { Load(); return antialiasing; } set => Store(ref antialiasing, Mathf.Clamp(value, 0, 2), "aa"); }
        /// <summary>Exposición añadida, en pasos de luz.</summary>
        public static float Brightness { get { Load(); return brightness; } set => Store(ref brightness, Mathf.Clamp(value, -1f, 1.5f), "bright"); }
        public static bool VSync { get { Load(); return vsync; } set => Store(ref vsync, value, "vsync"); }
        /// <summary>Índice en <see cref="FrameLimits"/>. 0 = sin límite.</summary>
        public static int FrameLimit { get { Load(); return frameLimit; } set => Store(ref frameLimit, Mathf.Clamp(value, 0, FrameLimits.Length - 1), "limit"); }
        public static bool ShowFps { get { Load(); return showFps; } set => Store(ref showFps, value, "fps"); }

        public static GraphicsLevel Level
        {
            get
            {
                Load();
                foreach (var l in new[] { GraphicsLevel.Low, GraphicsLevel.Medium, GraphicsLevel.High })
                    if (Preset(l) == (renderScale, shadows, antialiasing)) return l;
                return GraphicsLevel.Custom;
            }
            set
            {
                if (value == GraphicsLevel.Custom) return;
                (RenderScale, Shadows, Antialiasing) = Preset(value);
            }
        }

        private static (float, int, int) Preset(GraphicsLevel level) => level switch
        {
            GraphicsLevel.Low => (0.65f, 0, 0),
            GraphicsLevel.Medium => (0.85f, 1, 1),
            _ => (1f, 2, 1),
        };

        /// <summary>Resoluciones del monitor, sin repetir por frecuencia.</summary>
        public static Vector2Int[] Resolutions =>
            Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Where(r => r.y >= 600).Distinct().ToArray();

        public static void ResetToDefaults()
        {
            RenderScale = 1f;
            Shadows = 2;
            Antialiasing = 1;
            Brightness = 0f;
            VSync = true;
            FrameLimit = 0;
            ShowFps = false;
        }

        // ---------------- Guardar y aplicar ----------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
            copy = null;
            original = null;
            exposure = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyAtStart()
        {
            Load();
            Application.quitting -= Restore;
            Application.quitting += Restore;
            Apply();
        }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            renderScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "scale", 1f), 0.5f, 1f);
            shadows = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "shadows", 2), 0, 2);
            antialiasing = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "aa", 1), 0, 2);
            brightness = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "bright", 0f), -1f, 1.5f);
            vsync = PlayerPrefs.GetInt(Prefix + "vsync", 1) == 1;
            frameLimit = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "limit", 0), 0, FrameLimits.Length - 1);
            showFps = PlayerPrefs.GetInt(Prefix + "fps", 0) == 1;
        }

        private static void Store<T>(ref T field, T value, string key)
        {
            Load();
            if (Equals(field, value)) return;
            field = value;
            if (value is float f) PlayerPrefs.SetFloat(Prefix + key, f);
            else PlayerPrefs.SetInt(Prefix + key, value is bool b ? (b ? 1 : 0) : (int)(object)value);
            Apply();
        }

        private static void Apply()
        {
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            Application.targetFrameRate = FrameLimits[frameLimit] == 0 ? -1 : FrameLimits[frameLimit];
            ApplyPipeline();
            ApplyBrightness();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) ApplyTo(cam);
        }

        /// <summary>El suavizado de bordes es de cada cámara: la del jugador aparece después.</summary>
        public static void ApplyTo(Camera cam)
        {
            Load();
            cam.GetUniversalAdditionalCameraData().antialiasing = antialiasing switch
            {
                0 => AntialiasingMode.None,
                1 => AntialiasingMode.FastApproximateAntialiasing,
                _ => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
            };
        }

        private static void ApplyPipeline()
        {
            if (copy == null)
            {
                if (renderScale >= 1f && shadows == 2) return; // lo mismo que el proyecto: no hace falta copia
                if (QualitySettings.renderPipeline is not UniversalRenderPipelineAsset source) return;
                original = source;
                copy = Object.Instantiate(source);
                copy.name = source.name + " (ajustes)";
                copy.hideFlags = HideFlags.HideAndDontSave;
                QualitySettings.renderPipeline = copy;
            }
            copy.renderScale = renderScale;
            copy.upscalingFilter = renderScale < 1f ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto;
            copy.additionalLightsShadowmapResolution = ShadowSizes[shadows];
            copy.mainLightShadowmapResolution = ShadowSizes[shadows];
        }

        private static void ApplyBrightness()
        {
            if (exposure == null)
            {
                if (Mathf.Approximately(brightness, 0f)) return;
                var go = new GameObject("Brillo (ajustes)") { hideFlags = HideFlags.DontSave };
                Object.DontDestroyOnLoad(go);
                var volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 50f;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                volume.profile = profile;
                exposure = profile.Add<ColorAdjustments>();
            }
            exposure.postExposure.Override(brightness);
        }

        /// <summary>Al parar en el editor, la calidad del proyecto vuelve a apuntar a su asset.</summary>
        private static void Restore()
        {
            PlayerPrefs.Save();
            if (original != null) QualitySettings.renderPipeline = original;
            if (copy != null) Object.Destroy(copy);
            copy = null;
            original = null;
            QualitySettings.vSyncCount = 0;
        }
    }
}
