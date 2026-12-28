using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// El expediente del equipo: la misma hoja, limpia al entrar (<see cref="LobbyHud"/>) y al salir (<see cref="ReturnHud"/>), manchada al perder (<see cref="DefeatHud"/>).
    /// Las imágenes salen de Tools/generate-defeat-ui.py.
    /// </summary>
    internal static class CaseFile
    {
        public const float Aspect = 1280f / 1040f;
        public static readonly Color Ink = new Color(0.115f, 0.10f, 0.085f, 1f);
        public static readonly Color InkSoft = new Color(0.27f, 0.24f, 0.20f, 1f);
        public static readonly Color InkBlue = new Color(0.07f, 0.16f, 0.36f, 1f);
        /// <summary>Naranja quemado de los marcos: el ámbar del juego, oscurecido para que se lea sobre el papel.</summary>
        public static readonly Color Ember = new Color(0.83f, 0.40f, 0.09f, 1f);
        private static readonly float[] Tilts = { -11f, 7f, -6f, 12f, -9f, 5f };

        private static readonly Texture2D[] photos = new Texture2D[PlayerAppearance.Count];
        private static Texture2D clean, stained, noReturn, returned, ready;
        private static AudioClip thud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            System.Array.Clear(photos, 0, photos.Length);
            clean = stained = noReturn = returned = ready = null;
            thud = null;
        }

        public static Texture2D Clean => Load(ref clean, "hoja_limpia");
        public static Texture2D Stained => Load(ref stained, "hoja");
        public static Texture2D NoReturn => Load(ref noReturn, "sello");
        public static Texture2D Returned => Load(ref returned, "sello_regreso");
        public static Texture2D Ready => Load(ref ready, "sello_listo");

        public static Texture2D Photo(PlayerLook look)
        {
            int i = Mathf.Clamp((int)look, 0, photos.Length - 1);
            return Load(ref photos[i], "ficha_" + ((PlayerLook)i).ToString().ToLowerInvariant());
        }

        private static Texture2D Load(ref Texture2D cached, string name)
        {
            if (cached == null) cached = Resources.Load<Texture2D>("UI/Expediente/" + name);
            return cached;
        }

        /// <summary>A la derecha de la pantalla; a la izquierda queda la columna del título, como en el menú.</summary>
        public static Rect SheetRect(float w, float h)
        {
            float sheetW = Mathf.Min(w * 0.60f, h * 0.86f * Aspect), sheetH = sheetW / Aspect;
            return new Rect(w * 0.965f - sheetW, (h - sheetH) * 0.5f, sheetW, sheetH);
        }

        /// <summary>La luz que cae sobre la mesa, la sombra y la hoja.</summary>
        public static void DrawSheet(Rect s, Texture2D sheet, float alpha)
        {
            HudSkin.GlowRect(new Rect(s.x - s.width * 0.28f, s.y - s.height * 0.28f, s.width * 1.56f, s.height * 1.56f), new Color(0.95f, 0.78f, 0.50f, 0.13f * alpha));
            float drop = HudSkin.S(10f);
            HudSkin.Rect(new Rect(s.x + s.width * 0.025f + drop, s.y + s.height * 0.03f + drop, s.width * 0.95f, s.height * 0.94f), new Color(0f, 0f, 0f, 0.5f * alpha));
            Image(s, sheet, Color.white, alpha);
        }

        /// <summary>Foto con su margen blanco. Devuelve el grosor del margen.</summary>
        public static float DrawPhoto(Rect r, PlayerLook look, float light, float alpha) => DrawPhoto(r, Photo(look), light, alpha);

        public static float DrawPhoto(Rect r, Texture2D photo, float light, float alpha)
        {
            float edge = Mathf.Max(2f, Mathf.Round(r.width * 0.035f));
            HudSkin.Rect(new Rect(r.x - edge + 2f, r.y - edge + 3f, r.width + edge * 2f, r.height + edge * 2f), new Color(0f, 0f, 0f, 0.30f * alpha));
            HudSkin.Rect(new Rect(r.x - edge, r.y - edge, r.width + edge * 2f, r.height + edge * 2f), new Color(0.86f * light, 0.84f * light, 0.77f * light, alpha));
            Image(r, photo, new Color(light, light, light), alpha);
            return edge;
        }

        /// <summary>
        /// Marco naranja entre dos filos de tinta para la foto señalada; solo lo lleva una. Va después de <see cref="DrawPhoto(Rect, PlayerLook, float, float)"/>,
        /// que da <paramref name="edge"/>, y crece hacia dentro para no pisar los letreros.
        /// </summary>
        public static void Frame(Rect photo, float edge, float alpha)
        {
            float line = Mathf.Max(2f, HudSkin.S(2f)), band = Mathf.Max(5f, HudSkin.S(7f)), outer = edge + line;
            var r = new Rect(photo.x - outer, photo.y - outer, photo.width + outer * 2f, photo.height + outer * 2f);
            var ink = new Color(Ink.r, Ink.g, Ink.b, alpha);
            HudSkin.Border(r, line, ink);
            r = new Rect(r.x + line, r.y + line, r.width - line * 2f, r.height - line * 2f);
            HudSkin.Border(r, band, new Color(Ember.r, Ember.g, Ember.b, alpha));
            HudSkin.Border(new Rect(r.x + band, r.y + band, r.width - band * 2f, r.height - band * 2f), line, ink);
        }

        /// <summary>Sello sobre la parte baja de una foto. <paramref name="t"/>: 0 en el aire, 1 ya puesto.</summary>
        public static void DrawStamp(Rect photo, int index, Texture2D stamp, float t, bool still, float share = 1.10f)
        {
            if (stamp == null || t <= 0f || Event.current.type != EventType.Repaint) return;
            t = Mathf.Clamp01(t);
            float sw = photo.width * share * (still ? 1f : Mathf.Lerp(1.7f, 1f, t * t)), sh = sw * stamp.height / stamp.width;
            var centre = new Vector2(photo.center.x, photo.y + photo.height * 0.79f);
            var before = GUI.matrix;
            GUIUtility.RotateAroundPivot(Tilts[index % Tilts.Length], centre);
            Image(new Rect(centre.x - sw * 0.5f, centre.y - sh * 0.5f, sw, sh), stamp, Color.white, t * 0.94f);
            GUI.matrix = before;
        }

        /// <summary>
        /// Cuenta a palotes, como se lleva a lápiz en un parte: de cinco en cinco, el quinto cruzado. Acaba en <paramref name="r"/>.xMax.
        /// Si no caben todos no dibuja ninguno: el número, al lado, ya lo dice.
        /// </summary>
        public static void Tally(Rect r, int count, Color ink, float alpha)
        {
            if (count <= 0 || Event.current.type != EventType.Repaint) return;
            float tall = r.height * 0.64f, step = tall * 0.36f, gap = tall * 0.55f, thick = Mathf.Max(1.8f, tall * 0.125f);
            int fives = count / 5, loose = count % 5;
            float five = step * 3f + gap, wide = fives * five + Mathf.Max(0, loose - 1) * step;
            if (wide > r.width) return;
            ink.a *= alpha;
            var before = GUI.matrix;
            float x = r.xMax - wide - (loose == 0 ? -gap : 0f), y = r.y + (r.height - tall) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                int group = i / 5, k = i % 5;
                float wobble = Mathf.Sin(i * 12.9898f + count) , left = x + group * five; // a mano, pero siempre igual
                bool cross = k == 4;
                var at = cross ? new Rect(left + step * 1.5f - thick * 0.5f, y - tall * 0.16f, thick, tall * 1.32f) : new Rect(left + k * step - thick * 0.5f, y + wobble * tall * 0.05f, thick, tall * (1f + wobble * 0.06f));
                GUIUtility.RotateAroundPivot(cross ? 62f + wobble * 4f : 5f + wobble * 4f, at.center);
                HudSkin.Rect(at, ink);
                GUI.matrix = before;
            }
        }

        public static void Thud(AudioSource sound, float volume = 0.55f)
        {
            if (thud == null) thud = Resources.Load<AudioClip>("Audio/sello_golpe");
            if (sound != null && thud != null) sound.PlayOneShot(thud, volume);
        }

        /// <summary>Tinta sobre papel: sin la sombra de los textos claros. Encoge lo justo si no cabe a lo ancho.</summary>
        public static void Write(Rect r, string text, float size, Color ink, float alpha, TextAnchor anchor, HudSkin.Weight weight)
        {
            if (string.IsNullOrEmpty(text) || Event.current.type != EventType.Repaint) return;
            ink.a *= alpha;
            var style = HudSkin.Label(size, ink, anchor, weight);
            float wide = HudSkin.MeasureWidth(text, style);
            if (wide > r.width) style = HudSkin.Label(size * r.width / wide, ink, anchor, weight);
            GUI.Label(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height)), text, style);
        }

        /// <summary>Texto de varias líneas a tinta. Encoge lo justo para caber en <paramref name="r"/>. Devuelve el alto que ocupa.</summary>
        public static float Paragraph(Rect r, string text, float size, Color ink, float alpha, HudSkin.Weight weight)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            ink.a *= alpha;
            r.width = Mathf.Round(r.width); // medir y dibujar con el mismo ancho: si no, una palabra puede saltar de renglón y se corta el final
            var style = HudSkin.Label(size, ink, TextAnchor.UpperLeft, weight, wrap: true);
            float tall = HudSkin.MeasureHeight(text, style, r.width);
            for (; tall > r.height && size > 9f; size -= 0.5f)
            {
                style = HudSkin.Label(size, ink, TextAnchor.UpperLeft, weight, wrap: true);
                tall = HudSkin.MeasureHeight(text, style, r.width);
            }
            if (Event.current.type == EventType.Repaint) GUI.Label(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), r.width, Mathf.Ceil(Mathf.Max(tall, r.height))), text, style);
            return tall;
        }

        /// <summary>Título grande de la columna izquierda. No crece con el tamaño de letra: ya es grande, y encoge si no cabe.</summary>
        public static void Title(Rect r, string text, Color colour, float alpha)
        {
            HudSkin.GlowRect(new Rect(r.x - HudSkin.S(120f), r.y - HudSkin.S(60f), r.width + HudSkin.S(160f), r.height + HudSkin.S(120f)), new Color(colour.r, colour.g, colour.b, 0.10f * alpha));
            var c = new Color(colour.r, colour.g, colour.b, alpha);
            float size = 66f / HudSkin.TextScale;
            var style = HudSkin.Label(size, c, TextAnchor.UpperLeft, HudSkin.Weight.Display);
            float wide = HudSkin.MeasureWidth(text, style);
            if (wide > r.width) style = HudSkin.Label(size * r.width / wide, c, TextAnchor.UpperLeft, HudSkin.Weight.Display);
            HudSkin.Shadowed(r, text, style);
            HudSkin.FadeRect(new Rect(r.x, r.yMax + HudSkin.S(12f), r.width * 0.8f, Mathf.Max(1f, HudSkin.S(2f))), new Color(colour.r, colour.g, colour.b, 0.6f * alpha));
        }

        public static void Image(Rect r, Texture2D tex, Color tint, float alpha, bool flipped = false)
        {
            if (tex == null || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            GUI.DrawTextureWithTexCoords(r, tex, flipped ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f), true);
            GUI.color = old;
        }
    }
}
