using System.Linq;
using System.Text.RegularExpressions;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShadowQuality = SomethingWaits.World.ShadowQuality; // UnityEngine tiene otro con el mismo nombre

namespace SomethingWaits.UI
{
    public enum GraphicsLevel { VeryLow, Low, Medium, High, Custom }

    /// <summary>
    /// Ajustes gráficos de cada persona, guardados en su equipo. Nunca modifica los assets del proyecto:
    /// trabaja sobre una copia del perfil de URP que se descarta al salir.
    /// </summary>
    public static class GraphicsPreferences
    {
        private const string Prefix = "sw.gfx.";
        public static readonly int[] FrameLimits = { 0, 30, 60, 90, 120, 144, 165, 240 };
        private static readonly int[] ShadowSizes = { 512, 1024, 2048 }, MainShadowSizes = { 1024, 1024, 2048 }, Cascades = { 1, 2, 4 };
        private static readonly float[] LodBiases = { 1.2f, 1.6f, 2f };
        /// <summary>Error en píxeles que se admite al elegir el Mesh LOD: más alto, antes se ve la malla simplificada.</summary>
        private static readonly float[] MeshLodThresholds = { 4f, 2f, 1f };

        private static GraphicsLevel? thisComputer;
        private static bool qualitySaved;
        private static AnisotropicFiltering originalAnisotropy;
        private static float originalLodBias, originalMeshLodThreshold;

        private static RenderPipelineAsset original;
        private static UniversalRenderPipelineAsset copy;
        private static Volume picture;
        private static Volume lightEffects;
        private static ScriptableRendererFeature ambientOcclusion;
        private static bool ambientOcclusionWasActive;
        private static bool loaded;

        private static float renderScale = 1f, brightness;
        private static int shadows = 2, antialiasing = 2, effects = 2, frameLimit;
        private static int textures = 2, crosshair, colorFilter;
        private static float shadowLight, colorIntensity = 1f, hudOpacity = HudSkin.DefaultCornerRest;
        private static bool vsync = true, showFps, showAbility = true, bloom = true, grain = true, vignette = true;

        /// <summary>Exposición del laboratorio (PrototypeAssetBuilder.Lab): el brillo se suma a ella, no la sustituye.</summary>
        private const float SceneExposure = 0.55f;

        /// <summary>Nitidez: parte de la resolución a la que se dibuja la escena.</summary>
        public static float RenderScale { get { Load(); return renderScale; } set => Store(ref renderScale, Mathf.Round(Mathf.Clamp(value, 0.5f, 1f) * 20f) / 20f, "scale"); }
        /// <summary>0–1. No hay "sin sombras": sin ellas las linternas atravesarían las paredes.</summary>
        public static int Shadows { get { Load(); return shadows; } set => Store(ref shadows, Mathf.Clamp(value, 0, 2), "shadows"); }
        /// <summary>0 = no, 1 = FXAA, 2 = SMAA.</summary>
        public static int Antialiasing { get { Load(); return antialiasing; } set => Store(ref antialiasing, Mathf.Clamp(value, 0, 2), "aa"); }
        /// <summary>
        /// 0 bajos, 1 medios, 2 altos: oclusión ambiental, resplandor, grano, aberración, polvo y cuántas lámparas dan sombra.
        /// Es lo que más pesa en equipos modestos después de la resolución.
        /// </summary>
        public static int Effects { get { Load(); return effects; } set => Store(ref effects, Mathf.Clamp(value, 0, 2), "fx"); }
        /// <summary>Exposición añadida, en pasos de luz.</summary>
        public static float Brightness { get { Load(); return brightness; } set => Store(ref brightness, Mathf.Clamp(value, -1f, 1.5f), "bright"); }
        public static bool VSync { get { Load(); return vsync; } set => Store(ref vsync, value, "vsync"); }
        /// <summary>Índice en <see cref="FrameLimits"/>. 0 = sin límite.</summary>
        public static int FrameLimit { get { Load(); return frameLimit; } set => Store(ref frameLimit, Mathf.Clamp(value, 0, FrameLimits.Length - 1), "limit"); }
        public static bool ShowFps { get { Load(); return showFps; } set => Store(ref showFps, value, "fps"); }
        /// <summary>La ficha que explica la habilidad del personaje, encima de la linterna.</summary>
        public static bool ShowAbilityCard { get { Load(); return showAbility; } set => Store(ref showAbility, value, "ability"); }

