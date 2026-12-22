using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Vista desde dentro de un escondite + avisos difuminados sin cajas rígidas:
    /// recuerda cómo salir y avisa en rojo si la linterna sigue encendida.
    /// </summary>
    internal static class HidingHud
    {
        private static readonly Color Solid = new Color(0.004f, 0.005f, 0.006f, 0.985f);
        private static readonly Color SolidEdge = new Color(0.055f, 0.075f, 0.075f, 0.95f);
        private static float breathePhase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => breathePhase = 0f;

        public static void Draw(HidingSpot spot, float depth, bool flashlightOn)
        {
            float shut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 1f, depth));
            if (spot == null || shut <= 0f) return;

            var dark = Solid;
            var edge = SolidEdge;
            dark.a *= shut;
            edge.a *= shut;
            float w = Screen.width, h = Screen.height;
            float threat = ThreatSense.Level;
            if (Event.current.type == EventType.Repaint)
                breathePhase += Time.unscaledDeltaTime * Mathf.Lerp(1.5f, 4.2f, threat);
            float breathe = Mathf.Sin(breathePhase) * h * Mathf.Lerp(0.004f, 0.011f, threat) * AccessibilityPreferences.MotionScale;

            if (spot.Kind == HidingKind.Locker)
            {
                const int slats = 6;
                float top = h * 0.13f + breathe, span = h * 0.70f, pitch = span / slats, gap = pitch * 0.60f, side = w * 0.16f;
                HudSkin.Rect(new Rect(0, 0, w, top), dark);
                HudSkin.Rect(new Rect(0, top, side, span), dark);
                HudSkin.Rect(new Rect(w - side, top, side, span), dark);
                for (int i = 0; i < slats; i++)
                {
                    float y = top + i * pitch;
                    HudSkin.Rect(new Rect(side, y + gap, w - side * 2f, pitch - gap + 1f), dark);
                    HudSkin.Rect(new Rect(side, y + gap, w - side * 2f, HudSkin.S(3)), edge);
                }
                HudSkin.Rect(new Rect(0, top + span, w, h), dark);
            }
            else if (spot.Kind == HidingKind.Bin) Slit(w, h, h * 0.33f + breathe, h * 0.27f, dark, edge);
            else Slit(w, h, h * 0.40f + breathe, h * 0.42f, dark, edge);

            if (depth < 0.98f) return;

            float iconSize = HudSkin.S(32f);
            float barY = h - HudSkin.S(82f);

            // Aviso de linterna encendida dentro del escondite (peligro: nunca se oculta, sin caja dura).
            if (flashlightOn)
            {
                var warnStyle = HudSkin.Label(15f, HudSkin.Danger, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold);
                string warnText = "LINTERNA ENCENDIDA";
                float warnTextW = HudSkin.MeasureWidth(warnText, warnStyle);
                float hintW = InputPromptIcons.MeasureHint(iconSize, "Apagar", 15f);
                float totalW = iconSize + HudSkin.S(8f) + warnTextW + HudSkin.S(26f) + hintW;
                float warnW = Mathf.Max(HudSkin.TS(450f), totalW + HudSkin.S(64f)), warnH = HudSkin.TS(46f);
                var warnRect = new Rect((w - warnW) * 0.5f, barY - warnH - HudSkin.S(10f), warnW, warnH);
                HudSkin.GlowRect(new Rect(warnRect.x - HudSkin.S(30f), warnRect.y - HudSkin.S(14f), warnRect.width + HudSkin.S(60f), warnRect.height + HudSkin.S(28f)), new Color(HudSkin.Danger.r, HudSkin.Danger.g, HudSkin.Danger.b, 0.22f));
                HudSkin.SoftStrip(warnRect, 0.92f, danger: true, underline: true);
                float sx = (w - totalW) * 0.5f;
                float cy = warnRect.center.y;

                InputPromptIcons.DrawTexture(new Rect(sx, cy - iconSize * 0.5f, iconSize, iconSize), ProceduralUiIcons.TorchOn, HudSkin.Danger);
                sx += iconSize + HudSkin.S(8f);
                HudSkin.Shadowed(new Rect(sx, warnRect.y, warnTextW + 4f, warnRect.height), warnText, warnStyle);
                sx += warnTextW + HudSkin.S(26f);
                InputPromptIcons.DrawHint(sx, cy, iconSize, "Flashlight", "Apagar", HudSkin.Accent, HudSkin.Text, 15f);
            }

            // Franja inferior difuminada: estado + botón de salir.
            var statusStyle = HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            string statusText = "ESCONDIDO";
            float stW = HudSkin.MeasureWidth(statusText, statusStyle);
            float exitW = InputPromptIcons.MeasureHint(iconSize, "Salir", 15f);
            float stripContentW = stW + HudSkin.S(24f) + exitW;
            float stripW = stripContentW + HudSkin.S(80f);
            var strip = new Rect((w - stripW) * 0.5f, barY, stripW, HudSkin.S(44f));
            HudSkin.SoftStrip(strip, 0.80f, danger: false, underline: false);

            float ex = (w - stripContentW) * 0.5f;
            HudSkin.Shadowed(new Rect(ex, strip.y, stW + 4f, strip.height), statusText, statusStyle);
            InputPromptIcons.DrawHint(ex + stW + HudSkin.S(24f), strip.center.y, iconSize, "Interact", "Salir", HudSkin.Accent, HudSkin.Text, 15f);
        }

        private static void Slit(float w, float h, float y, float height, Color dark, Color edge)
        {
            HudSkin.Rect(new Rect(0, 0, w, y), dark);
            HudSkin.Rect(new Rect(0, y - HudSkin.S(4), w, HudSkin.S(4)), edge);
            HudSkin.Rect(new Rect(0, y + height, w, h), dark);
            HudSkin.Rect(new Rect(0, y + height, w, HudSkin.S(4)), edge);
        }
    }
}
