using System.Collections.Generic;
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

        // ---------------- Texturas hechas una vez: muchas marcas en una sola llamada ----------------

        public const int Ticks = 24;
        private const int BarTexels = 256, Strips = 16;
        private static readonly Color Off = new(0.60f, 0.62f, 0.59f, 0.28f);

        /// <summary>Las marcas de la esfera a un tamaño en píxeles: las N primeras encendidas y su complementario, hechos al pedirlos.</summary>
        private sealed class Ring
        {
            public byte[] Cover, Tick;
            public readonly Texture2D[] First = new Texture2D[Ticks + 1], Rest = new Texture2D[Ticks + 1];
        }

        private static readonly Dictionary<int, Ring> rings = new();
        private static readonly Dictionary<int, Texture2D> bars = new();
        private static int ringsForHeight;
        private static float ringsForText;
        private static Texture2D trace;
        private static (int Wide, int High, float Thick, float Tall) traceFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ClearRings();
            foreach (var t in bars.Values) Free(t);
            bars.Clear();
            Free(trace);
            trace = null;
            traceFor = default;
        }

        private static void Free(Texture2D t)
        {
            if (t == null) return;
            if (Application.isPlaying) Object.Destroy(t);
            else Object.DestroyImmediate(t);
        }

        private static void ClearRings()
        {
            foreach (var ring in rings.Values)
                for (int i = 0; i <= Ticks; i++)
                {
                    Free(ring.First[i]);
                    Free(ring.Rest[i]);
                }
            rings.Clear();
        }

        /// <summary>
        /// Las 24 marcas de la esfera en dos dibujos: <paramref name="full"/> encendidas y el resto apagadas.
        /// <paramref name="settled"/>: ancho final si la esfera está creciendo, para no hacer una textura en cada paso.
        /// </summary>
        public static void TickRing(Rect r, int full, Color lit, float alpha, float settled = 0f)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (ringsForHeight != Screen.height || !Mathf.Approximately(ringsForText, HudSkin.TextScale))
            {
                ClearRings(); // otra resolución u otro tamaño de letra: otros tamaños
                ringsForHeight = Screen.height;
                ringsForText = HudSkin.TextScale;
            }
            float width = settled > 0f ? settled : r.width;
            int px = Mathf.Max(8, Mathf.RoundToInt(width));
            if (!rings.TryGetValue(px, out var ring)) rings[px] = ring = MapRing(px, width);
            // En reposo, píxel a píxel sobre la rejilla de la pantalla.
            var at = settled > 0f && Mathf.Abs(settled - r.width) > 0.5f ? r
                : new Rect(Mathf.Round(r.center.x - px * 0.5f), Mathf.Round(r.center.y - px * 0.5f), px, px);
            full = Mathf.Clamp(full, 0, Ticks);
            var old = GUI.color;
            var on = new Color(lit.r, lit.g, lit.b, alpha);
            if (full > 0 && on.a >= 0.004f)
            {
                GUI.color = on;
                GUI.DrawTexture(at, ring.First[full] ??= Paint(ring, px, 0, full));
            }
            var off = Of(Off, alpha);
            if (full < Ticks && off.a >= 0.004f)
            {
                GUI.color = off;
                GUI.DrawTexture(at, ring.Rest[full] ??= Paint(ring, px, full, Ticks));
            }
            GUI.color = old;
        }

        /// <summary>Qué píxeles cubre cada marca (borde suavizado). Las marcas no se tocan entre sí.</summary>
        private static Ring MapRing(int px, float width)
        {
            var ring = new Ring { Cover = new byte[px * px], Tick = new byte[px * px] };
            float k = px / width, halfW = Mathf.Max(1.5f, width * 0.035f) * k * 0.5f, halfH = width * 0.085f * k * 0.5f;
            float mid = px * 0.5f, centre = halfH - mid, reach = halfW + halfH + 1f;
            for (int i = 0; i < Ticks; i++)
            {
                float a = Mathf.PI * 2f * i / Ticks, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                float cx = mid - centre * sin, cy = mid + centre * cos;
                for (int y = Mathf.Max(0, (int)(cy - reach)); y <= Mathf.Min(px - 1, (int)(cy + reach)); y++)
                    for (int x = Mathf.Max(0, (int)(cx - reach)); x <= Mathf.Min(px - 1, (int)(cx + reach)); x++)
                    {
                        float dx = x + 0.5f - mid, dy = y + 0.5f - mid;
                        float across = dx * cos + dy * sin, along = -dx * sin + dy * cos;
                        float cover = Mathf.Clamp01(halfW - Mathf.Abs(across) + 0.5f) * Mathf.Clamp01(halfH - Mathf.Abs(along - centre) + 0.5f);
                        int at = (px - 1 - y) * px + x; // las texturas empiezan por abajo
                        byte value = (byte)Mathf.RoundToInt(cover * 255f);
                        if (value <= ring.Cover[at]) continue;
                        ring.Cover[at] = value;
                        ring.Tick[at] = (byte)i;
                    }
            }
            return ring;
        }

        private static Texture2D Paint(Ring ring, int px, int from, int to)
        {
            var pixels = new Color32[px * px];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, ring.Tick[i] >= from && ring.Tick[i] < to ? ring.Cover[i] : (byte)0);
            return Make(px, px, pixels, FilterMode.Bilinear, TextureWrapMode.Clamp);
        }

        private static Texture2D Make(int wide, int high, Color32[] pixels, FilterMode filter, TextureWrapMode across)
        {
            var t = new Texture2D(wide, high, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave, filterMode = filter, wrapModeU = across, wrapModeV = TextureWrapMode.Clamp,
                ignoreMipmapLimit = true,
            };
            t.SetPixels32(pixels);
            t.Apply(false, true);
            return t;
        }

        /// <summary>Un periodo de la regla: la marca y su hueco.</summary>
        private static Texture2D Bar(float share)
        {
            int solid = Mathf.Clamp(Mathf.RoundToInt(share * BarTexels), 1, BarTexels);
            if (bars.TryGetValue(solid, out var t)) return t;
            var pixels = new Color32[BarTexels];
            for (int i = 0; i < BarTexels; i++) pixels[i] = new Color32(255, 255, 255, i < solid ? (byte)255 : (byte)0);
            return bars[solid] = Make(BarTexels, 1, pixels, FilterMode.Point, TextureWrapMode.Repeat);
        }

        /// <summary>Regla de marcas finas, encendidas hasta <paramref name="share"/>: lo mismo que el emblema, en recto.</summary>
        public static void TickBar(Rect r, float share, Color lit, float alpha)
        {
            float thick = Mathf.Max(1.5f, HudSkin.S(2f)), pitch = thick + Mathf.Max(2f, HudSkin.S(4f));
            int n = Mathf.Max(2, Mathf.FloorToInt((r.width + pitch - thick) / pitch)), on = Mathf.CeilToInt(Mathf.Clamp01(share) * n);
            pitch = (r.width - thick) / (n - 1);
            if (Event.current.type != EventType.Repaint) return;
            var mark = Bar(thick / pitch);
            var old = GUI.color;
            Marks(r, mark, 0, on, pitch, thick, Of(lit, alpha));
            Marks(r, mark, on, n - on, pitch, thick, Of(Off, alpha));
            GUI.color = old;
        }

        /// <summary>Las marcas seguidas desde <paramref name="first"/>, de una vez.</summary>
        private static void Marks(Rect r, Texture2D mark, int first, int count, float pitch, float thick, Color c)
        {
            if (count <= 0 || c.a < 0.004f) return;
            GUI.color = c;
            float wide = (count - 1) * pitch + thick;
            GUI.DrawTextureWithTexCoords(new Rect(r.x + first * pitch, r.y, wide, r.height), mark, new Rect(0f, 0f, wide / pitch, 1f));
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
            if (Event.current.type != EventType.Repaint) return;
            float step = Mathf.Max(1f, HudSkin.S(1.4f)), thick = Mathf.Max(1.5f, HudSkin.S(1.8f));
            float pad = Mathf.Ceil(thick);
            var key = (Mathf.Max(2, Mathf.RoundToInt(r.width / beats)), Mathf.CeilToInt(r.height + pad * 2f), thick, r.height);
            if (trace == null || !traceFor.Equals(key))
            {
                Free(trace);
                traceFor = key;
                trace = Trace(key.Item1, key.Item2, thick, r.height, pad, step);
            }

            // Franjas con el mismo salto de transparencia (u²): más estrechas cuanto más reciente, donde más cambia.
            float from = Mathf.Repeat(phase - beats, 1f), u = 0f;
            var old = GUI.color;
            for (int i = 0; i < Strips; i++)
            {
                float next = Mathf.Sqrt((i + 1f) / Strips);
                var tint = Of(c, alpha * (i + 0.5f) / Strips);
                if (tint.a >= 0.004f)
                {
                    GUI.color = tint;
                    GUI.DrawTextureWithTexCoords(new Rect(r.x + u * r.width, r.y - pad, (next - u) * r.width, key.Item2), trace,
                        new Rect(from + u * beats, 0f, (next - u) * beats, 1f));
                }
                u = next;
            }
            GUI.color = old;

            float last = r.y + r.height * (0.74f - 0.70f * Beat(phase));
            float dot = thick * 2.2f;
            HudSkin.GlowRect(new Rect(r.xMax - dot * 3f, last - dot * 3f, dot * 6f, dot * 6f), Of(c, 0.45f * alpha));
            HudSkin.Rect(new Rect(r.xMax - dot * 0.5f, last - dot * 0.5f, dot, dot), Of(c, alpha));
        }

        /// <summary>El trazo de un latido entero, repetible a lo ancho.</summary>
        private static Texture2D Trace(int wide, int high, float thick, float tall, float pad, float step)
        {
            var pixels = new Color32[wide * high];
            float back = step / wide; // cada columna recoge lo que sube o baja en un paso
            const int samples = 8;
            for (int x = 0; x < wide; x++)
            {
                float t = (x + 0.5f) / wide, low = float.MaxValue, top = float.MinValue;
                for (int i = 0; i <= samples; i++)
                {
                    float y = pad + tall * (0.74f - 0.70f * Beat(t - back * i / samples));
                    low = Mathf.Min(low, y);
                    top = Mathf.Max(top, y);
                }
                low -= thick * 0.5f;
                top += thick * 0.5f;
                for (int y = 0; y < high; y++)
                {
                    float cover = Mathf.Clamp01(Mathf.Min(top, y + 1f) - Mathf.Max(low, y));
                    pixels[(high - 1 - y) * wide + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cover * 255f));
                }
            }
            return Make(wide, high, pixels, FilterMode.Bilinear, TextureWrapMode.Repeat);
        }
    }
}
