using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// El aliento: unos pulmones que respiran entre dos filas de costillas que se apagan de fuera hacia dentro al correr.
    /// Solo aparece cuando falta aire. Cuatro dibujos en total: cada fila es una textura hecha una vez.
    /// </summary>
    internal static class BreathHud
    {
        internal const int Ribs = 13;
        private const float Low = 0.35f;

        private static HudAutoFade fade;
        private static float last = 1f, phase, red;
        private static Texture2D ribs;
        private static (int Wide, int High) ribsFor;

        public static void Reset()
        {
            fade.Reset(0f);
            last = 1f;
            phase = red = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (ribs != null) Object.Destroy(ribs);
            ribs = null;
            ribsFor = default;
            Reset();
        }

        /// <summary>Costillas encendidas a cada lado: mientras quede algo de aire, al menos una.</summary>
        internal static int Lit(float share) => Mathf.CeilToInt(Mathf.Clamp01(share) * Ribs - 0.001f);

        /// <summary>Respiraciones por segundo: tranquilo casi no se nota; sin aliento, jadeo.</summary>
        internal static float Rate(float share, bool exhausted) => exhausted ? 1.5f : Mathf.Lerp(1.15f, 0.4f, Mathf.Clamp01(share));

        public static void Draw(PlayerMotor motor)
        {
            if (Event.current.type != EventType.Repaint) return;
            float share = motor.Stamina01, now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            bool spent = motor.IsExhausted, missing = share < 0.999f;
            if (Mathf.Abs(share - last) > 0.005f)
            {
                last = share;
                if (missing) fade.Wake(now, 1f);
            }
            float alpha = fade.Tick(now, dt, urgent: spent || missing, restAlpha: 0f, fadeInSpeed: 8f, fadeOutSpeed: 2.2f);
            phase = Mathf.Repeat(phase + dt * Rate(share, spent), 1f);
            red = Mathf.MoveTowards(red, spent ? 1f : 0f, dt * 4f);
            if (alpha <= 0.01f) return;

            float breath = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f), effort = spent ? 1f : 1f - share; // 0 vacíos, 1 llenos
            var tone = Color.Lerp(share < Low ? HudSkin.Accent : HudSkin.Text, HudSkin.Danger, red);

            float icon = HudSkin.TS(34f), wide = HudSkin.TS(118f), high = HudSkin.TS(26f), gap = HudSkin.TS(9f);
            float cx = Mathf.Round(Screen.width * 0.5f), cy = Mathf.Round(Screen.height - HudSkin.S(148f) - high * 0.5f);
            float reach = icon * 0.5f + gap + wide;

            // Penumbra detrás: se lee igual sobre una pared clara.
            HudSkin.GlowRect(new Rect(cx - reach * 1.35f, cy - high * 1.9f, reach * 2.7f, high * 3.8f), new Color(0.004f, 0.006f, 0.008f, 0.72f * alpha));
            if (red > 0.01f || share < Low)
                HudSkin.GlowRect(new Rect(cx - icon * 1.9f, cy - icon * 1.5f, icon * 3.8f, icon * 3f), HudGauge.Of(tone, (0.12f + 0.16f * breath) * alpha));

            float swell = 1f + (0.05f + 0.11f * effort) * breath;
            var lungs = new Rect(cx - icon * swell * 0.5f, cy - icon * swell * 0.5f, icon * swell, icon * swell);
            InputPromptIcons.DrawTexture(lungs, ObjectiveIcons.Lungs, HudGauge.Of(tone, alpha * (0.78f + 0.22f * breath)));

            int lit = Lit(share);
            float tall = high * (1f - 0.10f * effort * (1f - breath)); // la caja se abre al coger aire
            var strip = Strip(Mathf.RoundToInt(wide), Mathf.RoundToInt(high));
            var old = GUI.color;
            for (int side = -1; side <= 1; side += 2)
            {
                float from = cx + side * (icon * 0.5f + gap), at = lit / (float)Ribs;
                Part(strip, from, cy, tall, wide * side, 0f, at, HudGauge.Of(tone, 0.95f * alpha));
                Part(strip, from, cy, tall, wide * side, at, 1f, new Color(0.60f, 0.62f, 0.59f, 0.26f * alpha));
            }
            GUI.color = old;

            if (red <= 0.01f) return;
            HudSkin.Shadowed(new Rect(cx - reach, cy - icon * 0.5f - HudSkin.TS(26f), reach * 2f, HudSkin.TS(20f)), "Sin aliento",
                HudSkin.Label(14f, HudGauge.Of(HudSkin.Danger, alpha * red), TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
        }

        /// <summary>De <paramref name="a"/> a <paramref name="b"/> contando desde los pulmones; con ancho negativo, hacia la izquierda y en espejo.</summary>
        private static void Part(Texture2D strip, float from, float cy, float tall, float width, float a, float b, Color c)
        {
            if (b - a < 0.001f || c.a < 0.004f) return;
            GUI.color = c;
            float x0 = from + width * a, x1 = from + width * b;
            bool mirror = width < 0f;
            var r = new Rect(mirror ? x1 : x0, cy - tall * 0.5f, Mathf.Abs(x1 - x0), tall);
            GUI.DrawTextureWithTexCoords(r, strip, mirror ? new Rect(b, 0f, a - b, 1f) : new Rect(a, 0f, b - a, 1f));
        }

        /// <summary>Costillas: arcos cada vez más cortos hacia fuera, con el borde suavizado. Ninguna sale de su casilla, para poder cortar entre dos.</summary>
        private static Texture2D Strip(int wide, int high)
        {
            if (ribs != null && ribsFor == (wide, high)) return ribs;
            if (ribs != null) Object.Destroy(ribs);
            ribsFor = (wide, high);
            var pixels = new Color32[wide * high];
            float cell = wide / (float)Ribs, half = Mathf.Max(0.8f, cell * 0.17f), bend = cell * 0.36f;
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    int i = Mathf.Min(Ribs - 1, (int)((x + 0.5f) / cell));
                    float reach = high * 0.5f * Mathf.Lerp(0.96f, 0.30f, Mathf.Pow(i / (Ribs - 1f), 1.25f)), up = y + 0.5f - high * 0.5f, v = up / reach;
                    float middle = i * cell + half + 0.6f + bend * (1f - Mathf.Min(1f, v * v));
                    float cover = Mathf.Clamp01(half - Mathf.Abs(x + 0.5f - middle) + 0.5f) * Mathf.Clamp01(reach - Mathf.Abs(up) + 0.5f);
                    pixels[y * wide + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cover * 255f));
                }
            ribs = new Texture2D(wide, high, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, ignoreMipmapLimit = true };
            ribs.SetPixels32(pixels);
            ribs.Apply(false, true);
            return ribs;
        }
    }
}
