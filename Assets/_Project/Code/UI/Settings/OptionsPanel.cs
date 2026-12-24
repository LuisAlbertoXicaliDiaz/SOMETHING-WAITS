using System;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Panel dinámico de Opciones (Gráficos, Sonido y Controles) usado en el menú principal y en la pausa.
    /// Agrupado por secciones, con descripción del ajuste elegido, desplazamiento automático con mando,
    /// restablecimiento por pestaña y confirmación de resolución/pantalla con vuelta atrás a los 15 s.
    /// </summary>
    internal static class OptionsPanel
    {
        private static readonly string[] Tabs = { "Gráficos", "Sonido", "Controles" };
        private static readonly string[] WasdIcons = { "keyboard_w_outline", "keyboard_a_outline", "keyboard_s_outline", "keyboard_d_outline" };
        private static readonly string[] QualityLabels = { "Bajo", "Medio", "Alto", "Personalizado" };
        private static readonly string[] ShadowLabels = { "Bajas", "Medias", "Altas" };
        private static readonly string[] AntiAliasingLabels = { "No", "FXAA", "SMAA" };
        private static readonly string[] EffectsLabels = { "Bajos", "Medios", "Altos" };
        private static readonly string[] WindowLabels = { "Completa sin bordes", "Completa", "Ventana" };
        private static readonly string[] TextSizeLabels = { "Normal", "Grande", "Muy grande" };

        private static readonly (string Label, string Action, string SecondaryAction, string Description)[] BindingRows =
        {
            ("Moverse", "Move", null, "Desplaza al personaje por los pasillos del laboratorio."),
            ("Mirar", "Look", null, "Gira la cámara en primera persona."),
            ("Correr", "Sprint", null, "Aumenta la velocidad consumiendo resistencia y generando más ruido."),
            ("Agacharse", "Crouch", null, "Reduce el ruido de tus pasos y te hace menos visible."),
            ("Usar, recoger y esconderse", "Interact", null, "Abre puertas, recoge objetos, activa consolas y entra o sale de escondites."),
            ("Linterna", "Flashlight", null, "Enciende o apaga la linterna. Apágala en escondites para no delatarte."),
            ("Cambiar batería", "Battery", null, "Recarga la linterna usando una pila de repuesto de tu inventario."),
            ("Usar objeto elegido", "UseSelected", null, "Usa el objeto seleccionado actualmente en la barra de inventario."),
            ("Cambiar hueco", "Previous", "Next", "Alterna entre los huecos del inventario."),
            ("Soltar objeto", "Drop", null, "Deja en el suelo el objeto que llevas seleccionado."),
            ("Habilidad del personaje", "Ability", null, "Usa la habilidad de tu rol. En la sala previa, «Leer historia» explica la de cada uno."),
            ("Pausa", "Pause", null, "Abre o cierra el menú de pausa (la partida sigue en marcha)."),
        };

        private static int tab;
        private static int resolution = -1;
        private static int window = -1;
        private static int focusIndex, controlIndex, navFrame = -1;
        private static int submitFrame = -1;
        private static int pendingHorizontal;
        private static bool pendingRepeat, inputPass;
        private static HeldDirection vertical, horizontal;

        // Animaciones suaves y desplazamiento vertical.
        private static float openBlend, tabSlide;
        private static float scrollY, targetScrollY, lastContentHeight, lastViewportHeight;
        private static float focusedRowTop, focusedRowBottom;
        private static bool hasFocusedRow, scrollToFocused;
        private static bool draggingScrollbar;
        private static float scrollbarDragOffset;
        private static string activeDescription = string.Empty;
        private static readonly float[] RowBlend = new float[32];

        // Confirmación de cambio de resolución / modo de pantalla (15 s).
        private static DisplayConfirmModel displayConfirm;
        private static int confirmFocus; // 0 = Confirmar, 1 = Revertir

        public static bool IsConfirmingDisplay => displayConfirm.IsPending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInputState()
        {
            focusIndex = controlIndex = 0;
            navFrame = submitFrame = -1;
            pendingHorizontal = 0;
            pendingRepeat = inputPass = false;
            vertical.Reset();
            horizontal.Reset();
            openBlend = tabSlide = 0f;
            scrollY = targetScrollY = lastContentHeight = lastViewportHeight = 0f;
            focusedRowTop = focusedRowBottom = 0f;
            hasFocusedRow = scrollToFocused = draggingScrollbar = false;
            scrollbarDragOffset = 0f;
            activeDescription = string.Empty;
            Array.Clear(RowBlend, 0, RowBlend.Length);
            displayConfirm.Reset();
            confirmFocus = 0;
            resolution = window = -1;
        }

        /// <summary>Primera pestaña y primera fila. La pulsación que abrió el panel no cuenta como aceptar dentro de él.</summary>
        public static void ResetFocus()
        {
            focusIndex = 0;
            pendingHorizontal = 0;
            tab = 0;
            tabSlide = 0f;
            openBlend = 0f;
            scrollY = targetScrollY = 0f;
            scrollToFocused = draggingScrollbar = false;
            submitFrame = Time.frameCount;
            activeDescription = string.Empty;
        }

        /// <summary>Cancela el diálogo de confirmación de pantalla (Esc/B/○) y revierte el cambio.</summary>
        public static bool TryCancelDisplayConfirm()
        {
            if (!displayConfirm.Cancel()) return false;
            RevertDisplay();
            return true;
        }

        /// <summary>Solo para capturas automáticas: abre una pestaña concreta sin ratón.</summary>
        public static void ShowTabForCapture(int tabIndex)
        {
            tab = Mathf.Clamp(tabIndex, 0, Tabs.Length - 1);
            tabSlide = tab;
            openBlend = 1f;
            focusIndex = 0;
            scrollY = targetScrollY = 0f;
            displayConfirm.Reset();
        }

        /// <summary>Solo para capturas automáticas: muestra el aviso de confirmación de pantalla.</summary>
        public static void ShowDisplayConfirmForCapture()
        {
            tab = 0;
            tabSlide = 0f;
            openBlend = 1f;
            displayConfirm.Begin(Screen.width, Screen.height, Screen.fullScreenMode, Mathf.Max(0, resolution), Mathf.Max(0, window));
            confirmFocus = 0;
        }

        public static void Draw(Rect area)
        {
            if (Event.current.type == EventType.Repaint)
            {
                float dt = Time.unscaledDeltaTime;
                openBlend = Mathf.MoveTowards(openBlend, 1f, dt * 6.5f);
                tabSlide = Mathf.Lerp(tabSlide, tab, 1f - Mathf.Exp(-14f * dt));
                if (displayConfirm.Tick(dt)) RevertDisplay();
            }

            // Mando y teclado se leen una vez por fotograma y solo al pintar: nunca durante Layout.
            inputPass = Event.current.type == EventType.Repaint && navFrame != Time.frameCount;
            if (inputPass)
            {
                if (displayConfirm.IsPending) ReadConfirmNavigation();
                else ReadNavigation();
            }

            // Entrada dinámica: leve deslizamiento desde la derecha + fundido suave (redondeado a píxel para máxima nitidez).
            float slideOffset = Mathf.Round((1f - Mathf.SmoothStep(0f, 1f, openBlend)) * HudSkin.S(24f));
            var shifted = new Rect(Mathf.Round(area.x + slideOffset), Mathf.Round(area.y), Mathf.Round(area.width), Mathf.Round(area.height));
            float alpha = Mathf.SmoothStep(0f, 1f, openBlend);

            // Cortina atmosférica vertical de arriba a abajo (cero bordes de caja) + hilo vertical ámbar difuminado.
            HudSkin.VerticalCurtain(shifted.x, shifted.width, alpha);
            HudSkin.FadeVerticalRect(new Rect(shifted.x, shifted.y, Mathf.Max(1.5f, HudSkin.S(2f)), shifted.height),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.38f * alpha));

            float pad = Mathf.Round(HudSkin.S(36f));
            float x = shifted.x + pad;
            float w = shifted.width - pad * 2f;
            float y = shifted.y + Mathf.Round(HudSkin.S(16f));

            // Cabecera en Special Elite + pestañas con barra deslizante suave.
            HudSkin.Shadowed(new Rect(x, y, w, HudSkin.S(38f)), "OPCIONES",
                HudSkin.Label(32f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, alpha), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            y += Mathf.Round(HudSkin.S(46f));

            bool showGamepadTabs = ControlInput.IsGamepad || InputPromptIcons.PreviewDevice is ControlInput.DeviceKind.Xbox or ControlInput.DeviceKind.PlayStation;
            float hintW = showGamepadTabs ? Mathf.Round(HudSkin.S(52f)) : 0f;
            float tabH = Mathf.Round(HudSkin.S(44f));
            if (showGamepadTabs)
            {
                float iconS = Mathf.Round(HudSkin.S(36f));
                var hintTint = new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.92f * alpha);
                InputPromptIcons.Draw(new Rect(x, Mathf.Round(y + (tabH - iconS) * 0.5f), iconS, iconS), "Previous", hintTint);
                InputPromptIcons.Draw(new Rect(x + w - iconS, Mathf.Round(y + (tabH - iconS) * 0.5f), iconS, iconS), "Next", hintTint);
            }

            float tw = Mathf.Round((w - hintW * 2f) / Tabs.Length);
            HudSkin.FadeRect(new Rect(x + hintW, y + tabH, w - hintW * 2f, 1f), new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.18f * alpha));
            for (int i = 0; i < Tabs.Length; i++)
            {
                var r = new Rect(x + hintW + i * tw, y, tw, tabH);
                bool on = i == tab;
                bool over = !displayConfirm.IsPending && r.Contains(Event.current.mousePosition);
                var c = on ? HudSkin.Accent : over ? HudSkin.Text : HudSkin.TextDim;
                c.a *= alpha;
                if (on) HudSkin.GlowRect(new Rect(r.x - HudSkin.S(8f), r.y, tw * 0.75f, tabH + HudSkin.S(6f)), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.10f * alpha));
                HudSkin.Shadowed(r, Tabs[i], HudSkin.Label(18f, c, TextAnchor.MiddleLeft, on ? HudSkin.Weight.SemiBold : HudSkin.Weight.Medium));
                if (!displayConfirm.IsPending && GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    SwitchTab(i);
                    ControlInput.BlockGameplayThisFrame();
                }
            }
            // Subrayado deslizante bajo la pestaña activa.
            float activeX = x + hintW + tabSlide * tw;
            HudSkin.FadeRect(new Rect(activeX, y + tabH - 1f, tw * 0.72f, 2f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.92f * alpha));

            y += tabH + Mathf.Round(HudSkin.S(16f));

            // Pie fijo para la descripción breve del ajuste seleccionado.
            float descH = Mathf.Round(HudSkin.TS(64f));
            float viewH = Mathf.Round(Mathf.Max(HudSkin.S(140f), shifted.yMax - y - descH - HudSkin.S(10f)));
            lastViewportHeight = viewH;

            // Desplazamiento con rueda del ratón dentro del área visible y con el stick derecho en mando.
            var viewRect = new Rect(x, y, w, viewH);
            float maxS = Mathf.Max(0f, lastContentHeight - viewH);
            if (!displayConfirm.IsPending && Event.current.type == EventType.ScrollWheel && viewRect.Contains(Event.current.mousePosition))
            {
                targetScrollY = Mathf.Clamp(targetScrollY + Event.current.delta.y * HudSkin.S(44f), 0f, maxS);
                scrollToFocused = false;
                Event.current.Use();
            }
            if (!displayConfirm.IsPending && Event.current.type == EventType.Repaint && ControlInput.IsGamepad && maxS > 0.5f)
            {
                var gamepad = Gamepad.current;
                float rightY = gamepad != null ? gamepad.rightStick.ReadValue().y : 0f;
                if (Mathf.Abs(rightY) > 0.25f)
                {
                    targetScrollY = Mathf.Clamp(targetScrollY - rightY * HudSkin.S(540f) * Time.unscaledDeltaTime, 0f, maxS);
                    scrollToFocused = false;
                }
            }

            // Barra de desplazamiento interactiva a la derecha (se puede hacer clic y arrastrar con el ratón).
            float scrollbarReserve = maxS > 2f ? Mathf.Round(HudSkin.S(24f)) : Mathf.Round(HudSkin.S(10f));
            if (!displayConfirm.IsPending && maxS > 2f)
                HandleScrollbarInput(viewRect, viewH, maxS);

            targetScrollY = Mathf.Clamp(targetScrollY, 0f, maxS);
            if (Event.current.type == EventType.Repaint)
                scrollY = draggingScrollbar ? targetScrollY : Mathf.Lerp(scrollY, targetScrollY, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            float snappedScroll = Mathf.Round(scrollY);

            // Área con recorte limpio (sin barras grises nativas de Unity).
            controlIndex = 0;
            hasFocusedRow = false;
            activeDescription = string.Empty;

            GUI.BeginGroup(viewRect);
            var row = new Rows(0f, -snappedScroll, w - scrollbarReserve, alpha, displayConfirm.IsPending);
            if (tab == 0) Graphics(row);
            else if (tab == 1) Sound(row);
            else Controls(row);
            lastContentHeight = row.ContentHeight;
            GUI.EndGroup();

            // Fundido suave inferior cuando quedan filas por debajo para evitar cortes bruscos de texto.
            if (lastContentHeight > viewH + 2f && scrollY < maxS - 2f)
            {
                float fadeH = HudSkin.S(34f);
                HudSkin.FadeBottomRect(new Rect(viewRect.x, viewRect.yMax - fadeH, viewRect.width - scrollbarReserve, fadeH),
                    new Color(0.006f, 0.009f, 0.011f, 0.88f * alpha));
            }

            // Barra de desplazamiento visual (se ilumina y ensancha al pasar el ratón o arrastrar).
            if (lastContentHeight > viewH + 2f)
            {
                DrawScrollbar(viewRect, viewH, maxS, alpha);
            }

            if (controlIndex > 0) focusIndex = Mathf.Clamp(focusIndex, 0, controlIndex - 1);
            if (hasFocusedRow && scrollToFocused && Event.current.type == EventType.Repaint)
            {
                EnsureFocusedVisible(snappedScroll);
                scrollToFocused = false;
            }
            pendingHorizontal = 0;

            // Zona inferior: descripción breve del ajuste seleccionado.
            float descY = viewRect.yMax + Mathf.Round(HudSkin.S(8f));
            HudSkin.FadeRect(new Rect(x, descY, w, 1f), new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.18f * alpha));
            if (!string.IsNullOrEmpty(activeDescription))
            {
                HudSkin.Shadowed(new Rect(x, descY + Mathf.Round(HudSkin.S(8f)), w, descH - HudSkin.S(8f)),
                    activeDescription, HudSkin.Label(15f, new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.94f * alpha), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));
            }

            if (displayConfirm.IsPending) DrawDisplayConfirm(shifted, alpha);
        }

        private static void HandleScrollbarInput(Rect viewRect, float viewH, float maxS)
        {
            float hitW = HudSkin.S(22f);
            var trackHit = new Rect(viewRect.xMax - hitW, viewRect.y, hitW, viewH);
            float thumbH = Mathf.Max(HudSkin.S(38f), viewH * (viewH / Mathf.Max(1f, lastContentHeight)));
            float travel = Mathf.Max(1f, viewH - thumbH);
            float thumbY = viewRect.y + travel * (maxS > 0.01f ? scrollY / maxS : 0f);
            var thumbHit = new Rect(trackHit.x, thumbY, hitW, thumbH);

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && trackHit.Contains(e.mousePosition))
            {
                draggingScrollbar = true;
                scrollToFocused = false;
                if (thumbHit.Contains(e.mousePosition))
                {
                    scrollbarDragOffset = e.mousePosition.y - thumbY;
                }
                else
                {
                    scrollbarDragOffset = thumbH * 0.5f;
                    float t = Mathf.Clamp01((e.mousePosition.y - viewRect.y - scrollbarDragOffset) / travel);
                    scrollY = targetScrollY = t * maxS;
                }
                e.Use();
            }
            else if (draggingScrollbar && e.type == EventType.MouseDrag)
            {
                float t = Mathf.Clamp01((e.mousePosition.y - viewRect.y - scrollbarDragOffset) / travel);
                scrollY = targetScrollY = t * maxS;
                scrollToFocused = false;
                e.Use();
            }
            else if (draggingScrollbar && (e.type == EventType.MouseUp || e.rawType == EventType.MouseUp))
            {
                draggingScrollbar = false;
                e.Use();
            }
        }

        private static void DrawScrollbar(Rect viewRect, float viewH, float maxS, float alpha)
        {
            float hitW = HudSkin.S(22f);
            var trackHit = new Rect(viewRect.xMax - hitW, viewRect.y, hitW, viewH);
            bool active = draggingScrollbar || (!displayConfirm.IsPending && trackHit.Contains(Event.current.mousePosition));
            float barW = HudSkin.S(active ? 5f : 3f);
            float trackX = Mathf.Round(viewRect.xMax - barW - HudSkin.S(4f));

            HudSkin.Rect(new Rect(trackX, viewRect.y, barW, viewH),
                new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, (active ? 0.28f : 0.16f) * alpha));
            float thumbH = Mathf.Max(HudSkin.S(38f), viewH * (viewH / Mathf.Max(1f, lastContentHeight)));
            float thumbT = maxS > 0.01f ? scrollY / maxS : 0f;
            HudSkin.Rect(new Rect(trackX, Mathf.Round(viewRect.y + (viewH - thumbH) * thumbT), barW, Mathf.Round(thumbH)),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, (active ? 0.98f : 0.78f) * alpha));
        }

        private static void SwitchTab(int next)
        {
            if (next == tab) return;
            tab = next;
            focusIndex = 0;
            scrollY = targetScrollY = 0f;
            scrollToFocused = draggingScrollbar = false;
            activeDescription = string.Empty;
        }

        private static void EnsureFocusedVisible(float currentScroll)
        {
            float margin = HudSkin.S(32f);
            float topInContent = focusedRowTop + currentScroll;
            float botInContent = focusedRowBottom + currentScroll;
            if (topInContent < targetScrollY + margin)
                targetScrollY = Mathf.Max(0f, topInContent - margin);
            else if (botInContent > targetScrollY + lastViewportHeight - margin)
                targetScrollY = Mathf.Max(0f, botInContent - lastViewportHeight + margin);
        }

        private static void ReadNavigation()
        {
            navFrame = Time.frameCount;
            if (ControlInput.MenuPressed("Previous")) { SwitchTab((tab + Tabs.Length - 1) % Tabs.Length); ControlInput.BlockGameplayThisFrame(); }
            else if (ControlInput.MenuPressed("Next")) { SwitchTab((tab + 1) % Tabs.Length); ControlInput.BlockGameplayThisFrame(); }
            float now = Time.unscaledTime;
            Vector2 nav = ControlInput.Navigate;
            int step = vertical.Update(nav.y < -0.55f ? 1 : nav.y > 0.55f ? -1 : 0, now, out _);
            if (step != 0)
            {
                focusIndex = Mathf.Max(0, focusIndex + step);
                scrollToFocused = true;
                ControlInput.BlockGameplayThisFrame();
            }
            pendingHorizontal = horizontal.Update(nav.x > 0.55f ? 1 : nav.x < -0.55f ? -1 : 0, now, out pendingRepeat);
        }

        private static void ReadConfirmNavigation()
        {
            navFrame = Time.frameCount;
            float now = Time.unscaledTime;
            Vector2 nav = ControlInput.Navigate;
            int h = horizontal.Update(nav.x > 0.55f ? 1 : nav.x < -0.55f ? -1 : 0, now, out _);
            if (h != 0)
            {
                confirmFocus = (confirmFocus + (h > 0 ? 1 : 1)) % 2;
                ControlInput.BlockGameplayThisFrame();
            }
            if (ControlInput.SubmitPressed && submitFrame != Time.frameCount)
            {
                submitFrame = Time.frameCount;
                ControlInput.BlockGameplayThisFrame();
                if (confirmFocus == 0) displayConfirm.Confirm();
                else TryCancelDisplayConfirm();
            }
        }

        // ---------------- Pestaña: Gráficos ----------------

        private static void Graphics(Rows row)
        {
            row.Section("CALIDAD VISUAL");
            int level = (int)GraphicsPreferences.Level;
            int next = row.Step("Calidad", QualityLabels[level], level, level == 3 ? 4 : 3,
                "Ajuste rápido de nitidez, sombras, suavizado y efectos. Usa Bajo en equipos modestos.");
            if (next != level) GraphicsPreferences.Level = (GraphicsLevel)Mathf.Min(next, 2);

            GraphicsPreferences.RenderScale = row.Slider("Nitidez", $"{GraphicsPreferences.RenderScale * 100f:0} %", GraphicsPreferences.RenderScale, 0.5f, 1f,
                "Porcentaje de resolución interna. Bajarlo gana fluidez con un ligero suavizado.");
            GraphicsPreferences.Shadows = row.Step("Sombras", ShadowLabels[GraphicsPreferences.Shadows], GraphicsPreferences.Shadows, 3,
                "Resolución de las sombras de linternas y lámparas del laboratorio.");
            GraphicsPreferences.Antialiasing = row.Step("Suavizado de bordes", AntiAliasingLabels[GraphicsPreferences.Antialiasing], GraphicsPreferences.Antialiasing, 3,
                "Reduce los bordes dentados. FXAA es ligero; SMAA es más nítido.");
            GraphicsPreferences.Effects = row.Step("Efectos", EffectsLabels[GraphicsPreferences.Effects], GraphicsPreferences.Effects, 3,
                "Sombreado de rincones, resplandor, grano, polvo y lámparas con sombra. En Bajos el juego va mucho más fluido.");

            row.Section("IMAGEN Y CÁMARA");
            GraphicsPreferences.Brightness = row.Slider("Brillo", $"{GraphicsPreferences.Brightness:+0.0;-0.0;0.0}", GraphicsPreferences.Brightness, -1f, 1.5f,
                "Ajusta la exposición general. Mantén el laboratorio oscuro para conservar la tensión.");
            PlayerPreferences.FieldOfView = Mathf.Round(row.Slider("Campo de visión", $"{PlayerPreferences.FieldOfView:0}°", PlayerPreferences.FieldOfView, 55f, 95f,
                "Ángulo vertical de la cámara. Valores altos muestran más pasillo a los lados."));

            row.Section("PANTALLA Y RENDIMIENTO");
            Display(row);
            GraphicsPreferences.VSync = row.Toggle("Sincronización vertical", GraphicsPreferences.VSync,
                "Evita cortes horizontales en la imagen sincronizando con el monitor.");
            int limit = GraphicsPreferences.FrameLimits[GraphicsPreferences.FrameLimit];
            GraphicsPreferences.FrameLimit = row.Step("Límite de fotogramas", limit == 0 ? "Sin límite" : $"{limit} fps", GraphicsPreferences.FrameLimit, GraphicsPreferences.FrameLimits.Length,
                "Tope máximo de fotogramas por segundo para reducir calor y consumo.");
            GraphicsPreferences.ShowFps = row.Toggle("Mostrar fotogramas", GraphicsPreferences.ShowFps,
                "Muestra un contador discreto de FPS en la esquina superior derecha.");

            row.Section("ACCESIBILIDAD");
            int textSize = (int)AccessibilityPreferences.TextSize;
            int nextTextSize = row.Step("Tamaño de texto", TextSizeLabels[textSize], textSize, TextSizeLabels.Length,
                "Escala el tamaño de los textos de la interfaz y los menús.");
            if (nextTextSize != textSize) AccessibilityPreferences.TextSize = (TextSizeOption)nextTextSize;
            AccessibilityPreferences.ReduceCameraMotion = row.Toggle("Reducir movimiento de cámara", AccessibilityPreferences.ReduceCameraMotion,
                "Quita el vaivén al andar, la inclinación en escondites, el movimiento del menú y las sacudidas de sustos y cinemáticas.");
            AccessibilityPreferences.ReduceFlicker = row.Toggle("Reducir parpadeos", AccessibilityPreferences.ReduceFlicker,
                "Sustituye los destellos rápidos de luces, linterna y sustos por variaciones lentas y suaves.");

            row.Space(14f);
            if (row.Link("Restablecer gráficos", "Devuelve únicamente los ajustes de esta pestaña a sus valores iniciales."))
            {
                GraphicsPreferences.ResetToDefaults();
                PlayerPreferences.FieldOfView = PlayerPreferences.DefaultFov;
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                AccessibilityPreferences.ReduceCameraMotion = false;
                AccessibilityPreferences.ReduceFlicker = false;
            }
        }

        private static void Display(Rows row)
        {
            if (Application.isEditor)
            {
                row.Note("Resolución y ventana", "Las fija la vista Game de Unity");
                return;
            }
            var sizes = GraphicsPreferences.Resolutions;
            if (sizes.Length == 0) return;
            if (resolution < 0 || resolution >= sizes.Length)
            {
                resolution = Array.FindIndex(sizes, s => s.x == Screen.width && s.y == Screen.height);
                if (resolution < 0) resolution = sizes.Length - 1;
            }
            if (window < 0) window = Screen.fullScreenMode == FullScreenMode.Windowed ? 2 : Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 1 : 0;

            // Un paso por pulsación (arreglo de la Parte 1): mantener no encadena cambios de resolución.
            int r = row.Step("Resolución", $"{sizes[resolution].x} × {sizes[resolution].y}", resolution, sizes.Length,
                "Tamaño de la imagen en pantalla. Pide confirmación durante 15 s antes de fijarlo.", repeats: false);
            int m = row.Step("Pantalla", WindowLabels[window], window, 3,
                "Completa sin bordes permite cambiar rápido de ventana; Completa es exclusiva.", repeats: false);
            if (r == resolution && m == window) return;

            displayConfirm.Begin(Screen.width, Screen.height, Screen.fullScreenMode, resolution, window);
            confirmFocus = 0;
            resolution = r;
            window = m;
            Screen.SetResolution(sizes[r].x, sizes[r].y, ModeFromIndex(m));
        }

        private static FullScreenMode ModeFromIndex(int m) =>
            m == 2 ? FullScreenMode.Windowed : m == 1 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;

        private static void RevertDisplay()
        {
            if (Application.isEditor) return;
            resolution = displayConfirm.PreviousResolutionIndex;
            window = displayConfirm.PreviousWindowIndex;
            if (displayConfirm.PreviousWidth > 0 && displayConfirm.PreviousHeight > 0)
                Screen.SetResolution(displayConfirm.PreviousWidth, displayConfirm.PreviousHeight, displayConfirm.PreviousMode);
        }

        // ---------------- Pestaña: Sonido ----------------

        private static void Sound(Rows row)
        {
            row.Section("MEZCLA");
            PlayerPreferences.Volume = row.Slider("Volumen general", $"{PlayerPreferences.Volume * 100f:0} %", PlayerPreferences.Volume, 0f, 1f,
                "Controla el volumen maestro de todos los sonidos del juego.");
            AudioMix.Music = row.Slider("Música", $"{AudioMix.Music * 100f:0} %", AudioMix.Music, 0f, 1f,
                "Ajusta la música de tensión y el ambiente de fondo sin silenciar pasos ni puertas.");

            row.Section("ACCESIBILIDAD");
            AccessibilityPreferences.SoundSubtitles = row.Toggle("Subtítulos de sonidos", AccessibilityPreferences.SoundSubtitles,
                "Muestra avisos neutros con dirección de puertas, máquinas, alarmas y latido que puedas oír desde tu posición.");

            row.Section("NOTAS DE AUDIO");
            row.Note("Recomendado", "Auriculares: permiten ubicar el peligro");
            row.Note("Aviso", "Contiene sustos y sonidos repentinos");

            row.Space(14f);
            if (row.Link("Restablecer sonido", "Devuelve el volumen general, la música y los subtítulos a sus valores iniciales."))
            {
                PlayerPreferences.Volume = 1f;
                AudioMix.Music = 0.8f;
                AccessibilityPreferences.SoundSubtitles = false;
            }
        }

        // ---------------- Pestaña: Controles ----------------

        private static void Controls(Rows row)
        {
            row.Section("SENSIBILIDAD Y MANDO");
            PlayerPreferences.LookMultiplier = row.Slider("Sensibilidad del ratón", $"{PlayerPreferences.LookMultiplier:0.0}×", PlayerPreferences.LookMultiplier, 0.2f, 3f,
                "Velocidad de giro de la cámara al mover el ratón.");
            PlayerPreferences.StickLookSensitivity = row.Slider("Sensibilidad del stick", $"{PlayerPreferences.StickLookSensitivity:0}°/s", PlayerPreferences.StickLookSensitivity, 60f, 360f,
                "Velocidad máxima de giro con el stick derecho del mando.");
            PlayerPreferences.StickDeadzone = row.Slider("Zona muerta del stick", $"{PlayerPreferences.StickDeadzone:0.00}", PlayerPreferences.StickDeadzone, 0.05f, 0.4f,
                "Margen central ignorado del stick para evitar deriva involuntaria.");
            PlayerPreferences.StickCurve = row.Slider("Curva del stick", $"{PlayerPreferences.StickCurve:0.0}", PlayerPreferences.StickCurve, 1f, 2.5f,
                "Suaviza los movimientos pequeños del stick y acelera al llevarlo al borde.");
            PlayerPreferences.InvertMouseY = row.Toggle("Invertir eje vertical del ratón", PlayerPreferences.InvertMouseY,
                "Invierte mirar arriba y abajo al mover el ratón, independiente del mando.");
            PlayerPreferences.InvertY = row.Toggle("Invertir eje vertical del stick", PlayerPreferences.InvertY,
                "Invierte mirar arriba y abajo al usar el stick derecho del mando.");
            PlayerPreferences.CrouchToggle = row.Toggle("Agacharse con un toque", PlayerPreferences.CrouchToggle,
                "Alterna agacharse con una pulsación. Correr te levanta salvo bajo techo bajo.");

            row.Space(10f);
            if (row.Link("Restablecer controles", "Devuelve la sensibilidad, zona muerta, curva, inversión y agachado a sus valores iniciales."))
            {
                PlayerPreferences.LookMultiplier = 1f;
                PlayerPreferences.StickLookSensitivity = 180f;
                PlayerPreferences.StickDeadzone = 0.18f;
                PlayerPreferences.StickCurve = 1.5f;
                PlayerPreferences.InvertMouseY = false;
                PlayerPreferences.InvertY = false;
                PlayerPreferences.CrouchToggle = false;
            }

            row.Section("DISTRIBUCIÓN DEL MANDO");
            var layout = GamepadLayouts.All[GamepadLayouts.Current];
            GamepadLayouts.Current = row.Step("Distribución", layout.Name, GamepadLayouts.Current, GamepadLayouts.All.Length, layout.Description);

            row.Section("ASIGNACIÓN DE CONTROLES");
            for (int i = 0; i < BindingRows.Length; i++)
            {
                var b = BindingRows[i];
                row.Binding(b.Label, b.Action, b.SecondaryAction, b.Description);
            }
        }

        // ---------------- Diálogo de confirmación de pantalla (15 s) ----------------

        private static void DrawDisplayConfirm(Rect parent, float alpha)
        {
            // Oscurece toda la pantalla con suavidad para destacar la confirmación sin bordes de caja.
            HudSkin.Rect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.004f, 0.006f, 0.008f, 0.82f * alpha));

            float bw = Mathf.Min(Screen.width - HudSkin.S(80f), HudSkin.S(640f));
            float bh = HudSkin.S(196f);
            var box = new Rect((Screen.width - bw) * 0.5f, (Screen.height - bh) * 0.5f, bw, bh);

            HudSkin.GlowRect(new Rect(box.x - HudSkin.S(60f), box.y - HudSkin.S(36f), box.width + HudSkin.S(120f), box.height + HudSkin.S(72f)),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.14f * alpha));
            HudSkin.FadeCenterRect(new Rect(box.x, box.y, box.width, 1.5f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.55f * alpha));
            HudSkin.FadeCenterRect(new Rect(box.x, box.yMax - 1.5f, box.width, 1.5f), new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.24f * alpha));

            HudSkin.Shadowed(new Rect(box.x + HudSkin.S(24f), box.y + HudSkin.S(20f), box.width - HudSkin.S(48f), HudSkin.S(34f)),
                "¿MANTENER ESTA PANTALLA?", HudSkin.Label(24f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.Display));

            int secs = Mathf.CeilToInt(displayConfirm.Remaining);
            HudSkin.Shadowed(new Rect(box.x + HudSkin.S(24f), box.y + HudSkin.S(62f), box.width - HudSkin.S(48f), HudSkin.S(24f)),
                $"Volverá al ajuste anterior en {secs} s", HudSkin.Label(14f, HudSkin.Accent, TextAnchor.MiddleCenter, HudSkin.Weight.Medium));

            // Barra de tiempo restante muy fina.
            float barW = box.width - HudSkin.S(140f);
            float t = Mathf.Clamp01(displayConfirm.Remaining / DisplayConfirmModel.TimeoutSeconds);
            HudSkin.Rect(new Rect(box.center.x - barW * 0.5f, box.y + HudSkin.S(98f), barW, HudSkin.S(3f)), new Color(1f, 1f, 1f, 0.14f));
            HudSkin.Rect(new Rect(box.center.x - barW * 0.5f, box.y + HudSkin.S(98f), barW * t, HudSkin.S(3f)), HudSkin.Accent);

            // Botones Confirmar / Revertir (ratón + mando/teclado).
            float btnW = HudSkin.S(180f), btnH = HudSkin.S(42f), gap = HudSkin.S(34f);
            float bx = box.center.x - btnW - gap * 0.5f;
            float by = box.y + HudSkin.S(126f);

            if (ConfirmButton(new Rect(bx, by, btnW, btnH), "Confirmar", "Submit", confirmFocus == 0))
                displayConfirm.Confirm();
            if (ConfirmButton(new Rect(bx + btnW + gap, by, btnW, btnH), "Revertir", "Cancel", confirmFocus == 1))
                TryCancelDisplayConfirm();
        }

        private static bool ConfirmButton(Rect r, string label, string iconAction, bool focused)
        {
            bool over = r.Contains(Event.current.mousePosition);
            bool active = focused || over;
            if (active)
            {
                HudSkin.GlowRect(new Rect(r.x - HudSkin.S(12f), r.y - HudSkin.S(6f), r.width + HudSkin.S(24f), r.height + HudSkin.S(12f)),
                    new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.18f));
                HudSkin.FadeCenterRect(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.85f));
            }
            float iconS = Mathf.Round(HudSkin.S(30f));
            var col = active ? HudSkin.Accent : HudSkin.TextDim;
            float totalW = InputPromptIcons.MeasureHint(iconS, label, 15f);
            InputPromptIcons.DrawHint(r.center.x - totalW * 0.5f, r.center.y, iconS, iconAction, label, col, active ? HudSkin.Text : HudSkin.TextDim, 15f);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // ---------------- Constructor de filas dinámicas ----------------

        private sealed class Rows
        {
            private readonly float x, w, alpha;
            private readonly bool locked;
            private float y;
            private readonly float startY;

            public float ContentHeight => y - startY + HudSkin.S(16f);

            public Rows(float x, float y, float w, float alpha, bool locked)
            {
                this.x = x;
                this.y = startY = y;
                this.w = w;
                this.alpha = alpha;
                this.locked = locked;
            }

            public void Section(string title)
            {
                if (y > startY + 2f) y += Mathf.Round(HudSkin.S(18f));
                var r = new Rect(x, y, w, Mathf.Round(HudSkin.S(26f)));
                y += r.height + Mathf.Round(HudSkin.S(4f));
                var c = new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.82f * alpha);
                HudSkin.Shadowed(r, title, HudSkin.Label(13f, c, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
                HudSkin.FadeRect(new Rect(r.x, r.yMax, w * 0.78f, 1f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.24f * alpha));
            }

            public void Space(float px = 10f) => y += Mathf.Round(HudSkin.S(px));

            private Rect Next(float height, bool interactive, string description, out int id, out float blend)
            {
                var r = new Rect(x, y, w, Mathf.Round(HudSkin.TS(height)));
                y += r.height;
                id = -1;
                blend = 0f;
                if (!interactive) return r;

                id = controlIndex++;
                bool focused = id == focusIndex;
                bool over = !locked && r.Contains(Event.current.mousePosition);
                if (over && Event.current.type == EventType.MouseDown) { focusIndex = id; focused = true; }
                if (focused)
                {
                    hasFocusedRow = true;
                    focusedRowTop = r.y;
                    focusedRowBottom = r.yMax;
                }
                if ((focused || over) && !string.IsNullOrEmpty(description)) activeDescription = description;

                float target = (focused || over) ? 1f : 0f;
                if (id < RowBlend.Length)
                {
                    if (Event.current.type == EventType.Repaint)
                        RowBlend[id] = Mathf.MoveTowards(RowBlend[id], target, Time.unscaledDeltaTime * 8f);
                    blend = RowBlend[id];
                }
                else blend = target;

                if (blend > 0.01f)
                {
                    // Realce dinámico difuminado (sin marco de caja rectangular alrededor).
                    HudSkin.FadeRect(new Rect(r.x - HudSkin.S(10f), r.y + HudSkin.S(2f), r.width + HudSkin.S(10f), r.height - HudSkin.S(4f)),
                        new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.13f * blend * alpha));
                    HudSkin.Rect(new Rect(r.x - HudSkin.S(10f), r.y + HudSkin.S(8f), HudSkin.S(2.5f), r.height - HudSkin.S(16f)),
                        new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.90f * blend * alpha));
                }
                return r;
            }

            private static Rect Right(Rect r) => new Rect(r.x + r.width * 0.50f, r.y, r.width * 0.50f, r.height);

            private void Name(Rect r, string text, float blend = 0f)
            {
                var c = Color.Lerp(HudSkin.Text, new Color(1f, 0.90f, 0.68f, 1f), blend * 0.7f);
                c.a *= alpha;
                HudSkin.Shadowed(new Rect(Mathf.Round(r.x + HudSkin.S(4f * blend)), r.y, r.width * 0.50f, r.height),
                    text, HudSkin.Label(16f, c, TextAnchor.MiddleLeft, blend > 0.5f ? HudSkin.Weight.SemiBold : HudSkin.Weight.Medium));
            }

            public void Note(string label, string value)
            {
                var r = Next(36f, interactive: false, null, out _, out _);
                var labelCol = new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, alpha);
                HudSkin.Shadowed(new Rect(r.x, r.y, r.width * 0.34f, r.height),
                    label, HudSkin.Label(16f, labelCol, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
                var c = new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, alpha);
                HudSkin.Shadowed(new Rect(r.x + r.width * 0.34f, r.y, r.width * 0.66f, r.height),
                    value, HudSkin.Label(15f, c, TextAnchor.MiddleRight, HudSkin.Weight.Regular));
            }

            public void Binding(string label, string action, string secondaryAction, string description)
            {
                var r = Next(44f, interactive: true, description, out _, out float blend);
                Name(r, label, blend);
                float iconS = Mathf.Round(HudSkin.S(34f));
                var tint = Color.Lerp(HudSkin.Text, HudSkin.Accent, blend * 0.4f);
                tint.a = 0.95f * alpha;
                float rightX = r.xMax;
                float cy = r.center.y;

                var device = InputPromptIcons.PreviewDevice ?? ControlInput.LastDevice;
                if (action == "Move" && device == ControlInput.DeviceKind.KeyboardMouse)
                {
                    float gap = Mathf.Round(HudSkin.S(5f));
                    for (int i = 0; i < WasdIcons.Length; i++)
                    {
                        var tex = InputPromptIcons.GetByName(WasdIcons[i]);
                        float ix = Mathf.Round(rightX - (WasdIcons.Length - i) * iconS - (WasdIcons.Length - 1 - i) * gap);
                        InputPromptIcons.DrawTexture(new Rect(ix, Mathf.Round(cy - iconS * 0.5f), iconS, iconS), tex, tint);
                    }
                    return;
                }

                if (!string.IsNullOrEmpty(secondaryAction))
                {
                    InputPromptIcons.Draw(new Rect(Mathf.Round(rightX - iconS), Mathf.Round(cy - iconS * 0.5f), iconS, iconS), secondaryAction, tint);
                    InputPromptIcons.Draw(new Rect(Mathf.Round(rightX - iconS * 2f - HudSkin.S(6f)), Mathf.Round(cy - iconS * 0.5f), iconS, iconS), action, tint);
                }
                else
                {
                    InputPromptIcons.Draw(new Rect(Mathf.Round(rightX - iconS), Mathf.Round(cy - iconS * 0.5f), iconS, iconS), action, tint);
                }
            }

            /// <param name="repeats">Falso: mantener la dirección no repite; solo cuenta cada pulsación.</param>
            public int Step(string label, string value, int index, int count, string description, bool repeats = true)
            {
                var r = Next(42f, interactive: true, description, out int id, out float blend);
                Name(r, label, blend);
                var c = Right(r);
                float b = HudSkin.S(30f);
                var left = new Rect(c.x, c.y + (c.height - b) * 0.5f, b, b);
                var right = new Rect(c.xMax - b, c.y + (c.height - b) * 0.5f, b, b);

                var valColor = Color.Lerp(HudSkin.Text, HudSkin.Accent, blend * 0.5f);
                valColor.a *= alpha;
                HudSkin.Shadowed(new Rect(left.xMax, c.y, right.x - left.xMax, c.height), value, HudSkin.Label(16f, valColor, TextAnchor.MiddleCenter, HudSkin.Weight.Medium));

                if (!locked)
                {
                    int step = 0;
                    if (id == focusIndex)
                    {
                        int h = ConsumeHorizontal(out bool repeat);
                        if (repeats || !repeat) step = h;
                    }
                    if (step != 0) index = Mathf.Clamp(index + step, 0, count - 1);
                    if (id == focusIndex && SubmitOnce()) index = (index + 1) % count;
                    if (Arrow(left, "‹", index > 0, alpha)) index--;
                    if (Arrow(right, "›", index < count - 1, alpha)) index++;
                }
                return Mathf.Clamp(index, 0, count - 1);
            }

            private static bool Arrow(Rect r, string text, bool enabled, float alpha)
            {
                bool over = enabled && r.Contains(Event.current.mousePosition);
                var c = over ? HudSkin.Accent : HudSkin.TextDim;
                c.a = (enabled ? (over ? 1f : 0.85f) : 0.20f) * alpha;
                if (over) HudSkin.GlowRect(r, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.18f * alpha));
                HudSkin.Shadowed(r, text, HudSkin.Label(20f, c, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
                return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
            }

            public bool Toggle(string label, bool value, string description) =>
                Step(label, value ? "Sí" : "No", value ? 1 : 0, 2, description) == 1;

            public float Slider(string label, string shown, float value, float min, float max, string description)
            {
                var r = Next(42f, interactive: true, description, out int id, out float blend);
                Name(r, label, blend);
                var c = Right(r);
                float textW = HudSkin.TS(78f);
                var track = new Rect(c.x, c.y, c.width - textW, c.height);

                var shownCol = Color.Lerp(HudSkin.Text, HudSkin.Accent, blend * 0.45f);
                shownCol.a *= alpha;
                HudSkin.Shadowed(new Rect(track.xMax, c.y, textW, c.height), shown, HudSkin.Label(16f, shownCol, TextAnchor.MiddleRight, HudSkin.Weight.Medium));

                float k = Mathf.InverseLerp(min, max, value);
                float line = HudSkin.S(3f), knobH = HudSkin.S(14f), knobW = HudSkin.S(6f);
                HudSkin.Rect(new Rect(track.x, track.center.y - line * 0.5f, track.width, line), new Color(1f, 1f, 1f, 0.14f * alpha));
                HudSkin.Rect(new Rect(track.x, track.center.y - line * 0.5f, track.width * k, line), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.92f * alpha));
                float knobX = track.x + (track.width - knobW) * k;
                if (blend > 0.05f)
                    HudSkin.GlowRect(new Rect(knobX - HudSkin.S(10f), track.center.y - HudSkin.S(12f), knobW + HudSkin.S(20f), HudSkin.S(24f)),
                        new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.25f * blend * alpha));
                HudSkin.Rect(new Rect(knobX, track.center.y - knobH * 0.5f, knobW, knobH), new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, alpha));

                if (!locked && id == focusIndex)
                {
                    int step = ConsumeHorizontal(out _);
                    if (step != 0) value = Mathf.Clamp(value + step * (max - min) * 0.02f, min, max);
                }
                return locked ? value : GUI.HorizontalSlider(track, value, min, max, HudSkin.InvisibleTrack(track.height), HudSkin.InvisibleTrack(track.height));
            }

            public bool Link(string text, string description)
            {
                var r = Next(42f, interactive: true, description, out int id, out float blend);
                var hit = new Rect(r.x, r.y, r.width * 0.65f, r.height);
                bool focused = id == focusIndex;
                var c = Color.Lerp(HudSkin.TextDim, HudSkin.Accent, blend);
                c.a *= alpha;
                HudSkin.Shadowed(new Rect(Mathf.Round(hit.x + HudSkin.S(4f * blend)), hit.y, hit.width, hit.height),
                    text, HudSkin.Label(17f, c, TextAnchor.MiddleLeft, HudSkin.Weight.Display));
                return !locked && ((focused && SubmitOnce()) || GUI.Button(hit, GUIContent.none, GUIStyle.none));
            }

            private static int ConsumeHorizontal(out bool repeat)
            {
                int value = pendingHorizontal;
                repeat = pendingRepeat;
                pendingHorizontal = 0;
                return value;
            }

            private static bool SubmitOnce()
            {
                if (!inputPass || !ControlInput.SubmitPressed || submitFrame == Time.frameCount) return false;
                submitFrame = Time.frameCount;
                ControlInput.BlockGameplayThisFrame();
                return true;
            }
        }
    }

    /// <summary>
    /// Una dirección del mando o de las flechas: un paso al pulsarla y, si se mantiene, pasos repetidos tras una pausa.
    /// Lógica pura, sin Unity: se prueba en EditMode.
    /// </summary>
    internal struct HeldDirection
    {
        public const float FirstDelay = 0.35f, RepeatDelay = 0.12f;

        private int direction;
        private float nextAt;

        /// <param name="current">-1, 0 o 1 en este fotograma.</param>
        /// <param name="repeat">El paso viene de mantener la dirección, no de una pulsación nueva.</param>
        /// <returns>Paso de este fotograma: -1, 0 o 1.</returns>
        public int Update(int current, float now, out bool repeat)
        {
            bool fresh = current != 0 && current != direction;
            repeat = current != 0 && !fresh && now >= nextAt;
            if (fresh || repeat) nextAt = now + (fresh ? FirstDelay : RepeatDelay);
            direction = current;
            return fresh || repeat ? current : 0;
        }

        public void Reset()
        {
            direction = 0;
            nextAt = 0f;
        }
    }
}
