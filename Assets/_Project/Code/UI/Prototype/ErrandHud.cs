using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Encargos empezados, debajo del objetivo y más discretos: una marca por punto, el nombre y cuántos van.
    /// Los que nadie ha tocado no salen: descubrirlos es parte de explorar.
    /// </summary>
    internal static class ErrandHud
    {
        private const float StaysAfter = 7f;
        private static readonly System.Collections.Generic.Dictionary<(string, int, int), string> texts = new();

        public static void Draw(float left, float top, float textLeft)
        {
            float y = top;
            var all = NetworkErrand.All; // por índice: recorrerla como interfaz reserva memoria
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (e == null || !e.IsSpawned || e.Done == 0) continue;
                float since = Time.unscaledTime - e.CompletedAt, alpha = 1f;
                if (e.IsComplete)
                {
                    alpha = Mathf.Clamp01((StaysAfter - since) / 1.2f);
                    if (alpha <= 0f) continue;
                }
                float row = HudSkin.TS(22f), w = HudSkin.TS(330f);
                HudSkin.CornerShadeLeft(new Rect(0f, y - HudSkin.S(3f), textLeft + w * 0.8f, row + HudSkin.S(6f)), 0.6f * alpha);
                var ink = HudGauge.Of(e.IsComplete ? HudSkin.Accent : HudSkin.Text, alpha);
                Marks(new Rect(left, y, textLeft - left - HudSkin.S(14f), row), e, alpha);
                var key = (e.Title, e.IsComplete ? -1 : e.Done, e.Total);
                if (!texts.TryGetValue(key, out var text)) texts[key] = text = e.IsComplete ? $"{e.Title}: hecho" : $"{e.Title}, {e.Done} de {e.Total}";
                HudSkin.Shadowed(new Rect(textLeft, y, w, row), text, HudSkin.Label(14.5f, ink, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
                y += row + HudSkin.S(5f);
            }
        }

        /// <summary>Un trazo por punto, encendido cuando ya está.</summary>
        private static void Marks(Rect r, NetworkErrand e, float alpha)
        {
            float gap = HudSkin.S(3f), w = (r.width - gap * (e.Total - 1)) / Mathf.Max(1, e.Total), h = Mathf.Max(3f, HudSkin.S(4f));
            for (int i = 0; i < e.Total; i++)
                HudSkin.Rect(new Rect(r.x + i * (w + gap), r.center.y - h * 0.5f, w, h), HudGauge.Of(i < e.Done ? HudSkin.Accent : HudSkin.TextDim, (i < e.Done ? 1f : 0.45f) * alpha));
        }
    }
}
