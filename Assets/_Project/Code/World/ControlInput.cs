using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using System.Collections.Generic;

namespace SomethingWaits.World
{
    /// <summary>Shared action reads and last-device prompts for gameplay modules and IMGUI.</summary>
    public static class ControlInput
    {
        public enum DeviceKind { KeyboardMouse, Xbox, PlayStation }
        private static DeviceKind lastDevice;
        private static int lastDeviceId = -1;
        private static int gameplayBlockedThroughFrame = -1;
        private static bool gameplayMenuOpen;
        private static readonly GameplayInputReleaseGate releaseGate = new();
        private static readonly Dictionary<string, InputAction> found = new();
        private static InputActionAsset foundIn;

        /// <summary>Se busca una vez por nombre: lo consultan muchos componentes en cada fotograma.</summary>
        private static InputAction Action(string name)
        {
            var asset = InputSystem.actions;
            if (asset == null) return null;
            if (asset != foundIn) { found.Clear(); foundIn = asset; }
            if (!found.TryGetValue(name, out var action)) found[name] = action = asset.FindAction("Player/" + name, false);
            return action;
        }
        public static bool Pressed(string name)
        {
            var action = Action(name);
            return action != null && (name == "Pause" || IsGameplayActionAllowed(action)) && action.WasPressedThisFrame();
        }
        /// <summary>Para los menús: no la frena el bloqueo de las acciones de juego.</summary>
        public static bool MenuPressed(string name) => Action(name)?.WasPressedThisFrame() ?? false;
        public static bool Held(string name)
        {
            var action = Action(name);
            return action != null && IsGameplayActionAllowed(action) && action.IsPressed();
        }
        public static Vector2 ReadVector(string name)
        {
            var action = Action(name);
            return action != null && IsGameplayActionAllowed(action) ? action.ReadValue<Vector2>() : Vector2.zero;
        }
        public static float ReadFloat(string name)
        {
            var action = Action(name);
            return action != null && IsGameplayActionAllowed(action) ? action.ReadValue<float>() : 0f;
        }
        public static DeviceKind LastDevice => lastDevice;
        public static int LastDeviceId => lastDeviceId;
        public static bool IsGamepad => lastDevice != DeviceKind.KeyboardMouse;
        public static bool GameplayMenuOpen => gameplayMenuOpen;
        public static bool IsLastUsedDevice(InputDevice device) => device != null && device.deviceId == lastDeviceId;
        public static DeviceKind Classify(InputDevice device) => device is DualShockGamepad ? DeviceKind.PlayStation : device is Gamepad || device is Joystick ? DeviceKind.Xbox : DeviceKind.KeyboardMouse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { found.Clear(); foundIn = null; lastDevice = DeviceKind.KeyboardMouse; lastDeviceId = -1; gameplayBlockedThroughFrame = -1; gameplayMenuOpen = false; releaseGate.Reset(); }
        public static void BlockGameplayThisFrame()
        {
            gameplayBlockedThroughFrame = Time.frameCount;
            SuppressGameplayInputsUntilReleased();
        }
        public static bool GameplayBlocked => Time.frameCount <= gameplayBlockedThroughFrame || gameplayMenuOpen;
        public static void SetGameplayMenuOpen(bool open) => gameplayMenuOpen = open;
        public static void SuppressGameplayInputsUntilReleased()
        {
            var map = InputSystem.actions?.FindActionMap("Player", false);
            if (map != null) releaseGate.SuppressCurrentlyPressed(map.actions);
        }
        public static bool IsGameplayActionAllowed(InputAction action) => action != null && !gameplayMenuOpen && releaseGate.IsAllowed(action);
        public static void RecordLastUsedDevice(InputDevice device)
        {
            if (device == null) return;
            lastDevice = Classify(device);
            lastDeviceId = device.deviceId;
        }
        public static Vector2 Navigate => InputSystem.actions?.FindAction("UI/Navigate", false)?.ReadValue<Vector2>() ?? Vector2.zero;
        public static bool SubmitPressed => InputSystem.actions?.FindAction("UI/Submit", false)?.WasPressedThisFrame() ?? false;
        public static bool CancelPressed => InputSystem.actions?.FindAction("UI/Cancel", false)?.WasPressedThisFrame() ?? false;
        /// <summary>Votar para omitir la introducción: Enter, B u ○.</summary>
        public static bool SkipVotePressed
        {
            get
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) return true;
                return Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
            }
        }
        public static bool PausePressed => Pressed("Pause");

        public static void Observe()
        {
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude >= 4f || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame || Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f)) RecordLastAsKeyboardMouse(mouse);
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) RecordLastAsKeyboardMouse(keyboard);
            var gamepad = Gamepad.current;
            if (gamepad == null)
            {
                var joystick = Joystick.current;
                if (joystick != null && joystick.stick.ReadValue().sqrMagnitude > 0.09f) RecordLastUsedDevice(joystick);
                return;
            }
            if (gamepad.leftStick.ReadValue().sqrMagnitude > 0.09f || gamepad.rightStick.ReadValue().sqrMagnitude > 0.09f ||
                gamepad.dpad.ReadValue().sqrMagnitude > 0.09f || gamepad.buttonSouth.wasPressedThisFrame ||
                gamepad.buttonEast.wasPressedThisFrame || gamepad.buttonWest.wasPressedThisFrame ||
                gamepad.buttonNorth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame ||
                gamepad.leftShoulder.wasPressedThisFrame || gamepad.rightShoulder.wasPressedThisFrame ||
                gamepad.leftTrigger.wasPressedThisFrame || gamepad.rightTrigger.wasPressedThisFrame ||
                gamepad.leftStickButton.wasPressedThisFrame || gamepad.rightStickButton.wasPressedThisFrame)
                RecordLastUsedDevice(gamepad);
        }

        private static void RecordLastAsKeyboardMouse(InputDevice device)
        {
            lastDevice = DeviceKind.KeyboardMouse;
            lastDeviceId = device.deviceId;
        }

        public static string Button(string action)
        {
            return ButtonFor(action, lastDevice);
        }

        public static string ButtonFor(string action, DeviceKind device)
        {
            // Sale de la distribución de mando elegida (Opciones → Controles): el icono siempre es el botón que de verdad lo hace.
            string control = GamepadLayouts.ControlFor(action);
            return control != null ? GamepadLayouts.LabelFor(control, device == DeviceKind.PlayStation) : action;
        }

        /// <summary>Aceptar y volver en los menús: siempre el botón inferior y el derecho, sea cual sea la distribución.</summary>
        public static string MenuButton(bool submit, DeviceKind device) => GamepadLayouts.LabelFor(submit ? "buttonSouth" : "buttonEast", device == DeviceKind.PlayStation);

        public static string Prompt(string action) => PromptFor(action, lastDevice);

        public static string PromptFor(string action, DeviceKind device) => device != DeviceKind.KeyboardMouse ? ButtonFor(action, device)
            : KeyboardBindings.CanChange(action) ? KeyboardBindings.LabelFor(action) : action switch
        {
            "Previous" => "rueda ↑", "Next" => "rueda ↓", "Pause" => "Esc",
            "SpectatorPrevious" => "clic derecho", "SpectatorNext" => "clic izquierdo", _ => action,
        };
    }

    /// <summary>Blocks a gameplay action that was held when an IMGUI menu closed until it is released.</summary>
    public sealed class GameplayInputReleaseGate
    {
        private readonly HashSet<InputAction> suppressed = new();

        public void SuppressCurrentlyPressed(IEnumerable<InputAction> actions)
        {
            if (actions == null) return;
            foreach (var action in actions) if (action != null && action.IsPressed()) suppressed.Add(action);
        }

        public bool IsAllowed(InputAction action)
        {
            if (action == null || !suppressed.Contains(action)) return action != null;
            if (action.IsPressed()) return false;
            suppressed.Remove(action);
            return true;
        }

        public void Reset() => suppressed.Clear();
    }
}
