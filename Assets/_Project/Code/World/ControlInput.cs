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
        /// <summary>
        /// Mantener para hablar. Vale también con menús abiertos, pero ahí la cruceta mueve el foco: con el mando se habla con Y o △, que en los menús no hacen nada más.
        /// </summary>
        public static bool TalkHeld(bool inMenu)
        {
            var action = Action("Talk");
            if (action != null)
            {
                var controls = action.controls;
                for (int i = 0; i < controls.Count; i++)
                    if (!(inMenu && controls[i].device is Gamepad) && controls[i] is UnityEngine.InputSystem.Controls.ButtonControl { isPressed: true }) return true;
            }
            if (!inMenu) return false;
            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++) if (pads[i].buttonNorth.isPressed) return true;
            return false;
        }
        public static DeviceKind LastDevice => lastDevice;
        public static int LastDeviceId => lastDeviceId;
        public static bool IsGamepad => lastDevice != DeviceKind.KeyboardMouse;
        public static bool GameplayMenuOpen => gameplayMenuOpen;
        public static bool IsLastUsedDevice(InputDevice device) => device != null && device.deviceId == lastDeviceId;
        public static DeviceKind Classify(InputDevice device) => device is DualShockGamepad ? DeviceKind.PlayStation : device is Gamepad || device is Joystick ? DeviceKind.Xbox : DeviceKind.KeyboardMouse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { found.Clear(); foundIn = null; lastDevice = DeviceKind.KeyboardMouse; lastDeviceId = -1; gameplayBlockedThroughFrame = lookTakenThrough = -1; gameplayMenuOpen = false; mouseDrift = Vector2.zero; releaseGate.Reset(); }
        public static void BlockGameplayThisFrame()
        {
            gameplayBlockedThroughFrame = Time.frameCount;
            SuppressGameplayInputsUntilReleased();
        }
        public static bool GameplayBlocked => Time.frameCount <= gameplayBlockedThroughFrame || gameplayMenuOpen;
        private static int lookTakenThrough = -1;
        /// <summary>La rueda de frases usa el ratón o el stick de mirar: la vista no gira este fotograma ni el siguiente.</summary>
        public static void TakeLook() => lookTakenThrough = Time.frameCount + 1;
        public static bool LookTaken => Time.frameCount <= lookTakenThrough;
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
                foreach (var pad in Gamepad.all) if (pad.buttonEast.wasPressedThisFrame) return true;
                return false;
            }
        }
        public static bool PausePressed => Pressed("Pause");
        /// <summary>El stick derecho de cualquier mando, para desplazar textos y listas en los menús.</summary>
        public static float ScrollStick
        {
            get
            {
                float most = 0f;
                foreach (var pad in Gamepad.all)
                {
                    float y = pad.rightStick.ReadValue().y;
                    if (Mathf.Abs(y) > Mathf.Abs(most)) most = y;
                }
                return Mathf.Abs(most) > 0.25f ? most : 0f;
            }
        }

        /// <summary>Lo que se ha movido el ratón hace un momento: un golpe en la mesa va y vuelve, y no cuenta como usarlo.</summary>
        private static Vector2 mouseDrift;
        private const float MouseTaken = 8f;

        public static void Observe()
        {
            var mouse = Mouse.current;
            if (mouse != null) mouseDrift = mouseDrift * Mathf.Exp(-6f * Time.unscaledDeltaTime) + mouse.delta.ReadValue();
            if (mouse != null && (mouseDrift.sqrMagnitude >= MouseTaken * MouseTaken || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame || Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f)) RecordLastAsKeyboardMouse(mouse);
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) RecordLastAsKeyboardMouse(keyboard);
            // Todos, no solo el «actual»: un mando con giroscopio habla sin parar y tapaba al que de verdad se usa.
            // Si Windows ve el mismo mando dos veces (PlayStation con un programa que lo hace pasar por Xbox), manda el de PlayStation.
            Gamepad used = null;
            foreach (var pad in Gamepad.all)
                if (InUse(pad) && (used == null || Classify(pad) == DeviceKind.PlayStation)) used = pad;
            if (used != null) { mouseDrift = Vector2.zero; RecordLastUsedDevice(used); return; }
            var joystick = Joystick.current;
            if (Gamepad.all.Count == 0 && joystick != null && joystick.stick.ReadValue().sqrMagnitude > 0.09f) RecordLastUsedDevice(joystick);
        }

        private static bool InUse(Gamepad pad) =>
            pad.leftStick.ReadValue().sqrMagnitude > 0.16f || pad.rightStick.ReadValue().sqrMagnitude > 0.16f || pad.dpad.ReadValue().sqrMagnitude > 0.09f
            || pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
            || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
            || pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame || pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame;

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
