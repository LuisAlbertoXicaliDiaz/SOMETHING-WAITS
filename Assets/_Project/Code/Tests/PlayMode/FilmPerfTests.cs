using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Cuánto cuesta cada plano de las cinemáticas, como antes del 2026-12-28 y ahora, en la misma sesión. El procesador se mide a 1080p; la gráfica,
    /// con la escena al doble de tamaño para que no esté esperando. Deja BuildLogs/gama_baja/(tag)_cine_(mapa).txt y una foto por plano.
    /// Necesita ventana (nunca -batchmode). SW_PERF_LEVELS=«Low,VeryLow,High» elige niveles.
    /// </summary>
    public abstract class FilmPerf : HostSceneFixture
    {
        private const string Folder = "BuildLogs/gama_baja";
        private const int CpuFrames = 40, GpuFrames = 25, Warmup = 8;

        protected abstract string Map { get; }
        protected abstract Vector3 Gate { get; }
        protected override bool IntroEnabled => true;

        [UnityTest, Timeout(900000)]
        public IEnumerator EveryShot()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode) Assert.Ignore("Necesita ventana y tarjeta gráfica (nunca -batchmode).");
            string tag = Environment.GetEnvironmentVariable("SW_PERF_TAG") is { Length: > 0 } given ? given : "prueba";
            var levels = (Environment.GetEnvironmentVariable("SW_PERF_LEVELS") is { Length: > 0 } l ? l : "Low,VeryLow").Split(',').Select(Enum.Parse<GraphicsLevel>).ToArray();
            ScreenCaptureTests.SetGameView1080p();
            yield return WaitGrounded();
            yield return PerfView.WaitForWarmup();

            var was = (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects, GraphicsPreferences.Textures, GraphicsPreferences.VSync, GraphicsPreferences.FrameLimit);
            int prevSync = QualitySettings.vSyncCount, prevRate = Application.targetFrameRate;
            Directory.CreateDirectory(Folder);
            var report = new StringBuilder($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | CPU a 1920x1080, gráfica con la escena al doble | medianas\n");
            try
            {
                yield return TeleportLocal(Gate);
                Assert.AreEqual(InteractionResult.Ok, LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId));
                Assert.IsTrue(IntroSequence.IsPlaying);
                var shots = IntroCamera.Shots.Select(s => (s.Name, (s.Start + s.End) * 0.5f)).ToArray();
                yield return Film("inicio", shots, levels, IntroSequence.Instance, t => IntroCamera.PreviewTime = t, tag, report);
                IntroCamera.PreviewTime = null;
                IntroSequence.Instance.ServerToggleVote(LocalClientId);
                for (float left = 3f; IntroSequence.IsPlaying && left > 0f; left -= Time.unscaledDeltaTime) yield return null;
                yield return new WaitForSecondsRealtime(1f);

                EscapeSequence.Instance.ServerPlay(new[] { LocalClientId }, 0);
                Assert.IsTrue(EscapeSequence.IsPlaying);
                var cuts = (Map == "bosque" ? ForestEscapeFilm.Cuts : EscapeCamera.Cuts).Prepend(0f).ToArray();
                float end = Map == "bosque" ? ForestEscapeFilm.EndAt : EscapeCamera.EndAt;
                shots = cuts.Select((c, i) => ($"plano{i + 1}", (c + (i + 1 < cuts.Length ? cuts[i + 1] : end)) * 0.5f)).ToArray();
                yield return Film("final", shots, levels, EscapeSequence.Instance, t => EscapeCamera.PreviewTime = t, tag, report);
            }
            finally
            {
                IntroCamera.PreviewTime = EscapeCamera.PreviewTime = null;
                FilmScreen.Enabled = true;
                (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects, GraphicsPreferences.Textures, GraphicsPreferences.VSync, GraphicsPreferences.FrameLimit) = was;
                QualitySettings.vSyncCount = prevSync;
                Application.targetFrameRate = prevRate;
                PlayerPrefs.Save();
            }
        }

        private IEnumerator Film(string film, (string name, float at)[] shots, GraphicsLevel[] levels, NetworkBehaviour sequence, Action<float> preview, string tag, StringBuilder report)
        {
            var clock = (NetworkVariable<double>)sequence.GetType().GetField("startedAt", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sequence);
            foreach (var level in levels)
            {
                report.AppendLine().AppendLine($"=== {film}, {level} ===").AppendLine($"{"plano",-14}{"cámaras",9}{"cpu ms",17}{"gpu ms",17}{"draws",15}{"tri k",17}{"casters",15}   (antes > ahora)");
                foreach (var (name, at) in shots)
                {
                    var samples = new double[2][];
                    for (int now = 0; now < 2; now++)
                    {
                        clock.Value = NetworkManager.Singleton.ServerTime.Time; // que no se acabe a mitad de la medida
                        FilmScreen.Enabled = now == 1;
                        GraphicsPreferences.Level = level;
                        GraphicsPreferences.VSync = false;
                        GraphicsPreferences.FrameLimit = 0;
                        GraphicsPreferences.ApplyTo(player.GetComponent<PlayerCameraRig>().PlayerCamera);
                        QualitySettings.vSyncCount = 0;
                        Application.targetFrameRate = -1;
                        preview(at);
                        yield return new WaitForSecondsRealtime(0.4f);
                        samples[now] = new double[6];
                        yield return Measure(CpuFrames, samples[now], false);
                        yield return ScreenCaptureTests.Shot($"../gama_baja/{tag}_cine_{Map}_{film}_{level}_{name}_{(now == 1 ? "ahora" : "antes")}");
                        float scale = UniversalRenderPipeline.asset.renderScale;
                        UniversalRenderPipeline.asset.renderScale = 2f;
                        yield return Measure(GpuFrames, samples[now], true);
                        UniversalRenderPipeline.asset.renderScale = scale;
                    }
                    string Pair(int i, string format, int width) => (samples[0][i].ToString(format, CultureInfo.InvariantCulture) + " > " + samples[1][i].ToString(format, CultureInfo.InvariantCulture)).PadLeft(width);
                    report.AppendLine($"{name,-14}" + Pair(5, "0", 9) + Pair(0, "0.00", 17) + Pair(1, "0.00", 17) + Pair(2, "0", 15) + Pair(3, "0", 17) + Pair(4, "0", 15));
                    File.WriteAllText($"{Folder}/{tag}_cine_{Map}.txt", report.ToString());
                }
            }
        }

        private static IEnumerator Measure(int count, double[] into, bool gpuOnly)
        {
            using var draws = PerformanceTests.DrawCallRecorders.StartNew();
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            yield return Frames(Warmup);
            var timing = new FrameTiming[1];
            List<double> cpu = new(), gpu = new(), dc = new(), tri = new(), sh = new();
            for (int i = 0; i < count; i++)
            {
                yield return null;
                dc.Add(draws.TotalDrawCalls);
                tri.Add(tris.LastValue / 1000.0);
                sh.Add(casters.LastValue);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) == 0) continue;
                if (timing[0].cpuMainThreadFrameTime > 0.0001) cpu.Add(timing[0].cpuMainThreadFrameTime);
                if (timing[0].gpuFrameTime > 0.0001) gpu.Add(timing[0].gpuFrameTime);
            }
            if (gpuOnly) { into[1] = Median(gpu); yield break; }
            (into[0], into[2], into[3], into[4], into[5]) = (Median(cpu), Median(dc), Median(tri), Median(sh), Camera.allCameras.Count(c => c.targetTexture == null));
        }

        private static double Median(List<double> values)
        {
            if (values.Count == 0) return double.NaN;
            values.Sort();
            return values[values.Count / 2];
        }
    }

    public class FilmPerfLab : FilmPerf
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string Map => "lab";
        protected override Vector3 Gate => new(2.5f, 0.05f, -25.6f);
    }

    public class FilmPerfForest : FilmPerf
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override bool ScatterEnabled => true;
        protected override string Map => "bosque";
        protected override Vector3 Gate => new(4.6f, 0.05f, -36.5f);
    }
}
