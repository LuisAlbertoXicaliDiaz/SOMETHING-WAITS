using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.Players
{
    /// <summary>Entrada local de un frame.</summary>
    public struct PlayerInputFrame
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool SprintHeld;
        public bool CrouchHeld;
        public bool InteractPressed;
        public bool LookFromStick;
    }

    /// <summary>
    /// Lee las acciones del proyecto (Input System, acciones de proyecto "Player/*").
    /// Solo lo usa el jugador local; no es un singleton para no bloquear una futura pantalla dividida.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private InputAction move;
        private InputAction look;
        private InputAction sprint;
        private InputAction crouch;
        private InputAction interact;
        private InputAction sprintToggle;
        private bool sprintLatched;
        private bool sprintMovementSeen;

        /// <summary>Si es false, devuelve entrada vacía (p. ej. con un menú abierto).</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>Entrada simulada (partidas automáticas de prueba). Sustituye al teclado y ratón.</summary>
        public PlayerInputFrame? Simulated { get; set; }

        private void Awake()
        {
            var actions = InputSystem.actions;
            if (actions == null)
            {
                Debug.LogError("[PlayerInputReader] No hay acciones de proyecto configuradas en Input System.");
                return;
            }

            move = actions.FindAction("Player/Move");
            look = actions.FindAction("Player/Look");
            sprint = actions.FindAction("Player/Sprint");
            crouch = actions.FindAction("Player/Crouch");
            interact = actions.FindAction("Player/Interact");
            sprintToggle = actions.FindAction("Player/SprintToggle", false);
        }

        private void OnEnable()
        {
            InputSystem.actions?.FindActionMap("Player")?.Enable();
        }

        public PlayerInputFrame Read()
        {
            if (Simulated.HasValue) return Simulated.Value;
            if (!InputEnabled || ControlInput.GameplayBlocked || move == null) return default;
            // Con el cursor liberado (Esc) no giramos la cámara para poder usar la interfaz.
            bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
            Vector2 movement = move.ReadValue<Vector2>();
            if (sprintToggle != null && sprintToggle.WasPressedThisFrame())
            {
                sprintLatched = !sprintLatched;
                sprintMovementSeen = false;
            }
            if (sprintLatched && movement.sqrMagnitude >= 0.04f) sprintMovementSeen = true;
            if (sprintLatched && sprintMovementSeen && movement.sqrMagnitude < 0.04f)
            {
                sprintLatched = false;
                sprintMovementSeen = false;
            }
            return new PlayerInputFrame
            {
                Move = movement,
                Look = cursorLocked && look != null ? look.ReadValue<Vector2>() : Vector2.zero,
                LookFromStick = look != null && look.activeControl != null && look.activeControl.device is Gamepad,
                SprintHeld = (sprint != null && sprint.IsPressed()) || sprintLatched,
                CrouchHeld = crouch != null && crouch.IsPressed(),
                InteractPressed = interact != null && interact.WasPressedThisFrame(),
            };
        }
    }
}
