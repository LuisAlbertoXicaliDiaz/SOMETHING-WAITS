using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Estilo visual del HUD provisional (IMGUI): colores, texturas planas y tipografía escalada
    /// a la resolución. Se sustituirá con la UI definitiva; no es arte final.
    /// </summary>
    internal static class HudSkin
    {
        public static readonly Color Text = new Color(0.92f, 0.92f, 0.88f);
        public static readonly Color TextDim = new Color(0.62f, 0.64f, 0.62f);
        public static readonly Color Accent = new Color(0.86f, 0.72f, 0.45f);    // ámbar apagado
        public static readonly Color Danger = new Color(0.90f, 0.42f, 0.36f);
        public static readonly Color Panel = new Color(0.05f, 0.06f, 0.07f, 0.78f);
        public static readonly Color PanelLight = new Color(0.14f, 0.15f, 0.16f, 0.85f);
        public static readonly Color Overlay = new Color(0f, 0f, 0f, 0.55f);

        private static Texture2D white;
        private static GUIStyle label, title, button, field;
        private static int builtForHeight;

        public static float Scale => Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);
        public static float S(float px) => px * Scale;

        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                }
                return white;
            }
        }

        private static void EnsureStyles()
        {
            if (label != null && builtForHeight == Screen.height) return;
            builtForHeight = Screen.height;

            label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(S(17)), wordWrap = false, richText = false };
            label.normal.textColor = Text;

            title = new GUIStyle(label) { fontSize = Mathf.RoundToInt(S(40)), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(S(18)), fixedHeight = S(44) };
            button.normal.background = Solid(new Color(0.18f, 0.19f, 0.20f, 0.95f));
            button.hover.background = Solid(new Color(0.28f, 0.26f, 0.22f, 1f));
            button.active.background = Solid(new Color(0.40f, 0.34f, 0.24f, 1f));
            button.normal.textColor = button.hover.textColor = button.active.textColor = Text;

            field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(S(18)), fixedHeight = S(36), padding = new RectOffset(10, 10, 6, 6) };
            field.normal.background = field.focused.background = field.hover.background = Solid(new Color(0.10f, 0.11f, 0.12f, 1f));
            field.normal.textColor = field.focused.textColor = field.hover.textColor = Text;
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        public static GUIStyle Label(float size, Color color, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
        {
            EnsureStyles();
            var s = new GUIStyle(label) { fontSize = Mathf.RoundToInt(S(size)), alignment = anchor, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal };
            s.normal.textColor = color;
            return s;
        }

        public static GUIStyle Title { get { EnsureStyles(); return title; } }

        /// <summary>Estilo de título que reduce la letra hasta que el texto cabe en el ancho dado.</summary>
        public static GUIStyle TitleFitting(string text, float width)
        {
            EnsureStyles();
            var s = new GUIStyle(title);
            var content = new GUIContent(text);
            while (s.fontSize > 12 && s.CalcSize(content).x > width) s.fontSize -= 1;
            return s;
        }
        public static GUIStyle Button { get { EnsureStyles(); return button; } }
        public static GUIStyle Field { get { EnsureStyles(); return field; } }

        public static void Rect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public static void Border(Rect r, float thickness, Color c)
        {
            Rect(new Rect(r.x, r.y, r.width, thickness), c);
            Rect(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
            Rect(new Rect(r.x, r.y, thickness, r.height), c);
            Rect(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
        }

        /// <summary>Texto con sombra para que se lea sobre cualquier fondo.</summary>
        public static void Shadowed(Rect r, string text, GUIStyle style)
        {
            var shadow = new GUIStyle(style);
            shadow.normal.textColor = new Color(0f, 0f, 0f, 0.8f * style.normal.textColor.a);
            float o = Mathf.Max(1f, S(1.5f));
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, shadow);
            GUI.Label(r, text, style);
        }
    }
}
