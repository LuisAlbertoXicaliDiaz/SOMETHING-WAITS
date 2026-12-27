using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.DebugTools;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Netcode.Components;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.Profiling;
using UnityEditorInternal;
#endif

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Mide el laboratorio a 1920×1080 en calidad Alta y Baja, con y sin energía, con 2 criaturas a la vista/cerca
    /// en cada zona y con las 6 de Pesadilla (verificando que aparecen las 6 y sin mover al Residente de su pared),
    /// en 3 repeticiones de 120 fotogramas tras 1,5 s de estabilización de sombras.
    /// Separa el recorrido limpio (Profiler apagado, conteo real de tirones) del recorrido de diagnóstico (Profiler encendido,
    /// causas concretas) y perfila las 3 peores zonas separando el coste del juego (PlayerLoop) del editor (EditorLoop).
    /// Necesita ventana y tarjeta gráfica (nunca -batchmode).
    /// </summary>
    public class PerformanceTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private const float ZoneSettleSeconds = 1.5f;
        private const int DefaultSampleFrames = 120;
        private const float ResidentFarThresholdMeters = 15f;

        private static readonly (string name, Vector3 at, float yaw)[] Spots =
        {
            ("taller", new Vector3(13.4f, 0.05f, -15.0f), 130f),
            ("pasillo", new Vector3(0f, 0.05f, -22f), 0f),
            ("laboratorio", new Vector3(-9f, 0.05f, 2f), 45f),
            ("generador", new Vector3(6f, 0.05f, 2f), 0f),
            ("planta_alta", new Vector3(20f, 4.05f, -8f), 180f),
        };

        private static readonly (string name, Vector3 at, float yaw)[] AllZones =
        {
            ("taller", new Vector3(13.4f, 0.05f, -15.0f), 130f),
            ("pasillo", new Vector3(0f, 0.05f, -22f), 0f),
            ("laboratorio", new Vector3(-9f, 0.05f, 2f), 45f),
            ("generador", new Vector3(6f, 0.05f, 2f), 0f),
            ("planta_alta", new Vector3(20f, 4.05f, -8f), 180f),
            ("direccion", new Vector3(26.0f, 4.05f, 4.4f), 12f),
            ("muestras", new Vector3(33.8f, 4.05f, -1.2f), 195f),
            ("criogenia", new Vector3(-15.0f, 0.05f, 13.6f), -15f),
            ("quirofano", new Vector3(21.4f, 4.05f, -20.6f), 65f),
            ("muelle", new Vector3(37.2f, 0.05f, -7.2f), 70f),
            ("bioterio", new Vector3(10.0f, 0.05f, 44.0f), 0f),
            ("sotano", new Vector3(5.0f, -3.95f, -15.0f), 10f),
        };

        private static readonly (string zone, Vector3 a, Vector3 b)[] WalkthroughLegs =
        {
            ("seguridad", new Vector3(0f, 0.05f, -22f), new Vector3(0f, 0.05f, -15f)),
            ("pasillo", new Vector3(0f, 0.05f, -13f), new Vector3(0f, 0.05f, 10f)),
            ("laboratorio", new Vector3(-4f, 0.05f, -2f), new Vector3(-16f, 0.05f, 3f)),
            ("criogenia", new Vector3(-15f, 0.05f, 13f), new Vector3(-15f, 0.05f, 23f)),
            ("generador", new Vector3(4f, 0.05f, 2f), new Vector3(13f, 0.05f, 6f)),
            ("taller", new Vector3(13f, 0.05f, -15f), new Vector3(20f, 0.05f, -19f)),
            ("recepcion_alta", new Vector3(13f, 4.05f, -22f), new Vector3(19f, 4.05f, -15f)),
            ("quirofano", new Vector3(21f, 4.05f, -21f), new Vector3(28f, 4.05f, -16f)),
            ("pasillo_alta", new Vector3(20f, 4.05f, -13f), new Vector3(20f, 4.05f, 8f)),
            ("direccion", new Vector3(24f, 4.05f, 4.2f), new Vector3(28.2f, 4.05f, 8.6f)),
            ("muestras", new Vector3(34f, 4.05f, -1.2f), new Vector3(31.2f, 4.05f, -12.0f)),
            ("entreplanta", new Vector3(37f, 4.05f, 1.5f), new Vector3(40f, 4.05f, 10f)),
            ("muelle", new Vector3(38f, 0.05f, -12f), new Vector3(60f, 0.05f, 10f)),
            ("bioterio", new Vector3(-8f, 0.05f, 39f), new Vector3(28f, 0.05f, 54f)),
            ("sotano", new Vector3(-12f, -3.95f, -16f), new Vector3(20f, -3.95f, 4f)),
        };

        private struct ZoneSample
        {
            public float AvgMs;
            public float MedMs;
            public float FpsFromAvg;
            public float FpsFromMed;
            public float P95Ms;
            public float MaxMs;
            public double CpuMs;
            public double GpuMs;
            public int GpuValidCount;
            public double RenderThreadMs;
            public double DrawCalls;
            public double SetPassCalls;
            public double ShadowCasters;
            public double Triangles;
            public double GcBytes;
            public float CreatureDist0;
            public float CreatureDist1;
            public int CreaturesVisible;
            public float ResidentDist;
        }

        private readonly StringBuilder report = new();
        private readonly Dictionary<(string, string), float> medians = new();

        private static void EnsureDebugPanelsClosed()
        {
            foreach (var o in UnityEngine.Object.FindObjectsByType<CreatureDebugOverlay>(FindObjectsInactive.Include))
            {
                o.Visible = false;
                Assert.IsFalse(o.Visible, "El panel F3 debe estar cerrado");
            }
            foreach (var o in UnityEngine.Object.FindObjectsByType<StimulusDebugOverlay>(FindObjectsInactive.Include))
            {
                o.Visible = false;
                Assert.IsFalse(o.Visible, "El panel F2 debe estar cerrado");
            }
            GraphicsPreferences.ShowFps = false;
        }

        private static void AssertFloodedBasementActive(bool requireVisibleSurface)
        {
            var waterZone = UnityEngine.Object.FindAnyObjectByType<FloodedWaterZone>();
            Assert.IsNotNull(waterZone, "Debe existir FloodedWaterZone en la escena");
            Assert.IsTrue(waterZone.IsFlooded, "El agua del sótano debe estar activa (inundado)");
            Assert.IsTrue(waterZone.ContainsWaterAt(new Vector3(5.0f, -3.95f, -15.0f)),
                "El punto de medición del sótano debe estar sobre agua activa");

            if (!requireVisibleSurface) return;
            var surface = GameObject.Find("Superficie_Agua");
            Assert.IsNotNull(surface, "Debe existir Superficie_Agua en el sótano");
            var r = surface.GetComponent<Renderer>();
            Assert.IsNotNull(r, "Superficie_Agua debe tener Renderer");
            Assert.IsTrue(surface.activeInHierarchy && r.enabled,
                "Superficie_Agua debe estar activa y renderizándose al medir el sótano");
        }

        private static CreatureAgent SpawnRequired(CreatureSpawner spawner, Vector3 pos, int seed, string id)
        {
            var ag = spawner.ServerSpawn(pos, seed, id);
            Assert.IsNotNull(ag, $"ServerSpawn devolvió null para '{id}'");
            Assert.IsNotNull(ag.NetworkObject, $"La criatura '{id}' no tiene NetworkObject");
            Assert.IsTrue(ag.NetworkObject.IsSpawned, $"La criatura '{id}' no hizo Spawn de red");
            return ag;
        }

        private static bool IsWallResident(CreatureAgent agent)
        {
            if (agent == null) return false;
            var wall = agent.GetComponent<IWallDweller>();
            return wall != null && wall.Active;
        }

        private static void WarpCreature(CreatureAgent agent, Vector3 pos, Vector3 lookAt)
        {
            var nav = agent.GetComponent<NavMeshAgent>();
            if (nav != null && nav.enabled)
            {
                nav.Warp(pos);
                nav.ResetPath();
                nav.velocity = Vector3.zero;
            }
            else
            {
                agent.transform.position = pos;
            }
            Vector3 to = lookAt - pos;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                agent.transform.rotation = Quaternion.LookRotation(to.normalized);
            var nt = agent.GetComponent<NetworkTransform>();
            if (nt != null && agent.NetworkObject != null && agent.NetworkObject.IsSpawned)
                nt.Teleport(agent.transform.position, agent.transform.rotation, agent.transform.localScale);
        }

        private static bool TryFindFloorNavPoint(Vector3 desired, float floorY, float maxRadius, out Vector3 found)
        {
            found = default;
            if (!NavMesh.SamplePosition(desired, out var hit, maxRadius, NavMesh.AllAreas)) return false;
            if (Mathf.Abs(hit.position.y - floorY) > 1.25f) return false;
            found = hit.position;
            return true;
        }

        /// <summary>
        /// Coloca las dos primeras criaturas (móviles) a la vista o a pocos metros delante del jugador.
        /// En Pesadilla acerca también a las demás móviles, pero NUNCA mueve al Residente de su pared (D-22):
        /// en su lugar devuelve la distancia real a la que queda el Residente en esta zona.
        /// </summary>
        private static (float d0, float d1, int visible, float residentDist) PlaceCreaturesForZone(
            IReadOnlyList<CreatureAgent> creatures,
            Vector3 playerPos,
            float yaw,
            Camera cam)
        {
            if (creatures == null || creatures.Count == 0) return (-1f, -1f, 0, -1f);

            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 eyes = playerPos + Vector3.up * 1.55f;
            float floorY = playerPos.y;

            float[] sideSigns = { -1f, 1f };
            float[] dists = { 4.2f, 3.2f, 5.4f, 2.4f, 6.5f };
            float[] laterals = { 0.9f, 0.35f, 1.5f };

            var placed = new List<Vector3>();
            int frontPlaced = 0;
            CreatureAgent resident = null;
            var movable = new List<CreatureAgent>();

            for (int i = 0; i < creatures.Count; i++)
            {
                var ag = creatures[i];
                if (ag == null) continue;
                if (IsWallResident(ag))
                {
                    resident = ag;
                    continue; // D-22: el Residente vive dentro de la pared, no lo movemos al suelo.
                }
                movable.Add(ag);
            }

            // 1) Dos criaturas móviles delante del jugador, a la vista o a pocos metros.
            int frontCount = Mathf.Min(2, movable.Count);
            for (int i = 0; i < frontCount; i++)
            {
                Vector3 bestPos = Vector3.zero;
                bool hasVisible = false;
                bool hasAny = false;
                float sign = sideSigns[i % 2];

                foreach (float d in dists)
                {
                    foreach (float lat in laterals)
                    {
                        Vector3 cand = playerPos + fwd * d + right * (sign * lat);
                        if (!TryFindFloorNavPoint(cand, floorY, 1.6f, out var navPos)) continue;
                        if (Vector3.Distance(navPos, playerPos) < 1.6f) continue;
                        if (placed.Any(p => Vector3.Distance(p, navPos) < 1.0f)) continue;

                        bool clear = !Physics.Linecast(eyes, navPos + Vector3.up * 1.2f, ~((1 << 1) | (1 << 2)), QueryTriggerInteraction.Ignore);
                        if (clear)
                        {
                            bestPos = navPos;
                            hasVisible = true;
                            hasAny = true;
                            break;
                        }
                        if (!hasAny)
                        {
                            bestPos = navPos;
                            hasAny = true;
                        }
                    }
                    if (hasVisible) break;
                }

                if (!hasAny)
                {
                    for (int k = 0; k < 12 && !hasAny; k++)
                    {
                        float a = (k * 30f + i * 15f) * Mathf.Deg2Rad;
                        Vector3 cand = playerPos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3.5f;
                        if (TryFindFloorNavPoint(cand, floorY, 2.5f, out var navPos) &&
                            Vector3.Distance(navPos, playerPos) >= 1.4f)
                        {
                            bestPos = navPos;
                            hasAny = true;
                        }
                    }
                }

                if (!hasAny && NavMesh.SamplePosition(playerPos + fwd * 2.5f, out var fallbackHit, 5.0f, NavMesh.AllAreas))
                {
                    bestPos = fallbackHit.position;
                    hasAny = true;
                }

                Assert.IsTrue(hasAny, $"No se encontró punto NavMesh cercano para colocar criatura {i} en {playerPos}");
                WarpCreature(movable[i], bestPos, playerPos);
                placed.Add(bestPos);
                frontPlaced++;
            }

            // 2) Resto de criaturas móviles en Pesadilla (excluyendo al Residente).
            for (int i = frontPlaced; i < movable.Count; i++)
            {
                float angle = ((i - frontPlaced) * 80f - 110f) * Mathf.Deg2Rad;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 target = playerPos + dir * 6.5f;
                if (TryFindFloorNavPoint(target, floorY, 4.0f, out var navPos))
                    WarpCreature(movable[i], navPos, playerPos);
            }

            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            int vis = 0;
            for (int i = 0; i < creatures.Count; i++)
            {
                var c = creatures[i];
                if (c == null) continue;
                var b = new Bounds(c.transform.position + Vector3.up * 1.0f, new Vector3(1.0f, 2.0f, 1.0f));
                if (GeometryUtility.TestPlanesAABB(planes, b)) vis++;
            }

            float d0 = movable.Count > 0 ? Vector3.Distance(playerPos, movable[0].transform.position) : -1f;
            float d1 = movable.Count > 1 ? Vector3.Distance(playerPos, movable[1].transform.position) : -1f;
            float resDist = resident != null ? Vector3.Distance(playerPos, resident.transform.position) : -1f;
            return (d0, d1, vis, resDist);
        }

        internal struct DrawCallRecorders : IDisposable
        {
            public ProfilerRecorder Standard;
            public ProfilerRecorder SrpBatcher;
            public ProfilerRecorder Brg;
            public ProfilerRecorder NullGeom;
            public ProfilerRecorder SetPass;

            public static DrawCallRecorders StartNew() => new()
            {
                Standard = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Standard Draw Calls Count"),
                SrpBatcher = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SRP Batcher Draw Calls Count"),
                Brg = ProfilerRecorder.StartNew(ProfilerCategory.Render, "BRG Draw Calls Count"),
                NullGeom = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Null Geometry Draw Calls Count"),
                SetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"),
            };

            public long TotalDrawCalls => Standard.LastValue + SrpBatcher.LastValue + Brg.LastValue + NullGeom.LastValue;
            public long SetPassCalls => SetPass.LastValue;

            public void Dispose()
            {
                Standard.Dispose();
                SrpBatcher.Dispose();
                Brg.Dispose();
                NullGeom.Dispose();
                SetPass.Dispose();
            }
        }

        private IEnumerator MeasureZoneOnce(
            string name,
            Vector3 at,
            float yaw,
            int sampleFrames,
            IReadOnlyList<CreatureAgent> activeCreatures,
            Camera cam,
            PlayerVitals vitals,
            DrawCallRecorders draws,
            ProfilerRecorder casters,
            ProfilerRecorder tris,
            ProfilerRecorder gcAlloc,
            ProfilerRecorder mainThread,
            ProfilerRecorder renderThread,
            Action<ZoneSample> onResult)
        {
            yield return TeleportLocal(at);
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Espera >= 1,5 s reales para que LampShadows termine su retención (0,6 s) y fundido (0,35 s)
            // y WingVisibility estabilice la zona nueva antes de colocar criaturas y medir.
            yield return new WaitForSecondsRealtime(ZoneSettleSeconds);

            float d0 = -1f, d1 = -1f, resDist = -1f;
            int vis = 0;
            if (activeCreatures != null && activeCreatures.Count > 0)
            {
                (d0, d1, vis, resDist) = PlaceCreaturesForZone(activeCreatures, at, yaw, cam);
                yield return Frames(5);
            }
            else
            {
                yield return Frames(5);
            }

            if (name == "sotano")
                AssertFloodedBasementActive(requireVisibleSurface: true);

            var timing = new FrameTiming[1];
            var frames = new List<float>(sampleFrames);
            var gpu = new List<double>(sampleFrames);
            var cpu = new List<double>(sampleFrames);
            var rt = new List<double>(sampleFrames);
            double dcSum = 0, spSum = 0, shSum = 0, triSum = 0, gcSum = 0;

            for (int i = 0; i < sampleFrames; i++)
            {
                yield return null;
                FrameTimingManager.CaptureFrameTimings();
                frames.Add(Time.unscaledDeltaTime * 1000f);
                dcSum += draws.TotalDrawCalls;
                spSum += draws.SetPassCalls;
                shSum += casters.LastValue;
                triSum += tris.LastValue;
                gcSum += gcAlloc.LastValue;

                double cpuSample = 0d;
                double rtSample = 0d;
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                {
                    if (timing[0].gpuFrameTime > 0.0001) gpu.Add(timing[0].gpuFrameTime);
                    if (timing[0].cpuMainThreadFrameTime > 0.0001) cpuSample = timing[0].cpuMainThreadFrameTime;
                    if (timing[0].cpuRenderThreadFrameTime > 0.0001) rtSample = timing[0].cpuRenderThreadFrameTime;
                }
                if (cpuSample <= 0.0001 && mainThread.Valid && mainThread.LastValue > 0)
                    cpuSample = mainThread.LastValue * 1e-6;
                if (cpuSample > 0.0001) cpu.Add(cpuSample);

                if (rtSample <= 0.0001 && renderThread.Valid && renderThread.LastValue > 0)
                    rtSample = renderThread.LastValue * 1e-6;
                if (rtSample > 0.0001) rt.Add(rtSample);
            }

            if (vitals != null)
            {
                Assert.IsFalse(vitals.IsDowned, $"El jugador fue derribado en {name}");
                Assert.IsFalse(vitals.IsDead, $"El jugador murió en {name}");
            }

            float avg = frames.Average();
            frames.Sort();
            float med = frames[frames.Count / 2];
            float p95 = frames[Mathf.Min(frames.Count - 1, Mathf.FloorToInt(frames.Count * 0.95f))];
            float max = frames[frames.Count - 1];

            onResult(new ZoneSample
            {
                AvgMs = avg,
                MedMs = med,
                FpsFromAvg = 1000f / Mathf.Max(0.01f, avg),
                FpsFromMed = 1000f / Mathf.Max(0.01f, med),
                P95Ms = p95,
                MaxMs = max,
                CpuMs = cpu.Count > 0 ? cpu.Average() : 0d,
                GpuMs = gpu.Count > 0 ? gpu.Average() : -1d, // -1 = sin dato GPU válido
                GpuValidCount = gpu.Count,
                RenderThreadMs = rt.Count > 0 ? rt.Average() : 0d,
                DrawCalls = dcSum / Math.Max(1, sampleFrames),
                SetPassCalls = spSum / Math.Max(1, sampleFrames),
                ShadowCasters = shSum / Math.Max(1, sampleFrames),
                Triangles = triSum / Math.Max(1, sampleFrames),
                GcBytes = gcSum / Math.Max(1, sampleFrames),
                CreatureDist0 = d0,
                CreatureDist1 = d1,
                CreaturesVisible = vis,
                ResidentDist = resDist,
            });
        }

        private IEnumerator MeasureList(
            string label,
            (string name, Vector3 at, float yaw)[] list,
            int sampleFrames = DefaultSampleFrames,
            IReadOnlyList<CreatureAgent> activeCreatures = null,
            Dictionary<(string, string), List<ZoneSample>> collector = null)
        {
            using var draws = DrawCallRecorders.StartNew();
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            using var renderThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread");

            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var vitals = player.GetComponent<PlayerVitals>();

            foreach (var (name, at, yaw) in list)
            {
                ZoneSample sample = default;
                yield return MeasureZoneOnce(
                    name, at, yaw, sampleFrames, activeCreatures, cam, vitals,
                    draws, casters, tris, gcAlloc, mainThread, renderThread,
                    s => sample = s);

                medians[(label, name)] = sample.MedMs;
                if (collector != null)
                {
                    if (!collector.TryGetValue((label, name), out var runs))
                    {
                        runs = new List<ZoneSample>();
                        collector[(label, name)] = runs;
                    }
                    runs.Add(sample);
                }

                string gpuText = sample.GpuValidCount > 0 ? $"{sample.GpuMs,5:0.00}" : "  N/D";
                string creatureInfo = "";
                if (activeCreatures != null && activeCreatures.Count > 0)
                {
                    creatureInfo = $"  cr={sample.CreatureDist0:0.0}m/{sample.CreatureDist1:0.0}m(vis={sample.CreaturesVisible})";
                    if (sample.ResidentDist >= 0f)
                        creatureInfo += $"  res={sample.ResidentDist:0.0}m{(sample.ResidentDist > ResidentFarThresholdMeters ? "(LEJOS)" : "")}";
                }
                report.AppendLine(
                    $"{label,-20}{name,-14} avg {sample.AvgMs,6:0.00} ms ({sample.FpsFromAvg,5:0.0} FPS)  med {sample.MedMs,6:0.00}  " +
                    $"p95 {sample.P95Ms,6:0.00}  max {sample.MaxMs,6:0.00}  cpu {sample.CpuMs,5:0.00}  gpu {gpuText}  rt {sample.RenderThreadMs,5:0.00}  " +
                    $"sp {sample.SetPassCalls,4:0}  dc {sample.DrawCalls,4:0}  sh {sample.ShadowCasters,4:0}  tri {sample.Triangles / 1000.0,6:0.0}k  gc {sample.GcBytes,7:0}B{creatureInfo}");
            }
        }

        private IEnumerator Measure(string label) => MeasureList(label, Spots, 120);

        private static double MedianOf(IEnumerable<double> values)
        {
            var sorted = values.OrderBy(v => v).ToArray();
            if (sorted.Length == 0) return 0d;
            int mid = sorted.Length / 2;
            return sorted.Length % 2 == 1 ? sorted[mid] : 0.5 * (sorted[mid - 1] + sorted[mid]);
        }

        private static double HalfRange(IEnumerable<double> values)
        {
            var arr = values.ToArray();
            if (arr.Length == 0) return 0d;
            return 0.5 * (arr.Max() - arr.Min());
        }

        private static string FormatBenchmarkSummary(
            string tag,
            IReadOnlyList<string> completedScenarios,
            (string name, Vector3 at, float yaw)[] zones,
            Dictionary<(string scenario, string zone), List<ZoneSample>> collected)
        {
            var summary = new StringBuilder();
            summary.AppendLine($"[RESUMEN — MEDIANA Y VARIACION (±mitad del rango) — tag={tag}]");
            summary.AppendLine($"Hardware: {SystemInfo.graphicsDeviceName} · {SystemInfo.processorType} · 1920x1080 · VSync=0 · FrameTimingEnabled={FrameTimingManager.IsFeatureEnabled()} · EsperaZona={ZoneSettleSeconds:0.0}s · Muestra={DefaultSampleFrames}f");
            summary.AppendLine("Escenario            Zona           avg_ms (±var)        FPS (±var)       med_ms   p95_ms   max_ms   cpu_ms   gpu_ms   rt_ms     sp    dc    sh     tri       gc_B");
            foreach (var sc in completedScenarios)
            {
                foreach (var (zone, _, _) in zones)
                {
                    if (!collected.TryGetValue((sc, zone), out var runs) || runs.Count == 0) continue;
                    double avgMed = MedianOf(runs.Select(r => (double)r.AvgMs));
                    double avgVar = HalfRange(runs.Select(r => (double)r.AvgMs));
                    double fpsMed = MedianOf(runs.Select(r => (double)r.FpsFromAvg));
                    double fpsVar = HalfRange(runs.Select(r => (double)r.FpsFromAvg));
                    double medMed = MedianOf(runs.Select(r => (double)r.MedMs));
                    double p95Med = MedianOf(runs.Select(r => (double)r.P95Ms));
                    double maxMed = MedianOf(runs.Select(r => (double)r.MaxMs));
                    double cpuMed = MedianOf(runs.Select(r => r.CpuMs));
                    var validGpu = runs.Where(r => r.GpuValidCount > 0).Select(r => r.GpuMs).ToArray();
                    string gpuCol = validGpu.Length > 0 ? $"{MedianOf(validGpu),6:0.00}" : "   N/D";
                    double rtMed = MedianOf(runs.Select(r => r.RenderThreadMs));
                    double spMed = MedianOf(runs.Select(r => r.SetPassCalls));
                    double dcMed = MedianOf(runs.Select(r => r.DrawCalls));
                    double shMed = MedianOf(runs.Select(r => r.ShadowCasters));
                    double triMed = MedianOf(runs.Select(r => r.Triangles));
                    double gcMed = MedianOf(runs.Select(r => r.GcBytes));

                    string resNote = "";
                    if (sc == "alta_pesadilla_6")
                    {
                        double resMed = MedianOf(runs.Select(r => (double)r.ResidentDist));
                        if (resMed >= 0d)
                            resNote = $"  res={resMed:0.0}m{(resMed > ResidentFarThresholdMeters ? "(LEJOS)" : "")}";
                    }

                    summary.AppendLine(
                        $"{sc,-20} {zone,-14} {avgMed,6:0.00} (±{avgVar,4:0.00})  {fpsMed,6:0.0} (±{fpsVar,4:0.0})  " +
                        $"{medMed,6:0.00}   {p95Med,6:0.00}   {maxMed,6:0.00}   {cpuMed,6:0.00}   {gpuCol}   {rtMed,6:0.00}  " +
                        $"{spMed,4:0}  {dcMed,4:0}  {shMed,4:0}  {triMed / 1000.0,6:0.0}k  {gcMed,7:0}{resNote}");
                }
                summary.AppendLine();
            }

            // Resumen de zonas donde el Residente queda lejos en Pesadilla
            if (completedScenarios.Contains("alta_pesadilla_6"))
            {
                var farZones = new List<string>();
                foreach (var (zone, _, _) in zones)
                {
                    if (!collected.TryGetValue(("alta_pesadilla_6", zone), out var runs) || runs.Count == 0) continue;
                    double resMed = MedianOf(runs.Select(r => (double)r.ResidentDist));
                    if (resMed > ResidentFarThresholdMeters)
                        farZones.Add($"{zone} ({resMed:0.0}m)");
                }
                summary.AppendLine($"Residente en pared (D-22, no movido) — zonas donde queda lejos (>{ResidentFarThresholdMeters:0}m): {(farZones.Count > 0 ? string.Join(", ", farZones) : "ninguna")}");
            }
            return summary.ToString();
        }

        private void SaveBenchmarkCheckpoint(
            string tag,
            IReadOnlyList<string> completedScenarios,
            (string name, Vector3 at, float yaw)[] zones,
            Dictionary<(string scenario, string zone), List<ZoneSample>> collected,
            string extraFooter = "")
        {
            Directory.CreateDirectory("BuildLogs");
            string text = FormatBenchmarkSummary(tag, completedScenarios, zones, collected);
            if (!string.IsNullOrEmpty(extraFooter))
                text += "\n" + extraFooter + "\n";
            text += "\n=== DETALLE POR REPETICION ===\n" + report;
            File.WriteAllText($"BuildLogs/perf_013_{tag}.txt", text);
        }

        [UnityTest]
        public IEnumerator OnlyAFewLampsCastShadowsAtOnce()
        {
            yield return WaitGrounded();
            var shadows = UnityEngine.Object.FindAnyObjectByType<LampShadows>();
            Assert.Greater(shadows.Known, 25, "Conoce las lámparas del edificio");
            yield return RestoreMissionPower();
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
            var shadows = UnityEngine.Object.FindAnyObjectByType<LampShadows>();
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
            yield return RestoreMissionPower();
            yield return new WaitForSeconds(2f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PowerDoesNotSinkTheFrameRate()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode)
                Assert.Ignore("Necesita ventana y tarjeta gráfica (sin -batchmode).");
            yield return WaitGrounded();
            EnsureDebugPanelsClosed();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var target = new RenderTexture(1920, 1080, 24);
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<PlayerFlashlight>().ServerUse();
            yield return Measure("sin energía");

            yield return PowerOn();
            yield return Measure("con energía");
            var shadows = UnityEngine.Object.FindAnyObjectByType<LampShadows>();
            shadows.ChecksWalls = false;
            yield return Measure("energía, reparto previo");
            shadows.ChecksWalls = true;
            cam.targetTexture = null;
            target.Release();
            report.Insert(0, $"{SystemInfo.graphicsDeviceName} · {SystemInfo.processorType}\n");
            File.WriteAllText("BuildLogs/perf.txt", report.ToString());
            Debug.Log(report);
            foreach (var (name, _, _) in Spots)
                Assert.Less(medians[("con energía", name)], medians[("sin energía", name)] * 1.4f,
                    name + ": encender la luz no debe hundir los FPS");
        }

        /// <summary>
        /// Prueba corta de validación (1 repetición, 2 zonas: Dirección y Sótano, Alta con luz + 2 criaturas,
        /// más perfilado detallado y un tramo de recorrido con diagnóstico de Profiler) para verificar que salen
        /// datos reales de CPU, GPU, triángulos, draw calls, shadow casters, GC y causas antes del benchmark completo.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator SmokeCheckPerformanceMeasurement()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode)
                Assert.Ignore("Necesita ventana y tarjeta gráfica (nunca -batchmode).");

            yield return WaitGrounded();
            EnsureDebugPanelsClosed();
            AssertFloodedBasementActive(requireVisibleSurface: false);

            var prevLevel = GraphicsPreferences.Level;
            var prevVsync = GraphicsPreferences.VSync;
            var prevLimit = GraphicsPreferences.FrameLimit;
            var vitals = player.GetComponent<PlayerVitals>();

            var target = new RenderTexture(1920, 1080, 24);
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<PlayerFlashlight>().ServerUse();

            var spawned = new List<CreatureAgent>();
            var collected = new Dictionary<(string, string), List<ZoneSample>>();
            bool removedPrey = false;