        /// <summary>0 bajas, 1 medias, 2 altas: cuántos niveles de detalle se cargan.</summary>
        public static int Textures { get { Load(); return textures; } set => Store(ref textures, Mathf.Clamp(value, 0, 2), "tex"); }
        /// <summary>Aclara solo lo oscuro.</summary>
        public static float ShadowLight { get { Load(); return shadowLight; } set => Store(ref shadowLight, Mathf.Clamp(value, -0.3f, 0.5f), "gamma"); }
        /// <summary>0 = blanco y negro, 1 = como es.</summary>
        public static float ColorIntensity { get { Load(); return colorIntensity; } set => Store(ref colorIntensity, Mathf.Clamp(value, 0f, 1.6f), "color"); }
        /// <summary>Ayuda para daltonismo, índice en <see cref="ColorVision.Names"/>.</summary>
        public static int ColorFilter { get { Load(); return colorFilter; } set => Store(ref colorFilter, Mathf.Clamp(value, 0, ColorVision.Names.Length - 1), "vision"); }
        public static bool Bloom { get { Load(); return bloom; } set => Store(ref bloom, value, "bloom"); }
        public static bool Grain { get { Load(); return grain; } set => Store(ref grain, value, "grain"); }
        public static bool Vignette { get { Load(); return vignette; } set => Store(ref vignette, value, "vignette"); }
        /// <summary>Forma del punto de mira, índice en <see cref="UI.Crosshair.Names"/>.</summary>
        public static int Crosshair { get { Load(); return crosshair; } set => Store(ref crosshair, Mathf.Clamp(value, 0, UI.Crosshair.Names.Length - 1), "cross"); }
        /// <summary>Opacidad en reposo de la linterna y la habilidad.</summary>
        public static float HudOpacity { get { Load(); return hudOpacity; } set => Store(ref hudOpacity, Mathf.Clamp(value, 0.3f, 1f), "hud"); }

        public static GraphicsLevel Level
        {
            get
            {
                Load();
                foreach (var l in new[] { GraphicsLevel.VeryLow, GraphicsLevel.Low, GraphicsLevel.Medium, GraphicsLevel.High })
                    if (Preset(l) == (renderScale, shadows, antialiasing, effects, textures)) return l;
                return GraphicsLevel.Custom;
            }
            set
            {
                if (value == GraphicsLevel.Custom) return;
                (RenderScale, Shadows, Antialiasing, Effects, Textures) = Preset(value);
            }
        }

        private static (float Scale, int Shadows, int Antialiasing, int Effects, int Textures) Preset(GraphicsLevel level) => level switch
        {
            GraphicsLevel.VeryLow => (0.5f, 0, 1, 0, 0),
            GraphicsLevel.Low => (0.65f, 0, 1, 0, 1), // FXAA casi no cuesta y a baja resolución hace falta
            GraphicsLevel.Medium => (0.85f, 1, 1, 1, 2),
            _ => (1f, 2, 2, 2, 2), // Alta: SMAA, bordes limpios en grabaciones
        };

        /// <summary>
        /// Nivel para la primera vez que se abre el juego, según la tarjeta gráfica, la memoria y los núcleos.
        /// Las integradas declaran varios GB compartidos: se reconocen por el nombre y empiezan en Bajo.
        /// </summary>
        public static GraphicsLevel Recommended(int videoMb, int systemMb, int cores, string gpu = "")
        {
            if (IsIntegrated(gpu)) return GraphicsLevel.Low;
            if (videoMb < 2048 || systemMb < 6000 || cores <= 2) return GraphicsLevel.Low;
            if (videoMb < 4096 || systemMb < 12000 || cores <= 4) return GraphicsLevel.Medium;
            return GraphicsLevel.High;
        }

        public static bool IsIntegrated(string gpu)
        {
            if (string.IsNullOrEmpty(gpu)) return false;
            bool Has(string pattern) => Regex.IsMatch(gpu, pattern, RegexOptions.IgnoreCase);
            if (Has("Adreno|Microsoft Basic Render")) return true;
            // Arc A/B dedicadas llevan «A770», «B580»...; B370 y B390 son integradas.
            if (Has("Intel")) return !Has(@"Arc.*\b[AB]\d{2,3}M?\b") || Has(@"\bB3[79]0\b");
            if (!Has("AMD|Radeon")) return false;
            return Has(@"Radeon(\(TM\))? (R[2-7] )?Graphics") || Has(@"Vega (?!56|64)\d+ Graphics") || Has(@"\b(610|660|680|740|760|780|820|840|860|880|890)M\b");
        }

