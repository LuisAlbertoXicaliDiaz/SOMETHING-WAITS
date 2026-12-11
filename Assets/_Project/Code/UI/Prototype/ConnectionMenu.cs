using SomethingWaits.Inventory;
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
    /// Esc: pausa (libera el cursor). F1: datos de depuración.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private SessionService session;

        private string address = "127.0.0.1";
        private string port = SessionService.DefaultPort.ToString();
        private string status;
        private string rejection;
        private float rejectionUntil;
        private bool showDebug;
        private float staminaAlpha;

        private void OnEnable()
        {
            if (session != null) session.SessionEnded += OnSessionEnded;
            NetworkInteractable.LocalInteractionRejected += OnRejected;
            PlayerFeedback.LocalMessage += ShowMessage;
        }

        private void OnDisable()
        {
            if (session != null) session.SessionEnded -= OnSessionEnded;
            NetworkInteractable.LocalInteractionRejected -= OnRejected;
            PlayerFeedback.LocalMessage -= ShowMessage;
        }

        private void OnRejected(InteractionResult result) => ShowMessage(InteractionText.Describe(result));

        private void ShowMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            rejection = message;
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
            if (kb == null || !IsConnected) return;
            if (kb.escapeKey.wasPressedThisFrame) PlayerCameraRig.SetCursorLocked(!IsPlaying);
            if (kb.f1Key.wasPressedThisFrame) showDebug = !showDebug;
        }

        private bool IsConnected => session != null && session.Network != null && session.Network.IsListening;
        private static bool IsPlaying => Cursor.lockState == CursorLockMode.Locked;

        private void OnGUI()
        {
            if (session == null) return;
            if (!IsConnected) DrawMenu();
            else DrawHud();
        }

        // ---------------- Menú principal ----------------

        private void DrawMenu()
        {
            HudSkin.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.025f, 0.03f, 0.92f));

            float w = HudSkin.S(540), h = HudSkin.S(480);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            HudSkin.Rect(panel, HudSkin.Panel);
            HudSkin.Rect(new Rect(panel.x, panel.y, panel.width, HudSkin.S(3)), HudSkin.Accent);

            float pad = HudSkin.S(32);
            GUILayout.BeginArea(new Rect(panel.x + pad, panel.y + pad, panel.width - pad * 2, panel.height - pad * 2));
            GUILayout.Label("SOMETHING WAITS", HudSkin.TitleFitting("SOMETHING WAITS", panel.width - pad * 2));
            GUILayout.Label("Prototipo en red · Fase 1", HudSkin.Label(14, HudSkin.TextDim, TextAnchor.MiddleCenter));
            GUILayout.Space(HudSkin.S(24));

            GUILayout.Label("Dirección del host", HudSkin.Label(14, HudSkin.TextDim));
            address = GUILayout.TextField(address, HudSkin.Field);
            GUILayout.Space(HudSkin.S(8));
            GUILayout.Label("Puerto", HudSkin.Label(14, HudSkin.TextDim));
            port = GUILayout.TextField(port, HudSkin.Field);
            GUILayout.Space(HudSkin.S(20));

            ushort p = ushort.TryParse(port, out var parsed) ? parsed : SessionService.DefaultPort;
            if (GUILayout.Button("Crear partida", HudSkin.Button))
                status = session.StartHost(p) ? null : "No se pudo crear la partida.";
            GUILayout.Space(HudSkin.S(8));
            if (GUILayout.Button("Unirse", HudSkin.Button))
                status = session.StartClient(address, p) ? "Conectando..." : "No se pudo conectar.";

            GUILayout.Space(HudSkin.S(12));
            if (!string.IsNullOrEmpty(status))
                GUILayout.Label(status, HudSkin.Label(15, HudSkin.Accent, TextAnchor.MiddleCenter));
            GUILayout.EndArea();
        }

        // ---------------- HUD en partida ----------------

        private void DrawHud()
        {
            var nm = session.Network;
            var local = nm.LocalClient?.PlayerObject;
            var motor = local != null ? local.GetComponent<PlayerMotor>() : null;
            var identity = local != null ? local.GetComponent<PlayerIdentity>() : null;
            var inventory = local != null ? local.GetComponent<PlayerInventory>() : null;
            var interactor = local != null ? local.GetComponent<PlayerInteractor>() : null;
            var flashlight = local != null ? local.GetComponent<PlayerFlashlight>() : null;

            DrawSessionInfo(nm, identity);
            if (motor != null) DrawStamina(motor);
            if (inventory != null) DrawInventory(inventory);
            if (flashlight != null && flashlight.IsEquipped) DrawFlashlight(flashlight, inventory);
            if (IsPlaying) DrawCrosshair(interactor);
            if (showDebug && motor != null) DrawDebug(motor);
            if (!IsPlaying) DrawPause();
        }

        private void DrawSessionInfo(NetworkManager nm, PlayerIdentity identity)
        {
            string text = nm.IsHost ? "Host" : "Cliente";
            if (identity != null) text += $"  ·  {identity.DisplayName}";
            if (nm.IsServer) text += $"  ·  {nm.ConnectedClientsIds.Count} jugador{(nm.ConnectedClientsIds.Count == 1 ? "" : "es")}";
            float m = HudSkin.S(20);
            HudSkin.Shadowed(new Rect(m, m, HudSkin.S(600), HudSkin.S(26)), text, HudSkin.Label(15, HudSkin.TextDim));
        }

        private void DrawStamina(PlayerMotor motor)
        {
            // Solo se muestra cuando no está llena; aparece y desaparece suavemente.
            float target = motor.Stamina01 < 0.999f ? 1f : 0f;
            staminaAlpha = Mathf.MoveTowards(staminaAlpha, target, Time.unscaledDeltaTime * 2.5f);
            if (staminaAlpha <= 0.01f) return;

            float w = HudSkin.S(260), h = HudSkin.S(6);
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height - HudSkin.S(150), w, h);
            var bg = new Color(0f, 0f, 0f, 0.55f * staminaAlpha);
            var fill = motor.IsExhausted ? HudSkin.Danger : HudSkin.Text;
            fill.a *= staminaAlpha * 0.9f;
            HudSkin.Rect(r, bg);
            HudSkin.Rect(new Rect(r.x, r.y, r.width * motor.Stamina01, r.height), fill);
        }

        private void DrawInventory(PlayerInventory inventory)
        {
            int n = inventory.Capacity;
            float size = HudSkin.S(64), gap = HudSkin.S(8);
            float total = n * size + (n - 1) * gap;
            float x0 = (Screen.width - total) * 0.5f, y = Screen.height - size - HudSkin.S(56);
            var catalog = inventory.Catalog;
            float alpha = IsPlaying ? 1f : 0.5f;

            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (size + gap), y, size, size);
                bool selected = i == inventory.SelectedSlot;
                HudSkin.Rect(r, selected ? HudSkin.PanelLight : new Color(0.05f, 0.06f, 0.07f, 0.6f * alpha));
                HudSkin.Border(r, HudSkin.S(selected ? 2f : 1f), selected ? HudSkin.Accent : new Color(1f, 1f, 1f, 0.12f));
                HudSkin.Shadowed(new Rect(r.x + HudSkin.S(6), r.y + HudSkin.S(3), size, HudSkin.S(18)), (i + 1).ToString(), HudSkin.Label(12, HudSkin.TextDim));

                var item = catalog != null ? catalog.Get(inventory.GetItem(i)) : null;
                if (item == null) continue;
                float sw = HudSkin.S(26);
                var swatch = new Rect(r.center.x - sw * 0.5f, r.center.y - sw * 0.5f + HudSkin.S(3), sw, sw);
                HudSkin.Rect(swatch, item.Color);
                HudSkin.Border(swatch, HudSkin.S(1), new Color(0f, 0f, 0f, 0.6f));
            }

            var selectedItem = catalog != null ? catalog.Get(inventory.GetItem(inventory.SelectedSlot)) : null;
            string caption = selectedItem != null ? $"{selectedItem.DisplayName}    clic usar · G soltar" : "1-4 / rueda: elegir hueco";
            HudSkin.Shadowed(new Rect(0, y + size + HudSkin.S(8), Screen.width, HudSkin.S(24)), caption,
                HudSkin.Label(selectedItem != null ? 16 : 13, selectedItem != null ? HudSkin.Text : HudSkin.TextDim, TextAnchor.MiddleCenter));
        }

        private void DrawFlashlight(PlayerFlashlight flashlight, PlayerInventory inventory)
        {
            float charge = flashlight.Charge01;
            const int segments = 5;
            float segW = HudSkin.S(18), segH = HudSkin.S(8), gap = HudSkin.S(3);
            float barW = segments * segW + (segments - 1) * gap;
            float m = HudSkin.S(28);
            float x = Screen.width - m - barW, y = Screen.height - m - HudSkin.S(46);

            Color color = flashlight.IsCritical ? HudSkin.Danger : flashlight.IsLow ? HudSkin.Accent : HudSkin.Text;
            float dim = flashlight.IsOn ? 1f : 0.55f;

            string title = flashlight.IsRecharging ? $"Cambiando batería... {flashlight.RechargeRemaining:0.0} s"
                : flashlight.IsOn ? "Linterna" : "Linterna (apagada)";
            HudSkin.Shadowed(new Rect(x - HudSkin.S(140), y - HudSkin.S(6), HudSkin.S(140) + barW, HudSkin.S(20)),
                $"{title}  {charge * 100f:0}%", HudSkin.Label(14, new Color(color.r, color.g, color.b, dim), TextAnchor.MiddleRight));

            float by = y + HudSkin.S(18);
            for (int i = 0; i < segments; i++)
            {
                var r = new Rect(x + i * (segW + gap), by, segW, segH);
                HudSkin.Rect(r, new Color(0f, 0f, 0f, 0.55f));
                float fill = Mathf.Clamp01(charge * segments - i);
                if (fill > 0f) HudSkin.Rect(new Rect(r.x, r.y, r.width * fill, r.height), new Color(color.r, color.g, color.b, 0.9f * dim));
            }

            int batteries = inventory != null ? inventory.CountOfKind(ItemKind.Battery) : 0;
            string hint = batteries > 0 ? $"F encender · R cambiar batería ({batteries})" : "F encender · sin baterías de repuesto";
            HudSkin.Shadowed(new Rect(x - HudSkin.S(220), by + HudSkin.S(14), HudSkin.S(220) + barW, HudSkin.S(20)), hint,
                HudSkin.Label(12, HudSkin.TextDim, TextAnchor.MiddleRight));
        }

        private void DrawCrosshair(PlayerInteractor interactor)
        {
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            string action = interactor != null ? interactor.Prompt : null;
            bool hasTarget = !string.IsNullOrEmpty(action);

            float d = HudSkin.S(hasTarget ? 6f : 4f);
            HudSkin.Rect(new Rect(cx - d * 0.5f - 1, cy - d * 0.5f - 1, d + 2, d + 2), new Color(0f, 0f, 0f, 0.5f));
            HudSkin.Rect(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), hasTarget ? HudSkin.Accent : new Color(1f, 1f, 1f, 0.7f));

            if (hasTarget)
            {
                var style = HudSkin.Label(18, HudSkin.Text);
                var content = new GUIContent(action);
                float textW = style.CalcSize(content).x;
                float key = HudSkin.S(28), spacing = HudSkin.S(10);
                float total = key + spacing + textW;
                float x = cx - total * 0.5f, y = cy + HudSkin.S(36);
                var badge = new Rect(x, y, key, key);
                HudSkin.Rect(badge, HudSkin.PanelLight);
                HudSkin.Border(badge, HudSkin.S(1.5f), HudSkin.Accent);
                GUI.Label(badge, "E", HudSkin.Label(15, HudSkin.Accent, TextAnchor.MiddleCenter, bold: true));
                HudSkin.Shadowed(new Rect(x + key + spacing, y, textW + 4, key), action, new GUIStyle(style) { alignment = TextAnchor.MiddleLeft });
            }

            if (!string.IsNullOrEmpty(rejection) && Time.unscaledTime < rejectionUntil)
            {
                float a = Mathf.Clamp01((rejectionUntil - Time.unscaledTime) / 0.4f);
                var c = HudSkin.Danger;
                c.a = a;
                HudSkin.Shadowed(new Rect(0, cy + HudSkin.S(74), Screen.width, HudSkin.S(26)), rejection, HudSkin.Label(17, c, TextAnchor.MiddleCenter));
            }
        }

        private void DrawDebug(PlayerMotor motor)
        {
            string text = $"Modo: {motor.Mode}\nVelocidad: {motor.HorizontalSpeed:0.0} m/s\nResistencia: {motor.Stamina01 * 100f:0}%{(motor.IsExhausted ? " (agotado)" : "")}";
            var r = new Rect(HudSkin.S(20), HudSkin.S(52), HudSkin.S(260), HudSkin.S(80));
            HudSkin.Rect(r, HudSkin.Panel);
            GUI.Label(new Rect(r.x + HudSkin.S(10), r.y + HudSkin.S(8), r.width, r.height), text, HudSkin.Label(14, HudSkin.Text));
        }

        private void DrawPause()
        {
            HudSkin.Rect(new Rect(0, 0, Screen.width, Screen.height), HudSkin.Overlay);
            float w = HudSkin.S(400), h = HudSkin.S(490);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f - HudSkin.S(40), w, h);
            HudSkin.Rect(panel, HudSkin.Panel);
            HudSkin.Rect(new Rect(panel.x, panel.y, panel.width, HudSkin.S(3)), HudSkin.Accent);

            float pad = HudSkin.S(28);
            GUILayout.BeginArea(new Rect(panel.x + pad, panel.y + pad, panel.width - pad * 2, panel.height - pad * 2));
            GUILayout.Label("Pausa", HudSkin.Label(26, HudSkin.Text, TextAnchor.MiddleCenter, bold: true));
            GUILayout.Label("La partida sigue en marcha", HudSkin.Label(13, HudSkin.TextDim, TextAnchor.MiddleCenter));
            GUILayout.Space(HudSkin.S(16));
            GUILayout.Label("WASD  mover\nShift  correr\nC  agacharse\nE  usar / recoger\nF  linterna\nR  cambiar batería\nClic  usar objeto elegido\n1-4 · rueda  elegir hueco\nG  soltar\nF1  depuración · F2  estímulos (host)", HudSkin.Label(15, HudSkin.TextDim));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Reanudar  (Esc)", HudSkin.Button)) PlayerCameraRig.SetCursorLocked(true);
            GUILayout.Space(HudSkin.S(8));
            if (GUILayout.Button(session.Network.IsHost ? "Cerrar partida" : "Salir de la partida", HudSkin.Button)) session.Leave();
            GUILayout.EndArea();
        }
    }
}