#if UNITY_EDITOR
            bool prevProfilerEnabled = ProfilerDriver.enabled;
            bool prevProfileEditor = ProfilerDriver.profileEditor;
            bool prevDeep = ProfilerDriver.deepProfiling;
            ProfilerDriver.enabled = false;
            Profiler.enabled = false;
#endif

            try
            {
                GraphicsPreferences.VSync = false;
                GraphicsPreferences.FrameLimit = 0;
                GraphicsPreferences.Level = GraphicsLevel.High;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return PowerOn();

                if (vitals != null)
                {
                    PreyRegistry.Remove(vitals);
                    removedPrey = true;
                }

                var spawner = UnityEngine.Object.FindAnyObjectByType<CreatureSpawner>();
                Assert.IsNotNull(spawner, "Debe existir CreatureSpawner");
                spawned.Add(SpawnRequired(spawner, new Vector3(24.0f, 4.0f, 6.0f), 101, "huesped"));
                spawned.Add(SpawnRequired(spawner, new Vector3(10.0f, 0.0f, 4.0f), 102, "cabrio"));
                yield return new WaitForSecondsRealtime(0.5f);

                var twoZones = new[]
                {
                    ("direccion", new Vector3(26.0f, 4.05f, 4.4f), 12f),
                    ("sotano", new Vector3(5.0f, -3.95f, -15.0f), 10f),
                };

                yield return MeasureList("alta_2_criaturas", twoZones, DefaultSampleFrames, spawned, collected);

                var smoke = new StringBuilder();
                smoke.AppendLine(FormatBenchmarkSummary("smoke", new[] { "alta_2_criaturas" }, twoZones, collected));
                smoke.AppendLine("=== DETALLE ===");
                smoke.AppendLine(report.ToString());

                // Descubrir contadores disponibles de Render > 0 en Unity 6 / URP 17
                yield return AppendAvailableRenderCounters(smoke);

                // Perfilado detallado de ambas zonas
                AppendRenderPipelineAudit(smoke);
                foreach (var z in twoZones)
                    yield return ProfileZoneDetailed(z.Item1, z.Item2, z.Item3, spawned, cam, smoke);

                // Diagnóstico de causas en 2 tramos del recorrido
                smoke.AppendLine("=== PRUEBA DE DIAGNOSTICO DE CAUSAS (DIRECCION Y SOTANO) ===");
                var twoLegs = new[]
                {
                    ("direccion", new Vector3(24f, 4.05f, 4.2f), new Vector3(28.2f, 4.05f, 8.6f)),
                    ("sotano", new Vector3(-12f, -3.95f, -16f), new Vector3(20f, -3.95f, 4f)),
                };
                yield return RunWalkthroughLegsWithProfiler(1, twoLegs, smoke, thresholdMs: 10f);

                Directory.CreateDirectory("BuildLogs");
                File.WriteAllText("BuildLogs/perf_013_smoke.txt", smoke.ToString());
                Debug.Log(smoke.ToString());

                // Comprobar que los contadores básicos no son 0 sospechoso
                foreach (var z in twoZones)
                {
                    var s = collected[("alta_2_criaturas", z.Item1)][0];
                    Assert.Greater(s.AvgMs, 0.5f, $"{z.Item1}: avg_ms sospechoso");
                    Assert.Greater(s.CpuMs, 0.5d, $"{z.Item1}: cpu_ms salió 0");
                    Assert.Greater(s.GpuMs, 0.1d, $"{z.Item1}: gpu_ms salió 0 o N/D");
                    Assert.Greater(s.DrawCalls, 10d, $"{z.Item1}: draw calls salió 0");
                    Assert.Greater(s.SetPassCalls, 10d, $"{z.Item1}: SetPass Calls salió 0");
                    Assert.Greater(s.Triangles, 1000d, $"{z.Item1}: triángulos salió 0");
                }
            }
            finally
            {
#if UNITY_EDITOR
                ProfilerDriver.enabled = prevProfilerEnabled;
                ProfilerDriver.profileEditor = prevProfileEditor;
                ProfilerDriver.deepProfiling = prevDeep;
                Profiler.enabled = prevProfilerEnabled;
#endif
                if (removedPrey && vitals != null) PreyRegistry.Add(vitals);
                foreach (var ag in spawned)
                    if (ag != null && ag.NetworkObject != null && ag.NetworkObject.IsSpawned) ag.NetworkObject.Despawn(true);
                MatchSetup.Reset();
                GraphicsPreferences.Level = prevLevel;
                GraphicsPreferences.VSync = prevVsync;
                GraphicsPreferences.FrameLimit = prevLimit;
                cam.targetTexture = null;
                target.Release();
            }
        }

        /// <summary>
        /// Benchmark completo del Encargo 013 (Parte 5): 12 zonas, Alta y Baja, con y sin luz,
        /// 2 criaturas colocadas cerca/a la vista en cada zona y 6 de Pesadilla (verificadas con Assert, sin mover al Residente).
        /// 3 repeticiones de 120 fotogramas tras 1,5 s de espera real por zona, guardando al acabar cada escenario.
        /// Al final (tras las 3 repeticiones limpias con Profiler apagado), perfila las 3 peores zonas
        /// separando el coste del juego (PlayerLoop) del coste del editor (EditorLoop) e inspecciona la escena.
        /// </summary>
        [UnityTest, Timeout(2700000)]
        public IEnumerator BenchmarkAllZonesAndScenarios()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode)
                Assert.Ignore("Necesita ventana y tarjeta gráfica (nunca -batchmode).");

            yield return WaitGrounded();
            EnsureDebugPanelsClosed();
            AssertFloodedBasementActive(requireVisibleSurface: false);

            string tag = Environment.GetEnvironmentVariable("SW_PERF_TAG");
            if (string.IsNullOrWhiteSpace(tag)) tag = "latest";

            var prevLevel = GraphicsPreferences.Level;
            var prevVsync = GraphicsPreferences.VSync;
            var prevLimit = GraphicsPreferences.FrameLimit;
            var vitals = player.GetComponent<PlayerVitals>();

            var target = new RenderTexture(1920, 1080, 24);
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<PlayerFlashlight>().ServerUse();

            var spawned = new List<CreatureAgent>();
            var collected = new Dictionary<(string scenario, string zone), List<ZoneSample>>();
            var completedScenarios = new List<string>();
            bool removedPrey = false;

