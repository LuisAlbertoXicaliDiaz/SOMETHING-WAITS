using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SomethingWaits.DebugTools;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using ShadowQuality = SomethingWaits.World.ShadowQuality; // UnityEngine tiene otro con el mismo nombre
#if UNITY_EDITOR
using UnityEditorInternal;
#endif

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Cuánto cuesta cada pieza en calidad Baja: la quita, mide y la devuelve. El procesador se mide a 1080p; la gráfica,
    /// con un destino enorme para que esté ocupada de verdad y no esperando. Deja BuildLogs/gama_baja/(tag)_variantes_(mapa).txt.
    /// Necesita ventana y tarjeta gráfica (nunca -batchmode). Sin «LowEnd» en el nombre para que ese filtro no la ejecute.
    /// </summary>
    public abstract class PerfVariants : HostSceneFixture
    {
        private const string Folder = "BuildLogs/gama_baja";
        private const float SettleSeconds = 1.5f, RecoverSeconds = 0.6f;
        private const int Warmup = 15, CpuFrames = 60, GpuFrames = 40;

        protected abstract string Map { get; }
        protected abstract (string name, Vector3 at, float yaw)[] Spots { get; }
        private bool Forest => Map == "bosque";

        private struct Sample
        {
            public double Cpu, Render, Gpu, Draws, SetPass, Triangles, Casters;
        }

        private Camera cam;
        private PlayerFlashlight flashlight;
        private Action keep; // lo que hay que volver a imponer antes de dibujar cada fotograma
        private int touched;

        [UnityTest, Timeout(600000)]
        public IEnumerator Variants()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode)
                Assert.Ignore("Necesita ventana y tarjeta gráfica (nunca -batchmode).");

            string tag = Environment.GetEnvironmentVariable("SW_PERF_TAG");
            if (string.IsNullOrWhiteSpace(tag)) tag = "prueba";

            ScreenCaptureTests.SetGameView1080p();
            yield return WaitGrounded();
            yield return PerfView.WaitForWarmup();
            view = PerfView.On(player.gameObject);

            // Son los ajustes reales de quien ejecuta las pruebas: se devuelven al terminar.
            var (scale, shadows, aa, fx) = (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects);
            var (textures, vsync, limit, showFps) = (GraphicsPreferences.Textures, GraphicsPreferences.VSync, GraphicsPreferences.FrameLimit, GraphicsPreferences.ShowFps);
            int prevVsyncCount = QualitySettings.vSyncCount, prevFrameRate = Application.targetFrameRate;
            float prevRain = ForestRain.Forced;
            cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var small = Target(1920, 1080);
            var big = Target(7680, 4320);
            if (big == null) big = Target(5120, 2880);
            Action<ScriptableRenderContext, List<Camera>> enforce = (_, _) => keep?.Invoke();
#if UNITY_EDITOR
            bool prevProfiler = ProfilerDriver.enabled;
            ProfilerDriver.enabled = false;
            UnityEngine.Profiling.Profiler.enabled = false;
