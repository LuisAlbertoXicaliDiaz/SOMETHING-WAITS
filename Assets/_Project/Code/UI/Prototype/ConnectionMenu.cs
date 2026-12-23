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
    /// Menú principal, pausa y HUD del prototipo (IMGUI).
    /// Menú principal: fondo tétrico con niebla y polvo animados, tipografía Special Elite sin cajas.
    /// HUD: estilo limpio y atmosférico en IBM Plex Mono, con atenuación automática en calma;
    /// los avisos de peligro nunca se ocultan. Esc: pausa. F1: datos de depuración.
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
        private int sourceMenuFocus;
        private float connectBlend, pauseBlend;

        // Atenuación automática del HUD (Alien: Isolation / GTFO).
        private HudAutoFade staminaFade;
        private HudAutoFade inventoryFade;
        private HudAutoFade flashlightFade;
        private int lastSelectedSlot = -1;
        private int lastInventoryHash = int.MinValue;
        private bool lastFlashlightOn;
        private int lastBatteryCount = -1;
        private float lastFlashlightCharge = -1f;
        private float lastStamina = 1f;

        // Caché simple para no regenerar textos ni buscar componentes en cada fotograma.
        private MissionStage cachedObjectiveStage = (MissionStage)255;
        private int cachedObjectiveInside = -1, cachedObjectiveTotal = -1, cachedSystemsMask = -1;
        private int cachedGeneratorsRunning = -1, cachedGeneratorsRequired = -1, cachedCredentialsMask = -1;
        private string cachedObjectiveText = string.Empty;

        private NetworkObject cachedLocal;
        private PlayerMotor cachedMotor;
        private PlayerIdentity cachedIdentity;
        private PlayerInventory cachedInventory;
        private PlayerInteractor cachedInteractor;
        private PlayerFlashlight cachedFlashlight;
        private PlayerVitals cachedVitals;
        private PlayerHiding cachedHiding;
        private PlayerCameraRig cachedCameraRig;

        private bool cachedSessionIsHost, cachedSessionIsServer;
        private string cachedSessionName;
        private int cachedSessionCount = -1;
        private string cachedSessionText = string.Empty;
        private int cachedRechargeTenths = -1;
        private string cachedRechargeText = string.Empty;
        private int cachedFpsValue = -1;
        private string cachedFpsText = "0 FPS";

        private static readonly string[] SlotNumbers = { "1", "2", "3", "4", "5", "6", "7", "8" };
        private static readonly string[] PercentStrings = BuildPercentStrings();
        private static readonly string[] BatteryCountStrings = BuildCountStrings(16);

        private static string[] BuildPercentStrings()
        {
            var arr = new string[101];
            for (int i = 0; i <= 100; i++) arr[i] = $"{i} %";
            return arr;
        }

        private static string[] BuildCountStrings(int max)
        {
            var arr = new string[max + 1];
            for (int i = 0; i <= max; i++) arr[i] = $"×{i}";
            return arr;
        }

        // Motas de polvo deterministas para la atmósfera del menú principal (0 asignaciones).
        private readonly struct DustMote
        {
            public readonly float X, Y, SpeedY, Drift, Size, Phase, Alpha;
            public DustMote(float x, float y, float sy, float drift, float size, float phase, float alpha)
            {
                X = x; Y = y; SpeedY = sy; Drift = drift; Size = size; Phase = phase; Alpha = alpha;
            }
        }

        private static readonly DustMote[] MenuDust = BuildMenuDust();

        private static DustMote[] BuildMenuDust()
        {
            var list = new DustMote[30];
            uint s = 2463534242u;
            float Next()
            {
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                return (s & 0xFFFFu) / 65535f;
            }
            for (int i = 0; i < list.Length; i++)
            {
                list[i] = new DustMote(
                    x: 0.10f + Next() * 0.86f,
                    y: Next(),
                    sy: 0.008f + Next() * 0.016f,
                    drift: 0.006f + Next() * 0.014f,
                    size: 4f + Next() * 9f,
                    phase: Next() * Mathf.PI * 2f,
                    alpha: 0.18f + Next() * 0.42f);
            }
            return list;
        }

        private void Awake()
        {
            // Todo el menú y el HUD usan coordenadas explícitas (GUI.*), nunca GUILayout:
            // desactivar useGUILayout evita el pase EventType.Layout y sus asignaciones GC cada fotograma.
            useGUILayout = false;
        }

        private void OnEnable()
        {
            InputSystem.onDeviceChange += OnInputDeviceChange;
            InputSystem.actions?.FindActionMap("UI")?.Enable();
            if (session != null) session.SessionEnded += OnSessionEnded;
            NetworkInteractable.LocalInteractionRejectedWithMessage += OnRejected;
            PlayerFeedback.LocalMessage += ShowMessage;
            LabMission.StageChanged += OnStageChanged;
            status = carriedStatus;
            carriedStatus = null;

            staminaFade.Reset(0f);
            inventoryFade.Reset(1f);
            flashlightFade.Reset(1f);
            inventoryFade.Wake(Time.unscaledTime, 4.5f);
            flashlightFade.Wake(Time.unscaledTime, 4.5f);
            lastSelectedSlot = -1;
            lastInventoryHash = int.MinValue;
            lastBatteryCount = -1;
            lastFlashlightCharge = -1f;
            lastStamina = 1f;
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnInputDeviceChange;
            if (session != null) session.SessionEnded -= OnSessionEnded;
            NetworkInteractable.LocalInteractionRejectedWithMessage -= OnRejected;
            PlayerFeedback.LocalMessage -= ShowMessage;
            LabMission.StageChanged -= OnStageChanged;
            ControlInput.SetGameplayMenuOpen(false);
        }

        private void OnRejected(InteractionResult result, string message) => ShowMessage(string.IsNullOrEmpty(message) ? InteractionText.Describe(result) : message);

        private void ShowMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            rejection = message;
            rejectionUntil = Time.unscaledTime + 2.4f;
        }

        private void OnSessionEnded(string reason)
        {
            status = string.IsNullOrEmpty(reason) ? "Sesión cerrada." : reason;
            PlayerCameraRig.SetCursorLocked(false);
            if (played && isActiveAndEnabled) StartCoroutine(ResetScene());
        }

        private IEnumerator ResetScene()
        {
            played = false;
            carriedStatus = status;
            while (session.Network.ShutdownInProgress) yield return null;
            yield return null;
            string scene = SceneManager.GetActiveScene().path;
            Destroy(gameObject);
            SceneManager.LoadScene(scene);
        }

        private int reachedStages; // etapas ya vistas en esta partida: volver atrás (soltar el fusible) no es completar un paso
        private AudioSource uiChimeSource;
        private bool stepCompletedNotice;

        private void OnStageChanged(MissionStage stage)
        {
            stageChangedAt = Time.unscaledTime;
            cachedObjectiveStage = (MissionStage)255;
            bool advanced = stage != MissionStage.Briefing
                && stage != MissionStage.LayoutError
                && stage != MissionStage.Failed
                && reachedStages != 0
                && (reachedStages & (1 << (int)stage)) == 0;
            if (stage == MissionStage.Briefing || MissionModel.IsOver(stage)) reachedStages = 0;
            else reachedStages |= 1 << (int)stage;
            stepCompletedNotice = advanced && !MissionModel.IsOver(stage);
            if (advanced && !MissionModel.IsOver(stage)) PlayStepCompleteChime();

            if (MissionModel.IsOver(stage))
            {
                HudSkin.ResetFocus();
                ControlInput.SetGameplayMenuOpen(true);
                PlayerCameraRig.SetCursorLocked(false);
            }
        }

        private void PlayStepCompleteChime()
        {
            if (uiChimeSource == null)
            {
                uiChimeSource = gameObject.AddComponent<AudioSource>();
                uiChimeSource.playOnAwake = false;
                uiChimeSource.spatialBlend = 0f;
            }
            uiChimeSource.PlayOneShot(ProceduralSounds.ConsoleBeep, 0.24f);
        }

        private static bool MissionOver => LabMission.Instance != null && MissionModel.IsOver(LabMission.Instance.Stage);

        private void Update()
        {
            ControlInput.Observe();
            bool intro = IsConnected && IntroSequence.IsPlaying;
            ControlInput.SetGameplayMenuOpen(IsConnected && (!IsPlaying || MissionOver || intro));
            var body = IsConnected ? session.Network.LocalClient?.PlayerObject : null;
            if (body != null && !played)
            {
                played = true;
                if (body.TryGetComponent(out PlayerCameraRig rig) && rig.PlayerCamera != null)
                    GraphicsPreferences.ApplyTo(rig.PlayerCamera);
            }
            if (ControlInput.CancelPressed && !IsPlaying && !MissionOver)
            {
                ControlInput.BlockGameplayThisFrame();
                if (OptionsPanel.TryCancelDisplayConfirm()) return;
                if (pauseOptions) { pauseOptions = false; HudSkin.ResetFocus(1); }
                else if (page != Page.Main) Go(Page.Main);
                else if (IsConnected) { pauseForControllerDisconnect = false; PlayerCameraRig.SetCursorLocked(true); ControlInput.SetGameplayMenuOpen(false); }
                return;
            }
            if (!IsConnected) return;
            if (!IsPlaying || MissionOver || intro) ControlInput.BlockGameplayThisFrame();
            if (intro && IsPlaying && ControlInput.SkipVotePressed) IntroSequence.Instance.RequestToggleVote();
            if (MissionOver && EscapeSequence.IsPlaying && ControlInput.SkipVotePressed) EscapeSequence.Instance.RequestToggleVote();
            if (ControlInput.Pressed("Pause") && !MissionOver)
            {
                ControlInput.BlockGameplayThisFrame();
                bool opening = IsPlaying;
                PlayerCameraRig.SetCursorLocked(!IsPlaying);
                ControlInput.SetGameplayMenuOpen(!IsPlaying);
                pauseForControllerDisconnect = pauseOptions = false;
                if (opening) { pauseBlend = 0f; HudSkin.ResetFocus(); }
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
            if (!IsConnected)
            {
                DrawMenu();
            }
            else
            {
                if (Event.current.type == EventType.Repaint) NetworkSteamValve.DrawSteamVeil();
                DrawHud();
            }
            DrawFps();
        }

        // ---------------- Menú principal tétrico (sin cajas rígidas) ----------------

        private enum Page { Main, Host, Join, Options }

        private Page page;

        /// <summary>Solo para las capturas automáticas: abre una página o pestaña concreta sin ratón.</summary>
        public void ShowForCapture(string name)
        {
            connectBlend = pauseBlend = 1f;
            switch (name)
            {
                case "Pause": pauseOptions = false; return;
                case "OptionsGraphics": page = Page.Options; OptionsPanel.ShowTabForCapture(0); return;
                case "OptionsSound": page = Page.Options; OptionsPanel.ShowTabForCapture(1); return;
                case "OptionsControls": page = Page.Options; OptionsPanel.ShowTabForCapture(2); return;
                case "OptionsConfirm": page = Page.Options; OptionsPanel.ShowDisplayConfirmForCapture(); return;
                case "pauseOptions": pauseOptions = true; OptionsPanel.ShowTabForCapture(0); return;
            }
            if (System.Enum.TryParse(name, out Page p))
            {
                page = p;
                if (p == Page.Options) OptionsPanel.ShowTabForCapture(0);
                else if (p == Page.Host || p == Page.Join) HudSkin.ResetFocus(4);
                else if (p == Page.Main) HudSkin.ResetFocus(0);
            }
            else
            {
                pauseOptions = true;
            }
        }

        /// <summary>Solo para las capturas automáticas: despierta los bloques del HUD para verlos nítidos.</summary>
        public void WakeHudForCapture()
        {
            float now = Time.unscaledTime;
            inventoryFade.Wake(now, 8f);
            flashlightFade.Wake(now, 8f);
        }

        /// <summary>Solo para las capturas automáticas: fuerza iconos de Teclado, Xbox o PlayStation (null = automático).</summary>
        public static void SetPreviewDeviceForCapture(ControlInput.DeviceKind? device) => InputPromptIcons.PreviewDevice = device;

        private void Go(Page next)
        {
            if (page == Page.Main && next != Page.Main) sourceMenuFocus = next == Page.Host ? 0 : next == Page.Join ? 1 : 2;
            page = page == next ? Page.Main : next;
            if (page == Page.Options) OptionsPanel.ResetFocus();
            else if (page is Page.Host or Page.Join) connectBlend = 0f;
            status = null;
            HudSkin.ResetFocus(page == Page.Host || page == Page.Join ? 4 : page == Page.Main ? sourceMenuFocus : 0);
            GUI.FocusControl(null);
        }

        private void DrawMenuBackdrop(float w, float h, out float lightPower, out float glitch)
        {
            float t = Time.unscaledTime;
            if (AccessibilityPreferences.ReduceFlicker)
            {
                lightPower = 0.88f + 0.08f * Mathf.Sin(t * 0.9f);
                glitch = 0f;
            }
            else
            {
                // Ciclo irregular de parpadeo eléctrico y apagones breves (cada ~6,5 s un corte nervioso, más micro-parpadeos).
                float cycle = t % 6.8f;
                float dip = (cycle > 5.75f && cycle < 5.90f) || (cycle > 6.02f && cycle < 6.10f) || (cycle > 6.22f && cycle < 6.27f)
                    ? 0.22f
                    : (cycle > 2.30f && cycle < 2.38f ? 0.55f : 1f);
                float buzz = 0.88f + 0.12f * Mathf.PerlinNoise(t * 9.5f, 1.3f);
                lightPower = Mathf.Clamp01(dip * buzz);
                glitch = dip < 0.6f ? 1f - dip : 0f;
            }

            var bg = HudSkin.MenuBackdrop;
            if (bg != null)
            {
                // Respiración tensa y ligero balanceo de cámara de mano en el pasillo subterráneo (respeta Reducir movimiento).
                float motion = AccessibilityPreferences.MotionScale;
                float scale = 1.045f + (Mathf.Sin(t * 0.28f) * 0.016f + glitch * 0.008f) * motion;
                float aspect = bg.width / (float)Mathf.Max(1, bg.height);
                float drawW = w * scale, drawH = drawW / aspect;
                if (drawH < h * scale) { drawH = h * scale; drawW = drawH * aspect; }
                float panX = (Mathf.Sin(t * 0.19f) * HudSkin.S(14f) + (glitch > 0f ? Mathf.Sin(t * 73f) * HudSkin.S(3f) : 0f)) * motion;
                float panY = Mathf.Cos(t * 0.15f) * HudSkin.S(8f) * motion;
                var rect = new Rect((w - drawW) * 0.5f + panX, (h - drawH) * 0.5f + panY, drawW, drawH);

                var old = GUI.color;
                GUI.color = new Color(lightPower, lightPower * 0.96f, lightPower * 0.91f, 1f);
                GUI.DrawTexture(rect, bg, ScaleMode.StretchToFill);

                // Halo cálido ámbar alrededor de la bombilla colgante: se apaga y chisporrotea con la tensión.
                float bulbX = rect.x + rect.width * 0.724f;
                float bulbY = rect.y + rect.height * 0.258f;
                float bulbR = HudSkin.S((240f + 36f * Mathf.Sin(t * 2.4f)) * (0.55f + 0.45f * lightPower));
                HudSkin.GlowRect(new Rect(bulbX - bulbR, bulbY - bulbR, bulbR * 2f, bulbR * 2f),
                    new Color(1f, 0.64f, 0.24f, (0.28f * lightPower) + 0.08f * (AccessibilityPreferences.ReduceFlicker ? 0.5f : Mathf.PerlinNoise(t * 11f, 4.7f))));

                // Durante los apagones breves asoma un resplandor rojo de emergencia al fondo del pasillo.
                float redPulse = 0.07f + 0.05f * Mathf.Sin(t * 1.1f) + glitch * 0.24f;
                float redR = HudSkin.S(360f);
                HudSkin.GlowRect(new Rect(w * 0.76f - redR, h * 0.52f - redR, redR * 2f, redR * 2f),
                    new Color(0.88f, 0.12f, 0.08f, redPulse));

                // Dos capas de niebla desplazándose en sentidos opuestos por el pasillo.
                float fogScrollA = (t * 0.018f) % 1f;
                float fogScrollB = (1f - (t * 0.011f) % 1f);
                GUI.color = new Color(0.55f, 0.62f, 0.58f, 0.16f);
                GUI.DrawTextureWithTexCoords(new Rect(0f, h * 0.40f, w, h * 0.60f), HudSkin.FogTex, new Rect(fogScrollA, 0f, 1.35f, 1f));
                GUI.color = new Color(0.42f, 0.48f, 0.52f, 0.10f);
                GUI.DrawTextureWithTexCoords(new Rect(0f, h * 0.12f, w, h * 0.50f), HudSkin.FogTex, new Rect(fogScrollB, 0f, 1.1f, 1f));

                // Sombra fugaz al fondo del pasillo que cruza despacio cada ~15 s.
                float shadowCycle = (t % 15f) / 15f;
                if (shadowCycle > 0.72f && shadowCycle < 0.88f)
                {
                    float u = (shadowCycle - 0.72f) / 0.16f;
                    float sx = Mathf.Lerp(w * 0.62f, w * 0.84f, u);
                    float sAlpha = Mathf.Sin(u * Mathf.PI) * 0.55f;
                    HudSkin.GlowRect(new Rect(sx - HudSkin.S(65f), h * 0.26f, HudSkin.S(130f), h * 0.52f),
                        new Color(0.01f, 0.01f, 0.015f, sAlpha));
                }

                // Interferencia sutil de cinta/estática cuando cae la luz.
                if (glitch > 0.15f)
                {
                    float bandY = ((t * 317f) % 1f) * h;
                    HudSkin.Rect(new Rect(0f, bandY, w, HudSkin.S(3f)), new Color(0.85f, 0.88f, 0.86f, 0.07f * glitch));
                    HudSkin.Rect(new Rect(0f, (bandY + h * 0.37f) % h, w, HudSkin.S(1.5f)), new Color(0.9f, 0.2f, 0.15f, 0.08f * glitch));
                }
                GUI.color = old;
            }
            else
            {
                HudSkin.Rect(new Rect(0, 0, w, h), new Color(0.004f, 0.006f, 0.008f, 0.28f));
            }

            // Motas de polvo cálidas flotando lentamente en la penumbra (estilo terror cinematográfico).
            var prev = GUI.color;
            var moteTex = HudSkin.MoteTex;
            for (int i = 0; i < MenuDust.Length; i++)
            {
                var m = MenuDust[i];
                float my = (m.Y - t * m.SpeedY) % 1f;
                if (my < 0f) my += 1f;
                float mx = m.X + Mathf.Sin(t * 0.45f + m.Phase) * m.Drift;
                float twinkle = (0.45f + 0.55f * Mathf.Sin(t * 1.7f + m.Phase * 2f)) * (0.4f + 0.6f * lightPower);
                float sz = HudSkin.S(m.Size);
                GUI.color = new Color(0.98f, 0.80f, 0.50f, m.Alpha * twinkle);
                GUI.DrawTexture(new Rect(mx * w, my * h, sz, sz), moteTex);
            }
            GUI.color = prev;

            // Oscurecimiento orgánico en bordes (viñeta de pasillo) y columna izquierda para lectura sin cajas.
            HudSkin.FadeRect(new Rect(0, 0, w * 0.52f, h), new Color(0.005f, 0.007f, 0.008f, 0.84f));
            HudSkin.FadeRightRect(new Rect(w * 0.80f, 0, w * 0.20f, h), new Color(0.004f, 0.005f, 0.007f, 0.55f));
            HudSkin.FadeBottomRect(new Rect(0, h * 0.76f, w, h * 0.24f), new Color(0.004f, 0.006f, 0.007f, 0.76f));
        }

        private void DrawMenu()
        {
            // Crear partida: 4 del menú, personaje, dificultad, y las criaturas en dos columnas (6…12).
            if (page == Page.Host) HudSkin.MenuGrid(6, HostChoices - 1, 2);
            HudSkin.BeginMenu(page == Page.Options ? 0 : page == Page.Host ? 6 + HostChoices : page == Page.Join ? 6 : 4);
            float w = Screen.width, h = Screen.height;
            DrawMenuBackdrop(w, h, out float lightPower, out float glitch);

            float x = HudSkin.S(112f), column = HudSkin.S(380f), y = h * 0.16f;

            // El rótulo ya es enorme: no crece con el tamaño de letra, o invadiría los paneles.
            // Título desgastado en Special Elite con parpadeo eléctrico sincronizado con la bombilla del pasillo.
            float titleAlpha = 0.78f + 0.22f * lightPower;
            float jitterX = glitch > 0.35f ? Mathf.Sin(Time.unscaledTime * 110f) * HudSkin.S(2f) : 0f;
            HudSkin.GlowRect(new Rect(x - HudSkin.S(60f), y - HudSkin.S(30f), HudSkin.S(540f), HudSkin.S(210f)),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.12f * lightPower));
            HudSkin.Shadowed(new Rect(x + jitterX, y, w * 0.55f, HudSkin.S(78f)), "SOMETHING",
                HudSkin.Label(68f / HudSkin.TextScale, new Color(0.95f, 0.92f, 0.85f, titleAlpha), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            HudSkin.Shadowed(new Rect(x + HudSkin.S(4f) - jitterX, y + HudSkin.S(66f), w * 0.55f, HudSkin.S(78f)), "WAITS",
                HudSkin.Label(68f / HudSkin.TextScale, new Color(0.95f, 0.92f, 0.85f, titleAlpha), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            HudSkin.FadeRect(new Rect(x + HudSkin.S(4f), y + HudSkin.S(148f), HudSkin.S(150f), 1.5f),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.70f * titleAlpha));
            HudSkin.Shadowed(new Rect(x + HudSkin.S(4f), y + HudSkin.S(160f), w * 0.45f, HudSkin.S(28f)), "Algo te espera",
                HudSkin.Label(21f, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.82f * titleAlpha), TextAnchor.MiddleLeft, HudSkin.Weight.Display));

            // Opciones flotando directamente sobre la oscuridad (estilo RE7 / Outlast).
            y = h * 0.48f;
            float item = HudSkin.S(56f), gap = HudSkin.S(4f), left = x - HudSkin.S(8f);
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
                HudSkin.Shadowed(new Rect(x, y + HudSkin.S(18f), w * 0.42f, HudSkin.S(28f)), status,
                    HudSkin.Label(16f, HudSkin.Accent, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));

            // Pie limpio sin cajas: "Prototipo" e iconos nítidos.
            float footerY = h - HudSkin.S(78f);
            HudSkin.Shadowed(new Rect(x, footerY, HudSkin.S(240f), HudSkin.S(22f)), "Prototipo",
                HudSkin.Label(13f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));

            float hintY = h - HudSkin.S(38f);
            float iconS = HudSkin.S(34f);
            float hx = x;
            hx += InputPromptIcons.DrawHint(hx, hintY, iconS, "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
            hx += HudSkin.S(28f);
            InputPromptIcons.DrawHint(hx, hintY, iconS, "Cancel", "Volver", HudSkin.Text, HudSkin.TextDim, 15f);

            // Subpaneles dinámicos sin cuadros rígidos.
            float px = left + column + HudSkin.S(24f);
            if (page == Page.Options)
            {
                float pw = Mathf.Min(HudSkin.S(1280f), w - px - HudSkin.S(56f));
                float ph = h - HudSkin.S(72f);
                OptionsPanel.Draw(new Rect(Mathf.Round(px), Mathf.Round((h - ph) * 0.5f), Mathf.Round(pw), Mathf.Round(ph)));
            }
            else if (page != Page.Main)
            {
                float pw = Mathf.Min(HudSkin.S(600f), w - px - HudSkin.S(48f));
                float ch = HudSkin.S((page == Page.Host ? 706f : 466f) + PortraitRow);
                DrawConnect(new Rect(Mathf.Round(px + HudSkin.S(24f)), Mathf.Round(Mathf.Min(h * 0.36f, h - ch - HudSkin.S(60f))), Mathf.Round(pw), Mathf.Round(ch)));
            }
        }

        private void DrawConnect(Rect area)
        {
            if (Event.current.type == EventType.Repaint)
                connectBlend = Mathf.MoveTowards(connectBlend, 1f, Time.unscaledDeltaTime * 6.5f);

            float t = Mathf.SmoothStep(0f, 1f, connectBlend);
            var shifted = new Rect(area.x + (1f - t) * HudSkin.S(26f), area.y, area.width, area.height);
            bool host = page == Page.Host;

            // Cortina vertical atmosférica de arriba a abajo (cero bordes de caja) + hilo vertical ámbar difuminado.
            HudSkin.VerticalCurtain(shifted.x, shifted.width, t);
            HudSkin.FadeVerticalRect(new Rect(shifted.x, shifted.y, Mathf.Max(1.5f, HudSkin.S(2f)), shifted.height),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.42f * t));

            float pad = HudSkin.S(32f);
            float x = shifted.x + pad;
            float w = shifted.width - pad * 2f;
            float y = shifted.y + HudSkin.S(18f);

            // Cabecera en Special Elite con resplandor cálido suave.
            string heading = host ? "CREAR PARTIDA" : "UNIRSE A UNA PARTIDA";
            HudSkin.GlowRect(new Rect(x - HudSkin.S(30f), y - HudSkin.S(10f), HudSkin.S(360f), HudSkin.S(60f)),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.08f * t));
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(36f)), heading,
                HudSkin.Label(28f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, t), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            y += HudSkin.S(38f);
            HudSkin.FadeRect(new Rect(x, y, w * 0.65f, 1f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.40f * t));
            y += HudSkin.S(14f);

            string subtitle = host
                ? "Comparte tu dirección IP y el puerto para que se unan hasta 6 jugadores."
                : "Introduce la dirección IP y el puerto de quien haya creado la partida.";
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(42f)), subtitle,
                HudSkin.Label(13f, new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, t), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));
            y += HudSkin.S(46f);

            if (ControlInput.IsGamepad)
            {
                HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(22f)), "Conecta un teclado para editar la IP o el puerto.",
                    HudSkin.Label(12f, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.90f * t), TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
                y += HudSkin.S(26f);
            }

            if (!host)
            {
                address = DrawUnderlinedField(x, ref y, w, "DIRECCIÓN IP", "field_address", address, t);
                y += HudSkin.S(16f);
            }
            port = DrawUnderlinedField(x, ref y, w, "PUERTO", "field_port", port, t);
            y += HudSkin.S(26f);
            DrawLookChoice(x, ref y, w, t);
            if (host) DrawMatchChoices(x, ref y, w, t);

            var connect = new Rect(x - HudSkin.S(8f), y, w, HudSkin.S(50f));
            if (HudSkin.MenuItem(connect, host ? "Entrar al laboratorio" : "Unirse"))
            {
                bool ok = ushort.TryParse(port, out ushort p) && p > 0;
                if (!ok) status = "El puerto debe ser un número entre 1 y 65535.";
                else if (host) status = session.StartHost(p) ? null : "No se pudo crear la partida: ¿el puerto está en uso?";
                else status = session.StartClient(address.Trim(), p) ? "Conectando..." : "No se pudo conectar.";
            }
        }

        /// <summary>Le han dado con un dardo: velo oscuro y cuenta atrás.</summary>
        private static void DrawDarted(float seconds)
        {
            float pulse = 0.55f + 0.1f * Mathf.Sin(Time.unscaledTime * 2.2f);
            HudSkin.Rect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, pulse));
            HudSkin.Shadowed(new Rect(0f, Screen.height * 0.42f, Screen.width, HudSkin.S(40f)), "Te han dado con un dardo",
                HudSkin.Label(26f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.Display));
            HudSkin.Shadowed(new Rect(0f, Screen.height * 0.42f + HudSkin.S(42f), Screen.width, HudSkin.S(24f)), $"No puedes moverte · {Mathf.CeilToInt(seconds)} s",
                HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleCenter, HudSkin.Weight.Regular));
        }

        private static readonly Texture2D[] portraits = new Texture2D[PlayerAppearance.Count];
        private static readonly float[] portraitBlend = new float[PlayerAppearance.Count];

        /// <summary>Alto que añaden los retratos al panel de la partida.</summary>
        private const float PortraitRow = 144f;

        /// <summary>Personaje con el que entras: lo ven los demás. Se recuerda para la próxima vez. Un retrato por personaje.</summary>
        private static void DrawLookChoice(float x, ref float y, float w, float alpha)
        {
            Color amber = HudSkin.Accent;
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(18f)), "PERSONAJE",
                HudSkin.Label(11f, new Color(amber.r, amber.g, amber.b, 0.78f * alpha), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            y += HudSkin.S(24f);

            var look = PlayerAppearance.Chosen;
            float gap = HudSkin.S(8f), cw = (w - gap * (PlayerAppearance.Count - 1)) / PlayerAppearance.Count, ch = Mathf.Min(cw * 1.25f, HudSkin.S(108f));
            for (int i = 0; i < PlayerAppearance.Count; i++)
            {
                var r = new Rect(Mathf.Round(x + i * (cw + gap)), Mathf.Round(y), Mathf.Round(cw), Mathf.Round(ch));
                bool chosen = i == (int)look, over = r.Contains(Event.current.mousePosition);
                if (Event.current.type == EventType.Repaint)
                {
                    portraitBlend[i] = Mathf.MoveTowards(portraitBlend[i], chosen ? 1f : over ? 0.55f : 0f, Time.unscaledDeltaTime * 7f);
                    float b = portraitBlend[i];
                    if (portraits[i] == null) portraits[i] = Resources.Load<Texture2D>("UI/Portraits/Retrato_" + (PlayerLook)i);
                    if (chosen) HudSkin.GlowRect(new Rect(r.x - gap * 2f, r.y - gap * 2f, r.width + gap * 4f, r.height + gap * 4f), new Color(amber.r, amber.g, amber.b, 0.20f * alpha));
                    HudSkin.Rect(r, Color.Lerp(new Color(0.03f, 0.036f, 0.04f, 0.85f * alpha), new Color(0.13f, 0.115f, 0.09f, 0.95f * alpha), b));
                    if (portraits[i] != null)
                    {
                        var before = GUI.color;
                        float lit = Mathf.Lerp(0.72f, 1f, b);
                        GUI.color = new Color(lit, lit, lit, alpha);
                        GUI.DrawTexture(r, portraits[i], ScaleMode.StretchToFill, true);
                        GUI.color = before;
                    }
                    HudSkin.Border(r, chosen ? Mathf.Max(1.5f, HudSkin.S(2f)) : 1f, chosen ? new Color(amber.r, amber.g, amber.b, 0.9f * alpha) : new Color(1f, 1f, 1f, (0.10f + 0.2f * b) * alpha));
                }
                HudSkin.Shadowed(new Rect(r.x - gap * 0.5f, r.yMax + HudSkin.S(3f), r.width + gap, HudSkin.S(18f)), PlayerAppearance.PersonOf((PlayerLook)i),
                    HudSkin.Label(12f, chosen ? new Color(amber.r, amber.g, amber.b, alpha) : new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, alpha), TextAnchor.MiddleCenter, HudSkin.Weight.Medium));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) PlayerAppearance.Chosen = look = (PlayerLook)i;
            }
            y += HudSkin.S(PortraitRow - 4f);

            bool pick = HudSkin.MenuItem(new Rect(x - HudSkin.S(8f), y, w, HudSkin.S(38f)), $"<  {PlayerAppearance.PersonOf(look)} · {PlayerAppearance.NameOf(look)}  >", false, true, 21f);
            if (pick || (HudSkin.LastItemFocused && HudSkin.MenuHorizontal != 0)) // con el mando, también izquierda/derecha
                PlayerAppearance.Chosen = PlayerAppearance.Next(look, HudSkin.LastItemFocused && HudSkin.MenuHorizontal < 0 ? -1 : 1);
            y += HudSkin.S(46f);
        }

        /// <summary>Dificultad (1) + «Al azar» y las seis criaturas (7).</summary>
        private const int HostChoices = 8;

        /// <summary>Dificultad y criaturas de la partida. Las reglas (D-06, D-14) están en <see cref="MatchSetup"/>.</summary>
        private static void DrawMatchChoices(float x, ref float y, float w, float alpha)
        {
            Color accent = new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.78f * alpha);
            Color dim = new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, alpha);
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(18f)), "DIFICULTAD", HudSkin.Label(11f, accent, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            y += HudSkin.S(20f);
            var difficulty = MatchSetup.Difficulty;
            bool next = HudSkin.MenuItem(new Rect(x - HudSkin.S(8f), y, w, HudSkin.S(38f)), $"<  {MatchSetup.NameOf(difficulty)}  >", false, true, 21f);
            int step = next ? 1 : HudSkin.LastItemFocused ? HudSkin.MenuHorizontal : 0; // con el mando, izquierda baja y derecha sube
            if (step != 0)
                MatchSetup.SetDifficulty((MatchDifficulty)(((int)difficulty + step + MatchSetup.DifficultyCount) % MatchSetup.DifficultyCount));
            y += HudSkin.S(38f);
            string about = difficulty switch
            {
                MatchDifficulty.Facil => "Una sola criatura, algo más lenta, y tarda más en aparecer.",
                MatchDifficulty.Dificil => "Criaturas más rápidas que aparecen antes. Al azar, dos si hay compañía.",
                MatchDifficulty.Pesadilla => "Las seis criaturas a la vez, a la máxima dificultad. También en solitario.",
                _ => "Hasta dos criaturas si hay compañía. Al azar, una.",
            };
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(20f)), about, HudSkin.Label(12f, dim, TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            y += HudSkin.S(30f);

            int max = difficulty == MatchDifficulty.Facil ? 1 : MatchSetup.MaxCreatures;
            bool nightmare = difficulty == MatchDifficulty.Pesadilla;
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(18f)), nightmare ? "CRIATURAS (TODAS)" : max == 1 ? "CRIATURA (UNA)" : "CRIATURAS (HASTA DOS)", HudSkin.Label(11f, accent, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            y += HudSkin.S(20f);
            float row = HudSkin.S(34f), half = w * 0.5f;
            for (int i = 0; i <= MatchSetup.Creatures.Length; i++)
            {
                string id = i == 0 ? null : MatchSetup.Creatures[i - 1].Id;
                string name = i == 0 ? "Al azar" : MatchSetup.Creatures[i - 1].Name;
                bool on = nightmare ? id != null : id == null ? MatchSetup.IsRandom : MatchSetup.IsChosen(id);
                bool enabled = !nightmare && (id == null || on || MatchSetup.WhyNot(id) == null);
                var r = new Rect(x + (i % 2) * half, y + (i / 2) * row, half - HudSkin.S(8f), row);
                // Casilla: llena si está elegida.
                float box = HudSkin.S(12f);
                var b = new Rect(r.x, r.y + (r.height - box) * 0.5f, box, box);
                Color edge = enabled ? new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.55f * alpha) : new Color(HudSkin.TextMuted.r, HudSkin.TextMuted.g, HudSkin.TextMuted.b, 0.5f * alpha);
                HudSkin.Rect(new Rect(b.x, b.y, b.width, 1f), edge);
                HudSkin.Rect(new Rect(b.x, b.yMax - 1f, b.width, 1f), edge);
                HudSkin.Rect(new Rect(b.x, b.y, 1f, b.height), edge);
                HudSkin.Rect(new Rect(b.xMax - 1f, b.y, 1f, b.height), edge);
                if (on) HudSkin.Rect(new Rect(b.x + 3f, b.y + 3f, b.width - 6f, b.height - 6f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, alpha));
                if (HudSkin.MenuItem(new Rect(r.x + box, r.y, r.width - box, r.height), name, on, enabled, 18f))
                {
                    if (id == null) MatchSetup.ClearCreatures();
                    else MatchSetup.Toggle(id);
                }
            }
            y += row * Mathf.Ceil((MatchSetup.Creatures.Length + 1) * 0.5f) + HudSkin.S(4f);
            string note = nightmare ? "Todas salen juntas, una tras otra en pocos segundos."
                : MatchSetup.IsChosen("residente") || MatchSetup.IsChosen("trepador")
                ? "The Dweller y The Crawler no pueden ir juntos."
                : MatchSetup.Chosen.Count > 1 ? "Si juegas en solitario, sale solo la primera." : string.Empty;
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(20f)), note, HudSkin.Label(12f, dim, TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            y += HudSkin.S(30f);
        }

        private static string DrawUnderlinedField(float x, ref float y, float w, string label, string controlName, string value, float alpha)
        {
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(18f)), label,
                HudSkin.Label(11f, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.78f * alpha), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            y += HudSkin.S(22f);

            var fieldRect = new Rect(x, y, w, HudSkin.S(36f));
            GUI.SetNextControlName(controlName);
            string next = GUI.TextField(fieldRect, value, HudSkin.Field);
            bool focused = GUI.GetNameOfFocusedControl() == controlName;
            var lineColor = focused
                ? new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.90f * alpha)
                : new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.30f * alpha);
            HudSkin.FadeRect(new Rect(fieldRect.x, fieldRect.yMax, fieldRect.width, focused ? 2f : 1f), lineColor);
            y += fieldRect.height;
            return next;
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
            if (!GraphicsPreferences.ShowFps || Event.current.type != EventType.Repaint) return;
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.06f);
            int rounded = Mathf.RoundToInt(fps);
            if (rounded != cachedFpsValue)
            {
                cachedFpsValue = rounded;
                cachedFpsText = $"{rounded} FPS";
            }
            HudSkin.Shadowed(new Rect(0, HudSkin.S(14f), Screen.width - HudSkin.S(22f), HudSkin.S(20f)), cachedFpsText, HudSkin.Label(13f, HudSkin.TextDim, TextAnchor.MiddleRight, HudSkin.Weight.Medium));
        }

        private void EnsureLocalComponents(NetworkObject local)
        {
            if (local == cachedLocal) return;
            cachedLocal = local;
            if (local == null)
            {
                cachedMotor = null;
                cachedIdentity = null;
                cachedInventory = null;
                cachedInteractor = null;
                cachedFlashlight = null;
                cachedVitals = null;
                cachedHiding = null;
                cachedCameraRig = null;
                return;
            }
            local.TryGetComponent(out cachedMotor);
            local.TryGetComponent(out cachedIdentity);
            local.TryGetComponent(out cachedInventory);
            local.TryGetComponent(out cachedInteractor);
            local.TryGetComponent(out cachedFlashlight);
            local.TryGetComponent(out cachedVitals);
            local.TryGetComponent(out cachedHiding);
            local.TryGetComponent(out cachedCameraRig);
        }

        // ---------------- HUD en partida (atmosférico, sin cajas rígidas) ----------------

        private void DrawHud()
        {
            bool repaint = Event.current.type == EventType.Repaint;
            bool playingPassiveHud = IsPlaying && !MissionOver && !IntroSequence.IsPlaying;
            if (playingPassiveHud && !repaint) return;

            var nm = session.Network;
            var local = nm.LocalClient?.PlayerObject;
            EnsureLocalComponents(local);
            var motor = cachedMotor;
            var identity = cachedIdentity;
            var inventory = cachedInventory;
            var interactor = cachedInteractor;
            var flashlight = cachedFlashlight;
            var vitals = cachedVitals;

            if (MissionOver)
            {
                if (EscapeHud.Draw()) return;
                DrawEnding(LabMission.Instance);
                return;
            }
            if (IntroHud.Draw())
            {
                if (!IsPlaying) DrawPause();
                return;
            }
            if (!IsPlaying && !repaint)
            {
                if (!ThreatSense.IsScaring) DrawPause(); // durante un susto no se dibuja: tampoco se puede pulsar
                return;
            }
            if (ThreatSense.Blackout > 0f) HudSkin.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, ThreatSense.Blackout));
            if (ThreatSense.IsScaring) return;

            if (vitals != null && vitals.IsDead)
            {
                VitalsHud.Draw(local, crouched: false);
                if (LabMission.Instance != null) DrawObjective(LabMission.Instance, downed: true);
                if (!IsPlaying) DrawPause();
                return;
            }

            bool hidden = local != null && HidingSpot.Of(local.OwnerClientId) != null;
            bool flashlightOn = flashlight != null && flashlight.IsEquipped && flashlight.IsOn && flashlight.Charge01 > 0f;
            bool downed = vitals != null && vitals.IsDowned;

            if (cachedHiding != null)
                HidingHud.Draw(cachedHiding.Spot != null ? cachedHiding.Spot : cachedHiding.Moving, cachedHiding.Depth, flashlightOn);

            if (!hidden)
            {
                // Base oscura muy suave en el borde inferior para que el HUD flote limpio sin cajas.
                HudSkin.FadeBottomRect(new Rect(0, Screen.height - HudSkin.S(175f), Screen.width, HudSkin.S(175f)), new Color(0.005f, 0.007f, 0.009f, 0.58f));
            }

            VitalsHud.Draw(local, crouched: !hidden && motor != null && motor.IsCrouching);
            if (vitals != null && vitals.IsDarted && !vitals.IsDowned) DrawDarted(vitals.DartedSeconds);
            DrawSessionInfo(nm, identity);
            if (LabMission.Instance != null) DrawObjective(LabMission.Instance, downed);
            if (LabMission.Instance != null && local != null)
            {
                var rig = cachedCameraRig;
                ExtractionHud.Draw(LabMission.Instance, local.transform, rig != null && rig.PlayerCamera != null ? rig.PlayerCamera.transform : null);
            }

            if (!hidden)
            {
                if (motor != null) DrawStamina(motor);
                if (inventory != null) DrawInventory(inventory);
                if (flashlight != null && flashlight.IsEquipped) DrawFlashlight(flashlight, inventory);
                NoteHud.Draw();
                if (IsPlaying && !(ReadableNote.Open != null && ReadableNote.Open.IsMap)) DrawCrosshair(interactor);
            }
            else if (IsPlaying)
            {
                DrawRejectionOnly();
            }

            SoundSubtitlesHud.Draw();

            if (showDebug && motor != null) DrawDebug(motor);
            if (!IsPlaying) DrawPause();
        }

        private void DrawSessionInfo(NetworkManager nm, PlayerIdentity identity)
        {
            bool isHost = nm.IsHost;
            bool isServer = nm.IsServer;
            string name = identity != null ? identity.DisplayName : null;
            int count = isServer ? nm.ConnectedClientsIds.Count : -1;
            if (isHost != cachedSessionIsHost || isServer != cachedSessionIsServer || count != cachedSessionCount || !string.Equals(name, cachedSessionName, System.StringComparison.Ordinal))
            {
                cachedSessionIsHost = isHost;
                cachedSessionIsServer = isServer;
                cachedSessionName = name;
                cachedSessionCount = count;
                string text = isHost ? "HOST" : "CLIENTE";
                if (!string.IsNullOrEmpty(name)) text += $"  ·  {name.ToUpperInvariant()}";
                if (isServer) text += $"  ·  {count} {(count == 1 ? "JUGADOR" : "JUGADORES")}";
                cachedSessionText = text;
            }
            float m = HudSkin.S(32f);
            HudSkin.Shadowed(new Rect(m, HudSkin.S(18f), HudSkin.S(520f), HudSkin.S(18f)), cachedSessionText, HudSkin.Label(11f, HudSkin.TextMuted, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
        }

        private string GetCachedObjective(LabMission mission)
        {
            var stage = mission.Stage;
            int mask = 0;
            if (stage == MissionStage.RestoreSystems && mission.Systems != null)
            {
                for (int i = 0; i < mission.Systems.Length && i < 30; i++)
                    if (mission.Systems[i] != null && mission.Systems[i].IsActivated) mask |= 1 << i;
            }
            if (stage == cachedObjectiveStage &&
                mission.PlayersInside == cachedObjectiveInside &&
                mission.PlayersTotal == cachedObjectiveTotal &&
                mask == cachedSystemsMask &&
                mission.GeneratorsRunning == cachedGeneratorsRunning &&
                mission.GeneratorsRequired == cachedGeneratorsRequired &&
                mission.CredentialsMask == cachedCredentialsMask)
                return cachedObjectiveText;

            cachedObjectiveStage = stage;
            cachedObjectiveInside = mission.PlayersInside;
            cachedObjectiveTotal = mission.PlayersTotal;
            cachedSystemsMask = mask;
            cachedGeneratorsRunning = mission.GeneratorsRunning;
            cachedGeneratorsRequired = mission.GeneratorsRequired;
            cachedCredentialsMask = mission.CredentialsMask;
            cachedObjectiveText = mission.Objective;
            return cachedObjectiveText;
        }

        private void DrawObjective(LabMission mission, bool downed)
        {
            string objective = GetCachedObjective(mission);
            float m = HudSkin.S(32f), y = HudSkin.S(42f);
            float age = Time.unscaledTime - stageChangedAt;
            float pulse = Mathf.Clamp01(1f - age / 3.8f);

            // El texto largo baja de línea en vez de cortarse: la banda crece hacia abajo con él.
            var objStyle = HudSkin.Label(17f, Color.Lerp(HudSkin.Text, HudSkin.Accent, pulse), TextAnchor.UpperLeft, HudSkin.Weight.Medium, wrap: true);
            float textW = HudSkin.MeasureWidth(objective, objStyle);
            float bandW = Mathf.Clamp(textW + HudSkin.S(84f), HudSkin.S(260f), Screen.width * 0.46f);
            float lineW = bandW - HudSkin.S(40f);
            float textH = Mathf.Max(HudSkin.S(24f), HudSkin.MeasureHeight(objective, objStyle, lineW));

            // Sin caja: sombra suave difuminada hacia la derecha y leve acento vertical ámbar.
            float headerH = HudSkin.TS(18f);
            HudSkin.FadeRect(new Rect(m - HudSkin.S(12f), y - HudSkin.S(4f), bandW, textH + headerH + HudSkin.S(16f)), new Color(0.008f, 0.010f, 0.012f, 0.62f));
            HudSkin.Rect(new Rect(m, y + HudSkin.S(3f), Mathf.Max(2f, HudSkin.S(2f)), textH + headerH + HudSkin.S(4f)), Color.Lerp(HudSkin.TextDim, HudSkin.Accent, 0.50f + pulse * 0.50f));

            HudSkin.Shadowed(new Rect(m + HudSkin.S(14f), y + HudSkin.S(2f), bandW, headerH),
                "OBJETIVO", HudSkin.Label(11f, HudSkin.Accent, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            HudSkin.Shadowed(new Rect(m + HudSkin.S(14f), y + headerH + HudSkin.S(4f), lineW, textH),
                objective, objStyle);

            if (age > 4f || downed) return;

            float a = Mathf.Clamp01(age * 3f) * Mathf.Clamp01((4f - age) / 0.8f);
            var c = HudSkin.Text;
            c.a = a;
            var bannerStyle = HudSkin.Label(22f, c, TextAnchor.MiddleCenter, HudSkin.Weight.Display, wrap: true);
            float bannerW = Mathf.Min(Screen.width * 0.72f, HudSkin.MeasureWidth(objective, bannerStyle) + HudSkin.S(120f));
            float bannerH = Mathf.Max(HudSkin.TS(46f), HudSkin.MeasureHeight(objective, bannerStyle, bannerW - HudSkin.S(60f)) + HudSkin.S(18f));
            var banner = new Rect((Screen.width - bannerW) * 0.5f, Screen.height * 0.21f, bannerW, bannerH);
            if (stepCompletedNotice)
            {
                var okCol = new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, a * 0.92f);
                HudSkin.Shadowed(new Rect(banner.x, banner.y - HudSkin.TS(24f), banner.width, HudSkin.TS(22f)),
                    "PASO COMPLETADO", HudSkin.Label(12f, okCol, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }
            HudSkin.SoftStrip(banner, a * 0.85f, danger: false, underline: true);
            HudSkin.Shadowed(new Rect(banner.x + HudSkin.S(30f), banner.y, banner.width - HudSkin.S(60f), banner.height), objective, bannerStyle);
        }

        private void DrawEnding(LabMission mission)
        {
            HudSkin.BeginMenu(1);
            bool won = mission.Stage == MissionStage.Completed;
            float since = Time.unscaledTime - stageChangedAt;
            if (EscapeSequence.Instance != null && EscapeSequence.Instance.HasFinished) since = Mathf.Min(since, EscapeSequence.Instance.SinceEnd);
            float k = Mathf.Clamp01(since / 2.2f);
            float w = Screen.width, h = Screen.height;
            HudSkin.Rect(new Rect(0, 0, w, h), new Color(0.004f, 0.006f, 0.008f, 0.94f * k));
            if (k < 0.55f) return;

            float textAlpha = Mathf.InverseLerp(0.55f, 1f, k);
            float cy = h * 0.30f;
            var accent = won ? HudSkin.Accent : HudSkin.Danger;
            HudSkin.GlowRect(new Rect(w * 0.22f, cy - HudSkin.S(40f), w * 0.56f, HudSkin.S(160f)),
                new Color(accent.r, accent.g, accent.b, 0.14f * textAlpha));
            HudSkin.Shadowed(new Rect(0, cy, w, HudSkin.TS(64f)),
                won ? "EXTRACCIÓN COMPLETADA" : "NADIE HA SALIDO",
                HudSkin.Label(46f, new Color(accent.r, accent.g, accent.b, textAlpha), TextAnchor.MiddleCenter, HudSkin.Weight.Display));
            HudSkin.FadeCenterRect(new Rect(w * 0.32f, cy + HudSkin.TS(70f), w * 0.36f, 1.5f),
                new Color(accent.r, accent.g, accent.b, 0.55f * textAlpha));

            int seconds = Mathf.RoundToInt(mission.ElapsedSeconds), n = mission.PlayersTotal;
            string summary = $"Tiempo {seconds / 60}:{seconds % 60:00}   ·   " + (won ? $"{n} superviviente{(n == 1 ? "" : "s")}" : "nadie quedó en pie");
            HudSkin.Shadowed(new Rect(0, cy + HudSkin.TS(84f), w, HudSkin.TS(32f)),
                summary, HudSkin.Label(16f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, textAlpha), TextAnchor.MiddleCenter, HudSkin.Weight.Medium));

            float bw = HudSkin.TS(280f);
            if (HudSkin.MenuItem(new Rect((w - bw) * 0.5f, cy + HudSkin.S(154f), bw, HudSkin.TS(54f)), "Volver al menú")) session.Leave();
            IncidentReportHud.Draw(textAlpha);

            float iconS = HudSkin.S(32f);
            float hintW = InputPromptIcons.MeasureHint(iconS, "Aceptar", 15f);
            InputPromptIcons.DrawHint((w - hintW) * 0.5f, h - HudSkin.S(38f), iconS, "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
        }

        private void DrawStamina(PlayerMotor motor)
        {
            float now = Time.unscaledTime;
            bool depleted = motor.Stamina01 < 0.999f;
            if (Mathf.Abs(motor.Stamina01 - lastStamina) > 0.005f)
            {
                lastStamina = motor.Stamina01;
                if (depleted) staminaFade.Wake(now, 1.0f);
            }
            float alpha = Event.current.type == EventType.Repaint
                ? staminaFade.Tick(now, Time.unscaledDeltaTime, urgent: motor.IsExhausted || depleted, restAlpha: 0f, fadeInSpeed: 8f, fadeOutSpeed: 2.2f)
                : staminaFade.Alpha;
            if (alpha <= 0.01f) return;

            float w = HudSkin.S(276f), h = HudSkin.S(4f);
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - HudSkin.S(142f);

            if (motor.IsExhausted)
            {
                var warn = HudSkin.Danger;
                warn.a = alpha;
                HudSkin.GlowRect(new Rect(x, y - HudSkin.S(24f), w, HudSkin.S(34f)), new Color(HudSkin.Danger.r, HudSkin.Danger.g, HudSkin.Danger.b, 0.16f * alpha));
                HudSkin.Shadowed(new Rect(x, y - HudSkin.S(20f), w, HudSkin.S(16f)), "AGOTADO", HudSkin.Label(12f, warn, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }

            // Línea de estamina limpia, sin caja de marco alrededor.
            HudSkin.Rect(new Rect(x, y, w, h), new Color(1f, 1f, 1f, 0.14f * alpha));
            var fill = motor.IsExhausted ? HudSkin.Danger : motor.Stamina01 < 0.25f ? HudSkin.Accent : HudSkin.Text;
            fill.a *= 0.92f * alpha;
            HudSkin.Rect(new Rect(x, y, w * Mathf.Clamp01(motor.Stamina01), h), fill);
        }

        private void DrawInventory(PlayerInventory inventory)
        {
            int n = inventory.Capacity;
            int hash = 17;
            for (int i = 0; i < n; i++) hash = hash * 31 + inventory.GetItem(i);

            float now = Time.unscaledTime;
            if (inventory.SelectedSlot != lastSelectedSlot || hash != lastInventoryHash)
            {
                lastSelectedSlot = inventory.SelectedSlot;
                lastInventoryHash = hash;
                inventoryFade.Wake(now, 4.5f);
            }

            float alpha = Event.current.type == EventType.Repaint
                ? inventoryFade.Tick(now, Time.unscaledDeltaTime, urgent: false, restAlpha: 0.58f)
                : inventoryFade.Alpha;
            if (!IsPlaying) alpha *= 0.55f;

            float size = HudSkin.S(62f), gap = HudSkin.S(10f);
            float total = n * size + (n - 1) * gap;
            float x0 = (Screen.width - total) * 0.5f;
            float y = Screen.height - size - HudSkin.S(60f);
            var catalog = inventory.Catalog;

            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (size + gap), y, size, size);
                bool selected = i == inventory.SelectedSlot;

                // Contraste reforzado sin aumentar el tamaño de los huecos.
                var bg = selected
                    ? new Color(0.115f, 0.105f, 0.075f, 0.88f * alpha)
                    : new Color(0.032f, 0.040f, 0.046f, 0.78f * alpha);
                HudSkin.Rect(r, bg);

                if (selected)
                {
                    HudSkin.GlowRect(new Rect(r.x - HudSkin.S(10f), r.yMax - HudSkin.S(18f), r.width + HudSkin.S(20f), HudSkin.S(26f)),
                        new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.30f * alpha));
                    HudSkin.Border(r, Mathf.Max(1.5f, HudSkin.S(1.5f)),
                        new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.88f * alpha));
                    HudSkin.Rect(new Rect(r.x, r.yMax - HudSkin.S(3f), r.width, HudSkin.S(3f)),
                        new Color(1f, 0.82f, 0.42f, alpha));
                }
                else
                {
                    HudSkin.Border(r, 1f, new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.36f * alpha));
                    HudSkin.Rect(new Rect(r.x + HudSkin.S(4f), r.yMax - 1.5f, r.width - HudSkin.S(8f), 1.5f),
                        new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.45f * alpha));
                }

                var idxColor = selected
                    ? new Color(1f, 0.86f, 0.50f, alpha)
                    : new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.88f * alpha);
                string slotLabel = i < SlotNumbers.Length ? SlotNumbers[i] : (i + 1).ToString();
                HudSkin.Shadowed(new Rect(r.x + HudSkin.S(5f), r.y + HudSkin.S(3f), HudSkin.S(18f), HudSkin.S(16f)),
                    slotLabel, HudSkin.Label(12f, idxColor, TextAnchor.UpperLeft, HudSkin.Weight.SemiBold));

                var item = catalog != null ? catalog.Get(inventory.GetItem(i)) : null;
                if (item == null) continue;

                float pad = HudSkin.S(11f);
                var iconRect = new Rect(r.x + pad, r.y + pad, size - pad * 2f, size - pad * 2f);
                Texture2D roleIcon = ProceduralUiIcons.ForInventory(item.EffectiveRole, item.Kind);
                var tex = roleIcon != null
                    ? roleIcon
                    : (item.Icon != null ? item.Icon : ProceduralUiIcons.ForItemKind(item.Kind));
                var iconTint = (roleIcon != null || item.Icon != null)
                    ? new Color(1f, 1f, 1f, alpha)
                    : new Color(selected ? HudSkin.Text.r : HudSkin.TextDim.r, selected ? HudSkin.Text.g : HudSkin.TextDim.g, selected ? HudSkin.Text.b : HudSkin.TextDim.b, alpha);
                InputPromptIcons.DrawTexture(iconRect, tex, iconTint);

                var qtyColor = new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.90f * alpha);
                HudSkin.Shadowed(new Rect(r.x, r.yMax - HudSkin.S(18f), r.width - HudSkin.S(5f), HudSkin.S(15f)),
                    "×1", HudSkin.Label(10f, qtyColor, TextAnchor.LowerRight, HudSkin.Weight.Medium));
            }

            // Nombre del objeto elegido + controles con iconos nítidos (sin recuadro cortado).
            var selectedItem = catalog != null ? catalog.Get(inventory.GetItem(inventory.SelectedSlot)) : null;
            float rowY = y + size + HudSkin.S(24f);
            float iconS = HudSkin.S(30f);
            var textCol = new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, alpha);
            var dimCol = new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, Mathf.Min(1f, alpha * 1.15f));
            var accentCol = new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, alpha);

            if (selectedItem != null)
            {
                var nameStyle = HudSkin.Label(15f, textCol, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold);
                string itemName = selectedItem.DisplayName;
                float nameW = HudSkin.MeasureWidth(itemName, nameStyle);
                string useLabel = selectedItem.CanAim ? "Disparar"
                    : selectedItem.Kind == ItemKind.Decoy ? "Dar cuerda y lanzar"
                    : selectedItem.Kind == ItemKind.Flare ? (inventory.IsHoldingLitFlare ? "Lanzar" : "Encender")
                    : selectedItem.Kind == ItemKind.Syringe ? "Reanimar compañero"
                    : selectedItem.Kind == ItemKind.DoorWedge ? "Colocar cuña"
                    : selectedItem.EffectiveRole == MissionItemRole.CodeNote ? (PlayerInventory.ReadingCodeNote ? "Dejar de leer" : "Leer") : "Usar";
                float useW = InputPromptIcons.MeasureHint(iconS, useLabel, 14f);
                float dropW = InputPromptIcons.MeasureHint(iconS, "Soltar", 14f);
                float sep = HudSkin.S(20f);
                float aimW = selectedItem.CanAim ? InputPromptIcons.MeasureHint(iconS, "Apuntar", 14f) + HudSkin.S(16f) : 0f;
                float totalW = nameW + sep + aimW + useW + HudSkin.S(16f) + dropW;
                float sx = (Screen.width - totalW) * 0.5f;

                HudSkin.Shadowed(new Rect(sx, rowY - HudSkin.S(11f), nameW + 4f, HudSkin.S(22f)), itemName, nameStyle);
                sx += nameW + sep;
                if (selectedItem.CanAim) sx += InputPromptIcons.DrawHint(sx, rowY, iconS, "Aim", "Apuntar", textCol, dimCol, 14f) + HudSkin.S(16f);
                sx += InputPromptIcons.DrawHint(sx, rowY, iconS, "UseSelected", useLabel, accentCol, textCol, 14f);
                sx += HudSkin.S(16f);
                InputPromptIcons.DrawHint(sx, rowY, iconS, "Drop", "Soltar", textCol, dimCol, 14f);
            }
            else
            {
                string label = "Cambiar hueco";
                var style = HudSkin.Label(14f, dimCol, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
                float lw = HudSkin.MeasureWidth(label, style);
                float totalW = (ControlInput.IsGamepad ? iconS * 2f + HudSkin.S(4f) : iconS) + HudSkin.S(8f) + lw;
                float sx = (Screen.width - totalW) * 0.5f;
                if (ControlInput.IsGamepad)
                {
                    InputPromptIcons.Draw(new Rect(sx, rowY - iconS * 0.5f, iconS, iconS), "Previous", dimCol);
                    InputPromptIcons.Draw(new Rect(sx + iconS + HudSkin.S(4f), rowY - iconS * 0.5f, iconS, iconS), "Next", dimCol);
                    sx += iconS * 2f + HudSkin.S(12f);
                }
                else
                {
                    InputPromptIcons.Draw(new Rect(sx, rowY - iconS * 0.5f, iconS, iconS), "InventoryWheel", dimCol);
                    sx += iconS + HudSkin.S(8f);
                }
                HudSkin.Shadowed(new Rect(sx, rowY - HudSkin.S(10f), lw + 4f, HudSkin.S(20f)), label, style);
            }
        }

        private void DrawFlashlight(PlayerFlashlight flashlight, PlayerInventory inventory)
        {
            float charge = flashlight.Charge01;
            int batteries = inventory != null ? inventory.CountOfKind(ItemKind.Battery) : 0;
            bool lowOrCritical = flashlight.IsLow || flashlight.IsCritical;

            float now = Time.unscaledTime;
            bool changed = flashlight.IsOn != lastFlashlightOn
                || batteries != lastBatteryCount
                || flashlight.IsRecharging
                || (lastFlashlightCharge >= 0f && Mathf.Abs(charge - lastFlashlightCharge) >= 0.05f);
            if (changed)
            {
                lastFlashlightOn = flashlight.IsOn;
                lastBatteryCount = batteries;
                lastFlashlightCharge = charge;
                flashlightFade.Wake(now, 4.5f);
            }

            float alpha = Event.current.type == EventType.Repaint
                ? flashlightFade.Tick(now, Time.unscaledDeltaTime, urgent: lowOrCritical || flashlight.IsRecharging, restAlpha: 0.30f)
                : flashlightFade.Alpha;
            if (!IsPlaying) alpha *= 0.55f;

            float m = HudSkin.S(32f);
            float blockW = HudSkin.TS(260f), blockH = HudSkin.TS(86f);
            var area = new Rect(Screen.width - m - blockW, Screen.height - m - blockH, blockW, blockH);

            bool danger = flashlight.IsCritical;

            // Sin caja cerrada: degradado suave hacia la derecha y resplandor rojo sutil solo si hay batería crítica.
            if (danger)
            {
                HudSkin.GlowRect(new Rect(area.x - HudSkin.S(36f), area.y - HudSkin.S(22f), area.width + HudSkin.S(72f), area.height + HudSkin.S(44f)),
                    new Color(HudSkin.Danger.r, HudSkin.Danger.g, HudSkin.Danger.b, 0.22f * alpha));
            }
            HudSkin.FadeRightRect(new Rect(area.x - HudSkin.S(24f), area.y - HudSkin.S(6f), area.width + HudSkin.S(34f), area.height + HudSkin.S(12f)),
                new Color(0.008f, 0.010f, 0.012f, 0.58f * alpha));

            Color stateColor = danger ? HudSkin.Danger : flashlight.IsLow ? HudSkin.Accent : flashlight.IsOn ? HudSkin.Text : HudSkin.TextDim;
            stateColor.a *= alpha;

            // Fila superior: icono nítido de linterna + estado + porcentaje.
            float padX = area.x;
            float topY = area.y + HudSkin.S(4f);
            float torchS = HudSkin.S(24f);
            InputPromptIcons.DrawTexture(new Rect(padX, topY, torchS, torchS), flashlight.IsOn ? ProceduralUiIcons.TorchOn : ProceduralUiIcons.TorchOff, stateColor);

            string title;
            if (flashlight.IsRecharging)
            {
                int tenths = Mathf.Max(0, Mathf.RoundToInt(flashlight.RechargeRemaining * 10f));
                if (tenths != cachedRechargeTenths)
                {
                    cachedRechargeTenths = tenths;
                    cachedRechargeText = $"CAMBIANDO {tenths * 0.1f:0.0} s";
                }
                title = cachedRechargeText;
            }
            else
            {
                title = danger ? "BATERÍA CRÍTICA"
                    : flashlight.IsLow ? "BATERÍA BAJA"
                    : flashlight.IsOn ? "LINTERNA" : "APAGADA";
            }
            int pct = Mathf.Clamp(Mathf.RoundToInt(charge * 100f), 0, 100);
            HudSkin.Shadowed(new Rect(padX + torchS + HudSkin.S(8f), topY, blockW - torchS - HudSkin.TS(64f), HudSkin.TS(26f)),
                title, HudSkin.Label(14f, stateColor, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            HudSkin.Shadowed(new Rect(area.x, topY, area.width, HudSkin.TS(26f)),
                PercentStrings[pct], HudSkin.Label(14f, stateColor, TextAnchor.MiddleRight, HudSkin.Weight.SemiBold));

            // Barra segmentada limpia (10 celdas).
            const int segments = 10;
            float segGap = HudSkin.S(3f);
            float segW = (blockW - (segments - 1) * segGap) / segments;
            float barY = area.y + HudSkin.S(35f), barH = HudSkin.S(7f);
            var segBg = new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.16f * alpha);
            var segFill = stateColor;
            segFill.a = 0.94f * alpha;
            for (int i = 0; i < segments; i++)
            {
                var r = new Rect(padX + i * (segW + segGap), barY, segW, barH);
                HudSkin.Rect(r, segBg);
                float fill = Mathf.Clamp01(charge * segments - i);
                if (fill > 0f) HudSkin.Rect(new Rect(r.x, r.y, r.width * fill, r.height), segFill);
            }

            // Fila inferior: iconos nítidos para apagar/encender y recargar pilas.
            float botY = area.y + HudSkin.S(66f);
            float iconS = HudSkin.S(30f);
            var labelCol = new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.88f * alpha);
            var accentCol = new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, alpha);

            string toggleVerb = flashlight.IsOn ? "Apagar" : "Encender";
            InputPromptIcons.DrawHint(padX, botY, iconS, "Flashlight", toggleVerb, accentCol, labelCol, 14f);

            var batColor = batteries > 0 ? new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, alpha) : new Color(HudSkin.TextMuted.r, HudSkin.TextMuted.g, HudSkin.TextMuted.b, alpha);
            float batRight = area.xMax;
            string batText = batteries >= 0 && batteries < BatteryCountStrings.Length ? BatteryCountStrings[batteries] : $"×{batteries}";
            var batStyle = HudSkin.Label(14f, batColor, TextAnchor.MiddleRight, HudSkin.Weight.SemiBold);
            float batTextW = HudSkin.MeasureWidth(batText, batStyle);
            HudSkin.Shadowed(new Rect(batRight - batTextW - 2f, botY - HudSkin.S(10f), batTextW + 2f, HudSkin.S(20f)), batText, batStyle);
            float batIconX = batRight - batTextW - HudSkin.S(4f) - iconS;
            InputPromptIcons.DrawTexture(new Rect(batIconX, botY - iconS * 0.5f, iconS, iconS), ProceduralUiIcons.Battery, batColor);
            if (batteries > 0)
            {
                InputPromptIcons.Draw(new Rect(batIconX - iconS - HudSkin.S(4f), botY - iconS * 0.5f, iconS, iconS), "Battery", accentCol);
            }
        }

        private void DrawCrosshair(PlayerInteractor interactor)
        {
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            string action = interactor != null ? interactor.Prompt : null;
            bool hasTarget = !string.IsNullOrEmpty(action);

            // Punto mínimo de mira, sin cajas ni adornos intrusivos.
            float d = HudSkin.S(hasTarget ? 4.5f : 3.0f);
            HudSkin.Rect(new Rect(cx - d * 0.5f - 1f, cy - d * 0.5f - 1f, d + 2f, d + 2f), new Color(0f, 0f, 0f, 0.55f));
            HudSkin.Rect(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), hasTarget ? HudSkin.Accent : new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.65f));

            if (hasTarget)
            {
                // Sin caja dura: solo una franja difuminada muy sutil detrás del icono nítido + texto.
                var style = HudSkin.Label(16f, HudSkin.Text, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
                float textW = HudSkin.MeasureWidth(action, style);
                float iconS = HudSkin.S(34f), spacing = HudSkin.S(10f);
                float contentW = iconS + spacing + textW;
                float stripW = contentW + HudSkin.S(76f);
                float stripH = HudSkin.S(44f);
                var strip = new Rect(cx - stripW * 0.5f, cy + HudSkin.S(32f), stripW, stripH);
                HudSkin.SoftStrip(strip, 0.80f, danger: false, underline: false);

                float ix = cx - contentW * 0.5f;
                InputPromptIcons.Draw(new Rect(ix, strip.center.y - iconS * 0.5f, iconS, iconS), "Interact", HudSkin.Accent);
                HudSkin.Shadowed(new Rect(ix + iconS + spacing, strip.y, textW + 4f, strip.height), action, style);
            }

            DrawRejectionOnly();
        }

        private void DrawRejectionOnly()
        {
            if (string.IsNullOrEmpty(rejection) || Time.unscaledTime >= rejectionUntil) return;
            float a = Mathf.Clamp01((rejectionUntil - Time.unscaledTime) / 0.45f);
            var c = HudSkin.Danger;
            c.a = a;
            float cy = Screen.height * 0.5f;
            HudSkin.Shadowed(new Rect(0, cy + HudSkin.S(80f), Screen.width, HudSkin.S(26f)), rejection, HudSkin.Label(16f, c, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
        }

        private void DrawDebug(PlayerMotor motor)
        {
            string text = $"Modo: {motor.Mode}\nVelocidad: {motor.HorizontalSpeed:0.0} m/s\nResistencia: {motor.Stamina01 * 100f:0}%{(motor.IsExhausted ? " (agotado)" : "")}";
            var r = new Rect(HudSkin.S(32f), HudSkin.S(108f), HudSkin.S(240f), HudSkin.S(74f));
            HudSkin.IndustrialPanel(r, 0.82f, accentLeft: false, danger: false);
            GUI.Label(new Rect(r.x + HudSkin.S(12f), r.y + HudSkin.S(8f), r.width - HudSkin.S(20f), r.height), text, HudSkin.Label(13f, HudSkin.Text, TextAnchor.UpperLeft, HudSkin.Weight.Regular));
        }

        private bool pauseOptions;

        private void DrawPause()
        {
            if (Event.current.type == EventType.Repaint)
                pauseBlend = Mathf.MoveTowards(pauseBlend, 1f, Time.unscaledDeltaTime * 7f);
            float t = Mathf.SmoothStep(0f, 1f, pauseBlend);

            HudSkin.BeginMenu(pauseOptions ? 0 : 3);
            float w = Screen.width, h = Screen.height;
            HudSkin.Rect(new Rect(0, 0, w, h), new Color(HudSkin.Overlay.r, HudSkin.Overlay.g, HudSkin.Overlay.b, HudSkin.Overlay.a * t));
            HudSkin.FadeRect(new Rect(0, 0, w * 0.56f, h), new Color(0.005f, 0.007f, 0.009f, 0.94f * t));

            float slide = (1f - t) * HudSkin.S(-20f);
            float x = HudSkin.S(112f) + slide, column = HudSkin.S(380f), y = h * 0.28f, item = HudSkin.S(56f);
            HudSkin.GlowRect(new Rect(x - HudSkin.S(40f), y - HudSkin.S(16f), HudSkin.S(300f), HudSkin.S(90f)),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.08f * t));
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(56f)), "PAUSA", HudSkin.Label(48f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, t), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            HudSkin.FadeRect(new Rect(x, y + HudSkin.S(54f), HudSkin.S(140f), 1.5f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.55f * t));
            HudSkin.Shadowed(new Rect(x, y + HudSkin.S(62f), w, HudSkin.S(24f)), "La partida sigue en marcha", HudSkin.Label(14f, new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, t), TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            if (pauseForControllerDisconnect) HudSkin.Shadowed(new Rect(x, y + HudSkin.S(88f), w, HudSkin.S(24f)), "Mando desconectado. Reconéctalo o usa teclado y ratón.", HudSkin.Label(14f, HudSkin.Accent, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
            y += HudSkin.S(120f);
            float left = x - HudSkin.S(8f);
            if (HudSkin.MenuItem(new Rect(left, y, column, item), "Reanudar"))
            {
                pauseForControllerDisconnect = false;
                PlayerCameraRig.SetCursorLocked(true);
                ControlInput.SetGameplayMenuOpen(false);
            }
            if (HudSkin.MenuItem(new Rect(left, y + item * 1.10f, column, item), "Opciones", pauseOptions))
            {
                pauseOptions = !pauseOptions;
                if (pauseOptions) OptionsPanel.ResetFocus();
                else HudSkin.ResetFocus();
            }
            if (HudSkin.MenuItem(new Rect(left, y + item * 2.20f, column, item), session.Network.IsHost ? "Cerrar la partida" : "Salir de la partida")) session.Leave();
            if (session.Network.IsHost && session.Network.ConnectedClientsIds.Count > 1)
                HudSkin.Shadowed(new Rect(x, y + item * 3.32f, w, HudSkin.S(24f)), "Eres el host: si la cierras, termina para todos", HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Regular));

            float hintY = h - HudSkin.S(38f);
            float iconS = HudSkin.S(34f);
            float hx = x;
            hx += InputPromptIcons.DrawHint(hx, hintY, iconS, "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
            hx += HudSkin.S(28f);
            InputPromptIcons.DrawHint(hx, hintY, iconS, "Cancel", "Volver", HudSkin.Text, HudSkin.TextDim, 15f);

            if (!pauseOptions) return;
            float px = left + column + HudSkin.S(24f);
            float pw = Mathf.Min(HudSkin.S(1280f), w - px - HudSkin.S(56f));
            float ph = h - HudSkin.S(72f);
            OptionsPanel.Draw(new Rect(Mathf.Round(px), Mathf.Round((h - ph) * 0.5f), Mathf.Round(pw), Mathf.Round(ph)));
        }
    }
}
