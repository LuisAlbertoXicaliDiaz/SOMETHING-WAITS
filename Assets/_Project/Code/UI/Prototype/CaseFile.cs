using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// El expediente del equipo: la misma hoja, limpia al entrar (<see cref="LobbyHud"/>) y manchada al perder (<see cref="DefeatHud"/>).
    /// Las imágenes salen de Tools/generate-defeat-ui.py.
    /// </summary>
    internal static class CaseFile
    {
        public const float Aspect = 1280f / 1040f;
        public static readonly Color Ink = new Color(0.115f, 0.10f, 0.085f, 1f);
        public static readonly Color InkSoft = new Color(0.27f, 0.24f, 0.20f, 1f);
        public static readonly Color InkBlue = new Color(0.07f, 0.16f, 0.36f, 1f);
        private static readonly float[] Tilts = { -11f, 7f, -6f, 12f, -9f, 5f };

        private static readonly Texture2D[] photos = new Texture2D[PlayerAppearance.Count];
        private static Texture2D clean, stained, noReturn, ready;
        private static AudioClip thud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            System.Array.Clear(photos, 0, photos.Length);
            clean = stained = noReturn = ready = null;
            thud = null;
        }

        public static Texture2D Clean => Load(ref clean, "hoja_limpia");
        public static Texture2D Stained => Load(ref stained, "hoja");
        public static Texture2D NoReturn => Load(ref noReturn, "sello");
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
