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
        }

        private void OnEnable()
        {
            InputSystem.actions?.FindActionMap("Player")?.Enable();
        }

        public PlayerInputFrame Read()
        {
            if (Simulated.HasValue) return Simulated.Value;
            if (!InputEnabled || move == null) return default;
            // Con el cursor liberado (Esc) no giramos la cámara para poder usar la interfaz.
            bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
            return new PlayerInputFrame
            {
                Move = move.ReadValue<Vector2>(),
                Look = cursorLocked && look != null ? look.ReadValue<Vector2>() : Vector2.zero,
                SprintHeld = sprint != null && sprint.IsPressed(),
                CrouchHeld = crouch != null && crouch.IsPressed(),
                InteractPressed = interact != null && interact.WasPressedThisFrame(),
            };
        }
    }
}
