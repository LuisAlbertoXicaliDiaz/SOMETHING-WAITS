using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Lo que se ve desde dentro de un escondite: rejilla de taquilla, rendija de contenedor o borde de la cama.</summary>
    internal static class HidingHud
    {
        private static readonly Color Solid = new Color(0.004f, 0.005f, 0.006f, 0.985f), SolidEdge = new Color(0.055f, 0.075f, 0.075f, 0.95f);
        private static Color Dark, Edge;

        /// <param name="depth">0 = fuera, 1 = dentro: la rendija aparece al cerrarse la puerta.</param>
        public static void Draw(HidingSpot spot, float depth)
        {
            float shut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 1f, depth));
            if (spot == null || shut <= 0f) return;
            Dark = Solid;
            Edge = SolidEdge;
            Dark.a *= shut;
            Edge.a *= shut;
            float w = Screen.width, h = Screen.height;
            // El aliento mueve un poco la rendija: no es un marco pegado a la pantalla.
            float breathe = Mathf.Sin(Time.unscaledTime * 1.5f) * h * 0.004f;
            if (spot.Kind == HidingKind.Locker)
            {
                const int slats = 6;
                float top = h * 0.13f + breathe, span = h * 0.70f, pitch = span / slats, gap = pitch * 0.60f, side = w * 0.16f;
                HudSkin.Rect(new Rect(0, 0, w, top), Dark);
                HudSkin.Rect(new Rect(0, top, side, span), Dark);
                HudSkin.Rect(new Rect(w - side, top, side, span), Dark);
                for (int i = 0; i < slats; i++)
                {
                    float y = top + i * pitch;
                    HudSkin.Rect(new Rect(side, y + gap, w - side * 2f, pitch - gap + 1f), Dark);
                    HudSkin.Rect(new Rect(side, y + gap, w - side * 2f, HudSkin.S(3)), Edge);
                }
                HudSkin.Rect(new Rect(0, top + span, w, h), Dark);
            }
            else if (spot.Kind == HidingKind.Bin) Slit(w, h, h * 0.33f + breathe, h * 0.27f);
            else Slit(w, h, h * 0.40f + breathe, h * 0.42f);

            if (depth >= 1f) HudSkin.Shadowed(new Rect(0, h * 0.89f, w, HudSkin.S(26)), "ESCONDIDO", HudSkin.Label(15, HudSkin.TextDim, TextAnchor.MiddleCenter, bold: true));
        }

        private static void Slit(float w, float h, float y, float height)
        {
            HudSkin.Rect(new Rect(0, 0, w, y), Dark);
            HudSkin.Rect(new Rect(0, y - HudSkin.S(4), w, HudSkin.S(4)), Edge);
            HudSkin.Rect(new Rect(0, y + height, w, h), Dark);
            HudSkin.Rect(new Rect(0, y + height, w, HudSkin.S(4)), Edge);
        }
    }
}
