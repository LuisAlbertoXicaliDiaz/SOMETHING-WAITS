using System;
using System.Collections.Generic;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Estilo visual común de la interfaz (IMGUI): atmósfera de terror sobrio sin cajas rígidas,
    /// tipografía Special Elite para título/menús e IBM Plex Mono para el HUD industrial,
    /// y caché completa de estilos y texturas sin asignaciones por fotograma.
    /// </summary>
    internal static class HudSkin
    {
        public enum Weight : byte { Regular = 0, Medium = 1, SemiBold = 2, Display = 3 }

        private readonly struct StyleKey : IEquatable<StyleKey>
        {
            public readonly int Size;
            public readonly TextAnchor Anchor;
            public readonly Weight Weight;
            public readonly bool Wrap;

            public StyleKey(int size, TextAnchor anchor, Weight weight, bool wrap)
            {
                Size = size;
                Anchor = anchor;
                Weight = weight;
                Wrap = wrap;
            }

            public bool Equals(StyleKey other) => Size == other.Size && Anchor == other.Anchor && Weight == other.Weight && Wrap == other.Wrap;
            public override bool Equals(object obj) => obj is StyleKey other && Equals(other);
            public override int GetHashCode() => (Size * 397) ^ ((int)Anchor * 31) ^ ((int)Weight * 7) ^ (Wrap ? 1 : 0);
        }

        // ---------------- Paleta única ----------------
        public static readonly Color BgDeep = new Color(0.012f, 0.015f, 0.017f, 0.90f);
        public static readonly Color Panel = new Color(0.022f, 0.027f, 0.030f, 0.78f);
        public static readonly Color PanelLight = new Color(0.068f, 0.076f, 0.080f, 0.84f);
        public static readonly Color PanelPressed = new Color(0.140f, 0.115f, 0.078f, 0.90f);
        public static readonly Color Hairline = new Color(0.72f, 0.74f, 0.70f, 0.15f);
        public static readonly Color Text = new Color(0.90f, 0.89f, 0.85f, 1f);         // blanco hueso cálido
        public static readonly Color TextDim = new Color(0.60f, 0.62f, 0.59f, 1f);
        public static readonly Color TextMuted = new Color(0.41f, 0.43f, 0.42f, 1f);
        public static readonly Color Accent = new Color(0.89f, 0.66f, 0.32f, 1f);       // ámbar tungsteno
        public static readonly Color Danger = new Color(0.86f, 0.23f, 0.20f, 1f);       // rojo solo para peligro/daño
        public static readonly Color Overlay = new Color(0.008f, 0.010f, 0.012f, 0.68f);

        // ---------------- Navegación de menú ----------------
        private static int menuFocus, menuIndex, menuCount, submitFrame = -1;
        private static float nextRepeat, nextRepeatX;
        private static int lastDirection, lastDirectionX;
        private static int gridStart = -1, gridCount, gridColumns = 1;

        /// <summary>Izquierda/derecha de este fotograma (-1, 0, 1) cuando el foco no está en una cuadrícula: para los selectores «‹ ›».</summary>
        public static int MenuHorizontal { get; private set; }
        /// <summary>El último <see cref="MenuItem"/> dibujado tenía el foco.</summary>
        public static bool LastItemFocused { get; private set; }

        /// <summary>
        /// Los elementos <paramref name="start"/>…start+count-1 del próximo menú forman una cuadrícula de <paramref name="columns"/> columnas:
        /// arriba/abajo cambian de fila y izquierda/derecha de columna. Llamar antes de <see cref="BeginMenu"/> en cada dibujado.
        /// </summary>
        public static void MenuGrid(int start, int count, int columns)
        {
            gridStart = start;
            gridCount = Mathf.Max(0, count);
            gridColumns = Mathf.Max(1, columns);
        }
        private static readonly float[] ItemBlend = new float[16];
        internal static int FocusIndex => menuFocus;
        internal static int ItemCount => menuCount;
        /// <summary>Lleva el foco a otra entrada de esta misma pantalla. Para una pantalla nueva, <see cref="ResetFocus"/>.</summary>
        internal static void FocusOn(int index) => menuFocus = index;

        // ---------------- Caché de recursos ----------------
        private static Texture2D white, fade, fadeRight, fadeBottom, fadeCenter, fadeVertical, glow, fogTex, moteTex, menuBackdrop, corner;
        private static Font fontDisplay, fontRegular, fontMedium, fontSemiBold;
        private static bool fontsLoaded, backdropLoaded;
        private static GUIStyle baseLabel, title, button, field, invisibleTrack;
        private static readonly Dictionary<StyleKey, GUIStyle> LabelCache = new();
        private static readonly GUIContent TempContent = new();
        private static int builtForHeight;
        private static float builtForText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetNavigation()
        {
            menuFocus = menuIndex = menuCount = 0;
            submitFrame = heldUntil = -1;
            nextRepeat = 0f;
            lastDirection = 0;
            Array.Clear(ItemBlend, 0, ItemBlend.Length);
            LabelCache.Clear();
            baseLabel = title = button = field = invisibleTrack = null;
            builtForHeight = 0;
            fontsLoaded = backdropLoaded = false;
            fontDisplay = fontRegular = fontMedium = fontSemiBold = null;
            white = fade = fadeRight = fadeBottom = fadeCenter = fadeVertical = glow = fogTex = moteTex = menuBackdrop = corner = null;
        }

        private static int heldUntil = -1;
        /// <summary>Mientras se escribe en un campo, las teclas son letras: no mueven el foco ni aceptan. Se llama en cada dibujado.</summary>
        public static void HoldMenu() => heldUntil = Time.frameCount + 1;
        private static bool MenuHeld => Time.frameCount <= heldUntil;

        /// <summary>El ratón está encima y es lo que se está usando. Con el mando, un puntero olvidado sobre una foto ni la enciende ni se lleva la pulsación.</summary>
        public static bool Hovers(Rect r) => !ControlInput.IsGamepad && r.Contains(Event.current.mousePosition);

        // Dónde quedó cada entrada la última vez que se pintó: arriba, abajo, izquierda y derecha van a lo que hay de verdad en ese lado.
        private const int MostItems = 48;
        private static readonly Rect[] places = new Rect[MostItems];
        private static int placed, sidesItem = -1;
        private static bool leftTaken, rightTaken;

        private static void Place(int index, Rect r)
        {
            if (Event.current.type != EventType.Repaint || index >= MostItems) return;
            places[index] = r;
            placed = index + 1;
        }

        /// <summary>La entrada recién dibujada usa izquierda y derecha para sí (un selector) mientras le quede a dónde ir por ese lado.</summary>
        public static void ClaimSides(bool left, bool right)
        {
            if (Event.current.type == EventType.Repaint && LastItemFocused) (sidesItem, leftTaken, rightTaken) = (menuIndex - 1, left, right);
        }

        /// <summary>
        /// La entrada más cercana en esa dirección, por su sitio en la pantalla. En vertical solo cuentan las de la misma columna y al llegar al final
        /// se vuelve por el otro lado; en horizontal vale cualquiera de ese lado, mejor cuanto más a la altura.
        /// </summary>
        public static int Steer(System.Collections.Generic.IReadOnlyList<Rect> rects, int count, int focus, int dx, int dy)
        {
            if (count <= 1 || focus < 0 || focus >= count || dx == 0 && dy == 0) return focus;
            var from = rects[focus];
            int best = -1, wrap = -1;
            float bestScore = float.MaxValue, wrapScore = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (i == focus) continue;
                var to = rects[i];
                float ahead = dy != 0 ? (to.center.y - from.center.y) * dy : (to.center.x - from.center.x) * dx;
                float aside = dy != 0 ? Mathf.Max(0f, Mathf.Max(to.xMin - from.xMax, from.xMin - to.xMax)) : Mathf.Max(0f, Mathf.Max(to.yMin - from.yMax, from.yMin - to.yMax));
                float off = dy != 0 ? Mathf.Abs(to.center.x - from.center.x) : Mathf.Abs(to.center.y - from.center.y);
                if (dy != 0 && aside > 0f) continue;
                if (dx != 0 && Mathf.Min(to.xMax, from.xMax) - Mathf.Max(to.xMin, from.xMin) > 0.5f * Mathf.Min(to.width, from.width)) continue; // está encima o debajo, no al lado
                if (ahead > 1f)
                {
                    float score = ahead + 3f * aside + 0.5f * off;
                    if (score < bestScore) (best, bestScore) = (i, score);
                }
                else if (dy != 0 && ahead < -1f && ahead + 0.1f * off < wrapScore) (wrap, wrapScore) = (i, ahead + 0.1f * off);
            }
            return best >= 0 ? best : wrap >= 0 ? wrap : focus;
        }

        /// <param name="pages">Izquierda y derecha son siempre para <see cref="MenuHorizontal"/> (pasar de ficha).</param>
        public static void BeginMenu(int itemCount, bool pages = false)
        {
            menuIndex = 0;
            menuCount = itemCount;
            if (menuCount <= 0) return;
            menuFocus = Mathf.Clamp(menuFocus, 0, menuCount - 1);
            if (sidesItem != menuFocus) sidesItem = -1;
            if (MenuHeld) { MenuHorizontal = 0; gridStart = -1; return; }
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

            float x = ControlInput.Navigate.x;
            int axisX = x > 0.55f ? 1 : x < -0.55f ? -1 : 0, horizontal = 0;
            if (axisDirection != 0 && Mathf.Abs(y) >= Mathf.Abs(x)) axisX = 0; // en diagonal manda lo que más se empuja
            bool freshX = axisX != lastDirectionX;
            if (axisX != 0 && (axisX != lastDirectionX || now >= nextRepeatX))
            {
                horizontal = axisX;
                nextRepeatX = now + (axisX == lastDirectionX ? 0.16f : 0.35f);
            }
            lastDirectionX = axisX;

            bool inGrid = gridStart >= 0 && menuFocus >= gridStart && menuFocus < gridStart + gridCount;
            bool own = pages || sidesItem == menuFocus && (horizontal < 0 ? leftTaken : rightTaken);
            MenuHorizontal = own || placed != menuCount && !inGrid ? horizontal : 0;
            int before = menuFocus;
            if (placed != menuCount) menuFocus = MoveFocus(menuFocus, menuCount, gridStart, gridCount, gridColumns, direction, pages ? 0 : horizontal); // aún no se ha pintado: por orden
            else if (direction != 0) menuFocus = Steer(places, menuCount, menuFocus, 0, direction);
            else if (horizontal != 0 && !own && (sidesItem != menuFocus || freshX)) menuFocus = Steer(places, menuCount, menuFocus, horizontal, 0); // del final de un selector solo se sale con otra pulsación
            if (menuFocus != before) UiSounds.Move();
            gridStart = -1; // la cuadrícula se declara en cada dibujado
        }

        /// <summary>
        /// Siguiente foco de un menú vertical con una cuadrícula opcional (<paramref name="gridStart"/> &lt; 0: sin cuadrícula).
        /// Dentro de la cuadrícula, arriba/abajo cambian de fila y izquierda/derecha de columna; fuera, izquierda/derecha no mueven el foco.
        /// </summary>
        public static int MoveFocus(int focus, int count, int gridStart, int gridCount, int columns, int vertical, int horizontal)
        {
            if (count <= 0) return 0;
            bool grid = gridStart >= 0 && gridCount > 0 && gridStart + gridCount <= count;
            columns = Mathf.Max(1, columns);
            bool inGrid = grid && focus >= gridStart && focus < gridStart + gridCount;
            if (inGrid && horizontal != 0)
            {
                int local = focus - gridStart, column = local % columns, target = local + horizontal;
                if (column + horizontal >= 0 && column + horizontal < columns && target >= 0 && target < gridCount) focus = gridStart + target;
            }
            if (vertical == 0) return focus;
            if (inGrid)
            {
                int local = focus - gridStart, target = local + vertical * columns;
                focus = target < 0 ? gridStart - 1
                    : target >= gridCount ? (local / columns < (gridCount - 1) / columns ? gridStart + gridCount - 1 : gridStart + gridCount)
                    : gridStart + target;
                return (focus + count) % count;
            }
            if (grid && vertical < 0 && focus == gridStart + gridCount)
                return gridStart + (gridCount - 1) / columns * columns; // al subir, primera columna de la última fila
            return (focus + vertical + count) % count;
        }

        public static void ResetFocus(int index = 0)
        {
            menuFocus = Mathf.Max(0, index);
            placed = 0; // otra pantalla: sus sitios se saben al pintarla
            sidesItem = -1;
            lastDirection = 0;
            nextRepeat = 0f;
        }

        public static float Scale => Mathf.Clamp(Screen.height / 1080f, 0.70f, 2f);
        public static float S(float px) => px * Scale;
        public static float TextScale => AccessibilityPreferences.TextSizeMultiplier;
        public static float TS(float px) => px * Scale * TextScale;

        public static Font FontFor(Weight weight)
        {
            EnsureFonts();
            return weight switch
            {
                Weight.Display => fontDisplay != null ? fontDisplay : fontRegular,
                Weight.SemiBold => fontSemiBold != null ? fontSemiBold : fontMedium != null ? fontMedium : fontRegular,
                Weight.Medium => fontMedium != null ? fontMedium : fontRegular,
                _ => fontRegular,
            };
        }

        private static void EnsureFonts()
        {
            if (fontsLoaded) return;
            fontsLoaded = true;
            fontDisplay = Resources.Load<Font>("UI/Fonts/SpecialElite-Regular");
            fontRegular = Resources.Load<Font>("UI/Fonts/IBMPlexMono-Regular");
            fontMedium = Resources.Load<Font>("UI/Fonts/IBMPlexMono-Medium");
            fontSemiBold = Resources.Load<Font>("UI/Fonts/IBMPlexMono-SemiBold");
        }

        public static Texture2D MenuBackdrop
        {
            get
            {
                if (!backdropLoaded)
                {
                    backdropLoaded = true;
                    menuBackdrop = Resources.Load<Texture2D>("UI/Backdrop/menu_backdrop");
                }
                return menuBackdrop;
            }
        }

        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                    white.SetPixel(0, 0, Color.white);
                    white.Apply(false);
                }
                return white;
            }
        }

        /// <summary>Degradado horizontal: opaco a la izquierda, transparente a la derecha.</summary>
        public static Texture2D Fade
        {
            get
            {
                if (fade != null) return fade;
                fade = new Texture2D(256, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 256; x++)
                    fade.SetPixel(x, 0, new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, x / 255f)));
                fade.Apply(false);
                return fade;
            }
        }

        /// <summary>Degradado horizontal inverso: transparente a la izquierda, opaco a la derecha.</summary>
        public static Texture2D FadeRight
        {
            get
            {
                if (fadeRight != null) return fadeRight;
                fadeRight = new Texture2D(256, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 256; x++)
                    fadeRight.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, x / 255f)));
                fadeRight.Apply(false);
                return fadeRight;
            }
        }

        /// <summary>Degradado horizontal simétrico: transparente en ambos lados, sólido en el centro (sin bordes duros).</summary>
        public static Texture2D FadeCenter
        {
            get
            {
                if (fadeCenter != null) return fadeCenter;
                fadeCenter = new Texture2D(256, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 256; x++)
                {
                    float t = x / 255f;
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) / 0.22f);
                    fadeCenter.SetPixel(x, 0, new Color(1f, 1f, 1f, edge));
                }
                fadeCenter.Apply(false);
                return fadeCenter;
            }
        }

        /// <summary>Degradado vertical: transparente arriba, opaco abajo.</summary>
        public static Texture2D FadeBottom
        {
            get
            {
                if (fadeBottom != null) return fadeBottom;
                fadeBottom = new Texture2D(1, 128, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 128; y++)
                    fadeBottom.SetPixel(0, y, new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, y / 127f)));
                fadeBottom.Apply(false);
                return fadeBottom;
            }
        }

        /// <summary>Degradado vertical simétrico: transparente arriba y abajo, opaco en el centro.</summary>
        public static Texture2D FadeVertical
        {
            get
            {
                if (fadeVertical != null) return fadeVertical;
                fadeVertical = new Texture2D(1, 256, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 256; y++)
                {
                    float t = y / 255f;
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) / 0.24f);
                    fadeVertical.SetPixel(0, y, new Color(1f, 1f, 1f, edge));
                }
                fadeVertical.Apply(false);
                return fadeVertical;
            }
        }

        /// <summary>Fondo de los bloques de la esquina derecha: opaco, con el lado izquierdo y los bordes de arriba y abajo difuminados.</summary>
        private static Texture2D CornerTex
        {
            get
            {
                if (corner != null) return corner;
                const int w = 128, h = 64;
                corner = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float v = (y + 0.5f) / h, side = Mathf.SmoothStep(0f, 1f, (x + 0.5f) / w / 0.16f), edge = Mathf.SmoothStep(0f, 1f, Mathf.Min(v, 1f - v) / 0.14f);
                        corner.SetPixel(x, y, new Color(1f, 1f, 1f, side * edge));
                    }
                corner.Apply(false);
                return corner;
            }
        }

        /// <summary>Lo menos que se atenúan los bloques de la esquina derecha (linterna y habilidad): siempre se tienen que poder leer.</summary>
        public const float DefaultCornerRest = 0.92f;
        public static float CornerRest => GraphicsPreferences.HudOpacity;

        /// <summary>Oscurece detrás de <paramref name="area"/>, hasta el borde derecho de la pantalla.</summary>
        public static void CornerShade(Rect area, float alpha)
        {
            if (0.80f * alpha < Faint || Event.current.type != EventType.Repaint) return;
            float left = area.x - S(46f);
            var old = GUI.color;
            GUI.color = new Color(0.010f, 0.013f, 0.015f, 0.80f * alpha);
            GUI.DrawTexture(new Rect(left, area.y - S(16f), Screen.width - left, area.height + S(32f)), CornerTex);
            GUI.color = old;
        }

        /// <summary>Lo mismo hacia el borde izquierdo.</summary>
        public static void CornerShadeLeft(Rect area, float alpha)
        {
            if (0.80f * alpha < Faint || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = new Color(0.010f, 0.013f, 0.015f, 0.80f * alpha);
            GUI.DrawTextureWithTexCoords(new Rect(0f, area.y - S(16f), area.xMax + S(46f), area.height + S(32f)), CornerTex, new Rect(1f, 0f, -1f, 1f));
            GUI.color = old;
        }

        /// <summary>Halo radial difuso (brillo cálido del título, bombilla, texto elegido o alertas suaves).</summary>
        public static Texture2D Glow
        {
            get
            {
                if (glow != null) return glow;
                const int n = 128;
                glow = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                        float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                        glow.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                glow.Apply(false);
                return glow;
            }
        }

        /// <summary>Niebla orgánica envolvente en horizontal para la atmósfera del menú principal.</summary>
        public static Texture2D FogTex
        {
            get
            {
                if (fogTex != null) return fogTex;
                const int w = 256, h = 128;
                fogTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat };
                for (int y = 0; y < h; y++)
                {
                    float vy = y / (float)(h - 1);
                    float vFade = Mathf.Sin(vy * Mathf.PI);
                    for (int x = 0; x < w; x++)
                    {
                        float ang = x / (float)w * Mathf.PI * 2f;
                        float nx = Mathf.Cos(ang) * 1.4f + 4.1f;
                        float nz = Mathf.Sin(ang) * 1.4f + 7.3f;
                        float n1 = Mathf.PerlinNoise(nx + vy * 0.9f, nz + vy * 2.2f);
                        float n2 = Mathf.PerlinNoise(nx * 2.1f + 12f, nz * 2.1f + vy * 3.8f);
                        float a = Mathf.SmoothStep(0.32f, 0.88f, n1 * 0.65f + n2 * 0.35f) * vFade;
                        fogTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                fogTex.Apply(false);
                return fogTex;
            }
        }

        public static Texture2D MoteTex
        {
            get
            {
                if (moteTex != null) return moteTex;
                const int n = 32;
                moteTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                        float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                        moteTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                moteTex.Apply(false);
                return moteTex;
            }
        }

        private static void EnsureStyles()
        {
            EnsureFonts();
            if (baseLabel != null && builtForHeight == Screen.height && Mathf.Approximately(builtForText, TextScale)) return;
            builtForHeight = Screen.height;
            builtForText = TextScale;
            LabelCache.Clear();

            var regular = FontFor(Weight.Regular);
            var display = FontFor(Weight.Display);

            baseLabel = new GUIStyle(GUI.skin.label)
            {
                font = regular,
                fontSize = Mathf.RoundToInt(S(16)),
                wordWrap = false,
                richText = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
            };
            baseLabel.normal.textColor = Text;

            title = new GUIStyle(baseLabel)
            {
                font = display,
                fontSize = Mathf.RoundToInt(S(42)),
                alignment = TextAnchor.MiddleCenter,
            };

            button = new GUIStyle(GUI.skin.button)
            {
                font = FontFor(Weight.Medium),
                fontSize = Mathf.RoundToInt(S(16)),
                fixedHeight = S(42),
            };
            button.normal.background = Solid(Panel);
            button.hover.background = Solid(PanelLight);
            button.active.background = Solid(PanelPressed);
            button.normal.textColor = button.hover.textColor = button.active.textColor = Text;

            field = new GUIStyle(GUI.skin.textField)
            {
                font = regular,
                fontSize = Mathf.RoundToInt(TS(18)),
                fixedHeight = 0f,
                // Sin margen arriba ni abajo: a 720p el de antes cortaba los rabos de «y», «g» y «j».
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(4, 8, 0, 0),
            };
            var fieldBg = Solid(new Color(0.012f, 0.016f, 0.018f, 0.20f));
            var fieldFocus = Solid(new Color(0.045f, 0.038f, 0.026f, 0.36f));
            field.normal.background = field.hover.background = fieldBg;
            field.focused.background = fieldFocus;
            field.normal.textColor = field.hover.textColor = Text;
            field.focused.textColor = new Color(1f, 0.91f, 0.72f, 1f);

            invisibleTrack = new GUIStyle { fixedWidth = 0f };
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply(false);
            return t;
        }

        public static GUIStyle Label(float size, Color color, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false) =>
            Label(size, color, anchor, bold ? Weight.SemiBold : Weight.Regular, wrap: false);

        /// <summary>Devuelve un GUIStyle en caché (sin asignaciones por fotograma) configurado con el color pedido.</summary>
        public static GUIStyle Label(float size, Color color, TextAnchor anchor, Weight weight, bool wrap = false)
        {
            EnsureStyles();
            int px = Mathf.Max(10, Mathf.RoundToInt(S(size) * TextScale));
            var key = new StyleKey(px, anchor, weight, wrap);
            if (!LabelCache.TryGetValue(key, out var s))
            {
                var f = FontFor(weight);
                s = new GUIStyle(baseLabel)
                {
                    font = f,
                    fontSize = px,
                    alignment = anchor,
                    wordWrap = wrap,
                    fontStyle = f == null && weight == Weight.SemiBold ? FontStyle.Bold : FontStyle.Normal,
                };
                LabelCache[key] = s;
            }
            s.normal.textColor = s.hover.textColor = color; // sin esto, el texto se vuelve blanco con el ratón encima
            return s;
        }

        public static float MeasureWidth(string text, GUIStyle style)
        {
            TempContent.text = text ?? string.Empty;
            return style.CalcSize(TempContent).x;
        }

        public static float MeasureHeight(string text, GUIStyle style, float width)
        {
            TempContent.text = text ?? string.Empty;
            return style.CalcHeight(TempContent, width);
        }

        public static GUIStyle Title { get { EnsureStyles(); return title; } }
        public static GUIStyle Button { get { EnsureStyles(); return button; } }
        public static GUIStyle Field { get { EnsureStyles(); return field; } }

        public static GUIStyle InvisibleTrack(float height)
        {
            EnsureStyles();
            invisibleTrack.fixedHeight = height;
            return invisibleTrack;
        }

        // ---------------- Primitivas suaves (sin cajas rígidas) ----------------

        /// <summary>Por debajo de esta opacidad no se ve: ni se dibuja.</summary>
        public const float Faint = 0.004f;

        public static void Rect(Rect r, Color c)
        {
            if (c.a < Faint || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public static void Border(Rect r, float thickness, Color c)
        {
            if (c.a < Faint || Event.current.type != EventType.Repaint) return;
            Rect(new Rect(r.x, r.y, r.width, thickness), c);
            Rect(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
            Rect(new Rect(r.x, r.y, thickness, r.height), c);
            Rect(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
        }

        public static void FadeRect(Rect r, Color c)
        {
            if (c.a < Faint || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Fade);
            GUI.color = old;
        }

        public static void FadeRightRect(Rect r, Color c)
        {
            if (c.a < Faint || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, FadeRight);
            GUI.color = old;
        }

        public static void FadeCenterRect(Rect r, Color c)
        {
            if (c.a < Faint || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, FadeCenter);
            GUI.color = old;
        }

        public static void FadeBottomRect(Rect r, Color c)
        {
            if (c.a < Faint || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, FadeBottom);
            GUI.color = old;
        }

        public static void FadeVerticalRect(Rect r, Color c)
        {
            if (c.a < Faint || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, FadeVertical);
            GUI.color = old;
        }

        /// <summary>Cortina vertical atmosférica de arriba a abajo con bordes suavemente fundidos (cero cajas).</summary>
        public static void VerticalCurtain(float x, float width, float alpha)
        {
            if (alpha <= 0.005f || Event.current.type != EventType.Repaint) return;
            float bleed = S(120f);
            FadeCenterRect(new Rect(x - bleed, 0f, width + bleed * 2f, Screen.height), new Color(0.006f, 0.009f, 0.011f, 0.80f * alpha));
        }

        public static void GlowRect(Rect r, Color c)
        {
            if (c.a < Faint || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Glow);
            GUI.color = old;
        }

        /// <summary>Franja oscura difuminada por los lados (sin bordes de ventana), con línea inferior opcional muy fina.</summary>
        public static void SoftStrip(Rect r, float alpha = 1f, bool danger = false, bool underline = true)
        {
            if (alpha <= 0.01f) return;
            var bg = danger ? new Color(0.11f, 0.018f, 0.016f, 0.84f * alpha) : new Color(0.012f, 0.015f, 0.017f, 0.76f * alpha);
            FadeCenterRect(r, bg);
            if (!underline) return;
            var line = danger ? new Color(Danger.r, Danger.g, Danger.b, 0.55f * alpha) : new Color(TextDim.r, TextDim.g, TextDim.b, 0.22f * alpha);
            FadeCenterRect(new Rect(r.x, r.yMax - 1f, r.width, 1f), line);
        }

        /// <summary>Panel sutil para subpaneles secundarios (sin escuadras ni marcos gruesos).</summary>
        public static void IndustrialPanel(Rect r, float alpha = 1f, bool accentLeft = false, bool danger = false)
        {
            if (alpha <= 0.01f) return;
            var bg = Panel;
            bg.a *= alpha;
            Rect(r, bg);
            if (accentLeft)
            {
                var bar = danger ? Danger : Accent;
                bar.a = 0.65f * alpha;
                Rect(new Rect(r.x, r.y, Mathf.Max(2f, S(2f)), r.height), bar);
            }
        }

        /// <summary>
        /// Entrada de menú de terror sin cajas ni recuadros: solo tipografía Special Elite sobre la oscuridad,
        /// con resplandor cálido suave al seleccionar o pasar el ratón.
        /// </summary>
        public static bool MenuItem(Rect r, string text, bool selected = false, bool enabled = true, float size = 27f)
        {
            int index = menuIndex++;
            bool focused = menuCount > 0 && index == menuFocus;
            LastItemFocused = focused;
            Place(index, r);
            bool over = enabled && Hovers(r);
            if (over && Event.current.type == EventType.Repaint) UiSounds.Hover(index, Event.current.mousePosition);
            bool pressed = over && Event.current.type == EventType.MouseDown;
            if (pressed) { menuFocus = index; focused = true; }

            float target = !enabled ? 0f : (over || focused) ? 1f : selected ? 0.55f : 0f;
            float blend = target;
            if (index >= 0 && index < ItemBlend.Length)
            {
                if (Event.current.type == EventType.Repaint)
                    ItemBlend[index] = Mathf.MoveTowards(ItemBlend[index], target, Time.unscaledDeltaTime * 7f);
                blend = ItemBlend[index];
            }

            if (blend > 0.01f)
            {
                // Resplandor cálido muy orgánico detrás del texto (nada de cajas rectangulares).
                var halo = pressed
                    ? new Color(Accent.r, Accent.g, Accent.b, 0.26f)
                    : new Color(Accent.r, Accent.g, Accent.b, 0.16f * blend);
                GlowRect(new Rect(r.x - S(30f), r.y - S(14f), r.width * 0.92f, r.height + S(28f)), halo);
                // Trazo sutil de subrayado difuminado bajo la palabra elegida.
                FadeRect(new Rect(r.x + S(8f), r.yMax - S(8f), r.width * 0.58f * blend, 1.5f), new Color(Accent.r, Accent.g, Accent.b, 0.60f * blend));
            }

            Color c = !enabled
                ? TextMuted
                : Color.Lerp(new Color(Text.r, Text.g, Text.b, 0.76f), new Color(1f, 0.87f, 0.62f, 1f), blend);
            float indent = S(8f + 10f * blend);
            // Con letra muy grande, una opción larga encoge lo justo para caber entera (medida con la sangría máxima: no tiembla).
            var style = Label(size, c, TextAnchor.MiddleLeft, Weight.Display);
            float wide = MeasureWidth(text, style), roomW = r.width - S(20f);
            if (wide > roomW) style = Label(size * roomW / wide, c, TextAnchor.MiddleLeft, Weight.Display);
            Shadowed(new Rect(r.x + indent, r.y, r.width - indent, r.height), text, style);

            bool clicked = enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (focused && enabled && Submitted()) { UiSounds.Choose(); return true; }
            if (clicked) { menuFocus = index; ControlInput.BlockGameplayThisFrame(); UiSounds.Choose(); }
            return clicked;
        }

        /// <summary>
        /// Zona pulsable sin dibujo propio (una foto, por ejemplo) que cuenta como entrada del menú: ratón, teclado y mando.
        /// Al elegirla no suena: cada pantalla pone lo suyo (papel, sello, interruptor).
        /// <paramref name="lit"/>: tiene el foco o el ratón encima. Sin <paramref name="enabled"/> se puede pasar por ella, pero no elegirla.
        /// </summary>
        public static bool MenuTile(Rect r, bool enabled, out bool lit, Rect? where = null)
        {
            int index = menuIndex++;
            bool focused = menuCount > 0 && index == menuFocus;
            LastItemFocused = focused;
            Place(index, where ?? r);
            bool over = enabled && Hovers(r);
            if (over && Event.current.type == EventType.Repaint) UiSounds.Hover(index, Event.current.mousePosition);
            lit = focused || over;
            if (enabled && GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                menuFocus = index;
                ControlInput.BlockGameplayThisFrame();
                return true;
            }
            return focused && enabled && Submitted();
        }

        /// <summary>Aceptar pulsado en este fotograma; se atiende una sola vez.</summary>
        private static bool Submitted()
        {
            if (MenuHeld) return false;
            bool submit = (ControlInput.SubmitPressed || (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))) && submitFrame != Time.frameCount;
            if (!submit) return false;
            submitFrame = Time.frameCount;
            ControlInput.BlockGameplayThisFrame();
            if (Event.current.type == EventType.KeyDown) Event.current.Use();
            return true;
        }

        /// <summary>Texto con sombra limpia de 1 px en coordenadas enteras (evita borrosidad subpíxel y doble contorno).</summary>
        public static void Shadowed(Rect r, string text, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            var fg = style.normal.textColor;
            if (fg.a < Faint) return;
            TempContent.text = text;
            var crisp = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));
            style.normal.textColor = style.hover.textColor = new Color(0f, 0f, 0f, 0.72f * fg.a);
            GUI.Label(new Rect(crisp.x + 1f, crisp.y + 1f, crisp.width, crisp.height), TempContent, style);
            style.normal.textColor = style.hover.textColor = fg;
            GUI.Label(crisp, TempContent, style);
        }
    }

    /// <summary>Medidas de texto ya hechas: con el mismo texto, estilo y ancho el resultado no cambia.</summary>
    internal static class HudMeasure
    {
        private const int Most = 256;
        private static readonly Dictionary<(string, GUIStyle, float), float> sizes = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => sizes.Clear();

        // HudSkin crea estilos nuevos al cambiar la resolución o el tamaño de letra: las medidas viejas no se reutilizan.
        public static float Width(string text, GUIStyle style)
        {
            var key = (text, style, -1f);
            if (sizes.TryGetValue(key, out float w)) return w;
            if (sizes.Count >= Most) sizes.Clear();
            return sizes[key] = HudSkin.MeasureWidth(text, style);
        }

        public static float Height(string text, GUIStyle style, float width)
        {
            var key = (text, style, width);
            if (sizes.TryGetValue(key, out float h)) return h;
            if (sizes.Count >= Most) sizes.Clear();
            return sizes[key] = HudSkin.MeasureHeight(text, style, width);
        }
    }

    /// <summary>Nombres de jugador sin crear una cadena en cada fotograma: se vuelven a leer cada medio segundo.</summary>
    internal static class HudNames
    {
        private const float Again = 0.5f;
        private const int Most = 64;
        private static readonly Dictionary<Component, (PlayerIdentity Who, string Name, float At)> names = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => names.Clear();

        /// <summary>El nombre de quien lleva <paramref name="on"/>, o null si no es un jugador.</summary>
        public static string Of(Component on)
        {
            if (on == null) return null;
            float now = Time.unscaledTime;
            if (names.TryGetValue(on, out var seen) && seen.Who != null && now < seen.At) return seen.Name;
            var who = seen.Who;
            if (who == null && !on.TryGetComponent(out who)) return null;
            string name = who.DisplayName;
            if (name == seen.Name) name = seen.Name; // la misma cadena: quien la compone no rehace su texto
            if (names.Count >= Most) names.Clear();
            names[on] = (who, name, now + Again);
            return name;
        }
    }
}
