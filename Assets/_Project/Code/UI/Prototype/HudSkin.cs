using UnityEngine;
using SomethingWaits.World;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Estilo visual del HUD provisional (IMGUI): colores, texturas planas y tipografía escalada
    /// a la resolución. Se sustituirá con la UI definitiva; no es arte final.
    /// </summary>
    internal static class HudSkin
    {
        private static int menuFocus, menuIndex, menuCount, submitFrame = -1;
        private static float nextRepeat;
        private static int lastDirection;
        internal static int FocusIndex => menuFocus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetNavigation() { menuFocus = menuIndex = menuCount = 0; submitFrame = -1; nextRepeat = 0f; lastDirection = 0; }

        public static void BeginMenu(int itemCount)
        {
            menuIndex = 0;
            menuCount = itemCount;
            if (menuCount <= 0) return;
            menuFocus = Mathf.Clamp(menuFocus, 0, menuCount - 1);
            int direction = 0;
            float y = ControlInput.Navigate.y;
            int axisDirection = y > 0.55f ? -1 : y < -0.55f ? 1 : 0;
            float now = Time.unscaledTime;
            if (axisDirection != 0 && (axisDirection != lastDirection || now >= nextRepeat))
            {
                direction = axisDirection;
                nextRepeat = now + (axisDirection == lastDirection ? 0.12f : 0.35f);
            }
            lastDirection = axisDirection;
            if (direction != 0) menuFocus = (menuFocus + direction + menuCount) % menuCount;
        }

        public static void ResetFocus(int index = 0) { menuFocus = Mathf.Max(0, index); lastDirection = 0; nextRepeat = 0f; }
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

        /// <summary>Zona de arrastre sin dibujo: la barra se pinta aparte.</summary>
        public static GUIStyle InvisibleTrack(float height) => new GUIStyle { fixedHeight = height, fixedWidth = 0f };

        private static Texture2D fade;
        /// <summary>Degradado horizontal: opaco a la izquierda, transparente a la derecha.</summary>
        public static Texture2D Fade
        {
            get
            {
                if (fade != null) return fade;
                fade = new Texture2D(256, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 256; x++) fade.SetPixel(x, 0, new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, x / 255f)));
                fade.Apply();
                return fade;
            }
        }

        public static void FadeRect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Fade);
            GUI.color = old;
        }

        /// <summary>Entrada de menú: solo texto, con una marca ámbar al pasar por encima.</summary>
        public static bool MenuItem(Rect r, string text, bool selected = false, bool enabled = true)
        {
            int index = menuIndex++;
            bool focused = menuCount > 0 && index == menuFocus;
            bool over = enabled && r.Contains(Event.current.mousePosition);
            if (over && Event.current.type == EventType.MouseDown) { menuFocus = index; focused = true; }
            if (over || selected || focused)
            {
                FadeRect(r, new Color(Accent.r, Accent.g, Accent.b, over ? 0.20f : focused ? 0.18f : 0.11f));
                Rect(new Rect(r.x, r.y, S(focused ? 4 : 3), r.height), Accent);
            }
            var c = over || selected || focused ? Accent : Text;
            c.a = enabled ? 1f : 0.35f;
            Shadowed(new Rect(r.x + S(over || focused ? 24 : 18), r.y, r.width, r.height), text, Label(24, c, TextAnchor.MiddleLeft));
            bool clicked = enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
            bool submit = (ControlInput.SubmitPressed || (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))) && submitFrame != Time.frameCount;
            if (submit && focused && enabled)
            {
                submitFrame = Time.frameCount;
                ControlInput.BlockGameplayThisFrame();
                if (Event.current.type == EventType.KeyDown) Event.current.Use();
                return true;
            }
            if (clicked) { menuFocus = index; ControlInput.BlockGameplayThisFrame(); }
            return clicked;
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
