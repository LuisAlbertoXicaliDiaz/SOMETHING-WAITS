using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// La misión sorpresa mientras aún falta la luz, debajo del objetivo y con el aspecto de <see cref="ErrandHud"/>:
    /// una marca por pieza y cuántas lleva el equipo. Se ve desde el principio, también con cero.
    /// </summary>
    internal static class SurpriseHud
    {
        private static readonly System.Collections.Generic.Dictionary<(SurpriseKind, int, int), string> texts = new();

        public static float Draw(float left, float top, float textLeft)
        {
            var active = SurpriseMission.Active;
            if (active == null || !active.IsSpawned || !active.IsActiveMission || active.IsComplete) return top;
            if (LabMission.Instance != null && LabMission.Instance.Stage == MissionStage.Surprise) return top;

            int total = active.Pieces.Length;
            int done = active.PiecesFound;
            if (total <= 0) return top;

            float row = HudSkin.TS(22f), w = HudSkin.TS(330f);
            HudSkin.CornerShadeLeft(new Rect(0f, top - HudSkin.S(3f), textLeft + w * 0.8f, row + HudSkin.S(6f)), 0.6f);
            Marks(new Rect(left, top, textLeft - left - HudSkin.S(14f), row), done, total);

            var key = (active.Kind, done, total);
            if (!texts.TryGetValue(key, out var text))
                texts[key] = text = $"{SurpriseRules.TitleOf(active.Kind)}, {done} de {total}";
            HudSkin.Shadowed(new Rect(textLeft, top, w, row), text, HudSkin.Label(14.5f, HudSkin.Text, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
            return top + row + HudSkin.S(5f);
        }

        private static void Marks(Rect r, int done, int total)
        {
            float gap = HudSkin.S(3f), w = (r.width - gap * (total - 1)) / Mathf.Max(1, total), h = Mathf.Max(3f, HudSkin.S(4f));
            for (int i = 0; i < total; i++)
                HudSkin.Rect(new Rect(r.x + i * (w + gap), r.center.y - h * 0.5f, w, h), HudGauge.Of(i < done ? HudSkin.Accent : HudSkin.TextDim, i < done ? 1f : 0.45f));
        }
    }
}
