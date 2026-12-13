using System;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Opciones de gráficos, sonido y controles. Se usa igual en el menú de inicio y en la pausa.</summary>
    internal static class OptionsPanel
    {
        private static readonly string[] Tabs = { "Gráficos", "Sonido", "Controles" };
        private static int tab;
        private static int resolution = -1;
        private static int window = -1;
        private static int focusIndex, controlIndex, tabFrame = -1;
        private static int submitFrame = -1;
        private static float nextRepeat;
        private static float nextHorizontalRepeat;
        private static int pendingHorizontal;
        private static int verticalDirection, horizontalDirection;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInputState() { focusIndex = controlIndex = 0; tabFrame = submitFrame = -1; nextRepeat = nextHorizontalRepeat = 0f; pendingHorizontal = verticalDirection = horizontalDirection = 0; }

        public static void ResetFocus() { focusIndex = 0; pendingHorizontal = 0; tab = 0; }

        public static void Draw(Rect area)
        {
            if (tabFrame != Time.frameCount)
            {
                if (ControlInput.MenuPressed("Previous")) { tab = (tab + Tabs.Length - 1) % Tabs.Length; tabFrame = Time.frameCount; ControlInput.BlockGameplayThisFrame(); }
                else if (ControlInput.MenuPressed("Next")) { tab = (tab + 1) % Tabs.Length; tabFrame = Time.frameCount; ControlInput.BlockGameplayThisFrame(); }
            }
            controlIndex = 0;
            float now = Time.unscaledTime;
            Vector2 nav = ControlInput.Navigate;
            int currentVertical = nav.y < -0.55f ? 1 : nav.y > 0.55f ? -1 : 0;
            if (currentVertical != 0 && (currentVertical != verticalDirection || now >= nextRepeat))
            {
                focusIndex = Mathf.Max(0, focusIndex + currentVertical);
                nextRepeat = now + (currentVertical == verticalDirection ? 0.12f : 0.35f);
                ControlInput.BlockGameplayThisFrame();
            }
            verticalDirection = currentVertical;
            int currentHorizontal = nav.x > 0.55f ? 1 : nav.x < -0.55f ? -1 : 0;
            pendingHorizontal = currentHorizontal != 0 && (currentHorizontal != horizontalDirection || now >= nextHorizontalRepeat) ? currentHorizontal : 0;
            if (pendingHorizontal != 0) nextHorizontalRepeat = now + (currentHorizontal == horizontalDirection ? 0.12f : 0.35f);
            horizontalDirection = currentHorizontal;
            HudSkin.Rect(area, new Color(0.03f, 0.037f, 0.042f, 0.90f));
            HudSkin.Rect(new Rect(area.x, area.y, HudSkin.S(2), area.height), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.55f));
            float pad = HudSkin.S(34), x = area.x + pad, w = area.width - pad * 2f, y = area.y + HudSkin.S(26);

            float tw = w / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var r = new Rect(x + i * tw, y, tw, HudSkin.S(40));
                bool on = i == tab, over = r.Contains(Event.current.mousePosition);
                GUI.Label(r, Tabs[i], HudSkin.Label(19, on ? HudSkin.Accent : over ? HudSkin.Text : HudSkin.TextDim, TextAnchor.MiddleLeft, bold: on));
                HudSkin.Rect(new Rect(r.x, r.yMax, tw, HudSkin.S(on ? 2 : 1)), on ? HudSkin.Accent : new Color(1f, 1f, 1f, 0.10f));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { tab = i; ControlInput.BlockGameplayThisFrame(); }
            }
            y += HudSkin.S(62);
            var row = new Rows(x, y, w);
            if (tab == 0) Graphics(row);
            else if (tab == 1) Sound(row);
            else Controls(row);
            if (controlIndex > 0) focusIndex = Mathf.Clamp(focusIndex, 0, controlIndex - 1);
        }

        private static void Graphics(Rows row)
        {
            int level = (int)GraphicsPreferences.Level;
            string[] levels = { "Bajo", "Medio", "Alto", "Personalizado" };
            int next = row.Step("Calidad", levels[level], level, level == 3 ? 4 : 3);
            if (next != level) GraphicsPreferences.Level = (GraphicsLevel)Mathf.Min(next, 2);

            row.Space();
            GraphicsPreferences.RenderScale = row.Slider("Nitidez", $"{GraphicsPreferences.RenderScale * 100f:0} %", GraphicsPreferences.RenderScale, 0.5f, 1f);
            GraphicsPreferences.Shadows = row.Step("Sombras", new[] { "Bajas", "Medias", "Altas" }[GraphicsPreferences.Shadows], GraphicsPreferences.Shadows, 3);
            GraphicsPreferences.Antialiasing = row.Step("Suavizado de bordes", new[] { "No", "FXAA", "SMAA" }[GraphicsPreferences.Antialiasing], GraphicsPreferences.Antialiasing, 3);
            row.Space();
            GraphicsPreferences.Brightness = row.Slider("Brillo", $"{GraphicsPreferences.Brightness:+0.0;-0.0;0.0}", GraphicsPreferences.Brightness, -1f, 1.5f);
            PlayerPreferences.FieldOfView = Mathf.Round(row.Slider("Campo de visión", $"{PlayerPreferences.FieldOfView:0}°", PlayerPreferences.FieldOfView, 55f, 95f));
            row.Space();
            row.SuppressHorizontalRepeatForNextStep();
            Display(row);
            GraphicsPreferences.VSync = row.Toggle("Sincronización vertical", GraphicsPreferences.VSync);
            int limit = GraphicsPreferences.FrameLimits[GraphicsPreferences.FrameLimit];
            GraphicsPreferences.FrameLimit = row.Step("Límite de fotogramas", limit == 0 ? "Sin límite" : $"{limit} fps", GraphicsPreferences.FrameLimit, GraphicsPreferences.FrameLimits.Length);
            GraphicsPreferences.ShowFps = row.Toggle("Mostrar fotogramas", GraphicsPreferences.ShowFps);
            row.Space();
            if (row.Link("Restablecer gráficos"))
            {
                GraphicsPreferences.ResetToDefaults();
                PlayerPreferences.FieldOfView = PlayerPreferences.DefaultFov;
            }
        }

        private static void Display(Rows row)
        {
            if (Application.isEditor)
            {
                row.Note("Resolución y ventana", "las fija la vista Game de Unity");
                return;
            }
            var sizes = GraphicsPreferences.Resolutions;
            if (sizes.Length == 0) return;
            // La lista cambia al mover la ventana a otro monitor o cambiar el escritorio: el índice guardado puede no existir ya.
            if (resolution < 0 || resolution >= sizes.Length)
            {
                resolution = Array.FindIndex(sizes, s => s.x == Screen.width && s.y == Screen.height);
                if (resolution < 0) resolution = sizes.Length - 1;
            }
            if (window < 0) window = Screen.fullScreenMode == FullScreenMode.Windowed ? 2 : Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 1 : 0;
            int r = row.Step("Resolución", $"{sizes[resolution].x} × {sizes[resolution].y}", resolution, sizes.Length);
            int m = row.Step("Pantalla", new[] { "Completa sin bordes", "Completa", "Ventana" }[window], window, 3);
            if (r == resolution && m == window) return;
            resolution = r;
            window = m;
            Screen.SetResolution(sizes[r].x, sizes[r].y, m == 2 ? FullScreenMode.Windowed : m == 1 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow);
        }

        private static void Sound(Rows row)
        {
            PlayerPreferences.Volume = row.Slider("Volumen general", $"{PlayerPreferences.Volume * 100f:0} %", PlayerPreferences.Volume, 0f, 1f);
            AudioMix.Music = row.Slider("Música", $"{AudioMix.Music * 100f:0} %", AudioMix.Music, 0f, 1f);
            row.Space();
            row.Note("Recomendado", "auriculares: se oye por dónde viene");
            row.Note("Aviso", "hay sustos con ruidos fuertes y repentinos");
        }

        private static void Controls(Rows row)
        {
            PlayerPreferences.LookMultiplier = row.Slider("Sensibilidad del ratón", $"{PlayerPreferences.LookMultiplier:0.0}×", PlayerPreferences.LookMultiplier, 0.2f, 3f);
            PlayerPreferences.StickLookSensitivity = row.Slider("Sensibilidad del stick", $"{PlayerPreferences.StickLookSensitivity:0}°/s", PlayerPreferences.StickLookSensitivity, 60f, 360f);
            PlayerPreferences.StickDeadzone = row.Slider("Zona muerta del stick", $"{PlayerPreferences.StickDeadzone:0.00}", PlayerPreferences.StickDeadzone, 0.05f, 0.4f);
            PlayerPreferences.StickCurve = row.Slider("Curva del stick", $"{PlayerPreferences.StickCurve:0.0}", PlayerPreferences.StickCurve, 1f, 2.5f);
            PlayerPreferences.InvertY = row.Toggle("Invertir eje vertical del stick", PlayerPreferences.InvertY);
            row.Space();
            string[] keys = ControlInput.IsGamepad
                ? new[] { "Stick izquierdo", "Stick derecho", "L3", ControlInput.Button("Crouch"), ControlInput.Button("Interact"), ControlInput.Button("Flashlight"), ControlInput.Button("Battery"), ControlInput.Button("UseSelected"), $"{ControlInput.Button("Previous")} / {ControlInput.Button("Next")}", "Cruceta ↓", ControlInput.Button("Pause") }
                : new[] { "W A S D", "Ratón", "Mayús", "C", "E", "F", "R", "Clic", "1 - 4 · rueda", "G", "Esc" };
            string[] actions = { "Moverse", "Mirar", "Correr", "Agacharse", "Usar, recoger, esconderse y salir", "Linterna", "Cambiar la batería", "Usar el objeto elegido", "Elegir hueco", "Soltar", "Pausa" };
            for (int i = 0; i < actions.Length; i++) row.Note(actions[i], keys[i]);
        }

        /// <summary>Filas de etiqueta a la izquierda y control a la derecha.</summary>
        private sealed class Rows
        {
            private readonly float x, w;
            private float y;
            private bool suppressHorizontalRepeat;
            public Rows(float x, float y, float w) { this.x = x; this.y = y; this.w = w; }

            private Rect Next(float height = 38f, bool interactive = false)
            {
                var r = new Rect(x, y, w, HudSkin.S(height));
                y += r.height;
                if (interactive)
                {
                    int index = controlIndex++;
                    if (index == focusIndex) HudSkin.Border(r, HudSkin.S(1.5f), HudSkin.Accent);
                }
                return r;
            }

            public void Space() => y += HudSkin.S(12);
            public void SuppressHorizontalRepeatForNextStep() => suppressHorizontalRepeat = true;

            private static Rect Right(Rect r) => new Rect(r.x + r.width * 0.50f, r.y, r.width * 0.50f, r.height);
            private static void Name(Rect r, string text) => GUI.Label(new Rect(r.x, r.y, r.width * 0.5f, r.height), text, HudSkin.Label(16, HudSkin.Text, TextAnchor.MiddleLeft));

            public void Note(string label, string value)
            {
                var r = Next(32f);
                Name(r, label);
                GUI.Label(Right(r), value, HudSkin.Label(15, HudSkin.TextDim, TextAnchor.MiddleRight));
            }

            public int Step(string label, string value, int index, int count)
            {
                var r = Next(interactive: true);
                Name(r, label);
                var c = Right(r);
                float b = HudSkin.S(30);
                var left = new Rect(c.x, c.y + HudSkin.S(4), b, b);
                var right = new Rect(c.xMax - b, c.y + HudSkin.S(4), b, b);
                GUI.Label(new Rect(left.xMax, c.y, right.x - left.xMax, c.height), value, HudSkin.Label(15, HudSkin.Text, TextAnchor.MiddleCenter));
                int id = controlIndex - 1;
                int step = 0;
                if (id == focusIndex)
                {
                    int horizontal = ConsumeHorizontal();
                    if (!suppressHorizontalRepeat) step = horizontal;
                }
                suppressHorizontalRepeat = false;
                if (step != 0) index = Mathf.Clamp(index + step, 0, count - 1);
                if (id == focusIndex && SubmitOnce()) index = (index + 1) % count;
                if (Arrow(left, "‹", index > 0)) index--;
                if (Arrow(right, "›", index < count - 1)) index++;
                return Mathf.Clamp(index, 0, count - 1);
            }

            private static bool Arrow(Rect r, string text, bool enabled)
            {
                bool over = enabled && r.Contains(Event.current.mousePosition);
                HudSkin.Rect(r, new Color(1f, 1f, 1f, over ? 0.14f : 0.05f));
                var c = over ? HudSkin.Accent : HudSkin.Text;
                c.a = enabled ? 1f : 0.2f;
                GUI.Label(r, text, HudSkin.Label(20, c, TextAnchor.MiddleCenter));
                return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
            }

            public bool Toggle(string label, bool value) => Step(label, value ? "Sí" : "No", value ? 1 : 0, 2) == 1;

            public float Slider(string label, string shown, float value, float min, float max)
            {
                var r = Next(interactive: true);
                Name(r, label);
                var c = Right(r);
                float text = HudSkin.S(64);
                var track = new Rect(c.x, c.y, c.width - text, c.height);
                GUI.Label(new Rect(track.xMax, c.y, text, c.height), shown, HudSkin.Label(15, HudSkin.Text, TextAnchor.MiddleRight));
                float k = Mathf.InverseLerp(min, max, value), line = HudSkin.S(4), knob = HudSkin.S(14);
                HudSkin.Rect(new Rect(track.x, track.center.y - line * 0.5f, track.width, line), new Color(1f, 1f, 1f, 0.13f));
                HudSkin.Rect(new Rect(track.x, track.center.y - line * 0.5f, track.width * k, line), HudSkin.Accent);
                HudSkin.Rect(new Rect(track.x + (track.width - knob * 0.5f) * k, track.center.y - knob * 0.5f, knob * 0.5f, knob), HudSkin.Text);
                if (controlIndex - 1 == focusIndex)
                {
                    int step = ConsumeHorizontal();
                    if (step != 0) value = Mathf.Clamp(value + step * (max - min) * 0.02f, min, max);
                }
                return GUI.HorizontalSlider(track, value, min, max, HudSkin.InvisibleTrack(track.height), HudSkin.InvisibleTrack(track.height));
            }

            public bool Link(string text)
            {
                var r = Next(interactive: true);
                var hit = new Rect(r.x, r.y, r.width * 0.5f, r.height);
                bool focused = controlIndex - 1 == focusIndex;
                GUI.Label(hit, text, HudSkin.Label(15, focused || hit.Contains(Event.current.mousePosition) ? HudSkin.Accent : HudSkin.TextDim, TextAnchor.MiddleLeft));
                return (focused && SubmitOnce()) || GUI.Button(hit, GUIContent.none, GUIStyle.none);
            }

            private static int ConsumeHorizontal()
            {
                int value = pendingHorizontal;
                pendingHorizontal = 0;
                return value;
            }

            private static bool SubmitOnce()
            {
                if (!ControlInput.SubmitPressed || submitFrame == Time.frameCount) return false;
                submitFrame = Time.frameCount;
                ControlInput.BlockGameplayThisFrame();
                return true;
            }
        }
    }
}
