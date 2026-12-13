using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using SomethingWaits.Players;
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
    }
}