        /// <summary>El nivel recomendado para este equipo.</summary>
        public static GraphicsLevel ForThisComputer => thisComputer ??=
            Recommended(SystemInfo.graphicsMemorySize, SystemInfo.systemMemorySize, SystemInfo.processorCount, SystemInfo.graphicsDeviceName);

        /// <summary>Valores de fábrica en este equipo.</summary>
        public static (float Scale, int Shadows, int Antialiasing, int Effects, int Textures) Defaults => Preset(ForThisComputer);

        /// <summary>El asset del proyecto mientras se usa la copia de este equipo.</summary>
        public static UniversalRenderPipelineAsset ProjectAsset => original as UniversalRenderPipelineAsset;

        /// <summary>Resoluciones del monitor, sin repetir por frecuencia.</summary>
        public static Vector2Int[] Resolutions =>
            Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Where(r => r.y >= 600).Distinct().ToArray();

        public static void ResetToDefaults()
        {
            (RenderScale, Shadows, Antialiasing, Effects, Textures) = Defaults;
            Brightness = 0f;
            VSync = true;
            FrameLimit = 0;
            ShowFps = false;
            ShowAbilityCard = true;
            ShadowLight = 0f;
            ColorIntensity = 1f;
            ColorFilter = Crosshair = 0;
            Bloom = Grain = Vignette = true;
            HudOpacity = HudSkin.DefaultCornerRest;
        }

