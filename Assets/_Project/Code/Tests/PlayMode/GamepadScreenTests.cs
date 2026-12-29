using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Usuario, 2026-12-27: «que funcionen en cada pantalla». Recorre los menús con un mando simulado de Xbox y otro de PlayStation, sin ratón ni teclado,
    /// y hace las fotos del candado, de reanimar y de las misiones. Con ventana: en batch no se dibuja la interfaz.
    /// </summary>
    public class GamepadScreenTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private Gamepad pad;
        private InputSettings.BackgroundBehavior behaviour;
        private InputSettings.EditorInputBehaviorInPlayMode editorBehaviour;

        private void Plug(string layout)
        {
            behaviour = InputSystem.settings.backgroundBehavior;
            editorBehaviour = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            pad = (Gamepad)InputSystem.AddDevice(layout);
        }

        [TearDown]
        public void Unplug()
        {
            if (pad == null) return;
            InputSystem.RemoveDevice(pad);
            pad = null;
            InputSystem.settings.backgroundBehavior = behaviour;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorBehaviour;
            MatchSetup.Reset();
            TeamLobby.Enabled = false;
        }

        private void Write<T>(InputControl<T> control, T value) where T : struct
        {
            using (StateEvent.From(pad, out var ptr))
            {
                control.WriteValueIntoEvent(value, ptr);
                InputSystem.QueueEvent(ptr);
            }
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Write(button, 1f);
            yield return Frames(3);
            Write(button, 0f);
            yield return Frames(3);
        }

        private IEnumerator Push(float x, float y)
        {
            Stick(x, y);
            yield return Frames(3);
            Stick(0f, 0f);
            yield return Frames(3);
        }

        /// <summary>
        /// Solo empujes a fondo (-1, 0 o 1). En los mandos de PlayStation, Unity escribe mal los valores negativos (NormalizeProcessor.Denormalize):
        /// un -1 acaba en el centro y casi cero, a fondo. Solo afecta a simularlos.
        /// </summary>
        private void Stick(float x, float y)
        {
            bool hid = ControlInput.Classify(pad) == ControlInput.DeviceKind.PlayStation;
            using (StateEvent.From(pad, out var ptr))
            {
                pad.leftStick.x.WriteValueIntoEvent(hid && x < 0f ? -0.0001f : x, ptr);
                pad.leftStick.y.WriteValueIntoEvent(hid && y > 0f ? 0.0001f : y, ptr); // va del revés
                InputSystem.QueueEvent(ptr);
            }
        }

        private static string Page(ConnectionMenu menu) => typeof(ConnectionMenu).GetField("page", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(menu).ToString();

        /// <summary>Paseo con el stick: tiene que poder llegar a todo lo que hay en la pantalla.</summary>
        private IEnumerator ReachesEverything(string screen)
        {
            var seen = new HashSet<int> { HudSkin.FocusIndex };
            var way = new System.Random(5);
            for (int i = 0; i < 260 && seen.Count < HudSkin.ItemCount; i++)
            {
                var (x, y) = way.Next(5) switch { 0 => (1f, 0f), 1 => (-1f, 0f), 2 => (0f, 1f), _ => (0f, -1f) };
                yield return Push(x, y);
                seen.Add(HudSkin.FocusIndex);
            }
            Assert.AreEqual(HudSkin.ItemCount, seen.Count, $"{screen}: se llega a todo. Falta {string.Join(", ", Enumerable.Range(0, HudSkin.ItemCount).Except(seen))}");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator EveryScreenWorksWithThePadAlone([Values("Gamepad", "DualSenseGamepadHID")] string layout)
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            ScreenCaptureTests.SetGameView1080p();
            yield return WaitGrounded();
            session.Leave();
            yield return new WaitForSeconds(4f);
            session = Object.FindAnyObjectByType<SomethingWaits.Net.SessionService>();
            var menu = Object.FindAnyObjectByType<ConnectionMenu>();
            Plug(layout);
            yield return Frames(5);
            string tag = layout == "Gamepad" ? "xbox" : "ps";

            // Menú principal.
            HudSkin.ResetFocus(0);
            int heard = UiSounds.Count;
            yield return Push(0f, -1f);
            Assert.AreEqual(heard + 1, UiSounds.Count, "Un paso, un sonido");
            Assert.AreEqual(UiSounds.Kind.Move, UiSounds.Last);
            Assert.AreEqual(layout == "Gamepad" ? ControlInput.DeviceKind.Xbox : ControlInput.DeviceKind.PlayStation, ControlInput.LastDevice, "Los iconos son los de este mando");
            Assert.AreEqual(1, HudSkin.FocusIndex);
            yield return ScreenCaptureTests.Shot($"mando_{tag}_menu");
            yield return ReachesEverything("Menú");

            // Crear partida.
            HudSkin.ResetFocus(0);
            yield return Frames(3);
            yield return Tap(pad.buttonSouth);
            Assert.AreEqual(UiSounds.Kind.Choose, UiSounds.Last, "Suena al elegir");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual("Host", Page(menu));
            yield return ReachesEverything("Crear partida");
            yield return ScreenCaptureTests.Shot($"mando_{tag}_crear");
            HudSkin.ResetFocus(4); // una foto
            yield return Frames(3);
            yield return Tap(pad.buttonWest);
            Assert.GreaterOrEqual(HostSetupHud.Reading, 0, "Leer historia");
            int read = HostSetupHud.Reading;
            yield return Tap(pad.rightShoulder);
            Assert.AreNotEqual(read, HostSetupHud.Reading, "Pasa de ficha");
            yield return Tap(pad.buttonEast);
            Assert.Less(HostSetupHud.Reading, 0, "Vuelve a las fichas");
            Assert.AreEqual("Host", Page(menu));
            yield return Tap(pad.buttonEast);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual("Main", Page(menu), "Y al menú");
            Assert.AreEqual(UiSounds.Kind.Back, UiSounds.Last, "Suena al volver");

            // Unirse.
            HudSkin.ResetFocus(1);
            yield return Frames(3);
            yield return Tap(pad.buttonSouth);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual("Join", Page(menu));
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(i, JoinRoomHud.Entry.At);
                yield return Push(0f, 1f);
                if (i < 5) yield return Tap(pad.buttonSouth);
            }
            Assert.Zero(JoinRoomHud.Entry.Missing, "El código se escribe entero con el mando");
            yield return Tap(pad.buttonWest);
            Assert.AreEqual(1, JoinRoomHud.Entry.Missing, "Y se borra");
            yield return ScreenCaptureTests.Shot($"mando_{tag}_unirse");
            yield return Tap(pad.buttonEast);
            Assert.AreEqual("Join", Page(menu), "Primero deja de escribir");
            yield return ReachesEverything("Unirse");
            yield return Tap(pad.buttonEast);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual("Main", Page(menu));

            // Opciones.
            HudSkin.ResetFocus(2);
            yield return Frames(3);
            yield return Tap(pad.buttonSouth);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual("Options", Page(menu));
            var tab = typeof(OptionsPanel).GetField("tab", BindingFlags.Static | BindingFlags.NonPublic);
            var row = typeof(OptionsPanel).GetField("focusIndex", BindingFlags.Static | BindingFlags.NonPublic);
            heard = UiSounds.Count;
            yield return Push(0f, -1f);
            Assert.AreEqual(1, row.GetValue(null));
            Assert.AreEqual(heard + 1, UiSounds.Count, "También entre filas de Opciones");
            Assert.AreEqual(UiSounds.Kind.Move, UiSounds.Last);
            yield return Tap(pad.rightShoulder);
            yield return Tap(pad.rightShoulder);
            Assert.AreEqual(2, tab.GetValue(null), "Cambia de pestaña");
            yield return ScreenCaptureTests.Shot($"mando_{tag}_opciones");
            yield return Tap(pad.buttonEast);
            Assert.AreEqual("Main", Page(menu));

            // Sala.
            TeamLobby.Enabled = true;
            Assert.IsTrue(menu.HostForTests(room: false));
            yield return new WaitForSeconds(4f);
            Assert.IsTrue(TeamLobby.IsOpen);
            yield return ReachesEverything("Sala");
            HudSkin.ResetFocus(HudSkin.ItemCount - 1);
            yield return Frames(3);
            yield return Tap(pad.buttonSouth);
            yield return Push(0f, 1f);
            yield return ScreenCaptureTests.Shot($"mando_{tag}_nombre");
            yield return Tap(pad.buttonEast); // sin guardar: no cambia el nombre de quien pasa la prueba
            yield return Tap(pad.buttonEast);
            Assert.AreEqual(HudSkin.ItemCount - 2, HudSkin.FocusIndex, "Volver lleva a «Salir de la partida»");
            Assert.IsTrue(TeamLobby.IsOpen, "Pero no saca a nadie de golpe");
            HudSkin.ResetFocus(HudSkin.ItemCount - 3);
            yield return Frames(3);
            yield return Tap(pad.buttonSouth);
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(TeamLobby.IsOpen, "Se entra en la partida");

            // Pausa.
            yield return Tap(pad.startButton);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "Pausa");
            yield return Push(0f, -1f);
            Assert.AreEqual(1, HudSkin.FocusIndex);
            yield return Tap(pad.buttonSouth);
            yield return new WaitForSeconds(0.5f);
            yield return Tap(pad.leftShoulder);
            Assert.AreEqual(3, tab.GetValue(null), "Las pestañas dan la vuelta");
            yield return Tap(pad.buttonEast);
            yield return ScreenCaptureTests.Shot($"mando_{tag}_pausa");
            yield return Tap(pad.buttonEast);
            Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState, "Y a jugar");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator CaptureTheHoldsAndTheMissions()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var before = AccessibilityPreferences.TextSize;
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                ScreenCaptureTests.SetGameView1080p();
                yield return WaitGrounded();
                PlayerCameraRig.SetCursorLocked(true);
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);

                // Misiones, puestas a mano.
                var mission = LabMission.Instance;
                mission.enabled = false;
                object Field(string name) => typeof(LabMission).GetField(name, hidden).GetValue(mission);
                ((Unity.Netcode.NetworkVariable<int>)Field("generatorsRequired")).Value = 3;
                var stage = (Unity.Netcode.NetworkVariable<MissionStage>)Field("stage");
                var cell = (Unity.Netcode.NetworkVariable<CellClue>)Field("cell");
                stage.Value = MissionStage.FindRedKeycard;
                yield return new WaitForSeconds(0.8f);
                yield return ScreenCaptureTests.Shot("mision_1_aviso");
                stage.Value = MissionStage.FindCredentials;
                ((Unity.Netcode.NetworkVariable<byte>)Field("credentialsMask")).Value = 1;
                yield return new WaitForSeconds(4.5f);
                yield return ScreenCaptureTests.Shot("mision_1_pases");
                cell.Value = CellClue.Found;
                yield return new WaitForSeconds(0.8f);
                yield return ScreenCaptureTests.Shot("mision_1_celda");
                stage.Value = MissionStage.FindFuse;
                yield return new WaitForSeconds(0.8f);
                yield return ScreenCaptureTests.Shot("mision_2_aviso");
                stage.Value = MissionStage.ActivateGenerators;
                ((Unity.Netcode.NetworkVariable<int>)Field("generatorsRunning")).Value = 1;
                yield return new WaitForSeconds(4.5f);
                yield return ScreenCaptureTests.Shot("mision_2_generadores");
                stage.Value = MissionStage.FindCredentials;

                // Candado.
                player.GetComponent<PlayerFlashlight>().ServerUse();
                var padlock = Find<CellPadlock>("Candado_CeldaDogdi");
                var bag = player.GetComponent<PlayerInventory>();
                yield return TeleportLocal(new Vector3(22.7f, 0.05f, 56.9f));
                yield return LookAt(padlock.transform.position);
                Assert.AreSame(padlock, player.GetComponent<PlayerInteractor>().Target, "Mira al candado");
                yield return ScreenCaptureTests.Shot("accion_candado_sin_llave");
                Assert.GreaterOrEqual(bag.ServerTryAdd(bag.Catalog.IdOf(padlock.Key)), 0);
                yield return ScreenCaptureTests.Shot("accion_candado_con_llave");
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.PlayStation);
                yield return ScreenCaptureTests.Shot("accion_candado_ps");
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
                Plug("Gamepad");
                Write(pad.buttonSouth, 1f);
                yield return new WaitForSeconds(1.1f);
                yield return ScreenCaptureTests.Shot("accion_candado_abriendo");
                float end = Time.time + 5f;
                while (!padlock.IsOpen && Time.time < end) yield return null;
                Assert.IsTrue(padlock.IsOpen, "Se abre manteniendo el botón del mando");
                yield return new WaitForSeconds(0.15f);
                ScreenCapture.CaptureScreenshot("BuildLogs/Captures/accion_candado_abierto.png");
                yield return new WaitForSeconds(0.5f);
                Write(pad.buttonSouth, 0f);

                // Reanimar.
                yield return TeleportLocal(new Vector3(14f, 0.05f, 47f));
                var mate = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(14f, 0.05f, 48.4f), Quaternion.identity);
                mate.GetComponent<Unity.Netcode.NetworkObject>().SpawnWithOwnership(77, destroyWithScene: true);
                yield return new WaitForSeconds(0.3f);
                var body = mate.GetComponent<PlayerVitals>();
                Assert.IsTrue(body.ServerHit(mate.transform.position + Vector3.forward));
                yield return new WaitForSeconds(1f);
                yield return LookAt(mate.transform.position + Vector3.up * 0.35f);
                Assert.IsInstanceOf<PlayerRevive>(player.GetComponent<PlayerInteractor>().Target);
                yield return ScreenCaptureTests.Shot("accion_reanimar");
                yield return Tap(pad.buttonSouth);
                yield return new WaitForSeconds(0.8f);
                Assert.IsTrue(body.IsBeingRevived);
                yield return ScreenCaptureTests.Shot("accion_reanimando");
                end = Time.time + 12f;
                while (body.IsDowned && Time.time < end) yield return null;
                Assert.IsFalse(body.IsDowned);
                yield return new WaitForSeconds(0.15f);
                ScreenCapture.CaptureScreenshot("BuildLogs/Captures/accion_reanimado.png");
                yield return new WaitForSeconds(0.5f);

                // Y desde el suelo.
                var me = player.GetComponent<PlayerVitals>();
                Assert.IsTrue(me.ServerHit(player.transform.position + Vector3.forward));
                yield return new WaitForSeconds(1.5f);
                yield return ScreenCaptureTests.Shot("accion_te_levantas");
            }
            finally
            {
                AccessibilityPreferences.TextSize = before;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
            }
        }

        /// <summary>Gira el cuerpo y la vista hasta tener el punto en la mira.</summary>
        private IEnumerator LookAt(Vector3 at)
        {
            yield return new WaitForSeconds(0.4f);
            var rig = player.GetComponent<PlayerCameraRig>();
            Vector3 way = at - rig.PlayerCamera.transform.position;
            player.transform.rotation = Quaternion.LookRotation(new Vector3(way.x, 0f, way.z));
            Pitch(-Mathf.Asin(way.normalized.y) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.4f);
        }

        private void Pitch(float degrees)
        {
            var field = typeof(PlayerMotor).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(motor, degrees);
        }
    }
}