#if UNITY_EDITOR
            bool prevProfilerEnabled = ProfilerDriver.enabled;
            bool prevProfileEditor = ProfilerDriver.profileEditor;
            bool prevDeep = ProfilerDriver.deepProfiling;
            ProfilerDriver.enabled = false;
            Profiler.enabled = false;
#endif

            try
            {
                const int repetitions = 3;

                GraphicsPreferences.VSync = false;
                GraphicsPreferences.FrameLimit = 0;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;

                // 1) Alta sin luz (3 repeticiones)
                GraphicsPreferences.Level = GraphicsLevel.High;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return Frames(15);
                for (int rep = 1; rep <= repetitions; rep++)
                {
                    report.AppendLine($"--- alta_sin_luz (rep {rep}/{repetitions}) ---");
                    yield return MeasureList("alta_sin_luz", AllZones, DefaultSampleFrames, null, collected);
                }
                completedScenarios.Add("alta_sin_luz");
                SaveBenchmarkCheckpoint(tag, completedScenarios, AllZones, collected);

                // 2) Baja sin luz (3 repeticiones)
                GraphicsPreferences.Level = GraphicsLevel.Low;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return Frames(15);
                for (int rep = 1; rep <= repetitions; rep++)
                {
                    report.AppendLine($"--- baja_sin_luz (rep {rep}/{repetitions}) ---");
                    yield return MeasureList("baja_sin_luz", AllZones, DefaultSampleFrames, null, collected);
                }
                completedScenarios.Add("baja_sin_luz");
                SaveBenchmarkCheckpoint(tag, completedScenarios, AllZones, collected);

                // Encender energía
                yield return PowerOn();

                // 3) Baja con luz (3 repeticiones)
                for (int rep = 1; rep <= repetitions; rep++)
                {
                    report.AppendLine($"--- baja_con_luz (rep {rep}/{repetitions}) ---");
                    yield return MeasureList("baja_con_luz", AllZones, DefaultSampleFrames, null, collected);
                }
                completedScenarios.Add("baja_con_luz");
                SaveBenchmarkCheckpoint(tag, completedScenarios, AllZones, collected);

                // 4) Alta con luz (3 repeticiones)
                GraphicsPreferences.Level = GraphicsLevel.High;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return Frames(15);
                for (int rep = 1; rep <= repetitions; rep++)
                {
                    report.AppendLine($"--- alta_con_luz (rep {rep}/{repetitions}) ---");
                    yield return MeasureList("alta_con_luz", AllZones, DefaultSampleFrames, null, collected);
                }
                completedScenarios.Add("alta_con_luz");
                SaveBenchmarkCheckpoint(tag, completedScenarios, AllZones, collected);

                // Evitar que las criaturas capturen/derriben al jugador durante las mediciones de criaturas.
                if (vitals != null)
                {
                    PreyRegistry.Remove(vitals);
                    removedPrey = true;
                }

                // 5) Alta con luz + 2 criaturas colocadas cerca/a la vista en cada zona (3 repeticiones)
                var spawner = UnityEngine.Object.FindAnyObjectByType<CreatureSpawner>();
                Assert.IsNotNull(spawner, "Debe existir CreatureSpawner en la escena");
                spawned.Add(SpawnRequired(spawner, new Vector3(24.0f, 4.0f, 6.0f), 101, "huesped"));
                spawned.Add(SpawnRequired(spawner, new Vector3(10.0f, 0.0f, 4.0f), 102, "cabrio"));
                Assert.AreEqual(2, spawned.Count, "Deben aparecer 2 criaturas");
                Assert.AreEqual(2, CreatureAgent.All.Count, "Deben estar activas exactamente 2 criaturas");
                yield return new WaitForSecondsRealtime(1.0f);

                for (int rep = 1; rep <= repetitions; rep++)
                {
                    report.AppendLine($"--- alta_2_criaturas (rep {rep}/{repetitions}) ---");
                    yield return MeasureList("alta_2_criaturas", AllZones, DefaultSampleFrames, spawned, collected);
                }
                completedScenarios.Add("alta_2_criaturas");
                SaveBenchmarkCheckpoint(tag, completedScenarios, AllZones, collected);

                // 6) Alta con luz + las 6 criaturas de Pesadilla (verificadas; el Residente permanece en su pared) (3 repeticiones)
                MatchSetup.SetDifficulty(MatchDifficulty.Pesadilla);
                var extra = new[]
                {
                    ("rastreador", new Vector3(0f, 0f, -8f)),
                    ("observador", new Vector3(20f, 4f, -6f)),
                    ("trepador", new Vector3(38f, 0f, -10f)),
                    ("residente", new Vector3(-9f, 0f, 1f)),
                };
                int seed = 200;
                foreach (var (id, pos) in extra)
                    spawned.Add(SpawnRequired(spawner, pos, seed++, id));

                Assert.AreEqual(6, spawned.Count, "Deben aparecer las 6 criaturas de Pesadilla");
                Assert.AreEqual(6, CreatureAgent.All.Count, "CreatureAgent.All debe tener las 6 criaturas activas");
                yield return new WaitForSecondsRealtime(1.0f);

                for (int rep = 1; rep <= repetitions; rep++)
                {
                    report.AppendLine($"--- alta_pesadilla_6 (rep {rep}/{repetitions}) ---");
                    yield return MeasureList("alta_pesadilla_6", AllZones, DefaultSampleFrames, spawned, collected);
                }
                completedScenarios.Add("alta_pesadilla_6");

                // Determinar las 3 peores zonas en alta_2_criaturas (por avg_ms mediano)
                var worst3 = AllZones
                    .Select(z => (z.name, z.at, z.yaw, avgMs: MedianOf(collected[("alta_2_criaturas", z.name)].Select(r => (double)r.AvgMs))))
                    .OrderByDescending(x => x.avgMs)
                    .Take(3)
                    .ToArray();

                string worstLine = $"Top 3 peores zonas en alta_2_criaturas: {string.Join(", ", worst3.Select(w => $"{w.name} ({w.avgMs:0.00} ms / {1000.0 / w.avgMs:0.0} FPS)"))}";
                SaveBenchmarkCheckpoint(tag, completedScenarios, AllZones, collected, worstLine);
                Debug.Log(worstLine);

                // Perfilado profundo (Profiler + separación Juego vs Editor + inventario de render) en las 3 peores zonas
                // Se hace con las 2 criaturas principales (despawneando las 4 extra de Pesadilla primero).
                for (int i = spawned.Count - 1; i >= 2; i--)
                {
                    if (spawned[i] != null && spawned[i].NetworkObject != null && spawned[i].NetworkObject.IsSpawned)
                        spawned[i].NetworkObject.Despawn(true);
                    spawned.RemoveAt(i);
                }
                MatchSetup.Reset();
                yield return Frames(10);

                var profileReport = new StringBuilder();
                profileReport.AppendLine($"[PERFILADO 3 PEORES ZONAS — tag={tag}]");
                profileReport.AppendLine($"Hardware: {SystemInfo.graphicsDeviceName} · {SystemInfo.processorType} · 1920x1080 · Alta con luz + 2 criaturas");
                AppendRenderPipelineAudit(profileReport);

                foreach (var w in worst3)
                {
                    yield return ProfileZoneDetailed(w.name, w.at, w.yaw, spawned, cam, profileReport);
                }

                File.WriteAllText($"BuildLogs/perf_profile_013_{tag}.txt", profileReport.ToString());
                Debug.Log(profileReport.ToString());
            }
            finally
            {
#if UNITY_EDITOR
                ProfilerDriver.enabled = prevProfilerEnabled;
                ProfilerDriver.profileEditor = prevProfileEditor;
                ProfilerDriver.deepProfiling = prevDeep;
                Profiler.enabled = prevProfilerEnabled;
#endif
                if (removedPrey && vitals != null) PreyRegistry.Add(vitals);
                foreach (var ag in spawned)
                    if (ag != null && ag.NetworkObject != null && ag.NetworkObject.IsSpawned) ag.NetworkObject.Despawn(true);
                MatchSetup.Reset();
                GraphicsPreferences.Level = prevLevel;
                GraphicsPreferences.VSync = prevVsync;
                GraphicsPreferences.FrameLimit = prevLimit;
                cam.targetTexture = null;
                target.Release();
            }
        }

        /// <summary>
        /// Toma las 12 capturas exactas de AllZones a 1920x1080 en calidad Alta, con energía y linterna encendida,
        /// respetando la misma espera de estabilización (1,5 s) que el benchmark, para comparar antes/después a ojo.
        /// Guarda en BuildLogs/Captures/perf_013_{tag}_{nn}_{zona}.png usando SW_PERF_TAG.
        /// Necesita ventana y tarjeta gráfica (nunca -batchmode).
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureAllZones()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode)
                Assert.Ignore("Necesita ventana y tarjeta gráfica (nunca -batchmode).");

            yield return WaitGrounded();
            EnsureDebugPanelsClosed();
            AssertFloodedBasementActive(requireVisibleSurface: false);

            string tag = Environment.GetEnvironmentVariable("SW_PERF_TAG");
            if (string.IsNullOrWhiteSpace(tag)) tag = "latest";

            var prevLevel = GraphicsPreferences.Level;
            var prevVsync = GraphicsPreferences.VSync;
            var prevLimit = GraphicsPreferences.FrameLimit;

            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<PlayerFlashlight>().ServerUse();

            try
            {
                GraphicsPreferences.VSync = false;
                GraphicsPreferences.FrameLimit = 0;
                GraphicsPreferences.Level = GraphicsLevel.High;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return PowerOn();

                string outDir = Path.Combine("BuildLogs", "Captures", $"perf_013_{tag}");
                Directory.CreateDirectory(outDir);

                for (int i = 0; i < AllZones.Length; i++)
                {
                    var (name, at, yaw) = AllZones[i];
                    yield return TeleportLocal(at);
                    player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    yield return new WaitForSecondsRealtime(ZoneSettleSeconds);
                    yield return Frames(5);

                    if (name == "sotano")
                        AssertFloodedBasementActive(requireVisibleSurface: true);

                    cam.Render();
                    var prevActive = RenderTexture.active;
                    RenderTexture.active = target;
                    var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    tex.Apply();
                    RenderTexture.active = prevActive;

                    string file = Path.Combine(outDir, $"{i + 1:00}_{name}.png");
                    File.WriteAllBytes(file, tex.EncodeToPNG());

                    float maxChannel = 0f;
                    var pixels = tex.GetPixels32();
                    for (int p = 0; p < pixels.Length; p += 16)
                    {
                        var c = pixels[p];
                        float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                        if (m > maxChannel) maxChannel = m;
                    }
                    UnityEngine.Object.Destroy(tex);
                    Assert.Greater(maxChannel, 15f, $"Imagen negra en zona {name} ({file})");
                }
            }
            finally
            {
                GraphicsPreferences.Level = prevLevel;
                GraphicsPreferences.VSync = prevVsync;
                GraphicsPreferences.FrameLimit = prevLimit;
                cam.targetTexture = null;
                target.Release();
            }
        }

        /// <summary>
        /// Recorrido doble LIMPIO (Profiler APAGADO) a velocidad de carrera (5,6 m/s) por todas las zonas en Alta con luz.
        /// Sirve para medir los tirones reales (>33 ms, >50 ms, >100 ms) y compararlos con la meta sin el sobrecoste del Profiler.
        /// DEBE ejecutarse solo, en un Unity recién abierto.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WalkthroughSpikesTwoPasses()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode)
                Assert.Ignore("Necesita ventana y tarjeta gráfica (nunca -batchmode).");

            yield return WaitGrounded();
            EnsureDebugPanelsClosed();
            AssertFloodedBasementActive(requireVisibleSurface: false);

            var prevLevel = GraphicsPreferences.Level;
            var prevVsync = GraphicsPreferences.VSync;
            var prevLimit = GraphicsPreferences.FrameLimit;

            var target = new RenderTexture(1920, 1080, 24);
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<PlayerFlashlight>().ServerUse();

            var log = new StringBuilder();