        // ---------------- Guardar y aplicar ----------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
            copy = null;
            original = null;
            picture = null;
            lightEffects = null;
            ambientOcclusion = null;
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
            ChooseForThisComputer();
            renderScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "scale", 1f), 0.5f, 1f);
            shadows = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "shadows", 2), 0, 2);
            antialiasing = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "aa", 2), 0, 2);
            effects = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "fx", 2), 0, 2);
            brightness = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "bright", 0f), -1f, 1.5f);
            vsync = PlayerPrefs.GetInt(Prefix + "vsync", 1) == 1;
            frameLimit = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "limit", 0), 0, FrameLimits.Length - 1);
            showFps = PlayerPrefs.GetInt(Prefix + "fps", 0) == 1;
            showAbility = PlayerPrefs.GetInt(Prefix + "ability", 1) == 1;
            textures = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "tex", 2), 0, 2);
            shadowLight = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "gamma", 0f), -0.3f, 0.5f);
            colorIntensity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "color", 1f), 0f, 1.6f);
            colorFilter = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "vision", 0), 0, ColorVision.Names.Length - 1);
            bloom = PlayerPrefs.GetInt(Prefix + "bloom", 1) == 1;
            grain = PlayerPrefs.GetInt(Prefix + "grain", 1) == 1;
            vignette = PlayerPrefs.GetInt(Prefix + "vignette", 1) == 1;
            crosshair = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "cross", 0), 0, UI.Crosshair.Names.Length - 1);
            hudOpacity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "hud", HudSkin.DefaultCornerRest), 0.3f, 1f);
            MigrateLow();
        }

        /// <summary>Una sola vez: el Bajo de antes llevaba texturas altas y se leería «Personalizado».</summary>
        private static void MigrateLow()
        {
            if (PlayerPrefs.HasKey(Prefix + "v2")) return;
            PlayerPrefs.SetInt(Prefix + "v2", 1);
            if ((renderScale, shadows, antialiasing, effects, textures) != (0.65f, 0, 1, 0, 2)) return;
            textures = 1;
            PlayerPrefs.SetInt(Prefix + "tex", textures);
        }

        /// <summary>
        /// La primera vez, sin nada guardado, elige el nivel según el equipo y lo guarda como si lo hubiera elegido la persona.
        /// Quien ya tenía ajustes los conserva.
        /// </summary>
        private static void ChooseForThisComputer()
        {
            if (PlayerPrefs.HasKey(Prefix + "auto")) return;
            PlayerPrefs.SetInt(Prefix + "auto", 1);
            if (PlayerPrefs.HasKey(Prefix + "scale") || PlayerPrefs.HasKey(Prefix + "shadows") || PlayerPrefs.HasKey(Prefix + "aa")) return;
            var (scale, shadowLevel, aa, fx, tex) = Defaults;
            PlayerPrefs.SetFloat(Prefix + "scale", scale);
            PlayerPrefs.SetInt(Prefix + "shadows", shadowLevel);
            PlayerPrefs.SetInt(Prefix + "aa", aa);
            PlayerPrefs.SetInt(Prefix + "fx", fx);
            PlayerPrefs.SetInt(Prefix + "tex", tex);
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
            QualitySettings.globalTextureMipmapLimit = 2 - textures;
            AdaptiveVSyncDriver.Configure(vsync && FrameLimits[frameLimit] == 0);
            if (!qualitySaved)
            {
                qualitySaved = true;
                originalAnisotropy = QualitySettings.anisotropicFiltering;
                originalLodBias = QualitySettings.lodBias;
                originalMeshLodThreshold = QualitySettings.meshLodThreshold;
            }
            QualitySettings.anisotropicFiltering = effects switch
            {
                0 => AnisotropicFiltering.Disable,
                1 => AnisotropicFiltering.Enable,
                _ => AnisotropicFiltering.ForceEnable,
            };
            QualitySettings.lodBias = LodBiases[effects];
            QualitySettings.meshLodThreshold = MeshLodThresholds[effects];
            ApplyPipeline();
            ApplyPicture();
            ApplyEffects();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) ApplyTo(cam);
        }

        /// <summary>El suavizado de bordes es de cada cámara: la del jugador aparece después.</summary>
        public static void ApplyTo(Camera cam)
        {
            Load();
            var data = cam.GetUniversalAdditionalCameraData();
            data.antialiasing = antialiasing switch
            {
                0 => AntialiasingMode.None,
                1 => AntialiasingMode.FastApproximateAntialiasing,
                _ => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
            };
            data.antialiasingQuality = AntialiasingQuality.High;
        }

        private static void ApplyPipeline()
        {
            if (copy == null)
            {
                if (QualitySettings.renderPipeline is not UniversalRenderPipelineAsset source) return;
                original = source;
                copy = Object.Instantiate(source);
                copy.name = source.name + " (ajustes)";
                copy.hideFlags = HideFlags.HideAndDontSave;
                QualitySettings.renderPipeline = copy;
            }
            copy.renderScale = renderScale;
            // FSR es caro en una integrada: con efectos bajos se escala sin filtro.
            copy.upscalingFilter = renderScale >= 1f ? UpscalingFilterSelection.Auto
                : effects == 0 ? UpscalingFilterSelection.Linear : UpscalingFilterSelection.FSR;
            copy.shadowCascadeCount = Cascades[shadows];
            copy.additionalLightsShadowmapResolution = ShadowSizes[shadows];
            copy.mainLightShadowmapResolution = MainShadowSizes[shadows];
            ShadowQuality.Asset = copy;
            ShadowQuality.Level = shadows;
        }

        /// <summary>
        /// Efectos bajos: sin oclusión ambiental, resplandor, grano ni aberración. Medios: sin grano ni aberración.
        /// Se hace con un volumen propio de prioridad alta, sin tocar el perfil del laboratorio.
        /// </summary>
        private static void ApplyEffects()
        {
            EffectsQuality.Level = effects;
            SetAmbientOcclusion(effects >= 1);
            bool noGrain = effects <= 1 || !grain, noBloom = effects == 0 || !bloom;
            bool any = noGrain || noBloom || effects <= 1 || !vignette;
            if (lightEffects == null)
            {
                if (!any) return;
                var go = new GameObject("Efectos (ajustes)") { hideFlags = HideFlags.DontSave };
                Object.DontDestroyOnLoad(go);
                lightEffects = go.AddComponent<Volume>();
                lightEffects.isGlobal = true;
                lightEffects.priority = 60f;
                lightEffects.profile = ScriptableObject.CreateInstance<VolumeProfile>();
                lightEffects.profile.Add<Bloom>();
                lightEffects.profile.Add<FilmGrain>();
                lightEffects.profile.Add<ChromaticAberration>();
                lightEffects.profile.Add<Vignette>();
            }
            var profile = lightEffects.profile;
            profile.TryGet<Bloom>(out var glow);
            profile.TryGet<FilmGrain>(out var film);
            profile.TryGet<ChromaticAberration>(out var lens);
            profile.TryGet<Vignette>(out var corners);
            glow.active = noBloom;
            glow.intensity.Override(0f);
            film.active = noGrain;
            film.intensity.Override(0f);
            corners.active = !vignette;
            corners.intensity.Override(0f);
            lens.active = effects <= 1;
            lens.intensity.Override(0f);
            lightEffects.enabled = any;
        }

        /// <summary>
        /// La oclusión ambiental es una pieza del renderizador del proyecto: se apaga en este equipo y se deja
        /// como estaba al salir (en el editor, el asset no debe quedar cambiado).
        /// </summary>
        private static void SetAmbientOcclusion(bool on)
        {
            if (ambientOcclusion == null)
            {
                if (on) return;
                if (QualitySettings.renderPipeline is not UniversalRenderPipelineAsset asset) return;
                foreach (var data in asset.rendererDataList)
                {
                    if (data == null) continue;
                    foreach (var feature in data.rendererFeatures)
                        if (feature != null && feature.GetType().Name == "ScreenSpaceAmbientOcclusion") ambientOcclusion = feature;
                }
                if (ambientOcclusion == null) return;
                ambientOcclusionWasActive = ambientOcclusion.isActive;
            }
            ambientOcclusion.SetActive(on && ambientOcclusionWasActive);
        }

        /// <summary>
        /// Brillo, sombras y color, en un volumen propio de prioridad alta. Cada parte se activa solo si se ha cambiado:
        /// el tono de cada zona del laboratorio se conserva.
        /// </summary>
        private static void ApplyPicture()
        {
            bool light = !Mathf.Approximately(brightness, 0f), dark = !Mathf.Approximately(shadowLight, 0f);
            bool tint = colorFilter > 0 || !Mathf.Approximately(colorIntensity, 1f);
            if (picture == null)
            {
                if (!light && !dark && !tint) return;
                var go = new GameObject("Imagen (ajustes)") { hideFlags = HideFlags.DontSave };
                Object.DontDestroyOnLoad(go);
                picture = go.AddComponent<Volume>();
                picture.isGlobal = true;
                picture.priority = 50f;
                picture.profile = ScriptableObject.CreateInstance<VolumeProfile>();
                picture.profile.Add<ColorAdjustments>();
                picture.profile.Add<LiftGammaGain>();
                picture.profile.Add<ChannelMixer>();
            }
            picture.enabled = light || dark || tint;
            picture.profile.TryGet<ColorAdjustments>(out var exposure);
            picture.profile.TryGet<LiftGammaGain>(out var curve);
            picture.profile.TryGet<ChannelMixer>(out var mixer);
            exposure.active = light;
            exposure.postExposure.Override(SceneExposure + brightness);
            curve.active = dark;
            curve.gamma.Override(new Vector4(1f, 1f, 1f, shadowLight));
            mixer.active = tint;
            var rows = ColorVision.Matrix(colorFilter, colorIntensity);
            mixer.redOutRedIn.Override(rows[0].x * 100f); mixer.redOutGreenIn.Override(rows[0].y * 100f); mixer.redOutBlueIn.Override(rows[0].z * 100f);
            mixer.greenOutRedIn.Override(rows[1].x * 100f); mixer.greenOutGreenIn.Override(rows[1].y * 100f); mixer.greenOutBlueIn.Override(rows[1].z * 100f);
            mixer.blueOutRedIn.Override(rows[2].x * 100f); mixer.blueOutGreenIn.Override(rows[2].y * 100f); mixer.blueOutBlueIn.Override(rows[2].z * 100f);
        }

        /// <summary>Al parar en el editor, la calidad del proyecto vuelve a apuntar a su asset.</summary>
        private static void Restore()
        {
            PlayerPrefs.Save();
            if (ambientOcclusion != null) ambientOcclusion.SetActive(ambientOcclusionWasActive);
            ambientOcclusion = null;
            if (original != null) QualitySettings.renderPipeline = original;
            if (copy != null) Object.Destroy(copy);
            copy = null;
            original = null;
            ShadowQuality.Asset = null;
            AdaptiveVSyncDriver.Configure(false);
            if (qualitySaved)
            {
                QualitySettings.anisotropicFiltering = originalAnisotropy;
                QualitySettings.lodBias = originalLodBias;
                QualitySettings.meshLodThreshold = originalMeshLodThreshold;
                qualitySaved = false;
            }
            QualitySettings.vSyncCount = 0;
            QualitySettings.globalTextureMipmapLimit = 0;
        }
    }
}
