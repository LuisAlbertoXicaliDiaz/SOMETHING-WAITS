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
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditorInternal;
#endif

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Mide cada mapa a 1920×1080 en calidad Baja (o Alta con SW_PERF_LEVEL=high), como referencia para equipos sin tarjeta
    /// gráfica dedicada. Deja cifras y fotos en BuildLogs/gama_baja; SW_PERF_TAG distingue una tanda de otra.
    /// Necesita ventana y tarjeta gráfica (nunca -batchmode).
    /// </summary>
    public abstract class LowEndTests : HostSceneFixture
    {
        private const string Folder = "BuildLogs/gama_baja";
        private const float SettleSeconds = 1.5f;
        private const int CleanFrames = 120, DiagnosisFrames = 60, DiagnosisWarmup = 8;
        private const int Width = 1920, Height = 1080;

        protected abstract string Map { get; }
        protected abstract (string name, Vector3 at, float yaw)[] Spots { get; }
        protected abstract string[] DiagnosisSpots { get; }
        /// <summary>Puntos con la tabla de geometría a la vista.</summary>
        protected virtual string[] GeometrySpots => DiagnosisSpots;
        protected virtual bool NeedsPower => false;
        protected virtual bool SnapToGround => false;

        [UnityTest, Timeout(900000)]
        public IEnumerator Measure()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode)
                Assert.Ignore("Necesita ventana y tarjeta gráfica (nunca -batchmode).");

            string tag = Environment.GetEnvironmentVariable("SW_PERF_TAG");
            if (string.IsNullOrWhiteSpace(tag)) tag = "prueba";
            bool high = string.Equals(Environment.GetEnvironmentVariable("SW_PERF_LEVEL"), "high", StringComparison.OrdinalIgnoreCase);

            ScreenCaptureTests.SetGameView1080p();
            yield return WaitGrounded();
            yield return PerfView.WaitForWarmup();
            view = PerfView.On(player.gameObject);

            // Son los ajustes reales de quien ejecuta las pruebas: se devuelven al terminar.
            var (scale, shadows, aa, fx) = (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects);
            var (textures, vsync, limit, showFps) = (GraphicsPreferences.Textures, GraphicsPreferences.VSync, GraphicsPreferences.FrameLimit, GraphicsPreferences.ShowFps);
            int prevVsyncCount = QualitySettings.vSyncCount, prevFrameRate = Application.targetFrameRate;
            float prevRain = ForestRain.Forced;
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
#if UNITY_EDITOR
            bool prevProfiler = ProfilerDriver.enabled;
            ProfilerDriver.enabled = false;
            Profiler.enabled = false;
