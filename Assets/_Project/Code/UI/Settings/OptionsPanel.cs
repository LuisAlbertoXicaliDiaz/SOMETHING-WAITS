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

        private static readonly (string key, string action)[] Keys =
        {
            ("W A S D", "Moverse"), ("Ratón", "Mirar"), ("Mayús", "Correr"), ("C", "Agacharse"), ("E", "Usar, recoger, esconderse y salir"),
            ("F", "Linterna"), ("R", "Cambiar la batería"), ("Clic", "Usar el objeto elegido"), ("1 - 4 · rueda", "Elegir hueco"), ("G", "Soltar"), ("Esc", "Pausa"),
        };

        public static void Draw(Rect area)
        {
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
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) tab = i;
            }
            y += HudSkin.S(62);
            var row = new Rows(x, y, w);
            if (tab == 0) Graphics(row);
            else if (tab == 1) Sound(row);
            else Controls(row);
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
            if (resolution < 0)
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
            row.Space();
            foreach (var (key, action) in Keys) row.Note(action, key);
        }

        /// <summary>Filas de etiqueta a la izquierda y control a la derecha.</summary>
        private sealed class Rows
        {
            private readonly float x, w;
            private float y;
            public Rows(float x, float y, float w) { this.x = x; this.y = y; this.w = w; }

            private Rect Next(float height = 38f)
            {
                var r = new Rect(x, y, w, HudSkin.S(height));
                y += r.height;
                return r;
            }

            public void Space() => y += HudSkin.S(12);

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
                var r = Next();
                Name(r, label);
                var c = Right(r);
                float b = HudSkin.S(30);
                var left = new Rect(c.x, c.y + HudSkin.S(4), b, b);
                var right = new Rect(c.xMax - b, c.y + HudSkin.S(4), b, b);
                GUI.Label(new Rect(left.xMax, c.y, right.x - left.xMax, c.height), value, HudSkin.Label(15, HudSkin.Text, TextAnchor.MiddleCenter));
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
                var r = Next();
                Name(r, label);
                var c = Right(r);
                float text = HudSkin.S(64);
                var track = new Rect(c.x, c.y, c.width - text, c.height);
                GUI.Label(new Rect(track.xMax, c.y, text, c.height), shown, HudSkin.Label(15, HudSkin.Text, TextAnchor.MiddleRight));
                float k = Mathf.InverseLerp(min, max, value), line = HudSkin.S(4), knob = HudSkin.S(14);
                HudSkin.Rect(new Rect(track.x, track.center.y - line * 0.5f, track.width, line), new Color(1f, 1f, 1f, 0.13f));
                HudSkin.Rect(new Rect(track.x, track.center.y - line * 0.5f, track.width * k, line), HudSkin.Accent);
                HudSkin.Rect(new Rect(track.x + (track.width - knob * 0.5f) * k, track.center.y - knob * 0.5f, knob * 0.5f, knob), HudSkin.Text);
                return GUI.HorizontalSlider(track, value, min, max, HudSkin.InvisibleTrack(track.height), HudSkin.InvisibleTrack(track.height));
            }

            public bool Link(string text)
            {
                var r = Next();
                var hit = new Rect(r.x, r.y, r.width * 0.5f, r.height);
                GUI.Label(hit, text, HudSkin.Label(15, hit.Contains(Event.current.mousePosition) ? HudSkin.Accent : HudSkin.TextDim, TextAnchor.MiddleLeft));
                return GUI.Button(hit, GUIContent.none, GUIStyle.none);
            }
        }
    }
}