#endif
            try
            {
                Assert.IsNotNull(small);
                Assert.IsNotNull(big, "No cabe un destino de 5120x2880");
                RenderPipelineManager.beginContextRendering += enforce;
                foreach (var o in Object.FindObjectsByType<CreatureDebugOverlay>(FindObjectsInactive.Include)) o.Visible = false;
                foreach (var o in Object.FindObjectsByType<StimulusDebugOverlay>(FindObjectsInactive.Include)) o.Visible = false;
                GraphicsPreferences.ShowFps = false;
                GraphicsPreferences.Level = GraphicsLevel.Low;
                GraphicsPreferences.VSync = false;
                GraphicsPreferences.FrameLimit = 0;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                ForestRain.Forced = 0f;
                cam.targetTexture = small;

                if (!Forest)
                {
                    yield return RestoreMissionPower();
                    yield return new WaitForSeconds(2f);
                }

                flashlight = player.GetComponent<PlayerFlashlight>();
                flashlight.ServerSetEquipped(true);
                if (!flashlight.IsOn) flashlight.ServerUse();
                Assert.IsTrue(flashlight.IsOn, "La linterna debe estar encendida");

                Directory.CreateDirectory(Folder);
                string file = $"{Folder}/{tag}_variantes_{(Forest ? "bosque" : "lab")}.txt";
                var report = new StringBuilder();
                report.AppendLine($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | nivel Bajo | CPU y conteos a 1920x1080, gpu a {big.width}x{big.height} | medianas (diferencia con la base)");

                foreach (var spot in Spots)
                {
                    yield return Place(spot.at, spot.yaw);
                    flashlight.ServerSetCharge(1f);
                    yield return new WaitForSecondsRealtime(SettleSeconds);
                    report.AppendLine().AppendLine($"=== {spot.name} ===");
                    report.AppendLine($"{"variante",-34}{"quita",6}{"cpu ms",16}{"dibujo ms",16}{"gpu ms",16}{"draws",15}{"setpass",13}{"tri k",17}{"casters",13}");

                    Sample? baseline = null;
                    foreach (var (name, apply) in List().Where(v => Wanted(v.name)))
                    {
                        flashlight.ServerSetCharge(1f);
                        touched = 0;
                        Action undo = null;
                        var sample = new Sample[1];
                        try
                        {
                            undo = apply();
                            yield return Measure(small, CpuFrames, sample);
                            if (name.StartsWith("0 base", StringComparison.Ordinal) || name.StartsWith("16", StringComparison.Ordinal) || name.StartsWith("17", StringComparison.Ordinal) || name.StartsWith("18", StringComparison.Ordinal) || name.StartsWith("19", StringComparison.Ordinal))
                                Photo(small, $"{Folder}/{tag}_v{name.Split(' ')[0]}_{(Forest ? "bosque" : "lab")}_{spot.name}.png");
                            yield return Measure(big, GpuFrames, sample);
                            // El estado del GRD se lee ya recreada la tubería.
                            string label = name;
                            if (name.StartsWith("1 ", StringComparison.Ordinal) || baseline == null) label = $"{name} [GRD {DrawerState()}]";
                            baseline ??= sample[0];
                            report.AppendLine(Line(label, touched, sample[0], baseline.Value));
                        }
                        finally
                        {
                            keep = null;
                            undo?.Invoke();
                            cam.targetTexture = small;
                        }
                        File.WriteAllText(file, report.ToString());
                        yield return new WaitForSecondsRealtime(RecoverSeconds);
                    }
                }
            }
            finally
            {
                keep = null;
                RenderPipelineManager.beginContextRendering -= enforce;
                if (cam != null) cam.targetTexture = null;
                foreach (var target in new[] { small, big })
                {
                    if (target == null) continue;
                    target.Release();
                    Object.Destroy(target);
                }
                ForestRain.Forced = prevRain;
                (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects) = (scale, shadows, aa, fx);
                (GraphicsPreferences.Textures, GraphicsPreferences.VSync, GraphicsPreferences.FrameLimit, GraphicsPreferences.ShowFps) = (textures, vsync, limit, showFps);
                QualitySettings.vSyncCount = prevVsyncCount;
                Application.targetFrameRate = prevFrameRate;
                PlayerPrefs.Save();
#if UNITY_EDITOR
                ProfilerDriver.enabled = prevProfiler;
#endif
            }
        }

        private static RenderTexture Target(int width, int height)
        {
            if (Mathf.Max(width, height) > SystemInfo.maxTextureSize) return null;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            if (target.Create()) return target;
            Object.Destroy(target);
            return null;
        }

        private PerfView view;

        private IEnumerator Place(Vector3 at, float yaw)
        {
            if (Forest && Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 5f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(player.transform))
                at.y = hit.point.y + 0.05f;
            yield return TeleportLocal(at);
            view.Yaw = yaw;
            yield return Frames(4);
        }

        /// <summary>Con el destino pequeño llena todo menos la gráfica; con el grande, solo la gráfica.</summary>
        private IEnumerator Measure(RenderTexture target, int count, Sample[] result)
        {
            bool gpuPass = count == GpuFrames;
            cam.targetTexture = target;
            using var draws = PerformanceTests.DrawCallRecorders.StartNew();
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            yield return Frames(Warmup);

            var timing = new FrameTiming[1];
            List<double> cpu = new(), render = new(), gpu = new(), dc = new(), sp = new(), tri = new(), sh = new();
            for (int i = 0; i < count; i++)
            {
                yield return null;
                dc.Add(draws.TotalDrawCalls);
                sp.Add(draws.SetPassCalls);
                tri.Add(tris.LastValue);
                sh.Add(casters.LastValue);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) == 0) continue;
                if (timing[0].cpuMainThreadFrameTime > 0.0001) cpu.Add(timing[0].cpuMainThreadFrameTime);
                if (timing[0].cpuRenderThreadFrameTime > 0.0001) render.Add(timing[0].cpuRenderThreadFrameTime);
                if (timing[0].gpuFrameTime > 0.0001) gpu.Add(timing[0].gpuFrameTime);
            }

            if (gpuPass) result[0].Gpu = Median(gpu);
            else
            {
                (result[0].Cpu, result[0].Render) = (Median(cpu), Median(render));
                (result[0].Draws, result[0].SetPass, result[0].Triangles, result[0].Casters) = (Median(dc), Median(sp), Median(tri), Median(sh));
            }
        }

        private static double Median(List<double> values)
        {
            if (values.Count == 0) return double.NaN;
            values.Sort();
            return values[values.Count / 2];
        }

        private static string Line(string name, int touched, Sample s, Sample b)
        {
            string Cell(double value, double from, string format, int width) =>
                (value.ToString(format, CultureInfo.InvariantCulture) + " (" + (value - from).ToString($"+{format};-{format};{format}", CultureInfo.InvariantCulture) + ")").PadLeft(width);
            return $"{name,-34}{touched,6}" + Cell(s.Cpu, b.Cpu, "0.00", 16) + Cell(s.Render, b.Render, "0.00", 16) + Cell(s.Gpu, b.Gpu, "0.00", 16) +
                   Cell(s.Draws, b.Draws, "0", 15) + Cell(s.SetPass, b.SetPass, "0", 13) + Cell(s.Triangles / 1000.0, b.Triangles / 1000.0, "0.0", 17) + Cell(s.Casters, b.Casters, "0", 13);
        }

        /// <summary>El GPU Resident Drawer es interno: se pregunta por reflexión si está en marcha.</summary>
        private static string DrawerState()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEngine.Rendering.GPUResidentDrawer")).FirstOrDefault(t => t != null);
            var method = type?.GetMethod("IsInitialized", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            return method == null ? "?" : (bool)method.Invoke(null, null) ? "sí" : "no";
        }

        // ---------------- Variantes: cada una se aplica y devuelve cómo deshacerse ----------------

        private IEnumerable<(string name, Func<Action> apply)> List()
        {
            yield return ("0 base", () => null);
            yield return ("1 con GPU Resident Drawer", () => ResidentDrawer(1));
            if (Forest) yield return ("2 luna sin sombra", NoMoonShadow);
            yield return ("3 sin sombras adicionales", () => Lights(l => l.shadows != LightShadows.None, l => l.shadows, l => l.shadows = LightShadows.None, (l, was) => l.shadows = was));
            yield return ("4 linterna apagada", NoFlashlight);
            yield return ("5 sin partículas", () => Hide(r => r is ParticleSystemRenderer));
            yield return ("6 sin transparentes", () => Hide(r => r.sharedMaterials.Any(m => m != null && m.renderQueue >= 3000)));
            if (Forest)
            {
                yield return ("7 sin vegetación", () => Hide(r => Under(r, "Bosque", "Arboles", "Sotobosque", "Hierba")));
                yield return ("8 sin terreno", () => Hide(r => Under(r, "Bosque", "Terreno")));
            }
            string building = Forest ? "Bosque_Edificios" : "Laboratorio";
            yield return ("9 sin edificios", () => Hide(r => r.transform.root.name == building));
            yield return ("10 sin interactivos ni objetos", () => Hide(r => r.transform.root.name is "Interactivos" or "Objetos" or "Pickup(Clone)"));
            yield return ("11 sin interfaz", NoInterface);
            yield return ("12 sin FXAA", NoAntialiasing);
            yield return ("13 sin luces adicionales", () => Lights(l => l.enabled, l => l.enabled, l => l.enabled = false, (l, was) => l.enabled = was));
            yield return ("14 sin posprocesado", NoPost);
            yield return ("15 nivel Muy bajo", VeryLow);
            yield return ("16 sin mallas de sombra", NoShadowMeshes);
            yield return ("17 como estaba antes", AsBefore);
            yield return ("18 profundidad antes", DepthFirst);
            yield return ("19 sin luces tras paredes", HiddenLights);
            yield return ("0 base (repetida)", () => null);
        }

        /// <summary>SW_PERF_VARIANTS=«0,16,17»: solo esas, para comparar en un minuto. Vacío: todas.</summary>
        private static bool Wanted(string name)
        {
            string only = Environment.GetEnvironmentVariable("SW_PERF_VARIANTS");
            return string.IsNullOrWhiteSpace(only) || only.Split(',').Contains(name.Split(' ')[0]);
        }

        /// <summary>Primero solo la profundidad: cada píxel se ilumina una vez, a cambio de dibujar la geometría dos veces.</summary>
        private static Action DepthFirst()
        {
            var renderer = (UniversalRenderer)UniversalRenderPipeline.asset.scriptableRenderer;
            var was = renderer.depthPrimingMode;
            renderer.depthPrimingMode = DepthPrimingMode.Forced;
            return () => renderer.depthPrimingMode = was;
        }

        /// <summary>
        /// Apaga las luces sin sombra que quedan detrás de una pared y a más distancia que su alcance. Se probó en el juego el
        /// 2026-12-27 y se descartó: decidir cuáles costaba más procesador de lo que ahorraba la gráfica (Docs/RENDIMIENTO.md).
        /// </summary>
        private Action HiddenLights()
        {
            Vector3 eye = cam.transform.position;
            const int solid = ~((1 << 1) | (1 << 2));
            return Lights(l => l.enabled && l.shadows == LightShadows.None && Vector3.Distance(l.transform.position, eye) > l.range
                                && Physics.Linecast(eye, l.transform.position, solid, QueryTriggerInteraction.Ignore),
                l => l.enabled, l => l.enabled = false, (l, was) => l.enabled = was);
        }

        private static Action NoShadowMeshes()
        {
            ShadowMeshes.Enabled = false;
            return () => ShadowMeshes.Enabled = true;
        }

        /// <summary>El nivel Bajo de antes del 2026-12-27: todo lo que se puede deshacer en caliente (la interfaz y los guiones, no).</summary>
        private Action AsBefore()
        {
            var urp = UniversalRenderPipeline.asset;
            var (filter, cascades, moonMap) = (urp.upscalingFilter, urp.shadowCascadeCount, urp.mainLightShadowmapResolution);
            var (aniso, bias, meshLod, mips) = (QualitySettings.anisotropicFiltering, QualitySettings.lodBias, QualitySettings.meshLodThreshold, QualitySettings.globalTextureMipmapLimit);
            bool lowFog = Shader.IsKeywordEnabled("SW_FOG_LOW");
            var drawer = ResidentDrawer(1);
            var meshes = NoShadowMeshes();
            var sights = Object.FindObjectsByType<ForestSight>(FindObjectsInactive.Exclude).Where(f => f.enabled).ToArray();
            foreach (var sight in sights) sight.enabled = false; // vuelve a encender todo y deja las sombras en 50 m
            var outlines = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(o => o.name == "Contorno" && !o.enabled).ToArray();
            foreach (var o in outlines) o.enabled = true;
            urp.upscalingFilter = UpscalingFilterSelection.FSR;
            urp.shadowCascadeCount = 4;
            urp.mainLightShadowmapResolution = 512;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.lodBias = 2f;
            QualitySettings.meshLodThreshold = 1f;
            QualitySettings.globalTextureMipmapLimit = 0;
            Shader.DisableKeyword("SW_FOG_LOW");
            touched = outlines.Length;
            return () =>
            {
                (urp.upscalingFilter, urp.shadowCascadeCount, urp.mainLightShadowmapResolution) = (filter, cascades, moonMap);
                (QualitySettings.anisotropicFiltering, QualitySettings.lodBias) = (aniso, bias);
                (QualitySettings.meshLodThreshold, QualitySettings.globalTextureMipmapLimit) = (meshLod, mips);
                if (lowFog) Shader.EnableKeyword("SW_FOG_LOW");
                foreach (var o in outlines) if (o != null) o.enabled = false;
                foreach (var sight in sights) if (sight != null) sight.enabled = true;
                meshes();
                drawer();
            };
        }

        private static void Photo(RenderTexture from, string path)
        {
            var before = RenderTexture.active;
            RenderTexture.active = from;
            var shot = new Texture2D(from.width, from.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0);
            RenderTexture.active = before;
            File.WriteAllBytes(path, shot.EncodeToPNG());
            Object.Destroy(shot);
        }

        private Action ResidentDrawer(int wanted)
        {
            var urp = UniversalRenderPipeline.asset;
            Assert.AreNotSame(GraphicsPreferences.ProjectAsset, urp, "Nunca sobre el asset del proyecto");
            // Por reflexión: el tipo del modo vive en un ensamblado que las pruebas no referencian.
            var mode = typeof(UniversalRenderPipelineAsset).GetProperty("gpuResidentDrawerMode");
            var was = mode.GetValue(urp);
            mode.SetValue(urp, Enum.ToObject(mode.PropertyType, wanted)); // 0 = Disabled; en caliente: recrea la tubería
            return () => mode.SetValue(urp, was);
        }

        private Action NoMoonShadow()
        {
            var moon = GameObject.Find("Luna").GetComponent<Light>();
            var was = moon.shadows;
            keep = () => moon.shadows = LightShadows.None;
            keep();
            touched = 1;
            return () => moon.shadows = was;
        }

        /// <summary>Todas las luces menos la luna, con el reparto de sombras parado.</summary>
        private Action Lights<T>(Func<Light, bool> select, Func<Light, T> read, Action<Light> off, Action<Light, T> restore)
        {
            var lamps = Object.FindObjectsByType<LampShadows>(FindObjectsInactive.Exclude).Where(l => l.enabled).ToArray();
            foreach (var l in lamps) l.enabled = false;
            var saved = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)
                .Where(l => l.type != LightType.Directional && select(l)).Select(l => (light: l, was: read(l))).ToArray();
            keep = () =>
            {
                foreach (var (l, _) in saved) if (l != null) off(l);
            };
            keep();
            touched = saved.Length;
            return () =>
            {
                foreach (var (l, was) in saved) if (l != null) restore(l, was);
                foreach (var l in lamps) l.enabled = true;
            };
        }

        private Action NoFlashlight()
        {
            if (flashlight.IsOn) flashlight.ServerUse();
            Assert.IsFalse(flashlight.IsOn, "La linterna no se apagó");
            touched = 1;
            return () =>
            {
                if (!flashlight.IsOn) flashlight.ServerUse();
                Assert.IsTrue(flashlight.IsOn, "La linterna no volvió a encenderse");
            };
        }

        private static bool Under(Renderer r, string root, params string[] children)
        {
            var top = r.transform.root;
            if (top.name != root || r.transform == top) return false;
            var child = r.transform;
            while (child.parent != top) child = child.parent;
            return children.Contains(child.name);
        }

        /// <summary>
        /// Apaga los renderers elegidos. ForestSight se para mientras tanto, y lo que él tenía apagado sigue apagado
        /// (igual que sus sombras), para que la diferencia con la base sea solo la pieza quitada.
        /// </summary>
        private Action Hide(Func<Renderer, bool> select)
        {
            var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);
            var unseen = new HashSet<Renderer>(all.Where(r => !r.enabled));
            var sight = Object.FindObjectsByType<ForestSight>(FindObjectsInactive.Exclude).FirstOrDefault(s => s.enabled);
            if (sight != null)
            {
                var urp = ShadowQuality.Asset;
                float distance = urp != null ? urp.shadowDistance : 0f;
                var light = GameObject.Find("Luna");
                var moon = light != null ? light.GetComponent<Light>().GetUniversalAdditionalLightData() : null;
                var quality = moon != null ? moon.softShadowQuality : default;
                sight.enabled = false;
                if (urp != null) urp.shadowDistance = distance;
                if (moon != null) moon.softShadowQuality = quality;
            }
            var hidden = all.Where(r => r.enabled && (unseen.Contains(r) || select(r))).ToArray();
            touched = hidden.Count(r => !unseen.Contains(r));
            keep = () =>
            {
                foreach (var r in hidden) if (r != null) r.enabled = false;
            };
            keep();
            return () =>
            {
                foreach (var r in hidden) if (r != null) r.enabled = true;
                if (sight != null) sight.enabled = true;
            };
        }

        private Action NoInterface()
        {
            var menus = Object.FindObjectsByType<ConnectionMenu>(FindObjectsInactive.Exclude).Where(m => m.enabled).ToArray();
            foreach (var m in menus) m.enabled = false;
            touched = menus.Length;
            return () =>
            {
                foreach (var m in menus) m.enabled = true;
            };
        }

        private Action NoAntialiasing()
        {
            var data = cam.GetUniversalAdditionalCameraData();
            var was = data.antialiasing;
            data.antialiasing = AntialiasingMode.None;
            return () => data.antialiasing = was;
        }

        private Action NoPost()
        {
            var data = cam.GetUniversalAdditionalCameraData();
            var was = data.renderPostProcessing;
            data.renderPostProcessing = false;
            return () => data.renderPostProcessing = was;
        }

        private Action VeryLow()
        {
            Set(GraphicsLevel.VeryLow);
            return () => Set(GraphicsLevel.Low);
        }

        private void Set(GraphicsLevel level)
        {
            GraphicsPreferences.Level = level;
            GraphicsPreferences.ApplyTo(cam);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }
    }

    public class PerfVariantsLab : PerfVariants
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string Map => "lab";

        // Los mismos puntos que LowEndLabTests.
        protected override (string name, Vector3 at, float yaw)[] Spots => new (string, Vector3, float)[]
        {
            ("laboratorio", new(-9f, 0.05f, 2f), 45f), ("direccion", new(26f, 4.05f, 4.4f), 12f),
        };
    }

    public class PerfVariantsForest : PerfVariants
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override bool ScatterEnabled => true;
        protected override string Map => "bosque";

        // Los mismos puntos que LowEndForestTests.
        protected override (string name, Vector3 at, float yaw)[] Spots => new (string, Vector3, float)[]
        {
            ("carretera", new(1f, 0.05f, -26f), 0f), ("antena", new(23.5f, 0.05f, 13f), 180f),
        };
    }
}
