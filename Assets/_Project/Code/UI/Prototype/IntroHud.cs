using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Introducción en pantalla: texto sobre negro, votación para omitir y aclarado final. Solo dibuja.</summary>
    internal static class IntroHud
    {
        private const float FadeIn = 0.5f, FadeOut = 1.6f, LineFade = 0.9f;

        /// <summary>Devuelve true mientras tapa la pantalla: el resto del HUD no se dibuja.</summary>
        public static bool Draw()
        {
            var intro = IntroSequence.Instance;
            if (intro == null) return false;
            float w = Screen.width, h = Screen.height;
            if (!IntroSequence.IsPlaying)
            {
                float left = 1f - Mathf.Clamp01(intro.SinceEnd / FadeOut);
                if (left > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, left)));
                return left > 0.45f; // el HUD vuelve cuando ya se ve la sala
            }

            float t = intro.Elapsed;
            HudSkin.Rect(new Rect(0, 0, w, h), new Color(0.004f, 0.005f, 0.006f, Mathf.Clamp01(t / FadeIn)));

            float column = Mathf.Min(HudSkin.S(980f), w * 0.8f), x = (w - column) * 0.5f, y = h * 0.28f;
            for (int i = 0; i < intro.Lines.Length; i++)
            {
                float age = t - intro.FirstLineAt - i * intro.SecondsPerLine;
                if (age <= 0f) break;
                // La frase actual destaca; las anteriores se quedan, más tenues.
                float a = Mathf.Clamp01(age / LineFade) * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((age - intro.SecondsPerLine) / LineFade));
                var style = HudSkin.Label(28f, WithAlpha(HudSkin.Text, a), TextAnchor.UpperLeft, HudSkin.Weight.Display, wrap: true);
                float lineH = style.CalcHeight(new GUIContent(intro.Lines[i]), column);
                GUI.Label(new Rect(x, y, column, lineH), intro.Lines[i], style);
                y += lineH + HudSkin.S(26f);
            }

            float objective = Mathf.Clamp01((t - intro.ObjectiveAt) / LineFade);
            if (objective > 0f)
            {
                y += HudSkin.S(18f);
                GUI.Label(new Rect(x, y, column, HudSkin.S(24f)), "PRIMER OBJETIVO", HudSkin.Label(14f, WithAlpha(HudSkin.TextDim, objective), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
                GUI.Label(new Rect(x, y + HudSkin.S(28f), column, HudSkin.S(44f)), intro.Objective, HudSkin.Label(32f, WithAlpha(HudSkin.Accent, objective), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            }

            DrawVote(intro, w, h);
            return true;
        }

        /// <summary>Un segmento por jugador: se llena con cada voto y al completarse se omite para todos.</summary>
        private static void DrawVote(IntroSequence intro, float w, float h)
        {
            int total = Mathf.Max(1, intro.Players), votes = intro.Votes;
            string label = intro.LocalVoted ? "Cancelar voto" : "Omitir";
            float icon = HudSkin.S(36f), hint = InputPromptIcons.MeasureHint(icon, label, 17f);
            float right = w - HudSkin.S(64f), cy = h - HudSkin.S(84f);
            // En teclado es Enter; en mando, B o ○.
            InputPromptIcons.DrawHint(right - hint, cy, icon, ControlInput.IsGamepad ? "Cancel" : "Submit", label, HudSkin.Accent, HudSkin.Text, 17f);

            float bar = HudSkin.S(220f), gap = HudSkin.S(5f), segment = (bar - gap * (total - 1)) / total, y = cy + HudSkin.S(30f);
            for (int i = 0; i < total; i++)
                HudSkin.Rect(new Rect(right - bar + i * (segment + gap), y, segment, HudSkin.S(5f)), i < votes ? HudSkin.Accent : new Color(1f, 1f, 1f, 0.16f));
            if (total > 1)
                GUI.Label(new Rect(right - bar - HudSkin.S(220f), y - HudSkin.S(10f), HudSkin.S(206f), HudSkin.S(24f)), $"{votes} de {total} quieren omitir",
                    HudSkin.Label(15f, HudSkin.TextDim, TextAnchor.MiddleRight, HudSkin.Weight.Medium));
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
    }
}
