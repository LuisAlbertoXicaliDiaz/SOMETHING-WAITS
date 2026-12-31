using System.Collections;
using System.Collections.Generic;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Menú principal, pausa y HUD del prototipo (IMGUI).
    /// Menú principal: escena en vivo (<see cref="MenuStage"/>), tipografía Special Elite sin cajas.
    /// HUD: estilo limpio y atmosférico en IBM Plex Mono, con atenuación automática en calma;
    /// los avisos de peligro nunca se ocultan. Esc: pausa. F1: datos de depuración.
    /// </summary>
    public sealed class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private SessionService session;

        private string status;
        private static string carriedStatus; // sobrevive a la recarga de la escena
        private enum Pending { None, Room, Alone }
        private static Pending pendingHost; // lo que se abre en cuanto cargue el mapa elegido
        private bool played;
        private bool inLobby;
        private float stageChangedAt = float.NegativeInfinity;
        private string rejection;
        private float rejectionUntil;
        private bool messageIsInfo;
        private bool showDebug;
        private bool pauseForControllerDisconnect;
        private int sourceMenuFocus;
        private float pauseBlend, menuShade;

        // Atenuación automática del HUD (Alien: Isolation / GTFO).

        // Caché simple para no regenerar textos ni buscar componentes en cada fotograma.
        private MissionStage cachedObjectiveStage = (MissionStage)255;
        private int cachedObjectiveInside = -1, cachedObjectiveTotal = -1, cachedSystemsMask = -1, cachedSpecimensWaiting = -1;
        private int cachedGeneratorsRunning = -1, cachedGeneratorsRequired = -1, cachedCredentialsMask = -1, cachedFuses = -1;
        private CellClue cachedCell;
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

        // Cuánto cuesta cada bloque de la interfaz, para el Profiler y las pruebas de rendimiento.
        private static readonly ProfilerMarker
            MarkVapor = new("HUD.Vapor"), MarkPaso = new("HUD.PasoPagina"), MarkFps = new("HUD.Fps"),
            MarkSala = new("HUD.Sala"), MarkFinal = new("HUD.Final"), MarkIntro = new("HUD.Intro"), MarkPausa = new("HUD.Pausa"),
            MarkOscuro = new("HUD.Oscuro"), MarkEscondite = new("HUD.Escondite"), MarkSombra = new("HUD.Sombra"),
            MarkVida = new("HUD.Vida"), MarkDardo = new("HUD.Dardo"), MarkMision = new("HUD.Mision"), MarkEquipo = new("HUD.Equipo"),
            MarkExtraccion = new("HUD.Extraccion"), MarkResistencia = new("HUD.Resistencia"), MarkInventario = new("HUD.Inventario"),
            MarkLinterna = new("HUD.Linterna"), MarkHabilidad = new("HUD.Habilidad"), MarkNotas = new("HUD.Notas"),
            MarkTeclado = new("HUD.Teclado"), MarkMira = new("HUD.Mira"), MarkAviso = new("HUD.Aviso"), MarkCinta = new("HUD.Cinta"),
            MarkSubtitulos = new("HUD.Subtitulos"), MarkDepuracion = new("HUD.Depuracion");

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
            if (session != null) { session.SessionEnded += OnSessionEnded; session.RoomStarted += OnRoomStarted; }
            NetworkInteractable.LocalInteractionRejectedWithMessage += OnRejected;
            PlayerFeedback.LocalMessage += ShowMessage;
            PlayerFeedback.LocalInfo += ShowInfo;
            LabMission.StageChanged += OnStageChanged;
            status = carriedStatus;
            carriedStatus = null;
            LoadingScreen.Returning = DescribeReturn;
            LoadingScreen.Greet();

            BreathHud.Reset();
            FlashlightHud.Reset();
            InventoryHud.Reset();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            carriedStatus = null;
            pendingHost = Pending.None;
        }

        /// <summary>El mapa elegido no era el abierto: ya ha cargado, así que ahora sí se crea la partida.</summary>
        private IEnumerator Start()
        {
            if (pendingHost == Pending.None) yield break;
            var what = pendingHost;
            pendingHost = Pending.None;
            page = Page.Host;
            HostSetupHud.Begin();
            yield return null;
            if (!Host(what)) PageTurn.Arrive();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnInputDeviceChange;
            if (session != null) { session.SessionEnded -= OnSessionEnded; session.RoomStarted -= OnRoomStarted; }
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
            if (!played && !session.WasAccepted || !isActiveAndEnabled) return;
            session.AwaitsReload = true; // si va a volver, lo intentará la escena nueva
            StartCoroutine(ResetScene());
        }

        /// <summary>«Volviendo a la partida…» con el tiempo que queda, o null si no se está volviendo.</summary>
        private (string, float)? DescribeReturn()
        {
            if (session == null || !session.IsReturning) return null;
            if (session.WasAccepted && !session.AwaitsReload) return ("Entrando otra vez en la partida…", 1f);
            int left = session.ReturnSecondsLeft;
            if (left != returnSecond) { returnSecond = left; returnText = $"Se ha cortado la conexión. Volviendo a la partida… {left} s"; }
            return (returnText, left / (float)ReturnBook.Window);
        }

        private int returnSecond = -1;
        private string returnText;

        /// <summary>Justo antes de que despierte la escena nueva. Si otra carga ya se llevó este menú, no hay nada que quitar: un error aquí dejaría la carga a medias.</summary>
        private void RemoveMe()
        {
            if (this != null) Destroy(gameObject);
        }

        private IEnumerator ResetScene()
        {
            played = false;
            carriedStatus = status;
            while (session.Network.ShutdownInProgress) yield return null;
            yield return null;
            LoadingScreen.Travel(SceneManager.GetActiveScene().path, session.IsReturning ? MatchMaps.Current : (MatchMap?)null, "Volviendo al menú", RemoveMe);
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

            if (MissionModel.IsOver(stage)) DefeatHud.Begin();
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
            if (Cursor.lockState != CursorLockMode.Locked && Cursor.visible == ControlInput.IsGamepad) Cursor.visible = !ControlInput.IsGamepad; // con el mando, el puntero estorba
            PageTurn.Tick(Time.unscaledDeltaTime);
            // Un instante de margen: quien entra directo a una partida no llega a cargarla. Crear partida tiene su propia pantalla.
            bool menu = !IsConnected && pendingHost == Pending.None && !session.IsReturning && !LoadingScreen.IsTravelling && Time.timeSinceLevelLoad > 0.1f && !Application.isBatchMode;
            if (!menu || page != Page.Host) MenuStage.Show(menu);
            MenuStage.Lean(page == Page.Main ? 0f : 1f);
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
                else if (IsConnected && !MissionOver)
                {
                    PlayerCameraRig.SetCursorLocked(true); // el host ha dado la orden: a jugar
                    PageTurn.Arrive(); // y se entra desde la oscuridad
                }
            }
            if (lobby && IsPlaying) PlayerCameraRig.SetCursorLocked(false);
            bool keypad = IsConnected && IsPlaying && !MissionOver && !intro && !lobby && KeypadHud.IsOpen;
            bool tape = IsConnected && IsPlaying && !MissionOver && !intro && !lobby && TapeHud.IsOpen;
            ControlInput.SetGameplayMenuOpen(IsConnected && (!IsPlaying || MissionOver || intro || keypad || tape));
            var body = IsConnected ? session.Network.LocalClient?.PlayerObject : null;
            if (body != null && !played)
            {
                played = true;
                if (body.TryGetComponent(out PlayerCameraRig rig) && rig.PlayerCamera != null)
                    GraphicsPreferences.ApplyTo(rig.PlayerCamera);
            }
            if (Uncover(body != null, lobby || intro)) return;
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
            if (tape)
            {
                ControlInput.BlockGameplayThisFrame();
                TapeHud.Tick();
                return;
            }
            if (PageTurn.Leaving && !IsConnected) return;
            if (ControlInput.CancelPressed && !IsPlaying && !MissionOver)
            {
                ControlInput.BlockGameplayThisFrame();
                if (page != Page.Main || pauseOptions || IsConnected || session.Rooms.IsBusy) UiSounds.Back();
                if (OptionsPanel.TryCancelDisplayConfirm()) return;
                if (!IsConnected && session.Rooms.IsBusy) { session.Rooms.Cancel(); return; }
                if (!IsConnected && page == Page.Join && JoinRoomHud.StopWriting()) return;
                if (pauseOptions) { pauseOptions = false; HudSkin.ResetFocus(1); }
                // En partida sigue puesta la página desde la que se entró: volver a ella hacía un apagón y cerraba la sala.
                else if (IsConnected) { pauseForControllerDisconnect = false; PlayerCameraRig.SetCursorLocked(true); ControlInput.SetGameplayMenuOpen(false); }
                else if (page == Page.Host && HostSetupHud.Reading >= 0) HostSetupHud.CloseStory();
                else if (page != Page.Main) Go(Page.Main);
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
                if (opening) UiSounds.Choose(); else UiSounds.Back();
                PlayerCameraRig.SetCursorLocked(!IsPlaying);
                ControlInput.SetGameplayMenuOpen(!IsPlaying);
                pauseForControllerDisconnect = pauseOptions = false;
                if (opening) { pauseBlend = 0f; HudSkin.ResetFocus(); }
            }
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) showDebug = !showDebug;
            if (IsPlaying && !MissionOver && !intro) RoleHud.ReadToggle(cachedRole);
        }

        private float bodySince = -1f;

        /// <summary>Quita la pantalla de carga cuando ya hay algo detrás. Devuelve si todavía tapa.</summary>
        private bool Uncover(bool hasBody, bool showing)
        {
            float now = Time.unscaledTime;
            if (!hasBody) bodySince = -1f;
            else if (bodySince < 0f) bodySince = now;
            if (session.IsReturning && LoadingScreen.CanCancel && ControlInput.CancelPressed) session.Leave();
            if (!LoadingScreen.Covers || LoadingScreen.IsTravelling) return LoadingScreen.IsTravelling;
            bool ready = IsConnected ? hasBody && (showing || now - bodySince > 0.5f)
                : pendingHost == Pending.None && !session.IsReturning && session.Rooms.State != RoomState.Creating && (MenuStage.Current != null || MenuStage.IsMissing || (page == Page.Host || Application.isBatchMode) && Time.timeSinceLevelLoad > 1.5f);
            if (ready) LoadingScreen.Close();
            else if (LoadingScreen.CanCancel && ControlInput.CancelPressed) session.Leave();
            return !ready;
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
            // La carga ya estaba abierta cuando nació este menú y Unity lo dejaría encima de ella: al volver a la partida no se pinta nada hasta que se quita.
            if (session.IsReturning || IsConnected && LoadingScreen.Covers) return;
            if (OptionsPanel.IsListening && Event.current.isMouse) Event.current.Use(); // ese clic es la tecla nueva
            if (!IsConnected)
            {
                DrawMenu();
            }
            else
            {
                if (Event.current.type == EventType.Repaint)
                    using (MarkVapor.Auto()) NetworkSteamValve.DrawSteamVeil();
                DrawHud();
                if (!inLobby && !(pauseOptions && !IsPlaying) && !ThreatSense.IsScaring && Event.current.type == EventType.Repaint) PhraseWheel.Draw(VoiceHud.Draw());
            }
            using (MarkPaso.Auto()) PageTurn.Draw();
            DrawFps();
        }

        // ---------------- Menú principal tétrico (sin cajas rígidas) ----------------

        private enum Page { Main, Host, Join, Options }

        private Page page;

        /// <summary>Solo para las capturas automáticas: abre una página o pestaña concreta sin ratón.</summary>
        public void ShowForCapture(string name)
        {
            pauseBlend = 1f;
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
                else if (p == Page.Join) JoinRoomHud.Begin();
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

        /// <summary>«Crear partida» ocupa toda la pantalla: se llega y se vuelve con un apagón corto. Lo demás se abre al lado.</summary>
        private void Go(Page next)
        {
            if (next == Page.Main) UiSounds.Back();
            if (page is Page.Host or Page.Join || next is Page.Host or Page.Join) PageTurn.Flip(() => Open(next));
            else Open(next);
        }

        private void Open(Page next)
        {
            if (page == Page.Main && next != Page.Main) sourceMenuFocus = next == Page.Host ? 0 : next == Page.Join ? 1 : 2;
            page = page == next ? Page.Main : next;
            if (page != Page.Main) MenuStage.Clap(1);
            if (page == Page.Options) OptionsPanel.ResetFocus();
            status = null;
            HudSkin.ResetFocus(page == Page.Main ? sourceMenuFocus : 0);
            if (!IsConnected) session.Rooms.Cancel(); // un error de antes no se queda en la pantalla siguiente; en partida cerraría la sala y su voz
            if (page == Page.Host) HostSetupHud.Begin();
            else if (page == Page.Join) JoinRoomHud.Begin();
            GUI.FocusControl(null);
        }

        /// <summary>Detrás del menú está la escena en vivo (<see cref="MenuStage"/>); si no carga, la imagen fija de antes.</summary>
        private void DrawMenuBackdrop(float w, float h, out float lightPower, out float glitch)
        {
            bool live = MenuStage.Current != null;
            lightPower = live ? MenuStage.Power : 1f;
            glitch = live && !AccessibilityPreferences.ReduceFlicker && lightPower < 0.55f ? 1f - lightPower : 0f;
            if (!live)
            {
                // Mientras llega la escena, negro: la imagen de antes asomaba al abrir el juego (usuario, 2026-12-24).
                HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.004f, 0.005f, 0.006f, 1f));
                var bg = MenuStage.IsMissing ? HudSkin.MenuBackdrop : null;
                if (bg != null) GUI.DrawTexture(new Rect(0f, 0f, w, h), bg, ScaleMode.ScaleAndCrop);
            }

            // La columna del menú se lee sobre la sombra; con un panel abierto, la sombra llega más lejos.
            menuShade = Mathf.MoveTowards(menuShade, page == Page.Main ? 0f : 1f, Event.current.type == EventType.Repaint ? Time.unscaledDeltaTime * 3f : 0f);
            float shade = Mathf.SmoothStep(0f, 1f, menuShade);
            HudSkin.FadeRect(new Rect(0, 0, w * Mathf.Lerp(0.56f, 1.15f, shade), h), new Color(0.004f, 0.006f, 0.008f, Mathf.Lerp(0.90f, 0.95f, shade)));
            HudSkin.FadeBottomRect(new Rect(0, h * 0.78f, w, h * 0.22f), new Color(0.004f, 0.006f, 0.007f, 0.70f));
        }

        private void DrawMenu()
        {
            if (pendingHost != Pending.None) return; // cargando el mapa elegido
            if (page == Page.Host)
            {
                var rooms = session.Rooms;
                bool failed = rooms.State == RoomState.Failed;
                var (what, fix) = RoomFlow.Explain(rooms.Error);
                var order = HostSetupHud.Draw(failed ? what + " " + fix : status, rooms.State == RoomState.Creating, failed, UiSound());
                if (PageTurn.Leaving) return;
                if (order is HostSetupHud.Command.Start or HostSetupHud.Command.Alone)
                {
                    var how = order == HostSetupHud.Command.Start ? Pending.Room : Pending.Alone;
                    UiSound().PlayOneShot(ProceduralSounds.Thunk, 0.35f); // salta el interruptor
                    if (how == Pending.Room && MatchMaps.Current == MatchSetup.Map) Host(how); // se queda a la vista hasta que haya sala
                    else PageTurn.Leave(() => Host(how));
                }
                else if (order == HostSetupHud.Command.Back) Go(Page.Main);
                return;
            }
            float w = Screen.width, h = Screen.height;
            if (page == Page.Join)
            {
                DrawMenuBackdrop(w, h, out _, out _);
                HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.004f, 0.006f, 0.008f, 0.45f));
                var rooms = session.Rooms;
                var order = JoinRoomHud.Draw(rooms.State, rooms.Error, UiSound());
                if (JoinRoomHud.Changed) { JoinRoomHud.Changed = false; if (rooms.State == RoomState.Failed) rooms.Cancel(); }
                if (PageTurn.Leaving) return;
                if (order == JoinRoomHud.Command.Join) rooms.Join(JoinRoomHud.Code);
                else if (order == JoinRoomHud.Command.Cancel) rooms.Cancel();
                else if (order == JoinRoomHud.Command.Back) Go(Page.Main);
                return;
            }
            HudSkin.BeginMenu(page == Page.Options ? 0 : 4);
            DrawMenuBackdrop(w, h, out float lightPower, out float glitch);

            float x = HudSkin.S(112f), column = HudSkin.S(380f), y = h * 0.16f;

            // El rótulo ya es enorme: no crece con el tamaño de letra, o invadiría los paneles.
            // Título desgastado en Special Elite con luz que sigue a la del farol.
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
            if (HudSkin.MenuItem(Next(), "Unirse a una partida")) Go(Page.Join);
            if (HudSkin.MenuItem(Next(), "Opciones", page == Page.Options)) Go(Page.Options);
            if (HudSkin.MenuItem(Next(), "Salir del juego")) Quit();

            if (!string.IsNullOrEmpty(status))
                HudSkin.Shadowed(new Rect(x, y + HudSkin.S(18f), w * 0.42f, HudSkin.S(28f)), status,
                    HudSkin.Label(16f, HudSkin.Accent, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));

            // Pie limpio sin cajas: versión e iconos nítidos.
            float footerY = h - HudSkin.S(78f);
            HudSkin.Shadowed(new Rect(x, footerY, HudSkin.S(240f), HudSkin.S(22f)), "Beta 2.0",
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
        }

        /// <summary>Abre la partida, con sala o a solas. Si el mapa elegido no es el abierto, primero se carga.</summary>
        private bool Host(Pending how)
        {
            status = null;
            if (MatchMaps.Current != MatchSetup.Map)
            {
                pendingHost = how;
                LoadingScreen.Travel(MatchMaps.SceneOf(MatchSetup.Map), MatchSetup.Map, "Reuniendo al equipo", RemoveMe);
                return true;
            }
            if (how == Pending.Room) return session.Rooms.Create();
            session.Rooms.Cancel();
            bool ok = session.StartAlone();
            if (!ok) status = "No se pudo abrir la partida. Vuelve a intentarlo.";
            return ok;
        }

        /// <summary>Solo para pruebas y capturas: el botón de «Crear partida».</summary>
        public bool HostForTests(bool room) => Host(room ? Pending.Room : Pending.Alone);

        /// <summary>La sala ya está y la red ha arrancado: quien se une espera tapado hasta recibir la partida.</summary>
        private void OnRoomStarted(bool host)
        {
            if (!host) LoadingScreen.Follow(session.Network, sameMap: session.IsReturning);
        }

        private static int dartedSecond = int.MinValue;
        private static string dartedText;

        /// <summary>Le han dado con un dardo: velo oscuro y cuenta atrás.</summary>
        private static void DrawDarted(float seconds)
        {
            float pulse = 0.55f + 0.1f * Mathf.Sin(Time.unscaledTime * 2.2f);
            HudSkin.Rect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, pulse));
            HudSkin.Shadowed(new Rect(0f, Screen.height * 0.42f, Screen.width, HudSkin.S(40f)), "Te han dado con un dardo",
                HudSkin.Label(26f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.Display));
            int left = Mathf.CeilToInt(seconds);
            if (left != dartedSecond) { dartedSecond = left; dartedText = $"No puedes moverte · {left} s"; }
            HudSkin.Shadowed(new Rect(0f, Screen.height * 0.42f + HudSkin.S(42f), Screen.width, HudSkin.S(24f)), dartedText,
                HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleCenter, HudSkin.Weight.Regular));
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private float fps, cpuMs, gpuMs, fpsTextAt;
        private string fpsText;
        private readonly FrameTiming[] frameTiming = new FrameTiming[1];

        /// <summary>FPS y, si el equipo lo dice, lo que tardan el procesador (sin esperar a presentar) y la gráfica.</summary>
        private void DrawFps()
        {
            if (!GraphicsPreferences.ShowFps || Event.current.type != EventType.Repaint) return;
            using var mark = MarkFps.Auto();
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.06f);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, frameTiming) > 0)
            {
                var t = frameTiming[0];
                cpuMs = Smooth(cpuMs, System.Math.Max(t.cpuMainThreadFrameTime - t.cpuMainThreadPresentWaitTime, t.cpuRenderThreadFrameTime));
                gpuMs = Smooth(gpuMs, t.gpuFrameTime);
            }
            if (fpsText == null || Time.unscaledTime >= fpsTextAt)
            {
                fpsTextAt = Time.unscaledTime + 0.25f;
                fpsText = $"{Mathf.RoundToInt(fps)} FPS";
                if (cpuMs > 0f) fpsText += $" · CPU {Mathf.RoundToInt(cpuMs)} ms";
                if (gpuMs > 0f) fpsText += $" · GPU {Mathf.RoundToInt(gpuMs)} ms";
            }
            HudSkin.Shadowed(new Rect(0, HudSkin.S(14f), Screen.width - HudSkin.S(22f), HudSkin.S(20f)), fpsText, HudSkin.Label(13f, HudSkin.TextDim, TextAnchor.MiddleRight, HudSkin.Weight.Medium));
        }

        private static float Smooth(float current, double sample) =>
            sample <= 0.0001 ? current : current <= 0f ? (float)sample : Mathf.Lerp(current, (float)sample, 0.06f);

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
                LobbyHud.Command order;
                using (MarkSala.Auto()) order = LobbyHud.Draw(session.Network.IsHost, UiSound(), session.Rooms.Code);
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
                using (MarkFinal.Auto())
                {
                    if (EscapeHud.Draw()) return;
                    DrawEnding(LabMission.Instance);
                }
                return;
            }
            bool introShown;
            using (MarkIntro.Auto()) introShown = IntroHud.Draw();
            if (introShown)
            {
                if (!IsPlaying) DrawPause();
                return;
            }
            if (!IsPlaying && !repaint)
            {
                if (!ThreatSense.IsScaring) DrawPause(); // durante un susto no se dibuja: tampoco se puede pulsar
                return;
            }
            if (ThreatSense.Blackout > 0f)
                using (MarkOscuro.Auto()) HudSkin.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, ThreatSense.Blackout));
            if (ThreatSense.IsScaring) return;

            if (vitals != null && vitals.IsDead)
            {
                using (MarkVida.Auto()) VitalsHud.Draw(local, crouched: false);
                if (LabMission.Instance != null) DrawObjective(LabMission.Instance, downed: true);
                if (!IsPlaying) DrawPause();
                return;
            }

            bool hidden = local != null && HidingSpot.Of(local.OwnerClientId) != null;
            bool flashlightOn = flashlight != null && flashlight.IsEquipped && flashlight.IsOn && flashlight.Charge01 > 0f;
            bool downed = vitals != null && vitals.IsDowned;

            if (cachedHiding != null)
                using (MarkEscondite.Auto()) HidingHud.Draw(cachedHiding.Spot != null ? cachedHiding.Spot : cachedHiding.Moving, cachedHiding.Depth, flashlightOn);

            if (!hidden)
            {
                // Base oscura muy suave en el borde inferior para que el HUD flote limpio sin cajas.
                using (MarkSombra.Auto()) HudSkin.FadeBottomRect(new Rect(0, Screen.height - HudSkin.S(175f), Screen.width, HudSkin.S(175f)), new Color(0.005f, 0.007f, 0.009f, 0.58f));
            }

            using (MarkVida.Auto()) VitalsHud.Draw(local, crouched: !hidden && motor != null && motor.IsCrouching);
            if (vitals != null && vitals.IsDarted && !vitals.IsDowned)
                using (MarkDardo.Auto()) DrawDarted(vitals.DartedSeconds);
            if (LabMission.Instance != null) DrawObjective(LabMission.Instance, downed);
            using (MarkEquipo.Auto()) DrawSessionInfo(nm, identity);
            if (LabMission.Instance != null && local != null)
            {
                using var mark = MarkExtraccion.Auto();
                var rig = cachedCameraRig;
                ExtractionHud.Draw(LabMission.Instance, local.transform, rig != null && rig.PlayerCamera != null ? rig.PlayerCamera.transform : null);
            }

            if (!hidden)
            {
                if (motor != null)
                    using (MarkResistencia.Auto()) BreathHud.Draw(motor);
                if (inventory != null)
                    using (MarkInventario.Auto()) InventoryHud.Draw(inventory, IsPlaying);
                if (flashlight != null && flashlight.IsEquipped)
                    using (MarkLinterna.Auto()) FlashlightHud.Draw(flashlight, inventory != null ? inventory.CountOfKind(ItemKind.Battery) : 0, IsPlaying);
                using (MarkHabilidad.Auto()) RoleHud.Draw(downed ? null : cachedRole, cachedCameraRig != null ? cachedCameraRig.PlayerCamera : null);
                using (MarkNotas.Auto()) NoteHud.Draw();
                if (IsPlaying)
                    using (MarkTeclado.Auto()) KeypadHud.Draw();
                if (IsPlaying && !KeypadHud.IsOpen && !(ReadableNote.Open != null && ReadableNote.Open.IsMap))
                    using (MarkMira.Auto()) DrawCrosshair(interactor);
            }
            else if (IsPlaying)
            {
                using (MarkAviso.Auto()) DrawRejectionOnly();
            }

            if (IsPlaying)
                using (MarkCinta.Auto()) TapeHud.Draw();
            using (MarkSubtitulos.Auto()) SoundSubtitlesHud.Draw();

            if (showDebug && motor != null)
                using (MarkDepuracion.Auto()) DrawDebug(motor);
            if (!IsPlaying) DrawPause();
        }

        private void DrawSessionInfo(NetworkManager nm, PlayerIdentity identity)
        {
            bool isHost = nm.IsHost;
            bool isServer = nm.IsServer;
            string name = HudNames.Of(identity);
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
            int mask = 0, waiting = 0;
            if (stage == MissionStage.RestoreSystems && mission.Systems != null)
            {
                for (int i = 0; i < mission.Systems.Length && i < 30; i++)
                    if (mission.Systems[i] != null && mission.Systems[i].IsActivated) mask |= 1 << i;
            }
            if (stage == MissionStage.CollectSpecimens)
            {
                mask = mission.SpecimenMask;
                // Una más: el aviso del centro lo ve todo el equipo, la haya cogido quien la haya cogido.
                if (stage == cachedObjectiveStage && (mask | 1 << 8) != (cachedSystemsMask | 1 << 8)) { stageChangedAt = Time.unscaledTime; stepCompletedNotice = false; }
                if (mission.SignalFound) mask |= 1 << 8;
                foreach (var s in mission.Specimens) if (s != null && s.IsWaiting) waiting++;
            }
            if (stage == MissionStage.ActivateGenerators && mission.HuntsSpecimens)
                for (int i = 0; i < mission.GeneratorCandidates.Length && i < 31; i++) // el objetivo dice cuáles faltan
                    if (mission.GeneratorCandidates[i] != null && mission.GeneratorCandidates[i].IsPowered) mask |= 1 << i;
            int fuses = mission.Generator != null ? mission.Generator.FusesPlaced : 0;
            // Alguien ha dado con la celda, o su llave: es noticia para todos.
            if (stage == MissionStage.FindCredentials && stage == cachedObjectiveStage && mission.Cell != cachedCell) { stageChangedAt = Time.unscaledTime; stepCompletedNotice = false; }
            if (stage == cachedObjectiveStage &&
                mission.PlayersInside == cachedObjectiveInside &&
                mission.PlayersTotal == cachedObjectiveTotal &&
                mask == cachedSystemsMask &&
                waiting == cachedSpecimensWaiting &&
                mission.GeneratorsRunning == cachedGeneratorsRunning &&
                mission.GeneratorsRequired == cachedGeneratorsRequired &&
                mission.CredentialsMask == cachedCredentialsMask &&
                mission.Cell == cachedCell && fuses == cachedFuses)
                return cachedObjectiveText;

            cachedObjectiveStage = stage;
            cachedObjectiveInside = mission.PlayersInside;
            cachedObjectiveTotal = mission.PlayersTotal;
            cachedSystemsMask = mask;
            cachedSpecimensWaiting = waiting;
            cachedGeneratorsRunning = mission.GeneratorsRunning;
            cachedGeneratorsRequired = mission.GeneratorsRequired;
            cachedCredentialsMask = mission.CredentialsMask;
            cachedCell = mission.Cell;
            cachedFuses = fuses;
            cachedObjectiveText = mission.Objective;
            return cachedObjectiveText;
        }

        private void DrawObjective(LabMission mission, bool downed)
        {
            using var mark = MarkMision.Auto();
            ObjectiveHud.Draw(mission, GetCachedObjective(mission), stageChangedAt, stepCompletedNotice, downed);
        }

        private void DrawEnding(LabMission mission)
        {
            HudSkin.BeginMenu(1);
            float since = Time.unscaledTime - stageChangedAt;
            if (EscapeSequence.Instance != null && EscapeSequence.Instance.HasFinished) since = Mathf.Min(since, EscapeSequence.Instance.SinceEnd);
            bool leave = mission.Stage == MissionStage.Completed ? ReturnHud.Draw(since, mission.ElapsedSeconds, UiSound()) : DefeatHud.Draw(since, mission.ElapsedSeconds, UiSound());
            if (leave) session.Leave();
        }

        private void DrawCrosshair(PlayerInteractor interactor)
        {
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            string action = interactor != null ? interactor.Prompt : null;
            bool hasTarget = !string.IsNullOrEmpty(action);
            HoldHud.Draw(cachedLocal, interactor, messageIsInfo ? 0f : Mathf.Clamp01(rejectionUntil - Time.unscaledTime));

            bool own = HoldHud.Bottom > 0f || hasTarget && HoldHud.Covers(interactor.Target);

            // Punto mínimo de mira, sin cajas ni adornos intrusivos.
            Crosshair.Draw(cx, cy, GraphicsPreferences.Crosshair, hasTarget);

            if (hasTarget && !own)
            {
                // Sin caja dura: solo una franja difuminada muy sutil detrás del icono nítido + texto.
                var style = HudSkin.Label(16f, HudSkin.Text, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
                float textW = HudMeasure.Width(action, style);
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

            if (!own || interactor == null || interactor.Target is not CellPadlock) DrawRejectionOnly(HoldHud.Bottom); // el candado ya dice qué le falta
        }

        private void DrawRejectionOnly(float under = 0f)
        {
            if (string.IsNullOrEmpty(rejection) || Time.unscaledTime >= rejectionUntil) return;
            float a = Mathf.Clamp01((rejectionUntil - Time.unscaledTime) / 0.45f);
            var c = messageIsInfo ? HudSkin.Accent : HudSkin.Danger;
            c.a = a;
            float cy = Screen.height * 0.5f;
            HudSkin.Shadowed(new Rect(0, under > 0f ? under + HudSkin.S(6f) : cy + HudSkin.S(80f), Screen.width, HudSkin.S(26f)), rejection, HudSkin.Label(16f, c, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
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
            using var mark = MarkPausa.Auto();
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
