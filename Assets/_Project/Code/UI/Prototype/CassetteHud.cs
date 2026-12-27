using SomethingWaits.Net;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// El casete con el código de la sala en la etiqueta (aprobado por el usuario el 2026-12-26: «ponle una animacion al cassete con movimiento»).
    /// La cinta y el giro de los carretes salen de Blender (ArtSource/UI/Cinta); aquí solo se colocan las letras y el sello.
    /// </summary>
    internal static class CassetteHud
    {
        /// <summary>Medidas de la cara en su imagen, en píxeles.</summary>
        private const float FaceW = 1400f, FaceH = 790f;
        public const float Aspect = FaceH / FaceW;
        private static readonly Rect Window = new(222f, 490f, 957f, 218f);
        private const int Frames = 24;
        private static readonly Color Ink = new(0.15f, 0.12f, 0.095f, 1f), Pen = new(0.69f, 0.33f, 0.08f, 1f), Cream = new(0.94f, 0.89f, 0.78f, 1f);
        private static Texture2D face, reels, signs;
        private static readonly Texture2D[] stamps = new Texture2D[System.Enum.GetValues(typeof(RoomError)).Length];
        private static float turned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            face = reels = signs = null;
            System.Array.Clear(stamps, 0, stamps.Length);
            turned = 0f;
        }

        internal static Texture2D Load(string name) => Resources.Load<Texture2D>("UI/Salas/" + name);

        internal static string StampOf(RoomError error) => error switch
        {
            RoomError.NotFound => "sello_no_existe",
            RoomError.Full => "sello_llena",
            RoomError.InMatch => "sello_empezada",
            RoomError.OtherVersion => "sello_version",
            RoomError.NoService => "sello_sin_conexion",
            RoomError.HostLeft => "sello_cerrada",
            _ => "sello_error",
        };

        /// <summary>Casilla <paramref name="i"/> dentro de un casete dibujado en <paramref name="r"/>.</summary>
        public static Rect BoxAt(Rect r, int i)
        {
            float k = r.width / FaceW;
            return new Rect(r.x + (104f + i * 202f) * k, r.y + 142f * k, 180f * k, 262f * k);
        }

        /// <param name="sign">Signo de cada casilla ('\0' si está vacía).</param>
        /// <param name="boxes">Con casillas para escribir; si no, el código a secas.</param>
        /// <param name="at">Casilla en la que se escribe, o -1.</param>
        /// <param name="speed">Vueltas: 1 en reposo; más deprisa mientras se busca.</param>
        public static void Draw(Rect r, System.Func<int, char> sign, bool boxes, int at, float speed, float alpha)
        {
            if (Event.current.type != EventType.Repaint || alpha <= 0f) return;
            if (face == null) { face = Load("cinta_cara"); reels = Load("cinta_giro"); signs = Load("signos"); }
            float k = r.width / FaceW;
            HudSkin.GlowRect(new Rect(r.x - r.width * 0.10f, r.y - r.height * 0.06f, r.width * 1.20f, r.height * 1.28f), new Color(0f, 0f, 0f, 0.85f * alpha));
            CaseFile.Image(r, face, Color.white, alpha);

            turned = (turned + Time.unscaledDeltaTime * 14f * speed * AccessibilityPreferences.MotionScale) % Frames;
            int f = (int)turned;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            // Medio píxel hacia dentro para que no asome el fotograma vecino.
            const float px = 0.5f / 1920f, py = 0.5f / 654f;
            if (reels != null)
                GUI.DrawTextureWithTexCoords(new Rect(r.x + Window.x * k, r.y + Window.y * k, Window.width * k, Window.height * k), reels,
                    new Rect(f % 4 / 4f + px, 1f - (f / 4 + 1) / 6f + py, 0.25f - px * 2f, 1f / 6f - py * 2f));
            GUI.color = old;

            HudSkinText(new Rect(r.x + 92f * k, r.y + 52f * k, 700f * k, 46f * k), "CÓDIGO DE LA SALA", 27f * k, Tint(Cream, alpha), TextAnchor.MiddleLeft);
            HudSkinText(new Rect(r.x + 700f * k, r.y + 52f * k, 608f * k, 46f * k), "SOMETHING WAITS", 22f * k, Tint(Cream, 0.8f * alpha), TextAnchor.MiddleRight);

            for (int i = 0; i < RoomCode.Length; i++)
            {
                var box = BoxAt(r, i);
                bool here = boxes && i == at;
                if (boxes) HudSkin.Border(box, Mathf.Max(1f, (here ? 9f : 4f) * k), Tint(here ? Pen : Ink, (here ? 1f : 0.62f) * alpha));
                char c = sign(i);
                if (c != '\0') Sign(boxes ? box : new Rect(r.x + (135f + i * 190f) * k, r.y + 122f * k, 180f * k, 300f * k), c, alpha);
                else if (here && (AccessibilityPreferences.ReduceFlicker || Time.unscaledTime % 1.1f < 0.65f))
                    HudSkin.Rect(new Rect(box.x + 50f * k, box.y + 210f * k, 80f * k, Mathf.Max(2f, 8f * k)), Tint(Pen, alpha));
            }
            if (!boxes) HudSkin.Rect(new Rect(r.x + 110f * k, r.y + 418f * k, 1180f * k, Mathf.Max(1f, 3f * k)), Tint(Ink, 0.45f * alpha));
        }

        private static void Sign(Rect into, char c, float alpha)
        {
            int n = RoomCode.Alphabet.IndexOf(c);
            if (n < 0 || signs == null) return;
            float h = Mathf.Min(into.height, into.width * 240f / 180f), w = h * 180f / 240f;
            var old = GUI.color;
            GUI.color = Tint(Ink, alpha);
            GUI.DrawTextureWithTexCoords(new Rect(into.center.x - w * 0.5f, into.center.y - h * 0.5f, w, h), signs, new Rect(n % 8 / 8f, 1f - (n / 8 + 1) / 4f, 1f / 8f, 1f / 4f));
            GUI.color = old;
        }

        /// <summary>El sello del error, sobre los carretes y nunca sobre el código. <paramref name="t"/> de 0 a 1: cae y se queda.</summary>
        public static void Stamp(Rect r, RoomError error, float t, float alpha)
        {
            if (Event.current.type != EventType.Repaint || error == RoomError.None || t <= 0f) return;
            var stamp = stamps[(int)error];
            if (stamp == null) stamp = stamps[(int)error] = Load(StampOf(error));
            if (stamp == null) return;
            float k = r.width / FaceW, big = AccessibilityPreferences.ReduceCameraMotion ? 1f : Mathf.Lerp(1.5f, 1f, t * t);
            float w = Mathf.Min(stamp.width, 900f) * k * big, h = w * stamp.height / stamp.width;
            var centre = new Vector2(r.x + 700f * k, r.y + 600f * k);
            var was = GUI.matrix;
            GUIUtility.RotateAroundPivot(-7f, centre);
            CaseFile.Image(new Rect(centre.x - w * 0.5f, centre.y - h * 0.5f, w, h), stamp, Color.white, Mathf.Clamp01(t * 2f) * alpha);
            GUI.matrix = was;
        }

        private static Color Tint(Color c, float a) => new(c.r, c.g, c.b, c.a * a);

        /// <summary>Letra de la etiqueta: mide lo mismo que el casete, no lo que diga el tamaño de letra elegido.</summary>
        private static void HudSkinText(Rect r, string text, float pixels, Color colour, TextAnchor anchor) =>
            GUI.Label(r, text, HudSkin.Label(pixels / (HudSkin.Scale * HudSkin.TextScale), colour, anchor, HudSkin.Weight.SemiBold));
    }
}
