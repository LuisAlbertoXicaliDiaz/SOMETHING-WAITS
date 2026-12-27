using NUnit.Framework;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode
{
    public sealed class GamepadActionMapTests : InputTestFixture
    {
        private InputActionAsset actions;
        private InputActionMap player;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            var source = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Settings/InputSystem_Actions.inputactions");
            Assert.That(source, Is.Not.Null);
            actions = UnityEngine.Object.Instantiate(source);
            player = actions.FindActionMap("Player", true);
            player.Enable();
        }

        [TearDown]
        public override void TearDown()
        {
            if (actions != null) UnityEngine.Object.DestroyImmediate(actions);
            base.TearDown();
        }

        [TestCase("buttonSouth", "Interact")]
        [TestCase("buttonEast", "Crouch")]
        [TestCase("buttonNorth", "Flashlight")]
        [TestCase("buttonWest", "Battery")]
        [TestCase("leftStickPress", "SprintToggle")]
        [TestCase("start", "Pause")]
        [TestCase("dpad/up", "Ability")]
        [TestCase("dpad/right", "AbilityInfo")]
        public void GamepadControlActivatesOnlyItsAssignedAction(string controlPath, string expectedAction)
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var control = pad.TryGetChildControl<ButtonControl>(controlPath);
            Assert.That(control, Is.Not.Null, controlPath);
            Press(control);
            Assert.That(player.FindAction(expectedAction, true).WasPressedThisFrame(), Is.True, expectedAction);
            foreach (var action in player.actions)
                if (action.name != expectedAction && action.name != "Move") Assert.That(action.WasPressedThisFrame(), Is.False, action.name);
        }

        [Test]
        public void TriggerUsesSelectedAndDoesNotToggleFlashlight()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            Set(pad.rightTrigger, 1f);
            InputSystem.Update();
            Assert.That(player.FindAction("UseSelected", true).IsPressed(), Is.True);
            Assert.That(player.FindAction("Flashlight", true).IsPressed(), Is.False);
        }

        [Test]
        public void ShoulderAndDpadBindingsDoNotOverlapExceptForSpectatorAliases()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            Press(pad.leftShoulder);
            Assert.That(player.FindAction("Previous", true).WasPressedThisFrame(), Is.True);
            Assert.That(player.FindAction("SpectatorPrevious", true).WasPressedThisFrame(), Is.True);
            Release(pad.leftShoulder);
            Press(pad.dpad.down);
            Assert.That(player.FindAction("Drop", true).WasPressedThisFrame(), Is.True);
            Assert.That(player.FindAction("Move", true).ReadValue<Vector2>(), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void KeyboardAndMouseBindingsRemainOnTheirPreviousActions()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            Press(keyboard.eKey);
            Assert.That(player.FindAction("Interact", true).WasPressedThisFrame(), Is.True);
            Release(keyboard.eKey);
            Press(keyboard.fKey);
            Assert.That(player.FindAction("Flashlight", true).WasPressedThisFrame(), Is.True);
            Release(keyboard.fKey);
            Press(mouse.leftButton);
            Assert.That(player.FindAction("UseSelected", true).WasPressedThisFrame(), Is.True);
            Assert.That(player.FindAction("Flashlight", true).WasPressedThisFrame(), Is.False);
        }

        [Test]
        public void StickLookHonorsDeadzoneInversionAndFrameRate()
        {
            float oldSensitivity = PlayerPreferences.StickLookSensitivity;
            float oldDeadzone = PlayerPreferences.StickDeadzone;
            float oldCurve = PlayerPreferences.StickCurve;
            bool oldInvert = PlayerPreferences.InvertY;
            try
            {
                PlayerPreferences.StickLookSensitivity = 120f;
                PlayerPreferences.StickDeadzone = 0.2f;
                PlayerPreferences.StickCurve = 1f;
                PlayerPreferences.InvertY = false;
                Assert.That(PlayerPreferences.ProcessStickLook(Vector2.right * 0.1f, 1f / 60f), Is.EqualTo(Vector2.zero));
                Vector2 at30 = PlayerPreferences.ProcessStickLook(Vector2.up, 1f / 30f);
                Vector2 at120 = PlayerPreferences.ProcessStickLook(Vector2.up, 1f / 120f);
                Assert.That(at30.y / (1f / 30f), Is.EqualTo(120f).Within(0.01f));
                Assert.That(at120.y / (1f / 120f), Is.EqualTo(120f).Within(0.01f));
                PlayerPreferences.InvertY = true;
                Assert.That(PlayerPreferences.ProcessStickLook(Vector2.up, 1f / 60f).y, Is.LessThan(0f));
                Assert.That(PlayerPrefs.GetFloat("sw.stickLook"), Is.EqualTo(120f));
            }
            finally
            {
                PlayerPreferences.StickLookSensitivity = oldSensitivity;
                PlayerPreferences.StickDeadzone = oldDeadzone;
                PlayerPreferences.StickCurve = oldCurve;
                PlayerPreferences.InvertY = oldInvert;
            }
        }

        [Test]
        public void PlayStationPromptNamesAreDistinctFromXbox()
        {
            Assert.That(ControlInput.ButtonFor("Interact", ControlInput.DeviceKind.Xbox), Is.EqualTo("A"));
            Assert.That(ControlInput.ButtonFor("Interact", ControlInput.DeviceKind.PlayStation), Is.EqualTo("X"));
            Assert.That(ControlInput.ButtonFor("Flashlight", ControlInput.DeviceKind.PlayStation), Is.EqualTo("△"));
            Assert.That(ControlInput.ButtonFor("Battery", ControlInput.DeviceKind.PlayStation), Is.EqualTo("□"));
        }

        [Test]
        public void ShouldersChangeTabWithThePauseMenuOpen()
        {
            var map = InputSystem.actions.FindActionMap("Player", true); // las acciones del proyecto: son las que lee ControlInput
            bool enabled = map.enabled;
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                map.Enable();
                ControlInput.SetGameplayMenuOpen(true);
                Press(pad.rightShoulder);
                Assert.That(ControlInput.Pressed("Next"), Is.False, "El inventario no cambia de hueco en pausa");
                Assert.That(ControlInput.MenuPressed("Next"), Is.True, "Opciones sí cambia de pestaña");
            }
            finally
            {
                ControlInput.SetGameplayMenuOpen(false);
                if (!enabled) map.Disable();
            }
        }

        [Test]
        public void EquipmentBatteryPromptUsesCurrentDeviceButton()
        {
            Assert.That(SomethingWaits.World.EquipmentText.Describe(SomethingWaits.World.EquipmentUseResult.Empty, ControlInput.DeviceKind.Xbox), Does.Contain("X"));
            Assert.That(SomethingWaits.World.EquipmentText.Describe(SomethingWaits.World.EquipmentUseResult.Empty, ControlInput.DeviceKind.PlayStation), Does.Contain("□"));
        }

        [Test]
        public void GameplayReleaseGateBlocksHeldMenuActionUntilRelease()
        {
            var action = new InputAction("Crouch", binding: "<Gamepad>/buttonEast");
            action.Enable();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                Press(pad.buttonEast);
                var gate = new GameplayInputReleaseGate();
                gate.SuppressCurrentlyPressed(new[] { action });
                Assert.That(gate.IsAllowed(action), Is.False);
                Release(pad.buttonEast);
                Assert.That(gate.IsAllowed(action), Is.True);
                Press(pad.buttonEast);
                Assert.That(gate.IsAllowed(action), Is.True);
            }
            finally { action.Disable(); action.Dispose(); }
        }

        [Test]
        public void MenuFocusCanStartOnConnectAndRestoreSourceItem()
        {
            HudSkin.ResetFocus(4);
            HudSkin.BeginMenu(5);
            Assert.That(HudSkin.FocusIndex, Is.EqualTo(4), "La acción de conexión recibe el foco inicial");
            HudSkin.ResetFocus(1);
            HudSkin.BeginMenu(4);
            Assert.That(HudSkin.FocusIndex, Is.EqualTo(1), "Al volver, el foco se restaura al botón Unirse");
        }

        [Test]
        public void GameplayReaderReturnsEmptyWhileMenuIsOpen()
        {
            var playerObject = new GameObject("Menu input gate test");
            var reader = playerObject.AddComponent<PlayerInputReader>();
            Bind(reader, "move", player.FindAction("Move", true));
            Bind(reader, "look", player.FindAction("Look", true));
            Bind(reader, "sprint", player.FindAction("Sprint", true));
            Bind(reader, "crouch", player.FindAction("Crouch", true));
            Bind(reader, "interact", player.FindAction("Interact", true));
            Bind(reader, "sprintToggle", player.FindAction("SprintToggle", true));
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                Set(pad.leftStick, Vector2.up);
                Set(pad.rightStick, Vector2.right);
                Press(pad.buttonEast);
                ControlInput.SetGameplayMenuOpen(true);
                var frame = reader.Read();
                Assert.That(frame.Move, Is.EqualTo(Vector2.zero));
                Assert.That(frame.Look, Is.EqualTo(Vector2.zero));
                Assert.That(frame.CrouchHeld, Is.False);
                Assert.That(frame.SprintHeld, Is.False);
                Assert.That(frame.InteractPressed, Is.False);
                Assert.That(frame.InteractHeld, Is.False);
            }
            finally
            {
                ControlInput.SetGameplayMenuOpen(false);
                Release(pad.buttonEast);
                Object.DestroyImmediate(playerObject);
            }
        }

        [Test]
        public void DisconnectMatchingUsesTheLastActivePhysicalDevice()
        {
            var active = InputSystem.AddDevice<Gamepad>();
            var other = InputSystem.AddDevice<Gamepad>();
            ControlInput.RecordLastUsedDevice(active);
            Assert.That(ControlInput.IsLastUsedDevice(active), Is.True);
            Assert.That(ControlInput.IsLastUsedDevice(other), Is.False);
        }

        [Test]
        public void SavedMasterVolumeLoadsBeforeSceneAndSpectatorKeyboardPromptsMatchActions()
        {
            var load = typeof(PlayerPreferences).GetMethod("LoadVolume", BindingFlags.Static | BindingFlags.NonPublic);
            var initialization = load.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
            Assert.That(initialization.loadType, Is.EqualTo(RuntimeInitializeLoadType.BeforeSceneLoad));
            Assert.That(ControlInput.PromptFor("SpectatorNext", ControlInput.DeviceKind.KeyboardMouse), Is.EqualTo("clic izquierdo"));
            Assert.That(ControlInput.PromptFor("SpectatorPrevious", ControlInput.DeviceKind.KeyboardMouse), Is.EqualTo("clic derecho"));
            float previous = AudioMix.Master;
            bool hadSaved = PlayerPrefs.HasKey("sw.volume");
            float saved = PlayerPrefs.GetFloat("sw.volume", 1f);
            try
            {
                PlayerPrefs.SetFloat("sw.volume", 0.37f);
                load.Invoke(null, null);
                Assert.That(AudioMix.Master, Is.EqualTo(0.37f).Within(0.001f));
                Assert.That(AudioListener.volume, Is.EqualTo(0.37f).Within(0.001f));
            }
            finally
            {
                if (hadSaved) PlayerPrefs.SetFloat("sw.volume", saved);
                else PlayerPrefs.DeleteKey("sw.volume");
                AudioMix.Master = previous;
            }
        }

        [Test]
        public void SprintToggleIsStableWhenTwoConsumersReadInOneFrame()
        {
            var playerObject = new GameObject("InputReader test");
            var reader = playerObject.AddComponent<PlayerInputReader>();
            Bind(reader, "move", player.FindAction("Move", true));
            Bind(reader, "look", player.FindAction("Look", true));
            Bind(reader, "sprint", player.FindAction("Sprint", true));
            Bind(reader, "crouch", player.FindAction("Crouch", true));
            Bind(reader, "interact", player.FindAction("Interact", true));
            Bind(reader, "sprintToggle", player.FindAction("SprintToggle", true));
            Cursor.lockState = CursorLockMode.Locked;
            try
            {
                var pad = InputSystem.AddDevice<Gamepad>();
                Set(pad.leftStick, Vector2.up);
                Press(pad.leftStickButton);
                Assert.That(ControlInput.GameplayBlocked, Is.False, "No debe haber un bloqueo de menú previo al caso");
                Assert.That(player.FindAction("SprintToggle", true).WasPressedThisFrame(), Is.True, "El flanco de L3 debe estar presente antes de leer");
                Assert.That(reader.InputEnabled, Is.True);
                Assert.That(ControlInput.PausePressed, Is.False, "L3 no debe leerse como pausa");
                var motorInput = reader.Read();
                var interactorInput = reader.Read();
                Assert.That(motorInput.SprintHeld, Is.True);
                Assert.That(interactorInput.SprintHeld, Is.True);
            }
            finally
            {
                Cursor.lockState = CursorLockMode.None;
                Object.DestroyImmediate(playerObject);
            }
        }

        private static void Bind(PlayerInputReader reader, string field, InputAction action)
        {
            typeof(PlayerInputReader).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reader, action);
        }

        [Test]
        public void EveryGamepadLayoutGivesEachActionItsOwnButton()
        {
            for (int layout = 0; layout < GamepadLayouts.All.Length; layout++)
            {
                GamepadLayouts.Apply(actions, layout);
                var used = new System.Collections.Generic.Dictionary<string, string>();
                foreach (var kv in GamepadLayouts.All[layout].Controls)
                {
                    var action = player.FindAction(kv.Key, true);
                    string path = null;
                    foreach (var b in action.bindings)
                        if (b.path != null && b.path.StartsWith("<Gamepad>/")) { path = b.effectivePath; break; }
                    Assert.That(path, Is.EqualTo("<Gamepad>/" + kv.Value), $"{GamepadLayouts.All[layout].Name}: {kv.Key}");
                    string key = kv.Key.Replace("Spectator", ""); // el espectador comparte botones con cambiar de objeto
                    if (used.TryGetValue(path, out var other) && other != key)
                        Assert.Fail($"{GamepadLayouts.All[layout].Name}: {kv.Key} y {other} comparten {path}");
                    used[path] = key;
                }
            }
            GamepadLayouts.Apply(actions, 0);
        }

        [Test]
        public void ButtonNamesFollowTheChosenLayoutButMenusKeepAAndB()
        {
            int before = GamepadLayouts.Current;
            try
            {
                GamepadLayouts.Current = 1; // Táctica
                Assert.That(ControlInput.ButtonFor("Crouch", ControlInput.DeviceKind.Xbox), Is.EqualTo("R3"));
                Assert.That(ControlInput.ButtonFor("Flashlight", ControlInput.DeviceKind.PlayStation), Is.EqualTo("○"));
                Assert.That(ControlInput.MenuButton(false, ControlInput.DeviceKind.Xbox), Is.EqualTo("B"), "Volver sigue en B");
                GamepadLayouts.Current = 3; // Zurda
                Assert.That(ControlInput.ButtonFor("UseSelected", ControlInput.DeviceKind.Xbox), Is.EqualTo("LT"));
                Assert.That(InputPromptIcons.ResourceNameFor("Move", ControlInput.DeviceKind.Xbox), Is.EqualTo("xbox_stick_r"));
            }
            finally { GamepadLayouts.Current = before; }
        }

        [Test]
        public void TheCreatureGridMovesByRowsAndColumns()
        {
            // Crear partida: 0-3 menú, 4 personaje, 5 dificultad, 6-12 criaturas en dos columnas, 13 entrar.
            int Move(int focus, int v, int h) => HudSkin.MoveFocus(focus, 14, 6, 7, 2, v, h);
            Assert.That(Move(5, 1, 0), Is.EqualTo(6), "De dificultad baja a «Al azar»");
            Assert.That(Move(6, 1, 0), Is.EqualTo(8), "Abajo: misma columna");
            Assert.That(Move(6, 0, 1), Is.EqualTo(7), "Derecha: otra columna");
            Assert.That(Move(7, 0, 1), Is.EqualTo(7), "No sale por la derecha");
            Assert.That(Move(8, -1, 0), Is.EqualTo(6));
            Assert.That(Move(6, -1, 0), Is.EqualTo(5), "Arriba desde la primera fila: dificultad");
            Assert.That(Move(11, 1, 0), Is.EqualTo(12), "A la última fila, aunque esté incompleta");
            Assert.That(Move(12, 1, 0), Is.EqualTo(13), "De la última criatura a «Entrar»");
            Assert.That(Move(13, -1, 0), Is.EqualTo(12), "Y vuelve");
            Assert.That(Move(4, 0, 1), Is.EqualTo(4), "Fuera de la cuadrícula, izquierda/derecha no mueven el foco");
            Assert.That(HudSkin.MoveFocus(2, 4, -1, 0, 1, 1, 0), Is.EqualTo(3), "Sin cuadrícula, igual que antes");
        }
    }
}
