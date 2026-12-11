using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Menú de conexión y HUD PROVISIONALES de la Fase 1 (IMGUI). Se sustituirán por la UI definitiva.
    /// Escape libera o captura el cursor.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private SessionService session;

        private string address = "127.0.0.1";
        private string port = SessionService.DefaultPort.ToString();
        private string status;
        private GUIStyle box;
        private GUIStyle prompt;
        private string rejection;
        private float rejectionUntil;

        private void OnEnable()
        {
            if (session != null) session.SessionEnded += OnSessionEnded;
            NetworkInteractable.LocalInteractionRejected += OnRejected;
        }

        private void OnDisable()
        {
            if (session != null) session.SessionEnded -= OnSessionEnded;
            NetworkInteractable.LocalInteractionRejected -= OnRejected;
        }

        private void OnRejected(InteractionResult result)
        {
            rejection = InteractionText.Describe(result);
            rejectionUntil = Time.unscaledTime + 2f;
        }

        private void OnSessionEnded(string reason)
        {
            status = string.IsNullOrEmpty(reason) ? "Sesión cerrada." : reason;
            PlayerCameraRig.SetCursorLocked(false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && IsConnected)
            {
                PlayerCameraRig.SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
            }
        }

        private bool IsConnected => session != null && session.Network != null && session.Network.IsListening;

        private void OnGUI()
        {
            if (session == null) return;
            box ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13 };
            prompt ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };

            if (!IsConnected) DrawMenu();
            else DrawHud();
        }

        private void DrawMenu()
        {
            GUILayout.BeginArea(new Rect(20, 20, 320, 260), GUI.skin.box);
            GUILayout.Label("SOMETHING WAITS — Prototipo Fase 1");
            GUILayout.Label("Dirección del host");
            address = GUILayout.TextField(address);
            GUILayout.Label("Puerto");
            port = GUILayout.TextField(port);

            ushort p = ushort.TryParse(port, out var parsed) ? parsed : SessionService.DefaultPort;
            if (GUILayout.Button("Crear partida (host)"))
            {
                status = session.StartHost(p) ? null : "No se pudo iniciar el host.";
            }
            if (GUILayout.Button("Unirse (cliente)"))
            {
                status = session.StartClient(address, p) ? "Conectando..." : "No se pudo iniciar el cliente.";
            }
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status);
            GUILayout.EndArea();
        }

        private void DrawHud()
        {
            var nm = session.Network;
            var local = nm.LocalClient?.PlayerObject;
            var motor = local != null ? local.GetComponent<PlayerMotor>() : null;
            var identity = local != null ? local.GetComponent<PlayerIdentity>() : null;

            string role = nm.IsHost ? "Host" : "Cliente";
            int players = nm.IsServer ? nm.ConnectedClientsIds.Count : -1;
            string text = $"{role}{(identity != null ? $" · {identity.DisplayName}" : "")}";
            if (players >= 0) text += $" · Jugadores: {players}";
            if (motor != null)
            {
                text += $"\nModo: {motor.Mode} · {motor.HorizontalSpeed:0.0} m/s";
                text += $"\nResistencia: {motor.Stamina01 * 100f:0}%{(motor.IsExhausted ? " (agotado)" : "")}";
            }
            text += "\nWASD mover · Shift correr · C agacharse · Esc cursor";
            GUI.Box(new Rect(10, 10, 330, 78), text, box);

            if (motor != null)
            {
                GUI.Box(new Rect(10, 92, 204, 14), GUIContent.none);
                GUI.Box(new Rect(12, 94, 200f * motor.Stamina01, 10), GUIContent.none);
            }

            DrawInteraction(local != null ? local.GetComponent<PlayerInteractor>() : null);

            if (Cursor.lockState != CursorLockMode.Locked && GUI.Button(new Rect(10, 112, 120, 24), "Salir"))
            {
                session.Leave();
            }
        }

        private void DrawInteraction(PlayerInteractor interactor)
        {
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            GUI.Box(new Rect(cx - 2f, cy - 2f, 4f, 4f), GUIContent.none); // punto de mira

            string action = interactor != null ? interactor.Prompt : null;
            if (!string.IsNullOrEmpty(action))
                GUI.Label(new Rect(cx - 200f, cy + 24f, 400f, 26f), $"[E] {action}", prompt);

            if (!string.IsNullOrEmpty(rejection) && Time.unscaledTime < rejectionUntil)
                GUI.Label(new Rect(cx - 200f, cy + 52f, 400f, 26f), rejection, prompt);
        }
    }
}
