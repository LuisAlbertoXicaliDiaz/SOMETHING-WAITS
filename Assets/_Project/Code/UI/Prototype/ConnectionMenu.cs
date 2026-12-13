using System.Collections;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Menú de inicio, pausa y HUD PROVISIONALES del prototipo (IMGUI). Se sustituirán por la UI definitiva.
    /// Esc: pausa (libera el cursor). F1: datos de depuración.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private SessionService session;

        private string address = "127.0.0.1";
        private string port = SessionService.DefaultPort.ToString();
        private string status;
        private static string carriedStatus; // sobrevive a la recarga de la escena
        private bool played;
        private float stageChangedAt = float.NegativeInfinity;
        private string rejection;
        private float rejectionUntil;
        private bool showDebug;
        private bool pauseForControllerDisconnect;
        private float staminaAlpha;
        private int sourceMenuFocus;

        private void OnEnable()
        {
            InputSystem.onDeviceChange += OnInputDeviceChange;
            InputSystem.actions?.FindActionMap("UI")?.Enable();
            if (session != null) session.SessionEnded += OnSessionEnded;
            NetworkInteractable.LocalInteractionRejected += OnRejected;
            PlayerFeedback.LocalMessage += ShowMessage;
            LabMission.StageChanged += OnStageChanged;
            status = carriedStatus;
            carriedStatus = null;
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnInputDeviceChange;
            if (session != null) session.SessionEnded -= OnSessionEnded;
            NetworkInteractable.LocalInteractionRejected -= OnRejected;
            PlayerFeedback.LocalMessage -= ShowMessage;
            LabMission.StageChanged -= OnStageChanged;
            ControlInput.SetGameplayMenuOpen(false);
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
            if (played && isActiveAndEnabled) StartCoroutine(ResetScene());
        }

        /// <summary>
        /// Tras una partida se recarga la escena: objetos recogidos, puertas y generador vuelven a su estado inicial
        /// y se puede crear o unirse a otra partida sin cerrar el juego.
        /// </summary>
        private IEnumerator ResetScene()
        {
            played = false;
            carriedStatus = status;
            while (session.Network.ShutdownInProgress) yield return null;
            yield return null;
            string scene = SceneManager.GetActiveScene().path;
            Destroy(gameObject); // NetworkManager persiste entre escenas: sin esto habría dos
            SceneManager.LoadScene(scene);
        }

        private void OnStageChanged(MissionStage stage)
        {
            stageChangedAt = Time.unscaledTime;
            if (MissionModel.IsOver(stage))
            {
                HudSkin.ResetFocus();
                ControlInput.SetGameplayMenuOpen(true);
                PlayerCameraRig.SetCursorLocked(false);
            }
        }

        private static bool MissionOver => LabMission.Instance != null && MissionModel.IsOver(LabMission.Instance.Stage);

        private void Update()
        {
            ControlInput.Observe();
            ControlInput.SetGameplayMenuOpen(IsConnected && (!IsPlaying || MissionOver));
            var body = IsConnected ? session.Network.LocalClient?.PlayerObject : null;
            if (body != null && !played)
            {
                played = true;
                GraphicsPreferences.ApplyTo(body.GetComponent<PlayerCameraRig>().PlayerCamera);
            }
            if (ControlInput.CancelPressed && !IsPlaying && !MissionOver)
            {
                ControlInput.BlockGameplayThisFrame();
                if (pauseOptions) { pauseOptions = false; HudSkin.ResetFocus(1); } // vuelve a la pausa, no al juego
                else if (page != Page.Main) Go(Page.Main);
                else if (IsConnected) { pauseForControllerDisconnect = false; PlayerCameraRig.SetCursorLocked(true); ControlInput.SetGameplayMenuOpen(false); }
                return;
            }
            if (!IsConnected) return;
            if (!IsPlaying || MissionOver) ControlInput.BlockGameplayThisFrame();
            if (ControlInput.Pressed("Pause") && !MissionOver)
            {
                ControlInput.BlockGameplayThisFrame();
                PlayerCameraRig.SetCursorLocked(!IsPlaying);
                ControlInput.SetGameplayMenuOpen(!IsPlaying);
                pauseForControllerDisconnect = pauseOptions = false;
                if (!IsPlaying) HudSkin.ResetFocus();
            }
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) showDebug = !showDebug;
        }

        private void OnInputDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad && (change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed) && ControlInput.IsGamepad && ControlInput.IsLastUsedDevice(device) && IsConnected && IsPlaying)
            {
                pauseForControllerDisconnect = true;
                pauseOptions = false;
                PlayerCameraRig.SetCursorLocked(false);
                ControlInput.BlockGameplayThisFrame();
            }
        }

        private bool IsConnected => session != null && session.Network != null && session.Network.IsListening;
        private static bool IsPlaying => Cursor.lockState == CursorLockMode.Locked;

        private void OnGUI()
        {
            if (session == null) return;
            if (!IsConnected) DrawMenu();
            else DrawHud();
            DrawFps();
        }

        // ---------------- Menú principal ----------------

        private enum Page { Main, Host, Join, Options }

        private Page page;

        /// <summary>Solo para las capturas automáticas: abre una página sin ratón.</summary>
        public void ShowForCapture(string name)
        {
            if (System.Enum.TryParse(name, out Page p)) page = p;
            else pauseOptions = true;
        }

        private void Go(Page next)
        {
            if (page == Page.Main && next != Page.Main) sourceMenuFocus = next == Page.Host ? 0 : next == Page.Join ? 1 : 2;
            page = page == next ? Page.Main : next;
            if (page == Page.Options) OptionsPanel.ResetFocus(); // como desde la pausa: primera pestaña y primera fila
            status = null;
            HudSkin.ResetFocus(page == Page.Host || page == Page.Join ? 4 : page == Page.Main ? sourceMenuFocus : 0);
            GUI.FocusControl(null);
        }

        private void DrawMenu()
        {
            HudSkin.BeginMenu(page == Page.Options ? 0 : page == Page.Host || page == Page.Join ? 5 : 4);
            float w = Screen.width, h = Screen.height;
            HudSkin.Rect(new Rect(0, 0, w, h), new Color(0.004f, 0.006f, 0.008f, 0.22f));
            HudSkin.FadeRect(new Rect(0, 0, w * 0.72f, h), new Color(0.004f, 0.006f, 0.008f, 0.94f));

            float x = HudSkin.S(96), column = HudSkin.S(430), y = h * 0.17f;
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(76)), "SOMETHING", HudSkin.Label(62, HudSkin.Text, TextAnchor.MiddleLeft, bold: true));
            HudSkin.Shadowed(new Rect(x, y + HudSkin.S(62), w, HudSkin.S(76)), "WAITS", HudSkin.Label(62, HudSkin.Text, TextAnchor.MiddleLeft, bold: true));
            HudSkin.Rect(new Rect(x + HudSkin.S(2), y + HudSkin.S(146), HudSkin.S(64), HudSkin.S(3)), HudSkin.Accent);
            HudSkin.Shadowed(new Rect(x, y + HudSkin.S(158), w, HudSkin.S(28)), "Algo te espera", HudSkin.Label(19, HudSkin.TextDim, TextAnchor.MiddleLeft));

            y = h * 0.47f;
            float item = HudSkin.S(52), gap = HudSkin.S(4), left = x - HudSkin.S(18);
            Rect Next()
            {
                var r = new Rect(left, y, column, item);
                y += item + gap;
                return r;
            }
            if (HudSkin.MenuItem(Next(), "Crear partida", page == Page.Host)) Go(Page.Host);
            if (HudSkin.MenuItem(Next(), "Unirse a una partida", page == Page.Join)) Go(Page.Join);
            if (HudSkin.MenuItem(Next(), "Opciones", page == Page.Options)) Go(Page.Options);
            if (HudSkin.MenuItem(Next(), "Salir del juego")) Quit();

            if (!string.IsNullOrEmpty(status))
                HudSkin.Shadowed(new Rect(x, y + HudSkin.S(14), w * 0.4f, HudSkin.S(26)), status, HudSkin.Label(16, HudSkin.Accent, TextAnchor.MiddleLeft));
            HudSkin.Shadowed(new Rect(x, h - HudSkin.S(58), w, HudSkin.S(22)), "Prototipo · Fase 2 · de 1 a 6 jugadores", HudSkin.Label(13, HudSkin.TextDim, TextAnchor.MiddleLeft));
            HudSkin.Shadowed(new Rect(x, h - HudSkin.S(34), w, HudSkin.S(20)), ControlInput.IsGamepad ? $"{ControlInput.Button("Interact")} aceptar · {ControlInput.Button("Crouch")} volver" : "Enter aceptar · Esc volver", HudSkin.Label(12, HudSkin.TextDim, TextAnchor.MiddleLeft));

            float px = left + column + HudSkin.S(56), pw = Mathf.Min(HudSkin.S(720), w - px - HudSkin.S(48));
            if (page == Page.Options)
            {
                float ph = Mathf.Min(HudSkin.S(700), h - HudSkin.S(120));
                OptionsPanel.Draw(new Rect(px, (h - ph) * 0.5f, pw, ph));
            }
            else if (page != Page.Main) DrawConnect(new Rect(px, h * 0.47f, Mathf.Min(pw, HudSkin.S(520)), HudSkin.S(page == Page.Host ? 250 : 330)));
        }

        private void DrawConnect(Rect area)
        {
            bool host = page == Page.Host;
            HudSkin.Rect(area, new Color(0.03f, 0.037f, 0.042f, 0.90f));
            HudSkin.Rect(new Rect(area.x, area.y, HudSkin.S(2), area.height), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.55f));
            float pad = HudSkin.S(30);
            GUILayout.BeginArea(new Rect(area.x + pad, area.y + HudSkin.S(24), area.width - pad * 2f, area.height - HudSkin.S(40)));
            GUILayout.Label(host ? "Los demás se unen con tu dirección IP y este puerto." : "Pide a quien crea la partida su dirección y su puerto.", HudSkin.Label(14, HudSkin.TextDim));
            if (ControlInput.IsGamepad) GUILayout.Label("Para escribir la dirección IP o el puerto, conecta un teclado físico.", HudSkin.Label(13, HudSkin.Accent));
            GUILayout.Space(HudSkin.S(16));
            if (!host)
            {
                GUILayout.Label("Dirección", HudSkin.Label(14, HudSkin.Text));
                address = GUILayout.TextField(address, HudSkin.Field);
                GUILayout.Space(HudSkin.S(10));
            }
            GUILayout.Label("Puerto", HudSkin.Label(14, HudSkin.Text));
            port = GUILayout.TextField(port, HudSkin.Field);
            GUILayout.Space(HudSkin.S(20));
            GUILayout.EndArea();
            float bw = area.width - pad * 2f;
            var connect = new Rect(area.x + pad, area.y + area.height - HudSkin.S(58), bw, HudSkin.S(40));
            if (HudSkin.MenuItem(connect, host ? "Entrar al laboratorio" : "Unirse"))
            {
                bool ok = ushort.TryParse(port, out ushort p) && p > 0;
                if (!ok) status = "El puerto debe ser un número entre 1 y 65535.";
                else if (host) status = session.StartHost(p) ? null : "No se pudo crear la partida: ¿el puerto está en uso?";
                else status = session.StartClient(address.Trim(), p) ? "Conectando..." : "No se pudo conectar.";
            }
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private float fps;

        private void DrawFps()
        {
            if (!GraphicsPreferences.ShowFps) return;
            if (Event.current.type == EventType.Repaint) fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.06f);
            HudSkin.Shadowed(new Rect(0, HudSkin.S(14), Screen.width - HudSkin.S(20), HudSkin.S(22)), $"{fps:0} fps", HudSkin.Label(14, HudSkin.TextDim, TextAnchor.MiddleRight));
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

            if (MissionOver)
            {
                DrawEnding(LabMission.Instance);
                return;
            }
            if (ThreatSense.Blackout > 0f) HudSkin.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, ThreatSense.Blackout));
            if (ThreatSense.IsScaring) return;
            if (local != null && local.TryGetComponent(out PlayerVitals vitals) && vitals.IsDead)
            {
                // Muerto: solo mira. Ni inventario, ni linterna, ni punto de mira.
                VitalsHud.Draw(local);
                if (LabMission.Instance != null) DrawObjective(LabMission.Instance, true);
                if (!IsPlaying) DrawPause();
                return;
            }
            bool hidden = local != null && HidingSpot.Of(local.OwnerClientId) != null;
            if (local != null && local.TryGetComponent(out PlayerHiding hiding)) HidingHud.Draw(hiding.Spot != null ? hiding.Spot : hiding.Moving, hiding.Depth);
            VitalsHud.Draw(local);
            DrawSessionInfo(nm, identity);
            if (LabMission.Instance != null) DrawObjective(LabMission.Instance, local != null && local.GetComponent<PlayerVitals>().IsDowned);
            if (motor != null) DrawStamina(motor);
            if (inventory != null && !hidden) DrawInventory(inventory);
            if (flashlight != null && flashlight.IsEquipped && !hidden) DrawFlashlight(flashlight, inventory);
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

        private void DrawObjective(LabMission mission, bool downed)
        {
            float m = HudSkin.S(20), y = HudSkin.S(52);
            float age = Time.unscaledTime - stageChangedAt;
            float pulse = Mathf.Clamp01(1f - age / 4f); // resalta al cambiar
            HudSkin.Rect(new Rect(m, y, HudSkin.S(3), HudSkin.S(44)), Color.Lerp(HudSkin.TextDim, HudSkin.Accent, 0.4f + pulse));
            HudSkin.Shadowed(new Rect(m + HudSkin.S(14), y, HudSkin.S(700), HudSkin.S(20)), "OBJETIVO", HudSkin.Label(12, HudSkin.TextDim, bold: true));
            HudSkin.Shadowed(new Rect(m + HudSkin.S(14), y + HudSkin.S(18), HudSkin.S(900), HudSkin.S(28)), mission.Objective,
                HudSkin.Label(18, Color.Lerp(HudSkin.Text, HudSkin.Accent, pulse)));
            if (age > 4f || downed) return; // derribado, el centro es para su propio aviso

            float a = Mathf.Clamp01(age * 3f) * Mathf.Clamp01((4f - age) / 0.8f);
            var c = HudSkin.Text;
            c.a = a;
            HudSkin.Shadowed(new Rect(0, Screen.height * 0.24f, Screen.width, HudSkin.S(40)), mission.Objective, HudSkin.Label(26, c, TextAnchor.MiddleCenter, bold: true));
        }

        private void DrawEnding(LabMission mission)
        {
            HudSkin.BeginMenu(1);
            bool won = mission.Stage == MissionStage.Completed;
            float k = Mathf.Clamp01((Time.unscaledTime - stageChangedAt) / 2.5f);
            HudSkin.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.92f * k));
            if (k < 0.6f) return;
            float cy = Screen.height * 0.36f;
            HudSkin.Shadowed(new Rect(0, cy, Screen.width, HudSkin.S(60)), won ? "EXTRACCIÓN COMPLETADA" : "NADIE HA SALIDO", HudSkin.Label(42, won ? HudSkin.Accent : HudSkin.Danger, TextAnchor.MiddleCenter, bold: true));
            int seconds = Mathf.RoundToInt(mission.ElapsedSeconds), n = mission.PlayersTotal;
            HudSkin.Shadowed(new Rect(0, cy + HudSkin.S(70), Screen.width, HudSkin.S(30)),
                $"Tiempo {seconds / 60}:{seconds % 60:00}   ·   " + (won ? $"{n} superviviente{(n == 1 ? "" : "s")}" : "nadie quedó en pie"), HudSkin.Label(20, HudSkin.Text, TextAnchor.MiddleCenter));
            float w = HudSkin.S(320);
            if (HudSkin.MenuItem(new Rect((Screen.width - w) * 0.5f, cy + HudSkin.S(140), w, HudSkin.S(44)), "Volver al menú")) session.Leave();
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
                if (item.Icon != null)
                {
                    float pad = HudSkin.S(9);
                    var old = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(new Rect(r.x + pad, r.y + pad, size - pad * 2, size - pad * 2), item.Icon, ScaleMode.ScaleToFit);
                    GUI.color = old;
                    continue;
                }
                float sw = HudSkin.S(26);
                var swatch = new Rect(r.center.x - sw * 0.5f, r.center.y - sw * 0.5f + HudSkin.S(3), sw, sw);
                HudSkin.Rect(swatch, item.Color);
                HudSkin.Border(swatch, HudSkin.S(1), new Color(0f, 0f, 0f, 0.6f));
            }

            var selectedItem = catalog != null ? catalog.Get(inventory.GetItem(inventory.SelectedSlot)) : null;
            string slots = ControlInput.IsGamepad ? $"{ControlInput.Button("Previous")} / {ControlInput.Button("Next")} hueco" : "1-4 / rueda: hueco";
            string caption = selectedItem != null ? $"{selectedItem.DisplayName}    {ControlInput.Prompt("UseSelected")} usar · {ControlInput.Prompt("Drop")} soltar · {slots}" : $"{slots} elegir";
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
            string hint = batteries > 0 ? $"{ControlInput.Prompt("Flashlight")} encender · {ControlInput.Prompt("Battery")} cambiar batería ({batteries})" : $"{ControlInput.Prompt("Flashlight")} encender · sin baterías de repuesto";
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
                GUI.Label(badge, ControlInput.Prompt("Interact"), HudSkin.Label(15, HudSkin.Accent, TextAnchor.MiddleCenter, bold: true));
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
            var r = new Rect(HudSkin.S(20), HudSkin.S(110), HudSkin.S(260), HudSkin.S(80));
            HudSkin.Rect(r, HudSkin.Panel);
            GUI.Label(new Rect(r.x + HudSkin.S(10), r.y + HudSkin.S(8), r.width, r.height), text, HudSkin.Label(14, HudSkin.Text));
        }

        private bool pauseOptions;

        private void DrawPause()
        {
            HudSkin.BeginMenu(pauseOptions ? 0 : 3);
            float w = Screen.width, h = Screen.height;
            HudSkin.Rect(new Rect(0, 0, w, h), HudSkin.Overlay);
            HudSkin.FadeRect(new Rect(0, 0, w * 0.7f, h), new Color(0.004f, 0.006f, 0.008f, 0.92f));
            float x = HudSkin.S(96), column = HudSkin.S(430), y = h * 0.30f, item = HudSkin.S(52);
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(56)), "PAUSA", HudSkin.Label(44, HudSkin.Text, TextAnchor.MiddleLeft, bold: true));
            string pauseHint = ControlInput.IsGamepad
                ? $"{ControlInput.Button("Interact")} aceptar · {ControlInput.Button("Crouch")} volver"
                : "Enter aceptar · Esc volver";
            HudSkin.Shadowed(new Rect(x, y + HudSkin.S(56), w, HudSkin.S(24)), $"La partida sigue en marcha · {pauseHint}", HudSkin.Label(15, HudSkin.TextDim, TextAnchor.MiddleLeft));
            if (pauseForControllerDisconnect) HudSkin.Shadowed(new Rect(x, y + HudSkin.S(82), w, HudSkin.S(24)), "Mando desconectado. Reconéctalo o usa teclado y ratón.", HudSkin.Label(14, HudSkin.Accent, TextAnchor.MiddleLeft));
            y += HudSkin.S(112);
            float left = x - HudSkin.S(18);
            if (HudSkin.MenuItem(new Rect(left, y, column, item), "Reanudar"))
            {
                pauseForControllerDisconnect = false;
                PlayerCameraRig.SetCursorLocked(true);
                ControlInput.SetGameplayMenuOpen(false);
            }
            if (HudSkin.MenuItem(new Rect(left, y + item * 1.08f, column, item), "Opciones", pauseOptions))
            {
                pauseOptions = !pauseOptions;
                if (pauseOptions) OptionsPanel.ResetFocus();
                else HudSkin.ResetFocus();
            }
            if (HudSkin.MenuItem(new Rect(left, y + item * 2.16f, column, item), session.Network.IsHost ? "Cerrar la partida" : "Salir de la partida")) session.Leave();
            if (session.Network.IsHost && session.Network.ConnectedClientsIds.Count > 1)
                HudSkin.Shadowed(new Rect(x, y + item * 3.2f, w, HudSkin.S(24)), "Eres el host: si la cierras, termina para todos", HudSkin.Label(14, HudSkin.TextDim, TextAnchor.MiddleLeft));
            if (!pauseOptions) return;
            float px = left + column + HudSkin.S(56), pw = Mathf.Min(HudSkin.S(720), w - px - HudSkin.S(48)), ph = Mathf.Min(HudSkin.S(700), h - HudSkin.S(120));
            OptionsPanel.Draw(new Rect(px, (h - ph) * 0.5f, pw, ph));
        }
    }
}
