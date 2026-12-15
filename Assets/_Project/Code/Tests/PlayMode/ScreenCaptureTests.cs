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
