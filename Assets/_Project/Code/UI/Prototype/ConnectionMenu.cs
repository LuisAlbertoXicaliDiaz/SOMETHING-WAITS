using System.Collections;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.Roles;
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
        private bool inLobby;
        private float stageChangedAt = float.NegativeInfinity;
        private string rejection;
        private float rejectionUntil;
        private bool messageIsInfo;
        private bool showDebug;
        private bool pauseForControllerDisconnect;
        private int sourceMenuFocus;
        private float connectBlend, pauseBlend;

        // Atenuación automática del HUD (Alien: Isolation / GTFO).
        private HudAutoFade staminaFade;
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
        private PlayerRole cachedRole;
        private PlayerCameraRig cachedCameraRig;

        private bool cachedSessionIsHost, cachedSessionIsServer;
        private string cachedSessionName;
        private int cachedSessionCount = -1;
        private string cachedSessionText = string.Empty;
        private int cachedFpsValue = -1;
        private string cachedFpsText = "0 FPS";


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
            PlayerFeedback.LocalInfo += ShowInfo;
            LabMission.StageChanged += OnStageChanged;
            status = carriedStatus;
            carriedStatus = null;

            staminaFade.Reset(0f);
            FlashlightHud.Reset();
            InventoryHud.Reset();
            lastStamina = 1f;
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnInputDeviceChange;
            if (session != null) session.SessionEnded -= OnSessionEnded;
            NetworkInteractable.LocalInteractionRejectedWithMessage -= OnRejected;
            PlayerFeedback.LocalMessage -= ShowMessage;
            PlayerFeedback.LocalInfo -= ShowInfo;
            LabMission.StageChanged -= OnStageChanged;
            ControlInput.SetGameplayMenuOpen(false);
        }

        private void OnRejected(InteractionResult result, string message) => ShowMessage(string.IsNullOrEmpty(message) ? InteractionText.Describe(result) : message);

        /// <summary>Avisos útiles (habilidades): en claro y con tiempo de leerlos.</summary>
        private void ShowInfo(string message)
        {
            rejection = message;
            messageIsInfo = true;
            rejectionUntil = Time.unscaledTime + Mathf.Clamp(message.Length * 0.075f, 2.8f, 6.5f);
        }

        private void ShowMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            rejection = message;
            messageIsInfo = false;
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
            PageTurn.Arrive(); // y al volver al menú, igual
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

            if (stage == MissionStage.Failed) DefeatHud.Begin();
            if (MissionModel.IsOver(stage))
            {
                HudSkin.ResetFocus();
                ControlInput.SetGameplayMenuOpen(true);
                PlayerCameraRig.SetCursorLocked(false);
            }
        }

        private void PlayStepCompleteChime() => UiSound().PlayOneShot(ProceduralSounds.ConsoleBeep, 0.24f);

        private AudioSource UiSound()
        {
            if (uiChimeSource == null)
            {
                uiChimeSource = gameObject.AddComponent<AudioSource>();
                uiChimeSource.playOnAwake = false;
                uiChimeSource.spatialBlend = 0f;
            }
            return uiChimeSource;
        }

        private static bool MissionOver => LabMission.Instance != null && MissionModel.IsOver(LabMission.Instance.Stage);

        private void Update()
        {
            ControlInput.Observe();
            PageTurn.Tick(Time.unscaledDeltaTime);
            bool intro = IsConnected && IntroSequence.IsPlaying;
            bool lobby = IsConnected && TeamLobby.IsOpen && !MissionOver;
            if (lobby != inLobby)
            {
                inLobby = lobby;
                if (lobby)
                {
                    LobbyHud.Begin();
                    PageTurn.Arrive();
                }
                else if (IsConnected && !MissionOver) PlayerCameraRig.SetCursorLocked(true); // el host ha dado la orden: a jugar
            }
            if (lobby && IsPlaying) PlayerCameraRig.SetCursorLocked(false);
            bool keypad = IsConnected && IsPlaying && !MissionOver && !intro && !lobby && KeypadHud.IsOpen;
            ControlInput.SetGameplayMenuOpen(IsConnected && (!IsPlaying || MissionOver || intro || keypad));
            var body = IsConnected ? session.Network.LocalClient?.PlayerObject : null;
            if (body != null && !played)
            {
                played = true;
                if (body.TryGetComponent(out PlayerCameraRig rig) && rig.PlayerCamera != null)
                    GraphicsPreferences.ApplyTo(rig.PlayerCamera);
            }
            if (lobby)
            {
                ControlInput.BlockGameplayThisFrame();
                return;
            }
            if (keypad)
            {
                ControlInput.BlockGameplayThisFrame(); // los números son cifras, no huecos de objetos
                KeypadHud.Tick(gameObject);
                return;
            }
            if (PageTurn.Leaving && !IsConnected) return;
            if (ControlInput.CancelPressed && !IsPlaying && !MissionOver)
            {
                ControlInput.BlockGameplayThisFrame();
                if (OptionsPanel.TryCancelDisplayConfirm()) return;
                if (pauseOptions) { pauseOptions = false; HudSkin.ResetFocus(1); }
                else if (page == Page.Host && HostSetupHud.Reading >= 0) HostSetupHud.CloseStory();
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
                if (OptionsPanel.TryCancelDisplayConfirm()) return;
                bool opening = IsPlaying;
                PlayerCameraRig.SetCursorLocked(!IsPlaying);
                ControlInput.SetGameplayMenuOpen(!IsPlaying);
                pauseForControllerDisconnect = pauseOptions = false;
                if (opening) { pauseBlend = 0f; HudSkin.ResetFocus(); }
            }
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) showDebug = !showDebug;
            if (IsPlaying && !MissionOver && !intro) RoleHud.ReadToggle(cachedRole);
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
            if (OptionsPanel.IsListening && Event.current.isMouse) Event.current.Use(); // ese clic es la tecla nueva
            if (!IsConnected)
            {
                DrawMenu();
            }
            else
            {
                if (Event.current.type == EventType.Repaint) NetworkSteamValve.DrawSteamVeil();
                DrawHud();
            }
            PageTurn.Draw();
            DrawFps();
        }

        // ---------------- Menú principal tétrico (sin cajas rígidas) ----------------

        private enum Page { Main, Host, Join, Options }

        private Page page;

        /// <summary>Solo para las capturas automáticas: abre una página o pestaña concreta sin ratón.</summary>
        public void ShowForCapture(string name)
        {
            connectBlend = pauseBlend = 1f;
            int at = name.IndexOf('@'); // «OptionsSound@3»: la pestaña con esa fila elegida
            if (at > 0)
            {
                ShowForCapture(name.Substring(0, at));
                OptionsPanel.FocusForCapture(int.Parse(name.Substring(at + 1)));
                return;
            }
            switch (name)
            {
                case "Pause": pauseOptions = false; return;
                case "OptionsGraphics": page = Page.Options; OptionsPanel.ShowTabForCapture(0); return;
                case "OptionsSound": page = Page.Options; OptionsPanel.ShowTabForCapture(1); return;
                case "OptionsControls": page = Page.Options; OptionsPanel.ShowTabForCapture(2); return;
                case "OptionsCredits": page = Page.Options; OptionsPanel.ShowTabForCapture(3); return;
                case "OptionsConfirm": page = Page.Options; OptionsPanel.ShowDisplayConfirmForCapture(); return;
                case "pauseOptions": pauseOptions = true; OptionsPanel.ShowTabForCapture(0); return;
            }
            if (System.Enum.TryParse(name, out Page p))
            {
                page = p;
                if (p == Page.Options) OptionsPanel.ShowTabForCapture(0);
                else if (p == Page.Host) HostSetupHud.Begin();
                else if (p == Page.Join) HudSkin.ResetFocus(4);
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
            InventoryHud.Wake(8f);
            FlashlightHud.Wake(8f);
        }

        /// <summary>Solo para las capturas automáticas: fuerza iconos de Teclado, Xbox o PlayStation (null = automático).</summary>
        public static void SetPreviewDeviceForCapture(ControlInput.DeviceKind? device) => InputPromptIcons.PreviewDevice = device;

        private void Go(Page next)
        {
            if (page == Page.Main && next != Page.Main) sourceMenuFocus = next == Page.Host ? 0 : next == Page.Join ? 1 : 2;
            page = page == next ? Page.Main : next;
            if (page == Page.Options) OptionsPanel.ResetFocus();
            else if (page == Page.Join) connectBlend = 0f;
            status = null;
            HudSkin.ResetFocus(page == Page.Join ? 4 : page == Page.Main ? sourceMenuFocus : 0);
            if (page == Page.Host) HostSetupHud.Begin();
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
            if (page == Page.Host)
            {
                var order = HostSetupHud.Draw(ref port, status, UiSound());
                if (PageTurn.Leaving) return;
                if (order == HostSetupHud.Command.Start)
                {
                    UiSound().PlayOneShot(ProceduralSounds.Thunk, 0.35f); // salta el interruptor
                    PageTurn.Leave(() => Connect(host: true));
                }
                else if (order == HostSetupHud.Command.Back) Go(Page.Main);
                return;
            }
            HudSkin.BeginMenu(page == Page.Options ? 0 : page == Page.Join ? 5 : 4);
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
            if (HudSkin.MenuItem(Next(), "Crear partida")) Go(Page.Host);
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
                float ch = HudSkin.S(466f);
                DrawConnect(new Rect(Mathf.Round(px + HudSkin.S(24f)), Mathf.Round(Mathf.Min(h * 0.36f, h - ch - HudSkin.S(60f))), Mathf.Round(pw), Mathf.Round(ch)));
            }
        }

        private void DrawConnect(Rect area)
        {
            if (Event.current.type == EventType.Repaint)
                connectBlend = Mathf.MoveTowards(connectBlend, 1f, Time.unscaledDeltaTime * 6.5f);

            float t = Mathf.SmoothStep(0f, 1f, connectBlend);
            var shifted = new Rect(area.x + (1f - t) * HudSkin.S(26f), area.y, area.width, area.height);

            // Cortina vertical atmosférica de arriba a abajo (cero bordes de caja) + hilo vertical ámbar difuminado.
            HudSkin.VerticalCurtain(shifted.x, shifted.width, t);
            HudSkin.FadeVerticalRect(new Rect(shifted.x, shifted.y, Mathf.Max(1.5f, HudSkin.S(2f)), shifted.height),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.42f * t));

            float pad = HudSkin.S(32f);
            float x = shifted.x + pad;
            float w = shifted.width - pad * 2f;
            float y = shifted.y + HudSkin.S(18f);

            // Cabecera en Special Elite con resplandor cálido suave.
            const string heading = "UNIRSE A UNA PARTIDA";
            HudSkin.GlowRect(new Rect(x - HudSkin.S(30f), y - HudSkin.S(10f), HudSkin.S(360f), HudSkin.S(60f)),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.08f * t));
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(36f)), heading,
                HudSkin.Label(28f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, t), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            y += HudSkin.S(38f);
            HudSkin.FadeRect(new Rect(x, y, w * 0.65f, 1f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.40f * t));
            y += HudSkin.S(14f);

            const string subtitle = "Introduce la dirección IP y el puerto de quien haya creado la partida.";
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(42f)), subtitle,
                HudSkin.Label(13f, new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, t), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));
            y += HudSkin.S(46f);

            if (ControlInput.IsGamepad)
            {
                HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(22f)), "Conecta un teclado para editar la IP o el puerto.",
                    HudSkin.Label(12f, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.90f * t), TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
                y += HudSkin.S(26f);
            }

            address = DrawUnderlinedField(x, ref y, w, "DIRECCIÓN IP", "field_address", address, t);
            y += HudSkin.S(16f);
            port = DrawUnderlinedField(x, ref y, w, "PUERTO", "field_port", port, t);
            y += HudSkin.S(26f);

            var connect = new Rect(x - HudSkin.S(8f), y, w, HudSkin.S(50f));
            if (HudSkin.MenuItem(connect, "Unirse")) Connect(host: false);
        }

        private bool Connect(bool host)
        {
            if (!ushort.TryParse(port, out ushort p) || p == 0)
            {
                status = "El puerto debe ser un número entre 1 y 65535.";
                return false;
            }
            bool ok = host ? session.StartHost(p) : session.StartClient(address.Trim(), p);
            status = host ? ok ? null : "No se pudo crear la partida: ¿el puerto está en uso?" : ok ? "Conectando..." : "No se pudo conectar.";
            return ok;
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
                cachedRole = null;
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
            local.TryGetComponent(out cachedRole);
        }

        // ---------------- HUD en partida (atmosférico, sin cajas rígidas) ----------------

        private void DrawHud()
        {
            bool repaint = Event.current.type == EventType.Repaint;
            if (inLobby)
            {
                var order = LobbyHud.Draw(session.Network.IsHost, UiSound());
                if (order == LobbyHud.Command.Start) LabMission.Instance.ServerCloseLobby();
                else if (order == LobbyHud.Command.Leave) session.Leave();
                return;
            }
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
            if (LabMission.Instance != null) DrawObjective(LabMission.Instance, downed);
            DrawSessionInfo(nm, identity);
            if (LabMission.Instance != null && local != null)
            {
                var rig = cachedCameraRig;
                ExtractionHud.Draw(LabMission.Instance, local.transform, rig != null && rig.PlayerCamera != null ? rig.PlayerCamera.transform : null);
            }

            if (!hidden)
            {
                if (motor != null) DrawStamina(motor);
                if (inventory != null) InventoryHud.Draw(inventory, IsPlaying);
                if (flashlight != null && flashlight.IsEquipped) FlashlightHud.Draw(flashlight, inventory != null ? inventory.CountOfKind(ItemKind.Battery) : 0, IsPlaying);
                RoleHud.Draw(downed ? null : cachedRole, cachedCameraRig != null ? cachedCameraRig.PlayerCamera : null);
                NoteHud.Draw();
                if (IsPlaying) KeypadHud.Draw();
                if (IsPlaying && !KeypadHud.IsOpen && !(ReadableNote.Open != null && ReadableNote.Open.IsMap)) DrawCrosshair(interactor);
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
                string text = isHost ? "Anfitrión" : "Invitado";
                if (!string.IsNullOrEmpty(name)) text += $"  ·  {name}";
                if (isServer) text += $"  ·  {count} {(count == 1 ? "jugador" : "jugadores")}";
                cachedSessionText = text;
            }
            float m = HudSkin.S(32f);
            HudSkin.Shadowed(new Rect(m, HudSkin.S(18f), HudSkin.S(520f), HudSkin.S(18f)), cachedSessionText, HudSkin.Label(12f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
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

        private void DrawObjective(LabMission mission, bool downed) => ObjectiveHud.Draw(mission, GetCachedObjective(mission), stageChangedAt, stepCompletedNotice, downed);

        private void DrawEnding(LabMission mission)
        {
            HudSkin.BeginMenu(1);
            bool won = mission.Stage == MissionStage.Completed;
            float since = Time.unscaledTime - stageChangedAt;
            if (EscapeSequence.Instance != null && EscapeSequence.Instance.HasFinished) since = Mathf.Min(since, EscapeSequence.Instance.SinceEnd);
            if (mission.Stage == MissionStage.Failed)
            {
                if (DefeatHud.Draw(since, mission.ElapsedSeconds, UiSound())) session.Leave();
                return;
            }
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
                HudSkin.Shadowed(new Rect(x, y - HudSkin.S(20f), w, HudSkin.S(16f)), "Sin aliento", HudSkin.Label(13f, warn, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }

            // La misma regla de marcas que el resto del HUD.
            var fill = motor.IsExhausted ? HudSkin.Danger : motor.Stamina01 < 0.25f ? HudSkin.Accent : HudSkin.Text;
            HudGauge.TickBar(new Rect(x, y - HudSkin.S(3f), w, h + HudSkin.S(3f)), motor.Stamina01, fill, 0.92f * alpha);
        }

        private void DrawCrosshair(PlayerInteractor interactor)
        {
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            string action = interactor != null ? interactor.Prompt : null;
            bool hasTarget = !string.IsNullOrEmpty(action);

            // Punto mínimo de mira, sin cajas ni adornos intrusivos.
            Crosshair.Draw(cx, cy, GraphicsPreferences.Crosshair, hasTarget);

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
            var c = messageIsInfo ? HudSkin.Accent : HudSkin.Danger;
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
