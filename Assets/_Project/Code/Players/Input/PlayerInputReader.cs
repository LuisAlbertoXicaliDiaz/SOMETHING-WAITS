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
        public bool CrouchPressed;
        public bool InteractPressed;
        public bool InteractHeld;
        public bool LookFromStick;
        public bool JumpPressed;
        /// <summary>El botón de usar es también el de saltar cuando no hay nada que usar delante (en el mando no quedan botones libres).</summary>
        public bool InteractMayJump;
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
        private InputAction jump;
        private bool sprintLatched;
        private bool sprintMovementSeen;
        private int cachedFrame = int.MinValue;
        private PlayerInputFrame cachedInput;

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
            jump = actions.FindAction("Player/Jump", false);
        }

        private void OnEnable()
        {
            InputSystem.actions?.FindActionMap("Player")?.Enable();
        }

        public PlayerInputFrame Read()
        {
            if (Simulated.HasValue) return Simulated.Value;
            bool blocked = !InputEnabled || ControlInput.GameplayBlocked || ControlInput.PausePressed;
            if (cachedFrame == Time.frameCount)
            {
                if (blocked && (cachedInput.Move != Vector2.zero || cachedInput.Look != Vector2.zero || cachedInput.SprintHeld || cachedInput.CrouchHeld || cachedInput.CrouchPressed || cachedInput.InteractPressed || cachedInput.InteractHeld || cachedInput.JumpPressed))
                    return Cache(default);
                return cachedInput;
            }
            // La pausa puede abrirse en cualquier orden de Update: su acción se consulta directamente aquí.
            if (blocked) return Cache(default);
            // PlayerMotor y PlayerInteractor consumen la misma entrada. No vuelvas a aplicar flancos como L3 dentro del frame.
            if (move == null) return Cache(default);
            // Con el cursor liberado (Esc) no giramos la cámara para poder usar la interfaz.
            bool canMove = ControlInput.IsGameplayActionAllowed(move);
            bool canToggleSprint = sprintToggle != null && ControlInput.IsGameplayActionAllowed(sprintToggle);
            if (!canMove || (sprint != null && !ControlInput.IsGameplayActionAllowed(sprint))) sprintLatched = false;
            Vector2 movement = canMove ? move.ReadValue<Vector2>() : Vector2.zero;
            bool sprintAllowed = sprint != null && ControlInput.IsGameplayActionAllowed(sprint), oneTap = PlayerPreferences.SprintToggle;
            if ((canToggleSprint && sprintToggle.WasPressedThisFrame()) || (oneTap && sprintAllowed && sprint.WasPressedThisFrame()))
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
            return Cache(new PlayerInputFrame
            {
                Move = movement,
                Look = Cursor.lockState == CursorLockMode.Locked && !ControlInput.LookTaken && look != null && ControlInput.IsGameplayActionAllowed(look) ? look.ReadValue<Vector2>() : Vector2.zero,
                LookFromStick = look != null && ControlInput.IsGameplayActionAllowed(look) && look.activeControl != null && look.activeControl.device is Gamepad,
                SprintHeld = (!oneTap && sprintAllowed && sprint.IsPressed()) || sprintLatched,
                CrouchHeld = crouch != null && ControlInput.IsGameplayActionAllowed(crouch) && crouch.IsPressed(),
                CrouchPressed = crouch != null && ControlInput.IsGameplayActionAllowed(crouch) && crouch.WasPressedThisFrame(),
                InteractPressed = interact != null && ControlInput.IsGameplayActionAllowed(interact) && interact.WasPressedThisFrame(),
                JumpPressed = jump != null && ControlInput.IsGameplayActionAllowed(jump) && jump.WasPressedThisFrame(),
                InteractMayJump = interact != null && interact.activeControl != null && interact.activeControl.device is Gamepad,
                InteractHeld = interact != null && ControlInput.IsGameplayActionAllowed(interact) && interact.IsPressed(),
            });
        }

        private PlayerInputFrame Cache(PlayerInputFrame frame)
        {
            cachedFrame = Time.frameCount;
            cachedInput = frame;
            return frame;
        }
    }
}
