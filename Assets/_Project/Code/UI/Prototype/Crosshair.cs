using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Punto de mira, en las formas de Opciones → Gráficos.</summary>
    internal static class Crosshair
    {
        public static readonly string[] Names = { "Punto", "Punto grande", "Cruz", "Solo al señalar" };

        public static void Draw(float cx, float cy, int style, bool hasTarget, float alpha = 1f)
        {
            var c = hasTarget ? HudSkin.Accent : new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.65f);
            c.a *= alpha;
            if (style == 3 && !hasTarget) return;
            if (style == 2)
            {
                float gap = HudSkin.S(hasTarget ? 3f : 5f), arm = HudSkin.S(8f), thick = Mathf.Max(2f, HudSkin.S(2f));
                for (int i = 0; i < 4; i++)
                {
                    float at = i < 2 ? -gap - arm : gap;
                    Dot(i % 2 == 0 ? new Rect(cx + at, cy - thick * 0.5f, arm, thick) : new Rect(cx - thick * 0.5f, cy + at, thick, arm), c, alpha);
                }
                return;
            }
            float d = HudSkin.S(style == 1 ? (hasTarget ? 8f : 6f) : (hasTarget ? 4.5f : 3f));
            Dot(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), c, alpha);
        }

        private static void Dot(Rect r, Color c, float alpha)
        {
            HudSkin.Rect(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0f, 0f, 0f, 0.55f * alpha));
            HudSkin.Rect(r, c);
        }
    }
}
