using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Subtítulos de sonidos accesibles: texto neutro y dirección relativa solo de sonidos audibles
    /// desde la posición del jugador local. Nunca nombra ni describe criaturas (D-07).
    /// </summary>
    internal static class SoundSubtitlesHud
    {
        public static void Draw()
        {
            if (!AccessibilityPreferences.SoundSubtitles) return;
            var entries = SoundSubtitles.Active;
            if (entries.Count == 0) return;

            var style = HudSkin.Label(14f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.Medium);
            float rowH = HudSkin.TS(28f);
            float gap = HudSkin.S(4f);
            float baseY = Screen.height - Mathf.Max(HudSkin.S(198f), HidingHud.WarningHeight + HudSkin.S(14f)) - rowH; // por encima del aviso de la linterna
            float maxW = Screen.width * 0.54f;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                string line = entries[i].Formatted;
                float textW = HudSkin.MeasureWidth(line, style);
                float w = Mathf.Clamp(textW + HudSkin.S(48f), HudSkin.S(180f), maxW);
                float y = baseY - (entries.Count - 1 - i) * (rowH + gap);
                if (y < HudSkin.S(100f)) break;

                var rect = new Rect((Screen.width - w) * 0.5f, y, w, rowH);
                HudSkin.SoftStrip(rect, 0.82f, danger: false, underline: false);
                HudSkin.Shadowed(rect, line, style);
            }
        }
    }
}