#endif
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsByType<CreatureDebugOverlay>(FindObjectsInactive.Include)) o.Visible = false;
                foreach (var o in UnityEngine.Object.FindObjectsByType<StimulusDebugOverlay>(FindObjectsInactive.Include)) o.Visible = false;
                GraphicsPreferences.ShowFps = false;
                GraphicsPreferences.Level = high ? GraphicsLevel.High : GraphicsLevel.Low;
                GraphicsPreferences.VSync = false;
                GraphicsPreferences.FrameLimit = 0;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                ForestRain.Forced = 0f;
                cam.targetTexture = target;

                if (NeedsPower)
                {
                    yield return RestoreMissionPower();
                    yield return new WaitForSeconds(2f);
                }

                var flashlight = player.GetComponent<PlayerFlashlight>();
                flashlight.ServerSetEquipped(true);
                if (!flashlight.IsOn) flashlight.ServerUse();
                Assert.IsTrue(flashlight.IsOn, "La linterna debe estar encendida");

                Directory.CreateDirectory(Folder);
                string file = $"{Folder}/{tag}_{Map}.txt";
                var report = new StringBuilder();

                // SW_PERF_SPOTS=«carretera,torre»: solo esos puntos y sin diagnóstico, para comparar en un minuto.
                string only = Environment.GetEnvironmentVariable("SW_PERF_SPOTS");
                bool quick = !string.IsNullOrWhiteSpace(only);
                var chosen = quick ? Spots.Where(s => only.Split(',').Contains(s.name)).ToArray() : Spots;
                if (chosen.Length == 0) Assert.Ignore("Ningún punto elegido en este mapa.");
                foreach (var spot in chosen)
                {
                    yield return Place(spot.at, spot.yaw);
                    flashlight.ServerSetCharge(1f);
                    yield return new WaitForSecondsRealtime(SettleSeconds);
                    if (report.Length == 0) report.AppendLine(Header(high, cam));
                    yield return MeasureClean(spot.name, report);
                    Assert.IsTrue(flashlight.IsOn, $"La linterna se apagó en {spot.name}");
                    yield return null;
                    Photo(target, $"{Folder}/{tag}_{Map}_{spot.name}.png");
                    File.WriteAllText(file, report.ToString());
                }

                foreach (var spot in Spots.Where(s => !quick && (DiagnosisSpots.Contains(s.name) || GeometrySpots.Contains(s.name))))
                {
                    yield return Place(spot.at, spot.yaw);
                    flashlight.ServerSetCharge(1f);
                    yield return new WaitForSecondsRealtime(SettleSeconds);
                    if (DiagnosisSpots.Contains(spot.name)) yield return Diagnose(spot.name, report);
                    if (GeometrySpots.Contains(spot.name)) AppendGeometry(report, spot.name, cam);
#if UNITY_EDITOR
                    if (DiagnosisSpots.Contains(spot.name)) yield return FrameBreakdown.Record(60, report, spot.name);
#endif
                    File.WriteAllText(file, report.ToString());
                }
            }
            finally
            {
                if (cam != null) cam.targetTexture = null;
                target.Release();
                UnityEngine.Object.Destroy(target);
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

        private PerfView view;

        private IEnumerator Place(Vector3 at, float yaw)
        {
            if (SnapToGround && Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 5f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(player.transform))
                at.y = hit.point.y + 0.05f;
            yield return TeleportLocal(at);
            view.Yaw = yaw;
            yield return Frames(4);
        }

        private static string Header(bool high, Camera cam)
        {
            var urp = UniversalRenderPipeline.asset;
            return Text($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | nivel {(high ? "Alto" : "Bajo")} | renderScale {urp.renderScale:0.00} | ") +
                        Text($"sombras {GraphicsPreferences.Shadows} ({urp.additionalLightsShadowmapResolution}) | texturas {GraphicsPreferences.Textures} | ") +
                        Text($"shadowDistance {urp.shadowDistance:0.#} | lodBias {QualitySettings.lodBias:0.##} | meshLodThreshold {QualitySettings.meshLodThreshold:0.##} | far {cam.farClipPlane:0.#}");
        }

        private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        private IEnumerator MeasureClean(string name, StringBuilder report)
        {
            using var draws = PerformanceTests.DrawCallRecorders.StartNew();
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var verts = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            yield return Frames(5);

            var timing = new FrameTiming[1];
            var frames = new float[CleanFrames];
            double cpu = 0, render = 0, gpu = 0, dc = 0, sp = 0, tri = 0, vert = 0, sh = 0, alloc = 0;
            int cpuCount = 0, renderCount = 0, gpuCount = 0;
            for (int i = 0; i < frames.Length; i++)
            {
                yield return null;
                frames[i] = Time.unscaledDeltaTime * 1000f;
                dc += draws.TotalDrawCalls;
                sp += draws.SetPassCalls;
                tri += tris.LastValue;
                vert += verts.LastValue;
                sh += casters.LastValue;
                alloc += gc.LastValue;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) == 0) continue;
                if (timing[0].cpuMainThreadFrameTime > 0.0001) { cpu += timing[0].cpuMainThreadFrameTime; cpuCount++; }
                if (timing[0].cpuRenderThreadFrameTime > 0.0001) { render += timing[0].cpuRenderThreadFrameTime; renderCount++; }
                if (timing[0].gpuFrameTime > 0.0001) { gpu += timing[0].gpuFrameTime; gpuCount++; }
            }

            Array.Sort(frames);
            float median = frames[frames.Length / 2];
            float p95 = frames[Mathf.FloorToInt(frames.Length * 0.95f)];
            string Ms(double sum, int count) => count > 0 ? Text($"{sum / count,6:0.00}") : "   N/D";
            int n = frames.Length;
            report.AppendLine(Text($"{name,-14} med {median,6:0.00} ms ({1000f / median,5:0.0} fps)  p95 {p95,6:0.00}  cpu {Ms(cpu, cpuCount)}  dibujo {Ms(render, renderCount)}  gpu {Ms(gpu, gpuCount)}  ") +
                              Text($"sp {sp / n,4:0}  dc {dc / n,5:0}  tri {tri / n / 1000,7:0.0}k  vert {vert / n / 1000,7:0.0}k  sh {sh / n,4:0}  gc {alloc / n,7:0} B"));
        }

        /// <summary>Todos los marcadores de tiempo a la vez: pesa sobre la medida, sirve para comparar entre ellos.</summary>
        private IEnumerator Diagnose(string name, StringBuilder report)
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var cpu = new List<(string name, ProfilerRecorder recorder)>();
            var gpu = new List<(string name, ProfilerRecorder recorder)>();
            const ProfilerRecorderOptions options = ProfilerRecorderOptions.SumAllSamplesInFrame |
                                                    ProfilerRecorderOptions.StartImmediately |
                                                    ProfilerRecorderOptions.WrapAroundWhenCapacityReached;
            try
            {
                foreach (var handle in handles)
                {
                    var description = ProfilerRecorderHandle.GetDescription(handle);
                    if (description.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                    if (description.Category.Name == "Jobs") continue;
                    string label = $"{description.Name} [{description.Category.Name}]";
                    try { cpu.Add((label, new ProfilerRecorder(handle, 1, options))); }
                    catch (Exception) { }
                    if (!SystemInfo.supportsGpuRecorder) continue;
                    try { gpu.Add((label, new ProfilerRecorder(handle, 1, options | ProfilerRecorderOptions.GpuRecorder))); }
                    catch (Exception) { }
                }

                yield return Frames(DiagnosisWarmup);
                var cpuSums = new double[cpu.Count];
                var gpuSums = new double[gpu.Count];
                for (int f = 0; f < DiagnosisFrames; f++)
                {
                    yield return null;
                    for (int i = 0; i < cpu.Count; i++) if (cpu[i].recorder.Valid) cpuSums[i] += cpu[i].recorder.LastValue;
                    for (int i = 0; i < gpu.Count; i++) if (gpu[i].recorder.Valid) gpuSums[i] += gpu[i].recorder.LastValue;
                }

                AppendTop(report, $"=== {name}: CPU (ms por fotograma, {cpu.Count} marcadores) ===", cpu, cpuSums, 45);
                if (SystemInfo.supportsGpuRecorder) AppendTop(report, $"=== {name}: GPU (ms por fotograma) ===", gpu, gpuSums, 30);
                else report.AppendLine($"=== {name}: GPU sin marcadores en este equipo ===");
            }
            finally
            {
                foreach (var (_, recorder) in cpu) recorder.Dispose();
                foreach (var (_, recorder) in gpu) recorder.Dispose();
            }
        }

        private static void AppendTop(StringBuilder report, string title, List<(string name, ProfilerRecorder recorder)> markers, double[] sums, int count)
        {
            report.AppendLine().AppendLine(title);
            var sorted = markers.Select((m, i) => (label: m.name, ms: sums[i] / DiagnosisFrames * 1e-6))
                .Where(m => m.ms >= 0 && m.ms <= 1000).OrderByDescending(m => m.ms).ToList();
            // Los de la interfaz salen siempre, aunque no entren entre los primeros.
            foreach (var (label, ms) in sorted.Where((m, i) => i < count || m.label.StartsWith("HUD.", StringComparison.Ordinal)))
                report.AppendLine(Text($"{ms,8:0.000}  {label}"));
        }

        private static readonly float[] Rings = { 15f, 30f, 60f, float.PositiveInfinity };

        /// <summary>
        /// Qué pone los triángulos dentro del cono de la cámara. Aproximado: no cuenta oclusión, sombras ni Mesh LOD,
        /// y el nivel de cada LODGroup se calcula por su distancia.
        /// </summary>
        private static void AppendGeometry(StringBuilder report, string name, Camera cam)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            Vector3 eye = cam.transform.position;
            float halfTan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

            var hidden = new HashSet<Renderer>(); // los niveles de detalle que no tocan a esta distancia
            var chosen = new HashSet<Renderer>();
            foreach (var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude))
            {
                if (!group.enabled) continue;
                var lods = group.GetLODs();
                var s = group.transform.lossyScale;
                float size = group.size * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                float distance = Vector3.Distance(eye, group.transform.TransformPoint(group.localReferencePoint));
                float relative = size / Mathf.Max(0.0001f, 2f * distance * halfTan) * QualitySettings.lodBias;
                int level = 0;
                while (level < lods.Length && relative < lods[level].screenRelativeTransitionHeight) level++;
                level = Mathf.Max(level, QualitySettings.maximumLODLevel);
                for (int i = 0; i < lods.Length; i++)
                    foreach (var r in lods[i].renderers)
                        if (r != null) (i == level ? chosen : hidden).Add(r);
            }
            hidden.ExceptWith(chosen);

            var groups = new Dictionary<string, (long[] tris, int[] count)>();
            var loose = new List<(string name, string mesh, long tris, float distance)>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || r.forceRenderingOff || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                if ((cam.cullingMask & (1 << r.gameObject.layer)) == 0 || hidden.Contains(r)) continue;
                var bounds = r.bounds;
                if (!GeometryUtility.TestPlanesAABB(planes, bounds)) continue;
                var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                long tris = Triangles(r, mesh);
                float distance = Mathf.Sqrt(bounds.SqrDistance(eye));

                var root = r.transform.root;
                string key = root.name;
                if (key == "Bosque" && r.transform != root)
                {
                    var child = r.transform;
                    while (child.parent != root) child = child.parent;
                    key = $"Bosque/{child.name}";
                }
                if (!groups.TryGetValue(key, out var row)) groups[key] = row = (new long[Rings.Length], new int[Rings.Length]);
                int ring = 0;
                while (distance >= Rings[ring] && ring < Rings.Length - 1) ring++;
                row.tris[ring] += tris;
                row.count[ring]++;
                loose.Add((r.name, mesh != null ? mesh.name : "-", tris, distance));
            }

            report.AppendLine().AppendLine($"=== {name}: geometría en el cono (miles de triángulos / renderers) ===");
            report.AppendLine($"{"grupo",-32}{"0-15 m",16}{"15-30 m",16}{"30-60 m",16}{"60+ m",16}{"total",16}");
            string Cell(long tris, int count) => Text($"{tris / 1000.0:0.0}k / {count}");
            void Row(string label, long[] tris, int[] count)
            {
                report.Append($"{label,-32}");
                for (int i = 0; i < Rings.Length; i++) report.Append($"{Cell(tris[i], count[i]),16}");
                report.AppendLine($"{Cell(tris.Sum(), count.Sum()),16}");
            }
            foreach (var g in groups.OrderByDescending(g => g.Value.tris.Sum())) Row(g.Key, g.Value.tris, g.Value.count);
            Row("TOTAL", Enumerable.Range(0, Rings.Length).Select(i => groups.Values.Sum(g => g.tris[i])).ToArray(),
                Enumerable.Range(0, Rings.Length).Select(i => groups.Values.Sum(g => g.count[i])).ToArray());

            report.AppendLine($"--- {name}: 15 objetos con más triángulos ---");
            foreach (var o in loose.OrderByDescending(o => o.tris).Take(15))
                report.AppendLine(Text($"{o.tris,9}  {o.distance,6:0.0} m  {o.name}  [{o.mesh}]"));
        }

        private static long Triangles(Renderer r, Mesh mesh)
        {
            if (mesh == null) return 0;
            // Con el agrupado estático la malla es la combinada: solo cuentan las submallas de este renderer.
            int first = r is MeshRenderer m && r.isPartOfStaticBatch ? m.subMeshStartIndex : 0;
            int end = r.isPartOfStaticBatch ? Mathf.Min(mesh.subMeshCount, first + r.sharedMaterials.Length) : mesh.subMeshCount;
            long indices = 0;
            for (int i = first; i < end; i++)
                if (mesh.GetTopology(i) == MeshTopology.Triangles) indices += mesh.GetIndexCount(i);
            return indices / 3;
        }

        private static void Photo(RenderTexture source, string path)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = source;
            var tex = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
        }
    }

    public class LowEndLabTests : LowEndTests
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string Map => "lab";
        protected override bool NeedsPower => true;
        protected override string[] DiagnosisSpots => new[] { "laboratorio", "direccion" };

        protected override (string name, Vector3 at, float yaw)[] Spots => new (string, Vector3, float)[]
        {
            ("pasillo", new(0f, 0.05f, -22f), 0f), ("laboratorio", new(-9f, 0.05f, 2f), 45f), ("generador", new(6f, 0.05f, 2f), 0f),
            ("planta_alta", new(20f, 4.05f, -8f), 180f), ("direccion", new(26f, 4.05f, 4.4f), 12f), ("sotano", new(5f, -3.95f, -15f), 10f),
        };
    }

    public class LowEndForestTests : LowEndTests
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override bool ScatterEnabled => true;
        protected override string Map => "bosque";
        protected override bool SnapToGround => true;
        protected override string[] DiagnosisSpots => new[] { "carretera", "antena" };
        protected override string[] GeometrySpots => new[] { "carretera", "antena", "torre" };

        // Los de ForestScreenTests y el balcón oeste de la torre (TowerAt y TowerDeck de PrototypeAssetBuilder.ForestTower).
        protected override (string name, Vector3 at, float yaw)[] Spots => new (string, Vector3, float)[]
        {
            ("verja", new(1f, 0.05f, -39f), 0f), ("carretera", new(1f, 0.05f, -26f), 0f), ("estacion", new(0f, 0.05f, -14f), -60f), ("pasillo", new(-11f, 0.05f, 2.2f), 90f), ("comedor", new(-15f, 0.05f, -9f), 262f),
            ("cabanas", new(-26f, 0.05f, 7f), -60f), ("lago", new(-10f, 0.4f, 26.5f), 45f), ("antena", new(23.5f, 0.05f, 13f), 180f), ("garaje", new(14f, 0.05f, -19.5f), -45f),
            ("torre", new(7.3f, 10.45f, -14.5f), -55f),
        };
    }
}