#if UNITY_EDITOR
            bool prevProfilerEnabled = ProfilerDriver.enabled;
            bool prevProfileEditor = ProfilerDriver.profileEditor;
            bool prevDeep = ProfilerDriver.deepProfiling;
            ProfilerDriver.enabled = false;
            Profiler.enabled = false;
#endif

            try
            {
                GraphicsPreferences.Level = GraphicsLevel.High;
                GraphicsPreferences.VSync = false;
                GraphicsPreferences.FrameLimit = 0;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return PowerOn();

                using var draws = DrawCallRecorders.StartNew();
                using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
                using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
                using var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
                using var mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");

                var timing = new FrameTiming[1];
                const float runSpeed = 5.6f;

                log.AppendLine($"[RECORRIDO LIMPIO — PROFILER APAGADO]");
                log.AppendLine($"Hardware: {SystemInfo.graphicsDeviceName} · {SystemInfo.processorType} · 1920x1080 · Alta con luz · VSync=0 · FrameTimingEnabled={FrameTimingManager.IsFeatureEnabled()}");
                log.AppendLine("Nota: ejecutado solo en Unity recién abierto. Mide desde el fotograma de entrada a cada zona.\n");

                for (int pass = 1; pass <= 2; pass++)
                {
                    int spikes33 = 0, spikes50 = 0, spikes100 = 0;
                    int entrySpikes50 = 0, entrySpikes100 = 0;
                    float worstMs = 0f, worstEntryMs = 0f;
                    string worstZone = "", worstEntryZone = "";
                    log.AppendLine($"=== PASADA {pass} (LIMPIA) ===");

                    foreach (var (zone, a, b) in WalkthroughLegs)
                    {
                        Vector3 dir = b - a;
                        float dist = dir.magnitude;
                        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

                        player.GetComponent<ServerMovementGuard>().ServerAcceptTeleport(a);
                        motor.TeleportOwner(a);
                        player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                        float duration = Mathf.Clamp(dist / runSpeed, 1.0f, 3.5f);
                        float elapsed = 0f;
                        int stepIndex = 0;

                        while (elapsed < duration)
                        {
                            if (stepIndex > 0)
                            {
                                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
                                elapsed += dt;
                                float u = Mathf.Clamp01(elapsed / duration);
                                Vector3 p = Vector3.Lerp(a, b, u);
                                player.GetComponent<ServerMovementGuard>().ServerAcceptTeleport(p);
                                motor.TeleportOwner(p);
                                player.transform.rotation = Quaternion.Euler(0f, yaw + Mathf.Sin(u * Mathf.PI * 2f) * 28f, 0f);
                            }

                            yield return null;
                            FrameTimingManager.CaptureFrameTimings();
                            float ms = Time.unscaledDeltaTime * 1000f;
                            bool isEntry = stepIndex < 2;
                            stepIndex++;

                            if (ms > worstMs) { worstMs = ms; worstZone = zone; }
                            if (isEntry && ms > worstEntryMs) { worstEntryMs = ms; worstEntryZone = zone; }
                            if (ms > 33f)
                            {
                                spikes33++;
                                if (ms > 50f) { spikes50++; if (isEntry) entrySpikes50++; }
                                if (ms > 100f) { spikes100++; if (isEntry) entrySpikes100++; }

                                double gpuMs = -1, cpuMs = 0;
                                if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                                {
                                    if (timing[0].gpuFrameTime > 0.0001) gpuMs = timing[0].gpuFrameTime;
                                    cpuMs = timing[0].cpuMainThreadFrameTime;
                                }
                                if (cpuMs <= 0.0001 && mainThread.Valid && mainThread.LastValue > 0)
                                    cpuMs = mainThread.LastValue * 1e-6;

                                string gpuTxt = gpuMs > 0 ? $"{gpuMs,5:0.0}" : "  N/D";
                                string kind = isEntry ? "ENT" : "REC";
                                Vector3 pos = player.transform.position;
                                log.AppendLine(
                                    $"  [P{pass}][{kind}] {zone,-15} pos=({pos.x:0.0},{pos.y:0.0},{pos.z:0.0})  " +
                                    $"dt={ms,6:0.0}ms  cpu={cpuMs,5:0.0}  gpu={gpuTxt}  gc={gcAlloc.LastValue,7}B  " +
                                    $"sp={draws.SetPassCalls}  dc={draws.TotalDrawCalls}  sh={casters.LastValue}  tri={tris.LastValue / 1000}k");
                            }
                        }
                    }

                    log.AppendLine(
                        $"Resumen Pasada {pass}: total(>33ms={spikes33}, >50ms={spikes50}, >100ms={spikes100}, peor={worstMs:0.0}ms en {worstZone}) | " +
                        $"entrada(>50ms={entrySpikes50}, >100ms={entrySpikes100}, peor={worstEntryMs:0.0}ms en {worstEntryZone})\n");
                }

                string tag = Environment.GetEnvironmentVariable("SW_PERF_TAG");
                if (string.IsNullOrWhiteSpace(tag)) tag = "latest";
                Directory.CreateDirectory("BuildLogs");
                File.WriteAllText($"BuildLogs/perf_spikes_clean_013_{tag}.txt", log.ToString());
                Debug.Log(log.ToString());
            }
            finally
            {
#if UNITY_EDITOR
                ProfilerDriver.enabled = prevProfilerEnabled;
                ProfilerDriver.profileEditor = prevProfileEditor;
                ProfilerDriver.deepProfiling = prevDeep;
                Profiler.enabled = prevProfilerEnabled;
#endif
                GraphicsPreferences.Level = prevLevel;
                GraphicsPreferences.VSync = prevVsync;
                GraphicsPreferences.FrameLimit = prevLimit;
                cam.targetTexture = null;
                target.Release();
            }
        }

        /// <summary>
        /// Recorrido doble de DIAGNÓSTICO (Profiler ENCENDIDO) para averiguar la causa concreta de cada tirón > 33 ms.
        /// Analiza cada tirón inmediatamente tras ocurrir (para que no se pierda del buffer del Profiler) y descarta
        /// el fotograma de análisis siguiente para no generar falsos tirones. Si algún fotograma aun así faltara en
        /// el Profiler, se contabiliza aparte como «sin datos», nunca como 0 ms.
        /// DEBE ejecutarse solo, en un Unity recién abierto.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WalkthroughSpikesDiagnoseWithProfiler()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || Application.isBatchMode)
                Assert.Ignore("Necesita ventana y tarjeta gráfica (nunca -batchmode).");

            yield return WaitGrounded();
            EnsureDebugPanelsClosed();
            AssertFloodedBasementActive(requireVisibleSurface: false);

            var prevLevel = GraphicsPreferences.Level;
            var prevVsync = GraphicsPreferences.VSync;
            var prevLimit = GraphicsPreferences.FrameLimit;

            var target = new RenderTexture(1920, 1080, 24);
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<PlayerFlashlight>().ServerUse();

            var log = new StringBuilder();
