using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SomethingWaits.Missions;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Mide el laboratorio a 1920×1080 con la luz apagada y encendida. Es una medida, no una garantía: depende del equipo.
    /// Con ventana: BuildLogs/win.sh PerformanceTests. Resultado en BuildLogs/perf.txt.
    /// </summary>
    public class PerformanceTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static readonly (string name, Vector3 at, float yaw)[] Spots =
        {
            ("pasillo", new Vector3(0f, 0.05f, -22f), 0f), ("laboratorio", new Vector3(-9f, 0.05f, 2f), 45f),
            ("generador", new Vector3(6f, 0.05f, 2f), 0f), ("planta alta", new Vector3(20f, 4.05f, -8f), 180f),
        };

        private readonly StringBuilder report = new();
        private readonly Dictionary<(string, string), float> medians = new();

        private IEnumerator Measure(string label)
        {
            foreach (var (name, at, yaw) in Spots)
            {
                yield return TeleportLocal(at);
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                yield return Frames(25);
                using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
                using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
                using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
                var frames = new List<float>();
                var gpu = new List<double>();
                var cpu = new List<double>();
                var timing = new FrameTiming[1];
                for (int i = 0; i < 120; i++)
                {
                    yield return null;
                    FrameTimingManager.CaptureFrameTimings();
                    frames.Add(Time.unscaledDeltaTime * 1000f);
                    if (FrameTimingManager.GetLatestTimings(1, timing) == 0) continue;
                    gpu.Add(timing[0].gpuFrameTime);
                    cpu.Add(timing[0].cpuMainThreadFrameTime);
                }
                frames.Sort();
                medians[(label, name)] = frames[60];
                report.AppendLine($"{label,-26}{name,-13} mediana {frames[60],6:0.00} ms ({1000f / frames[60],4:0} FPS)  p95 {frames[114],6:0.00}  gpu {(gpu.Count > 0 ? gpu.Average() : 0),6:0.00}  cpu {(cpu.Count > 0 ? cpu.Average() : 0),6:0.00}  dibujos {draws.LastValue}  sombras {casters.LastValue}  tri {tris.LastValue / 1000}k");
            }
        }

        [UnityTest]
        public IEnumerator OnlyAFewLampsCastShadowsAtOnce()
        {
            yield return WaitGrounded();
            var shadows = Object.FindAnyObjectByType<SomethingWaits.World.LampShadows>();
            Assert.Greater(shadows.Known, 25, "Conoce las lámparas del edificio");
            LabMission.Instance.Generator.ServerInstallFuse();
            yield return TeleportLocal(new Vector3(10.5f, 0.05f, 6.6f));
            LabMission.Instance.Generator.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(0.5f);
            LabMission.Instance.Generator.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(LabMission.Instance.Generator.StartupSeconds + 1f);
            foreach (var (_, at, _) in Spots)
            {
                yield return TeleportLocal(at);
                yield return new WaitForSeconds(0.6f);
                Assert.That(shadows.Casting, Is.InRange(1, shadows.Budget));
            }
        }

        [UnityTest]
        public IEnumerator LampsBehindWallsDoNotTakeTheBudget()
        {
            yield return WaitGrounded();
            yield return PowerOn();
            var shadows = Object.FindAnyObjectByType<SomethingWaits.World.LampShadows>();
            var log = new StringBuilder("sitio y giro            antes: con sombra / tapadas    ahora: con sombra / tapadas / descartadas\n");
            int before = 0, after = 0;
            foreach (var (name, at, _) in Spots)
                for (int yaw = 0; yaw < 360; yaw += 90)
                {
                    yield return TeleportLocal(at);
                    player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    shadows.ChecksWalls = false;
                    yield return new WaitForSeconds(1.2f);
                    int cast = shadows.Casting, wasted = shadows.CastingOccluded;
                    shadows.ChecksWalls = true;
                    yield return new WaitForSeconds(1.2f);
                    log.AppendLine($"{name,-13}{yaw,4}°      {cast} / {wasted}      {shadows.Casting} / {shadows.CastingOccluded} / {shadows.Hidden}");
                    before += wasted;
                    after += shadows.CastingOccluded;
                    Assert.LessOrEqual(shadows.Casting, shadows.Budget);
                }
            log.AppendLine($"total de sombras gastadas en lámparas tapadas: {before} -> {after}");
            File.WriteAllText("BuildLogs/lamparas.txt", log.ToString());
            Debug.Log(log);
            Assert.LessOrEqual(after, before);
        }

        private IEnumerator PowerOn()
        {
            var generator = LabMission.Instance.Generator;
            generator.ServerInstallFuse();
            yield return TeleportLocal(new Vector3(10.5f, 0.05f, 6.6f));
            generator.ServerTryInteract(LocalClientId); // solo coloca
            yield return new WaitForSeconds(0.5f);
            generator.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(generator.StartupSeconds + 2.5f);
            Assert.IsTrue(generator.IsPowered);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PowerDoesNotSinkTheFrameRate()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode) Assert.Ignore("Necesita ventana y tarjeta gráfica (win.sh).");
            yield return WaitGrounded();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var target = new RenderTexture(1920, 1080, 24);
            var cam = player.GetComponent<SomethingWaits.Players.PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<SomethingWaits.Players.PlayerFlashlight>().ServerUse();
            yield return Measure("sin energía");

            var generator = LabMission.Instance.Generator;
            generator.ServerInstallFuse();
            yield return TeleportLocal(new Vector3(10.5f, 0.05f, 6.6f));
            generator.ServerTryInteract(LocalClientId); // solo coloca
            yield return new WaitForSeconds(0.5f);
            generator.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(generator.StartupSeconds + 2.5f);
            Assert.IsTrue(generator.IsPowered);
            yield return Measure("con energía");
            var shadows = Object.FindAnyObjectByType<SomethingWaits.World.LampShadows>();
            shadows.ChecksWalls = false;
            yield return Measure("energía, reparto previo");
            shadows.ChecksWalls = true;
            cam.targetTexture = null;
            target.Release();
            report.Insert(0, $"{SystemInfo.graphicsDeviceName} · {SystemInfo.processorType}\n");
            File.WriteAllText("BuildLogs/perf.txt", report.ToString());
            Debug.Log(report);
            foreach (var (name, _, _) in Spots)
                Assert.Less(medians[("con energía", name)], medians[("sin energía", name)] * 1.4f, name + ": encender la luz no debe hundir los FPS");
        }
    }
}
