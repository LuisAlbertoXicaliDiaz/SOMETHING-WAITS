using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Medidas y piezas comunes de los bloques del HUD (vida, linterna, habilidad, objetivo): emblema con marcas, dos renglones y nada de cajas.</summary>
    internal static class HudGauge
    {
        public static float Dial => HudSkin.TS(50f);
        public static float Gap => HudSkin.S(12f);
        /// <summary>Ancho de los renglones, sin el emblema.</summary>
        public static float Width => HudSkin.TS(260f);
        public static float Head => HudSkin.TS(52f);
        public static float Full => Width + Dial + Gap;
        public static float Margin => HudSkin.S(32f);

        public static Color Of(Color c, float alpha) => new(c.r, c.g, c.b, c.a * alpha);

        /// <summary>Regla de marcas finas, encendidas hasta <paramref name="share"/>: lo mismo que el emblema, en recto.</summary>
        public static void TickBar(Rect r, float share, Color lit, float alpha)
        {
            float thick = Mathf.Max(1.5f, HudSkin.S(2f)), pitch = thick + Mathf.Max(2f, HudSkin.S(4f));
            int n = Mathf.Max(2, Mathf.FloorToInt((r.width + pitch - thick) / pitch)), on = Mathf.CeilToInt(Mathf.Clamp01(share) * n);
            pitch = (r.width - thick) / (n - 1);
            for (int i = 0; i < n; i++)
                HudSkin.Rect(new Rect(r.x + i * pitch, r.y, thick, r.height), i < on ? Of(lit, alpha) : new Color(0.60f, 0.62f, 0.59f, 0.28f * alpha));
        }

        /// <summary>Altura del trazo de un electro en ese punto del latido, de 0 a 1 (puede bajar de 0).</summary>
        public static float Beat(float phase)
        {
            float t = phase - Mathf.Floor(phase);
            float Bump(float at, float wide) { float d = (t - at) / wide; return Mathf.Exp(-d * d); }
            return 0.16f * Bump(0.20f, 0.040f) - 0.16f * Bump(0.335f, 0.014f) + Bump(0.37f, 0.016f) - 0.34f * Bump(0.41f, 0.018f) + 0.26f * Bump(0.62f, 0.055f);
        }

        /// <summary>Pulso que avanza hacia la derecha: lo último, encendido; lo anterior se va perdiendo.</summary>
        public static void Pulse(Rect r, float phase, float beats, Color c, float alpha)
        {
            float step = Mathf.Max(1f, HudSkin.S(1.4f)), thick = Mathf.Max(1.5f, HudSkin.S(1.8f)), last = 0f;
            int n = Mathf.CeilToInt(r.width / step);
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, y = r.y + r.height * (0.74f - 0.70f * Beat(phase - (1f - u) * beats));
                if (i > 0)
                    HudSkin.Rect(new Rect(r.x + i * step, Mathf.Min(last, y) - thick * 0.5f, step + 0.5f, Mathf.Abs(y - last) + thick), Of(c, alpha * u * u));
                last = y;
            }
            float dot = thick * 2.2f;
            HudSkin.GlowRect(new Rect(r.xMax - dot * 3f, last - dot * 3f, dot * 6f, dot * 6f), Of(c, 0.45f * alpha));
            HudSkin.Rect(new Rect(r.xMax - dot * 0.5f, last - dot * 0.5f, dot, dot), Of(c, alpha));
        }
    }
}