#if UNITY_EDITOR
            bool prevProfilerEnabled = ProfilerDriver.enabled;
            bool prevProfileEditor = ProfilerDriver.profileEditor;
            bool prevDeep = ProfilerDriver.deepProfiling;
            int prevMaxMem = Profiler.maxUsedMemory;
#endif

            try
            {
                GraphicsPreferences.Level = GraphicsLevel.High;
                GraphicsPreferences.VSync = false;
                GraphicsPreferences.FrameLimit = 0;
                GraphicsPreferences.ApplyTo(cam);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return PowerOn();

                log.AppendLine($"[RECORRIDO DIAGNOSTICO — PROFILER ENCENDIDO SOLO PARA CAUSAS]");
                log.AppendLine($"Hardware: {SystemInfo.graphicsDeviceName} · {SystemInfo.processorType} · 1920x1080 · Alta con luz · VSync=0");
                log.AppendLine("Nota: los tiempos aquí incluyen la sobrecarga del Profiler; el conteo oficial contra la meta viene de WalkthroughSpikesTwoPasses (Profiler apagado).\n");

                for (int pass = 1; pass <= 2; pass++)
                {
                    log.AppendLine($"=== PASADA {pass} (DIAGNOSTICO PROFILER) ===");
                    yield return RunWalkthroughLegsWithProfiler(pass, WalkthroughLegs, log, thresholdMs: 33f);
                }

                string tag = Environment.GetEnvironmentVariable("SW_PERF_TAG");
                if (string.IsNullOrWhiteSpace(tag)) tag = "latest";
                Directory.CreateDirectory("BuildLogs");
                File.WriteAllText($"BuildLogs/perf_spikes_diag_013_{tag}.txt", log.ToString());
                Debug.Log(log.ToString());
            }
            finally
            {
#if UNITY_EDITOR
                ProfilerDriver.enabled = prevProfilerEnabled;
                ProfilerDriver.profileEditor = prevProfileEditor;
                ProfilerDriver.deepProfiling = prevDeep;
                Profiler.enabled = prevProfilerEnabled;
                Profiler.maxUsedMemory = prevMaxMem;
#endif
                GraphicsPreferences.Level = prevLevel;
                GraphicsPreferences.VSync = prevVsync;
                GraphicsPreferences.FrameLimit = prevLimit;
                cam.targetTexture = null;
                target.Release();
            }
        }

        private IEnumerator RunWalkthroughLegsWithProfiler(
            int pass,
            (string zone, Vector3 a, Vector3 b)[] legs,
            StringBuilder log,
            float thresholdMs)
        {
#if UNITY_EDITOR
            Profiler.maxUsedMemory = 512 * 1024 * 1024;
            ProfilerDriver.deepProfiling = false;
            ProfilerDriver.profileEditor = true;
            ProfilerDriver.enabled = true;
            Profiler.enabled = true;
            ProfilerDriver.ClearAllFrames();
            yield return Frames(3);
#endif
            using var draws = DrawCallRecorders.StartNew();
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");

            const float runSpeed = 5.6f;
            int spikesTotal = 0, withData = 0, withoutData = 0;
            int game33 = 0, game50 = 0, game100 = 0;
            float worstGameMs = 0f;
            string worstGameZone = "";

            foreach (var (zone, a, b) in legs)
            {
                Vector3 dir = b - a;
                float dist = dir.magnitude;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

                player.GetComponent<ServerMovementGuard>().ServerAcceptTeleport(a);
                motor.TeleportOwner(a);
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                float duration = Mathf.Clamp(dist / runSpeed, 1.0f, 3.5f);
                float elapsed = 0f;
                int stepIndex = 0;

                while (elapsed < duration)
                {
                    if (stepIndex > 0)
                    {
                        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
                        elapsed += dt;
                        float u = Mathf.Clamp01(elapsed / duration);
                        Vector3 p = Vector3.Lerp(a, b, u);
                        player.GetComponent<ServerMovementGuard>().ServerAcceptTeleport(p);
                        motor.TeleportOwner(p);
                        player.transform.rotation = Quaternion.Euler(0f, yaw + Mathf.Sin(u * Mathf.PI * 2f) * 28f, 0f);
                    }

                    yield return null;
                    float ms = Time.unscaledDeltaTime * 1000f;
                    bool isEntry = stepIndex < 2;
                    stepIndex++;

                    if (ms <= thresholdMs) continue;

                    spikesTotal++;
                    Vector3 pos = player.transform.position;
                    long gc = gcAlloc.LastValue;
                    long sp = draws.SetPassCalls;
                    long dc = draws.TotalDrawCalls;
                    long sh = casters.LastValue;
                    long tr = tris.LastValue;

                    // Capturar índice inmediato y esperar 1 frame para que el Profiler cierre el fotograma exacto sin que salga del buffer.
                    int approxIdx = -1;
#if UNITY_EDITOR
                    approxIdx = ProfilerDriver.lastFrameIndex;
#endif
                    yield return null;

                    bool hasData = TryDescribeSpikeFromProfiler(approxIdx, out string causeDetail, out float playerLoopMs, out float editorLoopMs, out float gpuProfMs);
                    string kind = isEntry ? "ENT" : "REC";
                    if (hasData)
                    {
                        withData++;
                        if (playerLoopMs > worstGameMs) { worstGameMs = playerLoopMs; worstGameZone = zone; }
                        if (playerLoopMs > 33f) game33++;
                        if (playerLoopMs > 50f) game50++;
                        if (playerLoopMs > 100f) game100++;

                        string gpuTxt = gpuProfMs > 0.001f ? $"{gpuProfMs,5:0.0}ms" : "  N/D";
                        log.AppendLine(
                            $"  [P{pass}][{kind}] {zone,-15} pos=({pos.x:0.0},{pos.y:0.0},{pos.z:0.0})  " +
                            $"dt={ms,6:0.0}ms  juego={playerLoopMs,5:0.0}ms  editor={editorLoopMs,5:0.0}ms  gpuProf={gpuTxt}  " +
                            $"gc={gc,7}B  sp={sp}  dc={dc}  sh={sh}  tri={tr / 1000}k");
                        log.AppendLine($"        Causa Profiler: {causeDetail}");
                    }
                    else
                    {
                        withoutData++;
                        log.AppendLine(
                            $"  [P{pass}][{kind}] {zone,-15} pos=({pos.x:0.0},{pos.y:0.0},{pos.z:0.0})  " +
                            $"dt={ms,6:0.0}ms  [SIN DATOS PROFILER: {causeDetail}]  gc={gc,7}B  sp={sp}  dc={dc}  sh={sh}  tri={tr / 1000}k");
                    }

                    // Descartar el frame inmediatamente posterior a leer el Profiler para que el análisis no contamine la siguiente iteración.
                    yield return null;
                }
            }

            log.AppendLine(
                $"Resumen Diagnóstico Pasada {pass}: tirones>{thresholdMs:0}ms={spikesTotal} (conDatos={withData}, sinDatos={withoutData}) | " +
                $"soloJuegoConDatos(>33ms={game33}, >50ms={game50}, >100ms={game100}, peor={worstGameMs:0.0}ms en {worstGameZone})\n");
        }

        // ---------------- Diagnóstico Profiler e inventario de escena ----------------

        private static IEnumerator AppendAvailableRenderCounters(StringBuilder sb)
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var recorders = new List<(string name, ProfilerRecorder rec)>();
            foreach (var h in handles)
            {
                var desc = ProfilerRecorderHandle.GetDescription(h);
                if (desc.Category != ProfilerCategory.Render) continue;
                recorders.Add((desc.Name, ProfilerRecorder.StartNew(desc.Category, desc.Name)));
            }
            yield return Frames(3);
            sb.AppendLine("=== CONTADORES RENDER DISPONIBLES (>0 EN ESTA VISTA) ===");
            foreach (var (name, rec) in recorders)
            {
                if (rec.Valid && rec.LastValue > 0)
                    sb.AppendLine($"  {name,-48} = {rec.LastValue}");
                rec.Dispose();
            }
            sb.AppendLine();
        }

        private static void AppendRenderPipelineAudit(StringBuilder sb)
        {
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                sb.AppendLine($"URP Asset: {urp.name} | RenderScale={urp.renderScale:0.00} | HDR={urp.supportsHDR} | MSAA={urp.msaaSampleCount} | " +
                              $"RequireDepth={urp.supportsCameraDepthTexture} | RequireOpaque={urp.supportsCameraOpaqueTexture} | " +
                              $"ShadowDist={urp.shadowDistance:0.0} | MainShadowRes={urp.mainLightShadowmapResolution} | AddShadowRes={urp.additionalLightsShadowmapResolution} | " +
                              $"SRPBatcher={urp.useSRPBatcher}");
            }

            var allLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            int activeLights = allLights.Count(l => l.enabled && l.gameObject.activeInHierarchy);
            int shadowLights = allLights.Count(l => l.shadows != LightShadows.None);
            int activeShadowLights = allLights.Count(l => l.enabled && l.gameObject.activeInHierarchy && l.shadows != LightShadows.None);
            int pointShadow = allLights.Count(l => l.type == LightType.Point && l.shadows != LightShadows.None);
            int spotShadow = allLights.Count(l => l.type == LightType.Spot && l.shadows != LightShadows.None);
            int dirShadow = allLights.Count(l => l.type == LightType.Directional && l.shadows != LightShadows.None);
            var lampShadows = UnityEngine.Object.FindAnyObjectByType<LampShadows>();

            var allParticles = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include);
            var allAudio = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include);
            var allRenderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            int staticRenderers = allRenderers.Count(r => r.gameObject.isStatic);

            sb.AppendLine($"Escena global: Luces={allLights.Length} (activas={activeLights}, conSombra={shadowLights}, activasConSombra={activeShadowLights} [Spot={spotShadow}, Point={pointShadow}, Dir={dirShadow}], LampShadows.Known={lampShadows?.Known ?? -1})");
            sb.AppendLine($"Escena global: Renderers={allRenderers.Length} (estáticos={staticRenderers}) | Partículas={allParticles.Length} | AudioSources={allAudio.Length}");
            sb.AppendLine();
        }

        private IEnumerator ProfileZoneDetailed(
            string zoneName,
            Vector3 at,
            float yaw,
            IReadOnlyList<CreatureAgent> creatures,
            Camera cam,
            StringBuilder sb)
        {
            yield return TeleportLocal(at);
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            yield return new WaitForSecondsRealtime(ZoneSettleSeconds);
            if (creatures != null && creatures.Count > 0)
                PlaceCreaturesForZone(creatures, at, yaw, cam);
            yield return Frames(5);

            using var draws = DrawCallRecorders.StartNew();
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var verts = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            using var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");

            sb.AppendLine($"================ ZONA: {zoneName} ({at.x:0.0}, {at.y:0.0}, {at.z:0.0}, yaw={yaw:0}) ================");

#if UNITY_EDITOR
            Profiler.maxUsedMemory = 512 * 1024 * 1024;
            ProfilerDriver.deepProfiling = false;
            ProfilerDriver.profileEditor = true;
            ProfilerDriver.enabled = true;
            Profiler.enabled = true;
            ProfilerDriver.ClearAllFrames();
            yield return Frames(3);

            int startFrame = ProfilerDriver.lastFrameIndex + 1;
            const int nFrames = 30;
            long dcSum = 0, spSum = 0, stdSum = 0, srpSum = 0, brgSum = 0, shSum = 0, triSum = 0, vrtSum = 0, gcSum = 0;
            for (int i = 0; i < nFrames; i++)
            {
                yield return null;
                dcSum += draws.TotalDrawCalls;
                spSum += draws.SetPassCalls;
                stdSum += draws.Standard.LastValue;
                srpSum += draws.SrpBatcher.LastValue;
                brgSum += draws.Brg.LastValue;
                shSum += casters.LastValue;
                triSum += tris.LastValue;
                vrtSum += verts.LastValue;
                gcSum += gcAlloc.LastValue;
            }
            yield return null;
            int endFrame = ProfilerDriver.lastFrameIndex;
            ProfilerDriver.enabled = false;
            Profiler.enabled = false;

            sb.AppendLine($"Contadores Render (media {nFrames}f): DrawCalls={dcSum / nFrames} (Std={stdSum / nFrames}, SRP={srpSum / nFrames}, BRG={brgSum / nFrames}), SetPass={spSum / nFrames}, ShadowCasters={shSum / nFrames}, Tris={triSum / nFrames / 1000.0:0.0}k, Verts={vrtSum / nFrames / 1000.0:0.0}k, GC={gcSum / nFrames}B/f");
            AnalyzeProfilerRange(startFrame, endFrame, sb);
#else
            yield return Frames(10);
            sb.AppendLine($"Contadores Render: DrawCalls={draws.TotalDrawCalls}, SetPass={draws.SetPassCalls}, ShadowCasters={casters.LastValue}, Tris={tris.LastValue / 1000.0:0.0}k");
#endif

            // Inventario en vivo en esta vista
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var activeLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)
                .Where(l => l.enabled && l.gameObject.activeInHierarchy).ToArray();
            var castingLights = activeLights.Where(l => l.shadows != LightShadows.None).ToArray();
            var visibleCastingLights = castingLights
                .Where(l => l.type == LightType.Directional || GeometryUtility.TestPlanesAABB(planes, new Bounds(l.transform.position, Vector3.one * (l.range * 2f))))
                .ToArray();

            sb.AppendLine($"Luces activas={activeLights.Length} | Con sombra activa={castingLights.Length} (en frustum={visibleCastingLights.Length}):");
            foreach (var l in visibleCastingLights.OrderBy(l => Vector3.Distance(l.transform.position, at)).Take(12))
            {
                sb.AppendLine($"  Luz: {l.name,-34} tipo={l.type,-11} sombras={l.shadows,-4} dist={Vector3.Distance(l.transform.position, at),5:0.0}m range={l.range:0.0} intensity={l.intensity:0.0}");
            }

            // Top 15 renderers visibles por triángulos
            var visMeshes = new List<(string name, int tris, bool shadows, bool isStatic, float dist)>();
            foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                if (!GeometryUtility.TestPlanesAABB(planes, mr.bounds)) continue;
                var mf = mr.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) continue;
                int t = 0;
                for (int sm = 0; sm < mesh.subMeshCount; sm++) t += (int)(mesh.GetIndexCount(sm) / 3);
                visMeshes.Add((mr.name, t, mr.shadowCastingMode != ShadowCastingMode.Off, mr.gameObject.isStatic, Vector3.Distance(mr.bounds.center, at)));
            }
            foreach (var smr in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                if (!GeometryUtility.TestPlanesAABB(planes, smr.bounds)) continue;
                int t = 0;
                for (int sm = 0; sm < smr.sharedMesh.subMeshCount; sm++) t += (int)(smr.sharedMesh.GetIndexCount(sm) / 3);
                visMeshes.Add(("[Skinned] " + smr.name, t, smr.shadowCastingMode != ShadowCastingMode.Off, false, Vector3.Distance(smr.bounds.center, at)));
            }
            sb.AppendLine($"Mallas en frustum={visMeshes.Count} (tris suma frustum={visMeshes.Sum(x => (long)x.tris) / 1000.0:0.0}k). Top 15 por triángulos:");
            foreach (var m in visMeshes.OrderByDescending(x => x.tris).Take(15))
            {
                sb.AppendLine($"  Malla: {m.name,-38} tris={m.tris / 1000.0,6:0.0}k  sombra={(m.shadows ? "SI" : "no")}  static={(m.isStatic ? "SI" : "no")}  dist={m.dist,5:0.0}m");
            }

            // Partículas y Audio activos lejos del jugador
            var particles = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude);
            int playingPs = 0, farPlayingPs = 0, totalParticles = 0;
            foreach (var ps in particles)
            {
                if (!ps.isPlaying) continue;
                playingPs++;
                totalParticles += ps.particleCount;
                if (Vector3.Distance(ps.transform.position, at) > 25f) farPlayingPs++;
            }
            var audios = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude);
            int playingAudio = 0, farPlayingAudio = 0;
            foreach (var a in audios)
            {
                if (!a.isPlaying) continue;
                playingAudio++;
                if (Vector3.Distance(a.transform.position, at) > Mathf.Max(25f, a.maxDistance)) farPlayingAudio++;
            }
            sb.AppendLine($"Partículas activas: playing={playingPs}/{particles.Length} (lejos >25m={farPlayingPs}, total partículas vivas={totalParticles})");
            sb.AppendLine($"AudioSources activos: playing={playingAudio}/{audios.Length} (fuera de alcance/lejos={farPlayingAudio})");
            sb.AppendLine();
        }

