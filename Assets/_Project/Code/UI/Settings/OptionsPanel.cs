using System;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Panel de Opciones (Gráficos, Sonido, Controles y Créditos) del menú principal y de la pausa: a la izquierda la lista
    /// por secciones, a la derecha la ficha del ajuste elegido. Este archivo lleva el marco, la navegación y la confirmación de
    /// pantalla (15 s); los ajustes están en OptionsPanel.Tabs.cs y las filas en OptionsPanel.Rows.cs.
    /// </summary>
    internal static partial class OptionsPanel
    {
        private static readonly string[] Tabs = { "Gráficos", "Sonido", "Controles", "Créditos" };
        private static Texture2D TabIcon(int i) => i == 0 ? OptionIcons.Screen : i == 1 ? OptionIcons.Speaker : i == 2 ? OptionIcons.Pad : OptionIcons.Quill;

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
        private static Detail detail;
        private static float detailShare;
        private static bool mouseMoved;

        // Cambio de tecla en curso: qué acción espera, desde qué fotograma, y el aviso de la última.
        private static string listening, notice;
        private static int listenFrame;
        /// <summary>Última fila que ha sonado; -1 = acaba de cambiar la pestaña y la primera fila no suena.</summary>
        private static int heardRow = -1;
        private static float noticeUntil;

        /// <summary>Esperando una tecla nueva: ningún clic ni tecla debe hacer otra cosa.</summary>
        public static bool IsListening => listening != null;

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
            detail = default;
            listening = notice = null;
            noticeUntil = 0f;
            Array.Clear(RowBlend, 0, RowBlend.Length);
            Array.Clear(SwitchBlend, 0, SwitchBlend.Length);
            displayConfirm.Reset();
            confirmFocus = 0;
            resolution = window = -1;
        }

        /// <summary>Primera pestaña y primera fila. La pulsación que abrió el panel no cuenta como aceptar dentro de él.</summary>
        public static void ResetFocus()
        {
            focusIndex = 0;
            heardRow = -1;
            pendingHorizontal = 0;
            tab = 0;
            tabSlide = 0f;
            openBlend = 0f;
            scrollY = targetScrollY = 0f;
            scrollToFocused = draggingScrollbar = false;
            submitFrame = Time.frameCount;
            detail = default;
            listening = null;
        }

        /// <summary>Esc/B/○: deja de esperar una tecla o cancela la confirmación de pantalla y revierte el cambio.</summary>
        public static bool TryCancelDisplayConfirm()
        {
            if (listening != null) { listening = null; return true; }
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

        /// <summary>Solo para capturas automáticas: elige una fila de la pestaña.</summary>
        public static void FocusForCapture(int row)
        {
            focusIndex = row;
            scrollToFocused = true;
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
                else if (listening != null) ReadNewKey();
                else ReadNavigation();
                var mouse = UnityEngine.InputSystem.Mouse.current;
                mouseMoved = mouse != null && !ControlInput.IsGamepad && mouse.delta.ReadValue().sqrMagnitude > 0.5f;
                PlayDueSample();
            }

            // Entrada dinámica: leve deslizamiento desde la derecha + fundido suave (redondeado a píxel para máxima nitidez).
            float slideOffset = Mathf.Round((1f - Mathf.SmoothStep(0f, 1f, openBlend)) * HudSkin.S(24f));
            var shifted = new Rect(Mathf.Round(area.x + slideOffset), Mathf.Round(area.y), Mathf.Round(area.width), Mathf.Round(area.height));
            float alpha = Mathf.SmoothStep(0f, 1f, openBlend);

            // Cortina atmosférica vertical de arriba a abajo (cero bordes de caja) + hilo vertical ámbar difuminado.
            HudSkin.VerticalCurtain(shifted.x, shifted.width, alpha);
            HudSkin.FadeVerticalRect(new Rect(shifted.x, shifted.y, Mathf.Max(1.5f, HudSkin.S(2f)), shifted.height),
                new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.38f * alpha));

            bool locked = displayConfirm.IsPending || listening != null;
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
                bool over = !locked && HudSkin.Hovers(r);
                if (over && Event.current.type == EventType.Repaint) UiSounds.Hover(1000 + i, Event.current.mousePosition);
                var c = on ? HudSkin.Accent : over ? HudSkin.Text : HudSkin.TextDim;
                c.a *= alpha;
                if (on) HudSkin.GlowRect(new Rect(r.x - HudSkin.S(8f), r.y, tw * 0.75f, tabH + HudSkin.S(6f)), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.10f * alpha));
                float iconS = Mathf.Round(HudSkin.TS(24f)), textX = r.x + iconS + HudSkin.S(10f);
                InputPromptIcons.DrawTexture(new Rect(r.x, Mathf.Round(r.center.y - iconS * 0.5f), iconS, iconS), TabIcon(i), c);
                Fit(new Rect(textX, r.y, r.xMax - textX - HudSkin.S(8f), r.height), Tabs[i], 18f, c, TextAnchor.MiddleLeft, on ? HudSkin.Weight.SemiBold : HudSkin.Weight.Medium);
                if (!locked && GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    SwitchTab(i);
                    ControlInput.BlockGameplayThisFrame();
                }
            }
            // Subrayado deslizante bajo la pestaña activa.
            float activeX = x + hintW + tabSlide * tw;
            HudSkin.FadeRect(new Rect(activeX, y + tabH - 1f, tw * 0.72f, 2f), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.92f * alpha));

            y += tabH + Mathf.Round(HudSkin.S(16f));

            // Con sitio, la ficha va a la derecha de la lista; en pantallas estrechas, resumida al pie.
            bool beside = w >= HudSkin.S(1000f);
            float full = w, sideW = beside ? Mathf.Round(w * 0.32f) : 0f;
            if (beside) w -= sideW + Mathf.Round(HudSkin.S(52f));
            float descH = beside ? Mathf.Round(HudSkin.S(14f)) : Mathf.Round(HudSkin.TS(84f));
            float viewH = Mathf.Round(Mathf.Max(HudSkin.S(140f), shifted.yMax - y - descH - HudSkin.S(10f)));
            lastViewportHeight = viewH;

            // Desplazamiento con rueda del ratón dentro del área visible y con el stick derecho en mando.
            var viewRect = new Rect(x, y, w, viewH);
            float maxS = Mathf.Max(0f, lastContentHeight - viewH);
            if (!locked && Event.current.type == EventType.ScrollWheel && viewRect.Contains(Event.current.mousePosition))
            {
                targetScrollY = Mathf.Clamp(targetScrollY + Event.current.delta.y * HudSkin.S(44f), 0f, maxS);
                scrollToFocused = false;
                Event.current.Use();
            }
            if (!locked && Event.current.type == EventType.Repaint && ControlInput.IsGamepad && maxS > 0.5f)
            {
                float rightY = ControlInput.ScrollStick;
                if (controlIndex == 0 && rightY == 0f) rightY = Mathf.Abs(ControlInput.Navigate.y) > 0.3f ? ControlInput.Navigate.y : 0f; // en Créditos no hay filas: todo desplaza
                if (rightY != 0f)
                {
                    targetScrollY = Mathf.Clamp(targetScrollY - rightY * HudSkin.S(540f) * Time.unscaledDeltaTime, 0f, maxS);
                    scrollToFocused = false;
                }
            }

            // Barra de desplazamiento interactiva a la derecha (se puede hacer clic y arrastrar con el ratón).
            float scrollbarReserve = maxS > 2f ? Mathf.Round(HudSkin.S(24f)) : Mathf.Round(HudSkin.S(10f));
            if (!locked && maxS > 2f)
                HandleScrollbarInput(viewRect, viewH, maxS);

            targetScrollY = Mathf.Clamp(targetScrollY, 0f, maxS);
            if (Event.current.type == EventType.Repaint)
                scrollY = draggingScrollbar ? targetScrollY : Mathf.Lerp(scrollY, targetScrollY, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            float snappedScroll = Mathf.Round(scrollY);

            // Área con recorte limpio (sin barras grises nativas de Unity).
            controlIndex = 0;
            hasFocusedRow = false;

            GUI.BeginGroup(viewRect);
            var row = new Rows(0f, -snappedScroll, w - scrollbarReserve, alpha, locked);
            if (tab == 0) Graphics(row);
            else if (tab == 1) Sound(row);
            else if (tab == 2) Controls(row);
            else Credits(row);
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

            if (beside) DrawDetail(new Rect(x + full - sideW, y, sideW, viewH), alpha);
            else
            {
                float descY = viewRect.yMax + Mathf.Round(HudSkin.S(8f));
                HudSkin.FadeRect(new Rect(x, descY, w, 1f), new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.18f * alpha));
                string say = Time.unscaledTime < noticeUntil ? notice : detail.Link != null ? $"{detail.Body} {detail.Default}: {detail.Link.Replace('\n', ' ')}" : detail.Body;
                HudSkin.Shadowed(new Rect(x, descY + Mathf.Round(HudSkin.S(8f)), w, descH - HudSkin.S(8f)), say,
                    HudSkin.Label(15f, new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.94f * alpha), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));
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
            UiSounds.Choose();
            heardRow = -1;
            tab = next;
            focusIndex = 0;
            scrollY = targetScrollY = 0f;
            scrollToFocused = draggingScrollbar = false;
            detail = default;
            listening = null;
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
                if (confirmFocus != (h > 0 ? 1 : 0)) UiSounds.Move();
                confirmFocus = h > 0 ? 1 : 0;
                ControlInput.BlockGameplayThisFrame();
            }
            if (ControlInput.SubmitPressed && submitFrame != Time.frameCount)
            {
                submitFrame = Time.frameCount;
                ControlInput.BlockGameplayThisFrame();
                if (confirmFocus == 0) { UiSounds.Choose(); displayConfirm.Confirm(); }
                else { UiSounds.Back(); TryCancelDisplayConfirm(); }
            }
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
            {
                UiSounds.Choose();
                displayConfirm.Confirm();
            }
            if (ConfirmButton(new Rect(bx + btnW + gap, by, btnW, btnH), "Revertir", "Cancel", confirmFocus == 1))
            {
                UiSounds.Back();
                TryCancelDisplayConfirm();
            }
        }

        private static bool ConfirmButton(Rect r, string label, string iconAction, bool focused)
        {
            bool over = HudSkin.Hovers(r);
            if (over && Event.current.type == EventType.Repaint) UiSounds.Hover(iconAction == "Submit" ? 1100 : 1101, Event.current.mousePosition);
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
