using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace SomethingWaits.World
{
    /// <summary>Shared action reads and last-device prompts for gameplay modules and IMGUI.</summary>
    public static class ControlInput
    {
        public enum DeviceKind { KeyboardMouse, Xbox, PlayStation }
        private static DeviceKind lastDevice;
        private static int gameplayBlockedThroughFrame = -1;
        private static InputAction Action(string name) => InputSystem.actions?.FindAction("Player/" + name, false);
        public static bool Pressed(string name) => Action(name)?.WasPressedThisFrame() ?? false;
        public static bool Held(string name) => Action(name)?.IsPressed() ?? false;
        public static Vector2 ReadVector(string name) => Action(name)?.ReadValue<Vector2>() ?? Vector2.zero;
        public static float ReadFloat(string name) => Action(name)?.ReadValue<float>() ?? 0f;
        public static DeviceKind LastDevice => lastDevice;
        public static bool IsGamepad => lastDevice != DeviceKind.KeyboardMouse;
        public static DeviceKind Classify(InputDevice device) => device is DualShockGamepad ? DeviceKind.PlayStation : device is Gamepad || device is Joystick ? DeviceKind.Xbox : DeviceKind.KeyboardMouse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { lastDevice = DeviceKind.KeyboardMouse; gameplayBlockedThroughFrame = -1; }
        public static void BlockGameplayThisFrame() => gameplayBlockedThroughFrame = Time.frameCount;
        public static bool GameplayBlocked => Time.frameCount <= gameplayBlockedThroughFrame;
        public static Vector2 Navigate => InputSystem.actions?.FindAction("UI/Navigate", false)?.ReadValue<Vector2>() ?? Vector2.zero;
        public static bool SubmitPressed => InputSystem.actions?.FindAction("UI/Submit", false)?.WasPressedThisFrame() ?? false;
        public static bool CancelPressed => InputSystem.actions?.FindAction("UI/Cancel", false)?.WasPressedThisFrame() ?? false;

        public static void Observe()
        {
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude >= 4f || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame || Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f)) lastDevice = DeviceKind.KeyboardMouse;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) lastDevice = DeviceKind.KeyboardMouse;
            var gamepad = Gamepad.current;
            if (gamepad == null)
            {
                var joystick = Joystick.current;
                if (joystick != null && joystick.stick.ReadValue().sqrMagnitude > 0.09f) lastDevice = DeviceKind.Xbox;
                return;
            }
            if (gamepad.leftStick.ReadValue().sqrMagnitude > 0.09f || gamepad.rightStick.ReadValue().sqrMagnitude > 0.09f ||
                gamepad.dpad.ReadValue().sqrMagnitude > 0.09f || gamepad.buttonSouth.wasPressedThisFrame ||
                gamepad.buttonEast.wasPressedThisFrame || gamepad.buttonWest.wasPressedThisFrame ||
                gamepad.buttonNorth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame ||
                gamepad.leftShoulder.wasPressedThisFrame || gamepad.rightShoulder.wasPressedThisFrame ||
                gamepad.leftTrigger.wasPressedThisFrame || gamepad.rightTrigger.wasPressedThisFrame ||
                gamepad.leftStickButton.wasPressedThisFrame || gamepad.rightStickButton.wasPressedThisFrame)
                lastDevice = Classify(gamepad);
        }

        public static string Button(string action)
        {
            return ButtonFor(action, lastDevice);
        }

        public static string ButtonFor(string action, DeviceKind device)
        {
            bool ps = device == DeviceKind.PlayStation;
            return action switch
            {
                "Interact" => ps ? "X" : "A", "Crouch" => ps ? "○" : "B",
                "UseSelected" => ps ? "R2" : "RT", "Flashlight" => ps ? "△" : "Y",
                "Battery" => ps ? "□" : "X", "Drop" => "↓", "Previous" => ps ? "L1" : "LB",
                "Next" => ps ? "R1" : "RB", "Pause" => ps ? "Options" : "Menu",
                "SpectatorPrevious" => ps ? "L1" : "LB", "SpectatorNext" => ps ? "R1" : "RB",
                _ => action,
            };
        }

        public static string Prompt(string action) => IsGamepad ? Button(action) : action switch
        {
            "Interact" => "E", "Crouch" => "C", "UseSelected" => "Clic", "Flashlight" => "F",
            "Battery" => "R", "Drop" => "G", "Previous" => "rueda ↑", "Next" => "rueda ↓", "Pause" => "Esc",
            "SpectatorPrevious" => "clic derecho", "SpectatorNext" => "clic izquierdo", _ => action,
        };
    }
}
