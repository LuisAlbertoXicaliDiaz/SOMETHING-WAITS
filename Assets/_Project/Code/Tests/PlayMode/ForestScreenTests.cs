using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El bosque como lo ve quien juega: del menú del laboratorio al bosque, HUD de los encargos y fluidez.</summary>
    public class ForestScreenTests : HostSceneFixture
    {
        protected override string SceneToLoad => TestContext.CurrentContext.Test.Name.StartsWith("FromTheMenu") ? LabCaptureTests.LabScene : "Assets/_Project/Scenes/Forest_01.unity";
        protected override bool ScatterEnabled => true;
        protected override bool RolesEnabled => true;

        [UnityTest, Timeout(180000)]
        public IEnumerator FromTheMenuToTheForest()
        {
            yield return WaitGrounded();
            session.Leave();
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(MatchMap.Laboratorio, MatchMaps.Current);
            var menu = Object.FindAnyObjectByType<ConnectionMenu>();
            menu.ShowForCapture("Host");
            MatchSetup.Map = MatchMap.Bosque;
            try
            {
                if (!Application.isBatchMode)
                {
                    ScreenCaptureTests.SetGameView1080p();
                    yield return ScreenCaptureTests.Shot("ui_bosque_crear");
                }
                typeof(ConnectionMenu).GetField("port", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(menu, TestPort.ToString());
                typeof(ConnectionMenu).GetMethod("Connect", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(menu, new object[] { true });
                Assert.IsTrue(LoadingScreen.Covers, "La carga lo tapa desde el primer momento");
                if (!Application.isBatchMode)
                {
                    yield return new WaitForSecondsRealtime(1.1f);
                    yield return ScreenCaptureTests.Shot("carga_bosque");
                }
                for (float t = 0f; t < 30f && !(MatchMaps.Current == MatchMap.Bosque && LabMission.Instance != null && LabMission.Instance.IsSpawned); t += Time.unscaledDeltaTime) yield return null;
                Assert.AreEqual(MatchMap.Bosque, MatchMaps.Current, "Se abre el mapa elegido");
                Assert.IsTrue(LoadingScreen.IsOpen, "Sigue tapando mientras se crea la partida");
                yield return new WaitForSeconds(3f);
                Assert.IsFalse(LoadingScreen.IsOpen, "Y se quita cuando ya hay algo que ver");
                session = Object.FindObjectsByType<SessionService>().Single();
                Assert.IsTrue(session.Network.IsHost, "Y la partida queda creada");
                Assert.IsNotNull(session.Network.LocalClient.PlayerObject);
                Assert.AreEqual(1, Object.FindObjectsByType<ConnectionMenu>().Length);
                if (!Application.isBatchMode) yield return ScreenCaptureTests.Shot("ui_bosque_entrada");
            }
            finally { MatchSetup.Map = MatchMap.Laboratorio; }
        }

        /// <summary>Usuario, 2026-12-24: tras el logo de Unity asomaba la imagen antigua del menú. Aquí la escena tarda más que el plazo de la cortina.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator FromTheMenu_OpeningTheGameShowsOnlyBlackUntilTheStage()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            yield return WaitGrounded();
            session.Leave();
            yield return new WaitForSeconds(4f);
            Object.Destroy(Object.FindAnyObjectByType<ConnectionMenu>().gameObject);
            MenuStage.Show(false);
            yield return null;
            typeof(LoadingScreen).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

            void Stall(Scene scene, LoadSceneMode mode) => System.Threading.Thread.Sleep(5000);
            SceneManager.sceneLoaded += Stall;
            try
            {
                yield return SceneManager.LoadSceneAsync(LabCaptureTests.LabScene);
                var end = new WaitForEndOfFrame();
                float brightest = 0f;
                int black = 0, seen = 0;
                for (int i = 0; i < 240 && seen < 5; i++)
                {
                    yield return end;
                    if (MenuStage.Current != null) seen++; else black++;
                    var shot = ScreenCapture.CaptureScreenshotAsTexture();
                    // La mitad derecha, sin el contador de fotogramas: ahí están el pasillo antiguo y el farol.
                    foreach (var c in shot.GetPixels(shot.width / 2, shot.height / 8, shot.width / 2, shot.height * 3 / 4)) brightest = Mathf.Max(brightest, c.maxColorComponent);
                    Object.Destroy(shot);
                }
                Debug.Log($"[ARRANQUE] fotogramas sin escena {black}, con escena {seen}, lo más claro {brightest:0.000}");
                Assert.AreEqual(5, seen, "Llega la escena del menú");
                Assert.Less(brightest, 0.10f, "Hasta que llega, y en sus primeros fotogramas, solo negro");
                yield return new WaitForSeconds(2f);
                Assert.IsFalse(LoadingScreen.IsOpen, "La cortina se quita");
            }
            finally
            {
                SceneManager.sceneLoaded -= Stall;
                session = Object.FindObjectsByType<SessionService>().Single();
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator HudOfTheErrandsAndTheRanger()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            ScreenCaptureTests.SetGameView1080p();
            yield return WaitGrounded();
            PlayerCameraRig.SetCursorLocked(true);
            player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Guardabosques);
            player.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            yield return TeleportLocal(new Vector3(4.6f, 0.05f, -36.5f));
            yield return ScreenCaptureTests.Shot("ui_bosque_garita");
            LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(6f);
            yield return Look(new Vector3(1.2f, 0.05f, -16f), 0f);
            Assert.IsTrue(player.GetComponent<Roles.PlayerRole>().ServerUse(out string why), why);
            yield return Look(new Vector3(1.0f, 0.05f, -19f), 0f);
            yield return ScreenCaptureTests.Shot("ui_bosque_farol");
            var round = NetworkErrand.All[0];
            yield return Look(round.Points[0].transform.position + round.Points[0].transform.forward * 1.3f, round.Points[0].transform.eulerAngles.y + 180f);
            yield return ScreenCaptureTests.Shot("ui_bosque_reloj");
            round.ServerDo(0);
            round.ServerDo(1);
            NetworkErrand.All[2].ServerDo(0);
            yield return new WaitForSeconds(0.6f);
            yield return ScreenCaptureTests.Shot("ui_bosque_encargos");
            for (int i = 0; i < 3; i++) NetworkErrand.All[1].ServerDo(i);
            foreach (var s in LabMission.Instance.Specimens.Where(s => s.IsWaiting).Take(2).ToArray())
            {
                yield return TeleportLocal(s.transform.position + new Vector3(0.6f, 0.05f, 0.6f));
                s.ServerTryInteract(LocalClientId);
                yield return new WaitForSeconds(0.6f);
            }
            yield return Look(new Vector3(-5.5f, 0.05f, 27.5f), 8f);
            yield return ScreenCaptureTests.Shot("ui_bosque_antena");
            yield return new WaitForSeconds(5f);
            yield return ScreenCaptureTests.Shot("ui_bosque_objetivo");
        }

        /// <summary>Usuario, 2026-12-26: «mejora y rediseña esta pantalla». Solo, en equipo, con gente que se quedó atrás y con la letra más grande.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator TheReturnScreen()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var before = AccessibilityPreferences.TextSize;
            EscapeSequence.Enabled = false; // directos a los resultados
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                ScreenCaptureTests.SetGameView1080p();
                yield return WaitGrounded();
                LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId);
                yield return new WaitForSeconds(2f);
                LabMission.Instance.ServerForceEscape();
                yield return new WaitForSeconds(4f);
                yield return ScreenCaptureTests.Shot("ui_salida_solo");
                var team = Enumerable.Range(0, 6).Select(i => new DefeatHud.Member($"Jugador {i + 1}", (PlayerLook)((i + 6) % PlayerAppearance.Count))).ToList();
                var report = new IncidentReportData { DurationSeconds = 1451f, LoudNoises = 23, UnseenCloseEncounters = 4, Downs = 3, Revives = 2, SampleAnalyzedBy = "Jugador 2" };
                DefeatHud.SetTeamForCapture(team.GetRange(0, 4));
                ReturnHud.SetForCapture(i => i != 2, report);
                yield return ScreenCaptureTests.Shot("ui_salida_cuatro");
                DefeatHud.SetTeamForCapture(team);
                ReturnHud.SetForCapture(_ => true, report);
                yield return ScreenCaptureTests.Shot("ui_salida_seis");
                ScreenCaptureTests.SetGameViewSize(1280, 720, "1280x720 Preview");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                ReturnHud.SetForCapture(i => i < 2, report);
                yield return ScreenCaptureTests.Shot("ui_salida_720_letra_grande");
            }
            finally
            {
                EscapeSequence.Enabled = true;
                ReturnHud.SetForCapture(null, null);
                AccessibilityPreferences.TextSize = before;
                ScreenCaptureTests.SetGameView1080p();
            }
        }

        private static readonly (string name, Vector3 at, float yaw)[] Spots =
        {
            ("verja", new(1f, 0.05f, -39f), 0f), ("carretera", new(1f, 0.05f, -26f), 0f), ("estacion", new(0f, 0.05f, -14f), -60f), ("pasillo", new(-11f, 0.05f, 2.2f), 90f), ("comedor", new(-15f, 0.05f, -9f), 262f),
            ("cabanas", new(-26f, 0.05f, 7f), -60f), ("lago", new(-10f, 0.4f, 26.5f), 45f), ("antena", new(23.5f, 0.05f, 13f), 180f), ("garaje", new(14f, 0.05f, -19.5f), -45f),
        };

        /// <summary>Con la linterna encendida y sin criaturas. En el editor siempre va algo más lento que en el .exe.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator FrameTimes()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            ScreenCaptureTests.SetGameView1080p();
            yield return WaitGrounded();
            int vsync = QualitySettings.vSyncCount, cap = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            player.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            var report = new StringBuilder($"calidad {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceName}\n");
            try
            {
                foreach (bool power in new[] { false, true })
                {
                    if (power)
                    {
                        LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId);
                        yield return TeleportLocal(new Vector3(4.6f, 0.05f, -36.5f));
                        LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId);
                        yield return new WaitForSeconds(1f);
                        foreach (var s in LabMission.Instance.Specimens.Where(s => s.IsWaiting).ToArray())
                        {
                            yield return TeleportLocal(s.transform.position + new Vector3(0.6f, 0.05f, 0.6f));
                            s.ServerTryInteract(LocalClientId);
                            yield return new WaitForSeconds(0.5f);
                        }
                    }
                    foreach (var (name, at, yaw) in Spots)
                    {
                        yield return Look(at, yaw);
                        yield return new WaitForSeconds(1.2f);
                        var times = new float[150];
                        double gpu = 0, cpu = 0, render = 0;
                        var timing = new FrameTiming[1];
                        for (int i = 0; i < times.Length; i++) { yield return null; times[i] = Time.unscaledDeltaTime * 1000f; FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { gpu += timing[0].gpuFrameTime; cpu += timing[0].cpuMainThreadFrameTime; render += timing[0].cpuRenderThreadFrameTime; } }
                        System.Array.Sort(times);
                        report.AppendLine($"[FPS] {(LabMission.Instance.IsPowered ? "con luz" : "sin luz")} {name}: {1000f / times[75]:0} fps, peor 5 % {times[142]:0.0} ms (gráfica {gpu / 150:0.0}, principal {cpu / 150:0.0}, dibujo {render / 150:0.0})");
                    }
                }
            }
            finally
            {
                QualitySettings.vSyncCount = vsync;
                Application.targetFrameRate = cap;
                System.IO.File.WriteAllText("BuildLogs/fps_bosque.txt", report.ToString());
            }
        }

        private IEnumerator Look(Vector3 at, float yaw)
        {
            if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 5f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(player.transform)) at.y = hit.point.y + 0.05f;
            yield return TeleportLocal(at);
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            yield return Frames(4);
        }
    }
}