#if UNITY_EDITOR
        private static readonly HashSet<string> ContainerMarkers = new(StringComparer.Ordinal)
        {
            "PlayerLoop", "EditorLoop", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate",
            "FixedUpdate.ScriptRunBehaviourFixedUpdate", "PostLateUpdate.PlayerUpdateCanvases", "PostLateUpdate.FinishFrameRendering",
            "Camera.Render", "RenderPipelineManager.DoRenderLoop_Internal", "RenderPipeline.ExecuteRenderRequest",
            "UniversalRenderPipeline.RenderSingleCameraInternal", "UniversalRenderPipeline.RenderSingleCamera",
            "ScriptableRenderContext.Submit", "Inl_RenderPipeline", "BehaviourUpdate", "CoroutinesDelayedCalls",
            "PreLateUpdate.DirectorUpdateAnimationEnd", "GUIView.RepaintAll", "EditorApplication.Tick"
        };

        private static double GetOrZero(Dictionary<string, double> map, string key) =>
            map.TryGetValue(key, out double v) ? v : 0d;

        private static void AddTo(Dictionary<string, double> map, string key, double delta) =>
            map[key] = GetOrZero(map, key) + delta;

        private static void FindGameRoots(
            HierarchyFrameDataView view,
            int nodeId,
            int depth,
            List<int> updateSceneNodes,
            List<int> gameGuiNodes,
            bool insideGameView)
        {
            if (depth > 16) return;
            string name = view.GetItemName(nodeId);
            if (name == "PlayerLoop" || name == "UpdateScene")
            {
                updateSceneNodes.Add(nodeId);
                return;
            }
            bool nowInGameView = insideGameView || name == "GameView.Repaint";
            if (insideGameView && name == "OnGUI")
            {
                gameGuiNodes.Add(nodeId);
                return;
            }
            var kids = new List<int>();
            view.GetItemChildren(nodeId, kids);
            foreach (int k in kids)
                FindGameRoots(view, k, depth + 1, updateSceneNodes, gameGuiNodes, nowInGameView);
        }

        private static void AnalyzeProfilerRange(int startFrame, int endFrame, StringBuilder sb)
        {
            int count = 0, gpuCount = 0;
            double totalFrameMs = 0, totalGpuMs = 0, gameUpdateMs = 0, gameGuiMs = 0, editorOnlyMs = 0, waitForPresentMs = 0, renderThreadMs = 0;
            var markerTotalMs = new Dictionary<string, double>();
            var markerSelfMs = new Dictionary<string, double>();
            var markerGcBytes = new Dictionary<string, double>();
            var renderPassMs = new Dictionary<string, double>();
            var editorMarkers = new Dictionary<string, double>();

            var updateNodes = new List<int>(8);
            var guiNodes = new List<int>(8);

            for (int f = Math.Max(ProfilerDriver.firstFrameIndex, startFrame); f <= Math.Min(ProfilerDriver.lastFrameIndex, endFrame); f++)
            {
                using var view = ProfilerDriver.GetHierarchyFrameDataView(
                    f, 0,
                    HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                    HierarchyFrameDataView.columnTotalTime, false);
                if (view == null || !view.valid) continue;

                count++;
                double frameMs = view.frameTimeNs * 1e-6;
                totalFrameMs += frameMs;
                double gpuMs = view.frameGpuTimeNs * 1e-6;
                if (gpuMs > 0.0001)
                {
                    totalGpuMs += gpuMs;
                    gpuCount++;
                }

                int root = view.GetRootItemID();
                updateNodes.Clear();
                guiNodes.Clear();
                FindGameRoots(view, root, 0, updateNodes, guiNodes, insideGameView: false);

                double fUpdate = 0, fGui = 0;
                foreach (int uid in updateNodes)
                {
                    fUpdate += view.GetItemColumnDataAsDouble(uid, HierarchyFrameDataView.columnTotalTime);
                    WalkProfilerNode(view, uid, 0, markerTotalMs, markerSelfMs, markerGcBytes, renderPassMs, ref waitForPresentMs);
                }
                foreach (int gid in guiNodes)
                {
                    fGui += view.GetItemColumnDataAsDouble(gid, HierarchyFrameDataView.columnTotalTime);
                    WalkProfilerNode(view, gid, 0, markerTotalMs, markerSelfMs, markerGcBytes, renderPassMs, ref waitForPresentMs);
                }

                gameUpdateMs += fUpdate;
                gameGuiMs += fGui;
                editorOnlyMs += Math.Max(0.0, frameMs - (fUpdate + fGui));

                // Recoger principales marcadores puros de Editor (fuera de UpdateScene/PlayerLoop y OnGUI del juego)
                CollectEditorOnlyMarkers(view, root, 0, editorMarkers);

                for (int t = 1; t < 24; t++)
                {
                    using var rtView = ProfilerDriver.GetHierarchyFrameDataView(
                        f, t,
                        HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                        HierarchyFrameDataView.columnTotalTime, false);
                    if (rtView == null || !rtView.valid) break;
                    if (rtView.threadName != null && rtView.threadName.IndexOf("Render", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        int rtRoot = rtView.GetRootItemID();
                        double rtMs = rtView.GetItemColumnDataAsDouble(rtRoot, HierarchyFrameDataView.columnTotalTime);
                        if (rtMs <= 0.0001) rtMs = rtView.frameTimeNs * 1e-6;
                        renderThreadMs += rtMs;
                        break;
                    }
                }
            }

            if (count == 0)
            {
                sb.AppendLine("Profiler: sin fotogramas válidos capturados.");
                return;
            }

            double inv = 1.0 / count;
            double avgTotal = totalFrameMs * inv;
            double avgUpdate = gameUpdateMs * inv;
            double avgGui = gameGuiMs * inv;
            double avgGame = avgUpdate + avgGui;
            double avgEditor = editorOnlyMs * inv;
            double avgWait = waitForPresentMs * inv;
            double avgRt = renderThreadMs * inv;
            string avgGpuTxt = gpuCount > 0 ? $"{totalGpuMs / gpuCount:0.00} ms" : "N/D";

            sb.AppendLine($"SEPARACION JUEGO VS EDITOR (media {count}f):");
            sb.AppendLine($"  Frame total Editor       : {avgTotal,6:0.00} ms ({1000.0 / Math.Max(0.01, avgTotal),5:0.0} FPS)");
            sb.AppendLine($"  Juego (Update+Render+GUI): {avgGame,6:0.00} ms ({avgGame / Math.Max(0.01, avgTotal) * 100.0,4:0.0}%)  [UpdateScene/Loop={avgUpdate:0.00} ms + GameOnGUI={avgGui:0.00} ms | sin WaitForPresent={Math.Max(0, avgGame - avgWait):0.00} ms]");
            sb.AppendLine($"  Editor puro (resto)      : {avgEditor,6:0.00} ms ({avgEditor / Math.Max(0.01, avgTotal) * 100.0,4:0.0}%)");
            sb.AppendLine($"  WaitForPresent           : {avgWait,6:0.00} ms | RenderThread={avgRt:0.00} ms | ProfilerGPU={avgGpuTxt}");

            sb.AppendLine("  Principales costes del Editor puro (media ms/f):");
            foreach (var kv in editorMarkers.OrderByDescending(x => x.Value).Take(8))
                sb.AppendLine($"    {kv.Key,-52} {kv.Value * inv,6:0.00} ms");

            sb.AppendLine("  Pases de Render del juego (media ms/f):");
            foreach (var kv in renderPassMs.OrderByDescending(x => x.Value).Take(16))
                sb.AppendLine($"    {kv.Key,-52} {kv.Value * inv,6:0.00} ms");

            sb.AppendLine("  Top 15 marcadores del juego por SelfMs (media ms/f):");
            foreach (var kv in markerSelfMs.OrderByDescending(x => x.Value).Take(15))
                sb.AppendLine($"    {kv.Key,-52} self={kv.Value * inv,6:0.00} ms  tot={GetOrZero(markerTotalMs, kv.Key) * inv,6:0.00} ms");

            sb.AppendLine("  Top 10 marcadores del juego por GC Alloc (media bytes/f):");
            foreach (var kv in markerGcBytes.Where(x => x.Value > 0).OrderByDescending(x => x.Value).Take(10))
                sb.AppendLine($"    {kv.Key,-52} gc={kv.Value * inv,9:0} B/f");
        }

        private static void CollectEditorOnlyMarkers(
            HierarchyFrameDataView view,
            int nodeId,
            int depth,
            Dictionary<string, double> editorMap)
        {
            if (depth > 14) return;
            string name = view.GetItemName(nodeId);
            if (name == "PlayerLoop" || name == "UpdateScene") return;

            double self = view.GetItemColumnDataAsDouble(nodeId, HierarchyFrameDataView.columnSelfTime);
            double tot = view.GetItemColumnDataAsDouble(nodeId, HierarchyFrameDataView.columnTotalTime);
            if (depth > 0 && (name.EndsWith(".Repaint", StringComparison.Ordinal) || name.StartsWith("Profiler.", StringComparison.Ordinal) || name.Contains("SceneView", StringComparison.Ordinal) || name.Contains("Inspector", StringComparison.Ordinal) || name.Contains("Editor", StringComparison.Ordinal)) && tot >= 0.05)
            {
                AddTo(editorMap, name, name == "GameView.Repaint" ? self : tot);
                if (name != "GameView.Repaint" && name != "EditorLoop") return;
            }
            var kids = new List<int>();
            view.GetItemChildren(nodeId, kids);
            foreach (int k in kids)
                CollectEditorOnlyMarkers(view, k, depth + 1, editorMap);
        }

        private static void WalkProfilerNode(
            HierarchyFrameDataView view,
            int nodeId,
            int depth,
            Dictionary<string, double> totalMap,
            Dictionary<string, double> selfMap,
            Dictionary<string, double> gcMap,
            Dictionary<string, double> renderPassMap,
            ref double waitForPresentMs)
        {
            if (depth > 28) return;
            string name = view.GetItemName(nodeId);
            double tot = view.GetItemColumnDataAsDouble(nodeId, HierarchyFrameDataView.columnTotalTime);
            double self = view.GetItemColumnDataAsDouble(nodeId, HierarchyFrameDataView.columnSelfTime);
            double gc = view.GetItemColumnDataAsDouble(nodeId, HierarchyFrameDataView.columnGcMemory);

            if (name.Contains("WaitForPresent", StringComparison.Ordinal))
                waitForPresentMs += tot;

            if (depth > 0 && tot >= 0.02)
            {
                AddTo(totalMap, name, tot);
                if (self >= 0.01) AddTo(selfMap, name, self);
            }
            if (depth > 0 && gc > 0 && !ContainerMarkers.Contains(name))
            {
                AddTo(gcMap, name, gc);
            }

            if (IsRenderPassMarker(name) && tot >= 0.02)
            {
                AddTo(renderPassMap, name, tot);
            }

            var kids = new List<int>();
            view.GetItemChildren(nodeId, kids);
            foreach (int k in kids)
                WalkProfilerNode(view, k, depth + 1, totalMap, selfMap, gcMap, renderPassMap, ref waitForPresentMs);
        }

        private static bool IsRenderPassMarker(string name)
        {
            return name.Contains("Shadow", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Opaque", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Transparent", StringComparison.OrdinalIgnoreCase)
                || name.Contains("AmbientOcclusion", StringComparison.OrdinalIgnoreCase)
                || name.Contains("SSAO", StringComparison.OrdinalIgnoreCase)
                || name.Contains("PostProcess", StringComparison.OrdinalIgnoreCase)
                || name.Contains("CopyColor", StringComparison.OrdinalIgnoreCase)
                || name.Contains("CopyDepth", StringComparison.OrdinalIgnoreCase)
                || name.Contains("FinalBlit", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Culling", StringComparison.OrdinalIgnoreCase)
                || name.Contains("RenderSingleCamera", StringComparison.OrdinalIgnoreCase)
                || name.Contains("DrawRenderers", StringComparison.OrdinalIgnoreCase)
                || name.Contains("RenderObjects", StringComparison.OrdinalIgnoreCase)
                || name.Contains("DepthPrepass", StringComparison.OrdinalIgnoreCase)
                || name.Contains("ForwardLights", StringComparison.OrdinalIgnoreCase)
                || name.Contains("RenderGraph", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Submit", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Camera.Render", StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryDescribeSpikeFromProfiler(
            int approxFrame,
            out string detail,
            out float playerLoopMs,
            out float editorLoopMs,
            out float gpuProfMs)
        {
            playerLoopMs = 0f;
            editorLoopMs = 0f;
            gpuProfMs = 0f;
            if (approxFrame < 0)
            {
                detail = "índice de frame inválido";
                return false;
            }

            int minF = Math.Max(ProfilerDriver.firstFrameIndex, approxFrame - 1);
            int maxF = Math.Min(ProfilerDriver.lastFrameIndex, approxFrame + 1);
            int bestFrame = -1;
            float bestMs = -1f;
            for (int f = minF; f <= maxF; f++)
            {
                using var probe = ProfilerDriver.GetHierarchyFrameDataView(
                    f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                    HierarchyFrameDataView.columnTotalTime, false);
                if (probe == null || !probe.valid) continue;
                double probeMs = probe.frameTimeNs * 1e-6;
                if (probeMs > bestMs)
                {
                    bestMs = (float)probeMs;
                    bestFrame = f;
                }
            }
            if (bestFrame < 0)
            {
                detail = $"frame {approxFrame} fuera de buffer [{ProfilerDriver.firstFrameIndex}..{ProfilerDriver.lastFrameIndex}]";
                return false;
            }

            using var view = ProfilerDriver.GetHierarchyFrameDataView(
                bestFrame, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                HierarchyFrameDataView.columnTotalTime, false);
            if (view == null || !view.valid)
            {
                detail = "vista de Profiler inválida";
                return false;
            }

            float frameTotalMs = (float)(view.frameTimeNs * 1e-6);
            gpuProfMs = (float)(view.frameGpuTimeNs * 1e-6);

            var updateNodes = new List<int>(8);
            var guiNodes = new List<int>(8);
            FindGameRoots(view, view.GetRootItemID(), 0, updateNodes, guiNodes, insideGameView: false);

            var leaves = new List<(string name, double selfMs, double totMs, double gcBytes)>();
            foreach (int uid in updateNodes)
            {
                playerLoopMs += (float)view.GetItemColumnDataAsDouble(uid, HierarchyFrameDataView.columnTotalTime);
                CollectSpikeMarkers(view, uid, 0, leaves, prefix: "");
            }
            foreach (int gid in guiNodes)
            {
                playerLoopMs += (float)view.GetItemColumnDataAsDouble(gid, HierarchyFrameDataView.columnTotalTime);
                CollectSpikeMarkers(view, gid, 0, leaves, prefix: "[GUI]");
            }
            editorLoopMs = Mathf.Max(0f, frameTotalMs - playerLoopMs);

            var topSelf = leaves
                .Where(x => x.selfMs >= 0.4 || x.totMs >= 2.0)
                .OrderByDescending(x => x.selfMs)
                .Take(5)
                .Select(x => $"{x.name} (self {x.selfMs:0.0}ms, tot {x.totMs:0.0}ms{(x.gcBytes >= 1024 ? $", gc {x.gcBytes / 1024.0:0.0}KB" : "")})");

            var topSpecific = leaves
                .Where(x => !ContainerMarkers.Contains(x.name.Replace("[GUI]", "")) && x.totMs >= 2.0)
                .OrderByDescending(x => x.totMs)
                .Take(4)
                .Select(x => $"{x.name}={x.totMs:0.0}ms");

            detail = $"TopSelf: {string.Join(" | ", topSelf)}  ||  TopTotal: {string.Join(" | ", topSpecific)}";
            return true;
        }

        private static void CollectSpikeMarkers(
            HierarchyFrameDataView view,
            int nodeId,
            int depth,
            List<(string name, double selfMs, double totMs, double gcBytes)> outList,
            string prefix = "")
        {
            if (depth > 28) return;
            string name = view.GetItemName(nodeId);
            double tot = view.GetItemColumnDataAsDouble(nodeId, HierarchyFrameDataView.columnTotalTime);
            if (tot < 0.3) return;
            double self = view.GetItemColumnDataAsDouble(nodeId, HierarchyFrameDataView.columnSelfTime);
            double gc = view.GetItemColumnDataAsDouble(nodeId, HierarchyFrameDataView.columnGcMemory);

            if (depth > 0 && (self >= 0.3 || !ContainerMarkers.Contains(name)))
                outList.Add((prefix + name, self, tot, gc));

            var kids = new List<int>();
            view.GetItemChildren(nodeId, kids);
            foreach (int k in kids)
                CollectSpikeMarkers(view, k, depth + 1, outList, prefix);
        }
#else
        private static bool TryDescribeSpikeFromProfiler(
            int approxFrame,
            out string detail,
            out float playerLoopMs,
            out float editorLoopMs,
            out float gpuProfMs)
        {
            playerLoopMs = 0f;
            editorLoopMs = 0f;
            gpuProfMs = 0f;
            detail = "Profiler solo disponible en Editor";
            return false;
        }
#endif
    }
}
