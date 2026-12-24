using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Capturas de pantalla completas, con menú y HUD. Necesitan el editor con ventana (sin -batchmode): en batch se omiten.
    /// </summary>
    public class ScreenCaptureTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override bool LobbyEnabled => TestContext.CurrentContext.Test.Name.StartsWith("CaptureLobby");

        [UnityTest]
        public IEnumerator CaptureMenuAndHud()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            yield return WaitGrounded();
            PlayerCameraRig.SetCursorLocked(false);
            var menu = Object.FindAnyObjectByType<ConnectionMenu>();
            yield return Shot("ui_pausa");
            menu.ShowForCapture("pauseOptions");
            yield return Shot("ui_pausa_opciones");
            PlayerCameraRig.SetCursorLocked(true);
            var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
            foreach (string name in new[] { "Escondite_Taquilla_Pasillo", "Escondite_Contenedor_Almacen", "Escondite_Catre_2" })
            {
                spot = Find<HidingSpot>(name);
                yield return TeleportLocal(spot.ExitPosition - spot.View.forward * -1.2f);
                player.transform.rotation = Quaternion.LookRotation(-spot.View.forward);
                player.GetComponent<PlayerFlashlight>().ServerUse();
                yield return Shot("ui_fuera_" + name);
                yield return TeleportLocal(spot.ExitPosition);
                spot.ServerTryInteract(LocalClientId);
                yield return Shot("ui_dentro_" + name);
                spot.ServerRelease();
                yield return new WaitForSeconds(0.5f);
            }
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -5f), 11);
            agent.transform.rotation = Quaternion.identity;
            float end = Time.time + 10f;
            while (!agent.GetComponent<TrackerJumpscare>().IsPlaying && Time.time < end) yield return null;
            for (int i = 0; i < 5; i++)
            {
                ScreenCapture.CaptureScreenshot($"BuildLogs/Captures/ui_susto_{i}.png");
                yield return new WaitForSeconds(0.18f);
            }
            yield return new WaitForSeconds(0.6f);
            yield return Shot("ui_segunda_oportunidad");

            session.Leave();
            yield return new WaitForSeconds(3f);
            menu = Object.FindAnyObjectByType<ConnectionMenu>();
            yield return Shot("ui_menu");
            foreach (string page in new[] { "Host", "Join", "Options" })
            {
                menu.ShowForCapture(page);
                yield return Shot("ui_menu_" + page);
            }
            menu.ShowForCapture("Host");
            SomethingWaits.World.MatchSetup.SetDifficulty(SomethingWaits.World.MatchDifficulty.Dificil);
            SomethingWaits.World.MatchSetup.Toggle("cabrio");
            SomethingWaits.World.MatchSetup.Toggle("residente");
            yield return Shot("ui_menu_Host_elegidas");
            SomethingWaits.World.MatchSetup.Reset();
        }

        /// <summary>
        /// Capturas de revisión a 1920x1080 del menú principal y del HUD (objetos, estamina, batería baja, escondite y mando).
        /// Necesita el editor con ventana (sin -batchmode).
        /// </summary>
        [UnityTest]
        public IEnumerator CaptureUiPreview1080()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            Directory.CreateDirectory("BuildLogs/Captures");
            SetGameView1080p();
            yield return WaitGrounded();
            yield return new WaitForSeconds(0.4f);

            var menu = Object.FindAnyObjectByType<ConnectionMenu>();
            var inv = player.GetComponent<PlayerInventory>();
            var flash = player.GetComponent<PlayerFlashlight>();
            var input = player.GetComponent<PlayerInputReader>();

            // 1) HUD en partida mirando la consola de entrada: objetos (linterna, batería, llave, fusible), linterna encendida y estamina gastándose.
            inv.ServerTryAdd(3); // llave
            inv.ServerTryAdd(4); // fusible
            inv.Select(3);       // muestra el fusible elegido
            if (!flash.IsOn) flash.ServerUse();
            yield return TeleportLocal(new Vector3(2.1f, 0.05f, -26.0f));
            player.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
            input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
            yield return new WaitForSeconds(1.8f);
            input.Simulated = new PlayerInputFrame();
            yield return TeleportLocal(new Vector3(2.2f, 0.05f, -26.1f));
            player.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            menu.WakeHudForCapture();
            yield return Shot("ui_preview_hud_objetos_estamina");

            // 2) HUD con batería crítica, estamina agotada y agachado.
            flash.ServerSetCharge(0.08f);
            input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
            yield return new WaitForSeconds(5.5f);
            input.Simulated = new PlayerInputFrame { CrouchHeld = true };
            yield return TeleportLocal(new Vector3(0f, 0.05f, -26.2f));
            player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            menu.WakeHudForCapture();
            yield return Shot("ui_preview_hud_bateria_baja");
            input.Simulated = null;
            flash.ServerSetCharge(0.85f);

            // 3) Dentro de un escondite con la linterna encendida (aviso de linterna + salir).
            var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
            yield return TeleportLocal(spot.ExitPosition);
            spot.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("ui_preview_hud_escondite_linterna");
            spot.ServerRelease();
            yield return new WaitForSeconds(0.5f);

            // 3b) Pausa en partida a 1080p.
            PlayerCameraRig.SetCursorLocked(false);
            menu.ShowForCapture("Pause");
            yield return Shot("ui_preview_pausa");
            PlayerCameraRig.SetCursorLocked(true);

            // 4) Menú principal y todas las pantallas (Crear, Unirse, cada pestaña de Opciones, confirmación 15 s) a 1080p.
            session.Leave();
            yield return new WaitForSeconds(2.5f);
            menu = Object.FindAnyObjectByType<ConnectionMenu>();
            ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
            try
            {
                yield return Shot("ui_preview_menu_principal");

                menu.ShowForCapture("Host");
                yield return Shot("ui_preview_crear_partida");
                SomethingWaits.World.MatchSetup.SetDifficulty(SomethingWaits.World.MatchDifficulty.Dificil);
                SomethingWaits.World.MatchSetup.Toggle("cabrio");
                SomethingWaits.World.MatchSetup.Toggle("residente");
                yield return Shot("ui_preview_crear_partida_elegidas");
                SomethingWaits.World.MatchSetup.Reset();

                menu.ShowForCapture("Join");
                yield return Shot("ui_preview_unirse");

                menu.ShowForCapture("OptionsGraphics");
                yield return Shot("ui_preview_opciones_graficos");

                menu.ShowForCapture("OptionsSound");
                yield return Shot("ui_preview_opciones_sonido");

                menu.ShowForCapture("OptionsControls");
                yield return Shot("ui_preview_opciones_controles_teclado");

                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.PlayStation);
                menu.ShowForCapture("OptionsControls");
                yield return Shot("ui_preview_opciones_controles_mando");

                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                menu.ShowForCapture("OptionsConfirm");
                yield return Shot("ui_preview_opciones_confirmar_15s");

                menu.ShowForCapture("Main");
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.Xbox);
                yield return Shot("ui_preview_menu_mando_xbox");

                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.PlayStation);
                yield return Shot("ui_preview_menu_mando_ps");

                // 5) Comprobación a 1280x720 (Opciones y Menú principal).
                SetGameViewSize(1280, 720, "1280x720 Preview");
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                menu.ShowForCapture("OptionsGraphics");
                yield return Shot("ui_preview_720p_opciones");
                menu.ShowForCapture("Main");
                yield return Shot("ui_preview_720p_menu");
            }
            finally
            {
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameViewSize(1920, 1080, "1920x1080 Preview");
            }
        }

        /// <summary>Los tres tamaños de letra a 720p y 1080p: HUD, escondite, derribo, menús y resultados. Se miran a mano.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureTextSizes()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var before = AccessibilityPreferences.TextSize;
            bool subtitles = AccessibilityPreferences.SoundSubtitles;
            IEnumerator Every(string name)
            {
                foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
                {
                    SetGameViewSize(w, h, $"{w}x{h} Preview");
                    foreach (TextSizeOption size in System.Enum.GetValues(typeof(TextSizeOption)))
                    {
                        AccessibilityPreferences.TextSize = size;
                        yield return Shot($"letra_{name}_{h}_{(int)size}");
                    }
                }
            }
            try
            {
                AccessibilityPreferences.SoundSubtitles = true;
                yield return WaitGrounded();
                var menu = Object.FindAnyObjectByType<ConnectionMenu>();
                var inv = player.GetComponent<PlayerInventory>();
                var flash = player.GetComponent<PlayerFlashlight>();
                var vitals = player.GetComponent<PlayerVitals>();
                inv.ServerTryAdd(3);
                inv.ServerTryAdd(4);
                inv.Select(3);
                if (!flash.IsOn) flash.ServerUse();
                flash.ServerSetCharge(0.08f);
                yield return TeleportLocal(new Vector3(2.2f, 0.05f, -26.1f));
                player.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
                foreach (string s in new[] { "Puerta abriéndose", "Escape de vapor", "Latido acelerado" }) SoundSubtitles.ReportLocal(s, 60f);
                player.GetComponent<PlayerInputReader>().Simulated = new PlayerInputFrame { CrouchHeld = true };
                menu.WakeHudForCapture();
                yield return Every("hud");
                player.GetComponent<PlayerInputReader>().Simulated = null;

                var spot = Find<HidingSpot>("Escondite_Taquilla_Pasillo");
                yield return TeleportLocal(spot.ExitPosition);
                spot.ServerTryInteract(LocalClientId);
                yield return new WaitForSeconds(1.2f);
                yield return Every("escondite");
                spot.ServerRelease();
                yield return new WaitForSeconds(0.6f);

                PlayerCameraRig.SetCursorLocked(false);
                menu.ShowForCapture("Pause");
                yield return Every("pausa");
                PlayerCameraRig.SetCursorLocked(true);

                for (int i = 0; i <= vitals.Settings.RecoverableDowns; i++)
                {
                    if (i > 0) { vitals.ServerRecover(); yield return new WaitForSeconds(vitals.Settings.ProtectedSeconds + 0.1f); }
                    vitals.ServerHit(player.transform.position + Vector3.forward);
                }
                Assert.IsTrue(vitals.IsDead, "Sin la última caída no hay pantalla de resultado que capturar");
                yield return new WaitForSeconds(9f);
                yield return Every("resultado");

                session.Leave();
                yield return new WaitForSeconds(2.5f);
                menu = Object.FindAnyObjectByType<ConnectionMenu>();
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                foreach (string page in new[] { "Main", "Host", "Join", "OptionsGraphics", "OptionsSound", "OptionsControls" })
                {
                    menu.ShowForCapture(page);
                    yield return Every("menu_" + page);
                }
            }
            finally
            {
                AccessibilityPreferences.TextSize = before;
                AccessibilityPreferences.SoundSubtitles = subtitles;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
            }
        }

        /// <summary>Sala previa y derrota, con el equipo completo y en solitario, a 1080p y a 720p con la letra más grande.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureLobbyAndDefeat()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var before = AccessibilityPreferences.TextSize;
            ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
            var others = new System.Collections.Generic.List<Unity.Netcode.NetworkObject>();
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                SetGameView1080p();
                yield return WaitGrounded();
                yield return Shot("ui_sala_solo");
                for (ulong id = 91; id < 94; id++)
                {
                    var o = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.02f, -26f), Quaternion.identity).GetComponent<Unity.Netcode.NetworkObject>();
                    o.SpawnWithOwnership(id, destroyWithScene: true);
                    others.Add(o);
                }
                others[0].GetComponent<PlayerAppearance>().ServerSetReady(true);
                others[2].GetComponent<PlayerAppearance>().ServerSetReady(true);
                yield return Shot("ui_sala_equipo");
                for (int i = 0; i < PlayerAppearance.Count; i++)
                {
                    LobbyHud.Reading = i;
                    yield return new WaitForSeconds(0.3f);
                    yield return Shot($"ui_historia_{(PlayerLook)i}");
                }
                LobbyHud.Reading = -1;
                SetGameViewSize(1280, 720, "1280x720 Preview");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                yield return Shot("ui_sala_720_letra_grande");
                LobbyHud.Reading = (int)PlayerLook.Investigador;
                yield return new WaitForSeconds(0.3f);
                yield return Shot("ui_historia_720_letra_grande");
                LobbyHud.Reading = -1;
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                SetGameView1080p();

                SomethingWaits.Missions.LabMission.Instance.ServerCloseLobby();
                yield return new WaitForSeconds(0.5f);
                yield return Shot("ui_sala_al_salir");
                SomethingWaits.World.RoleTraits.Enabled = true;
                others[0].GetComponent<PlayerMotor>().transform.position = player.transform.position + new Vector3(2f, 0f, 7f);
                player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Comunicador);
                player.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("ui_rol_lista");
                Assert.IsTrue(player.GetComponent<SomethingWaits.Roles.PlayerRole>().ServerUse(out _));
                yield return new WaitForSeconds(1f);
                yield return Shot("ui_rol_activa");
                SomethingWaits.World.RoleTraits.Enabled = false;
                foreach (var o in others) o.Despawn();
                var entry = SomethingWaits.Missions.LabMission.Instance.EntryConsole;
                yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));
                entry.ServerTryInteract(LocalClientId);
                var vitals = player.GetComponent<PlayerVitals>();
                for (int i = 0; i <= vitals.Settings.RecoverableDowns; i++)
                {
                    if (i > 0) { vitals.ServerRecover(); yield return new WaitForSeconds(vitals.Settings.ProtectedSeconds + 0.1f); }
                    vitals.ServerHit(player.transform.position + Vector3.forward);
                }
                float limit = Time.time + 20f;
                while (SomethingWaits.Missions.LabMission.Instance.Stage != SomethingWaits.Missions.MissionStage.Failed && Time.time < limit) yield return null;
                Assert.AreEqual(SomethingWaits.Missions.MissionStage.Failed, SomethingWaits.Missions.LabMission.Instance.Stage);
                yield return new WaitForSeconds(4f);
                yield return Shot("ui_derrota_solo");
                var team = new System.Collections.Generic.List<DefeatHud.Member>();
                for (int i = 0; i < PlayerAppearance.Count; i++) team.Add(new DefeatHud.Member($"Jugador {i + 1}", (PlayerLook)i));
                DefeatHud.SetTeamForCapture(team.GetRange(0, 4));
                yield return Shot("ui_derrota_cuatro");
                DefeatHud.SetTeamForCapture(team);
                yield return Shot("ui_derrota_seis");
                SetGameViewSize(1280, 720, "1280x720 Preview");
                AccessibilityPreferences.TextSize = TextSizeOption.MuyGrande;
                yield return Shot("ui_derrota_720_letra_grande");
            }
            finally
            {
                AccessibilityPreferences.TextSize = before;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                SetGameView1080p();
            }
        }

        private static void SetGameView1080p() => SetGameViewSize(1920, 1080, "1920x1080 Preview");

        private static void SetGameViewSize(int targetW, int targetH, string label)
        {
#if UNITY_EDITOR
            try
            {
                var asm = typeof(UnityEditor.Editor).Assembly;
                var gvType = asm.GetType("UnityEditor.GameView");
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var singletonType = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType);
                var instance = singletonType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                var currentGroup = sizesType.GetProperty("currentGroup")?.GetValue(instance);
                var getTotalCount = currentGroup.GetType().GetMethod("GetTotalCount");
                var getGameViewSize = currentGroup.GetType().GetMethod("GetGameViewSize");
                int count = (int)getTotalCount.Invoke(currentGroup, null);
                int index = -1;
                for (int i = 0; i < count; i++)
                {
                    var s = getGameViewSize.Invoke(currentGroup, new object[] { i });
                    int w = (int)s.GetType().GetProperty("width").GetValue(s);
                    int h = (int)s.GetType().GetProperty("height").GetValue(s);
                    if (w == targetW && h == targetH) { index = i; break; }
                }
                if (index < 0)
                {
                    var sizeType = asm.GetType("UnityEditor.GameViewSize");
                    var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
                    var fixedRes = System.Enum.Parse(sizeKind, "FixedResolution");
                    var custom = System.Activator.CreateInstance(sizeType, fixedRes, targetW, targetH, label);
                    currentGroup.GetType().GetMethod("AddCustomSize")?.Invoke(currentGroup, new[] { custom });
                    index = count;
                }
                var gv = UnityEditor.EditorWindow.GetWindow(gvType);
                gv.minSize = new Vector2(960f, 540f);
                gvType.GetProperty("selectedSizeIndex")?.SetValue(gv, index);
                gv.Repaint();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[ScreenCaptureTests] No se pudo fijar GameView a {targetW}x{targetH}: {e.Message}");
            }
#endif
        }

        private static IEnumerator Shot(string name)
        {
            Directory.CreateDirectory("BuildLogs/Captures");
            yield return new WaitForSeconds(0.5f);
            ScreenCapture.CaptureScreenshot($"BuildLogs/Captures/{name}.png");
            yield return new WaitForSeconds(0.35f);
        }
    }
}
