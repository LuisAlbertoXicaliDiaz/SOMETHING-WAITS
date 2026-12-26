using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Introducción en pantalla: bandas de cine, fundidos entre planos, la radio como subtítulos,
    /// votación para omitir y corte final a la vista del jugador. Solo dibuja.
    /// </summary>
    internal static class IntroHud
    {
        private const float FadeIn = 0.4f, NormalFadeOut = 0.35f, SkipFadeOut = 0.6f, LineFade = 0.65f;

        /// <summary>Devuelve true mientras tapa la pantalla: el resto del HUD no se dibuja.</summary>
        public static bool Draw()
        {
            var intro = IntroSequence.Instance;
            if (intro == null) return false;
            float w = Screen.width, h = Screen.height;
            if (!IntroSequence.IsPlaying)
            {
                bool fromBlack = intro.WasSkipped || !MatchMaps.InForest; // el laboratorio acaba en negro
                float fadeOut = fromBlack ? SkipFadeOut : NormalFadeOut;
                float left = 1f - Mathf.Clamp01(intro.SinceEnd / fadeOut);
                if (left > 0f)
                {
                    float alpha = Mathf.SmoothStep(0f, 1f, left) * (intro.WasSkipped ? 0.95f : fromBlack ? 1f : 0.45f);
                    HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, alpha));
                }
                return left > 0.45f; // el HUD vuelve cuando ya se ve la sala
            }

            float t = intro.Elapsed;
            float openFade = 1f - Mathf.Clamp01(t / FadeIn);
            var shot = IntroCamera.Shots[IntroCamera.ShotAt(t)];
            float band = 0f;
            if (IntroCamera.IsActive)
            {
                band = h * 0.1f;
                HudSkin.Rect(new Rect(0, 0, w, band), Color.black);
                HudSkin.Rect(new Rect(0, h - band, w, band), Color.black);
                // Un plano se funde a negro y el siguiente sale de él; nada de cortes secos.
                float sinceCut = t - shot.Start;
                bool last = shot.End >= IntroCamera.Shots[^1].End;
                float veil = Mathf.Max(1f - Mathf.Clamp01(sinceCut / 0.55f), last ? 0f : 1f - Mathf.Clamp01((shot.End - t) / 0.4f));
                float dark = Mathf.Max(Mathf.SmoothStep(0f, 1f, veil), IntroCamera.Blackout(t));
                if (dark > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, dark));
            }
            else HudSkin.Rect(new Rect(0, 0, w, h), new Color(0.004f, 0.005f, 0.007f, 0.96f));
            if (openFade > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, openFade));

            // La radio, como subtítulos: la frase actual abajo, en el centro; la anterior se apaga.
            float column = Mathf.Min(HudSkin.S(1100f), w * 0.8f), x = (w - column) * 0.5f;
            for (int i = 0; i < intro.Lines.Length; i++)
            {
                float age = t - intro.FirstLineAt - i * intro.SecondsPerLine;
                if (age <= 0f) break;
                float a = Mathf.Clamp01(age / LineFade) * (1f - Mathf.Clamp01((age - intro.SecondsPerLine + LineFade * 0.5f) / (LineFade * 0.5f)));
                if (i == intro.Lines.Length - 1) a = Mathf.Clamp01(age / LineFade) * (1f - Mathf.Clamp01((t - intro.ObjectiveAt) / LineFade));
                if (a <= 0f) continue;
                string text = intro.Lines[i];
                int colon = text.IndexOf(':');
                string speaker = colon > 0 ? text.Substring(0, colon) : "";
                string said = colon > 0 ? text.Substring(colon + 1).Trim() : text;
                if (said.Length > 0) said = char.ToUpper(said[0]) + said.Substring(1); // detrás del rótulo empieza frase
                var style = HudSkin.Label(22f, WithAlpha(HudSkin.Text, a), TextAnchor.UpperCenter, HudSkin.Weight.Medium, wrap: true);
                float lineH = style.CalcHeight(new GUIContent(said), column);
                float y = h - Mathf.Max(band, HudSkin.S(40f)) - lineH - HudSkin.S(36f);
                HudSkin.Rect(new Rect(x - HudSkin.S(18f), y - HudSkin.S(30f), column + HudSkin.S(36f), lineH + HudSkin.S(42f)), new Color(0f, 0f, 0f, 0.45f * a));
                if (speaker.Length > 0)
                    GUI.Label(new Rect(x, y - HudSkin.S(24f), column, HudSkin.S(20f)), "RADIO · " + speaker.ToUpperInvariant(),
                        HudSkin.Label(13f, WithAlpha(HudSkin.Accent, a), TextAnchor.UpperCenter, HudSkin.Weight.SemiBold));
                GUI.Label(new Rect(x, y, column, lineH), said, style);
            }

            float objective = Mathf.Clamp01((t - intro.ObjectiveAt) / LineFade);
            if (objective > 0f)
            {
                float y = h * 0.62f;
                GUI.Label(new Rect(x, y, column, HudSkin.S(22f)), "PRIMER OBJETIVO", HudSkin.Label(13f, WithAlpha(HudSkin.TextDim, objective), TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
                GUI.Label(new Rect(x, y + HudSkin.S(24f), column, HudSkin.S(40f)), intro.Objective, HudSkin.Label(30f, WithAlpha(HudSkin.Accent, objective), TextAnchor.MiddleCenter, HudSkin.Weight.Display));
            }

            DrawVote(intro, w, h);
            return true;
        }

        /// <summary>Un segmento por jugador: se llena con cada voto, pulsa en ámbar el propio y al completarse muestra «Omitiendo…».</summary>
        private static void DrawVote(IntroSequence intro, float w, float h)
        {
            int total = Mathf.Max(1, intro.Players), votes = intro.Votes;
            bool skipping = votes >= total;
            string label = skipping ? "Omitiendo…" : intro.LocalVoted ? "Cancelar voto" : "Omitir";
            float icon = HudSkin.S(36f), hint = InputPromptIcons.MeasureHint(icon, label, 17f);
            float right = w - HudSkin.S(64f), cy = h - HudSkin.S(84f);
            // En teclado es Enter; en mando, B o ○.
            Color textColor = skipping ? HudSkin.Accent : HudSkin.Text;
            InputPromptIcons.DrawHint(right - hint, cy, icon, ControlInput.IsGamepad ? "Cancel" : "Submit", label, HudSkin.Accent, textColor, 17f);

            float bar = HudSkin.S(220f), gap = HudSkin.S(5f), segment = (bar - gap * (total - 1)) / total, y = cy + HudSkin.S(30f);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
            Color ownAccent = Color.Lerp(HudSkin.Accent, new Color(1f, 0.88f, 0.58f, 1f), pulse * 0.55f);
            for (int i = 0; i < total; i++)
            {
                bool filled = i < votes;
                bool isOwn = intro.LocalVoted && i == votes - 1;
                Color c = filled ? (isOwn ? ownAccent : HudSkin.Accent) : new Color(1f, 1f, 1f, 0.16f);
                HudSkin.Rect(new Rect(right - bar + i * (segment + gap), y, segment, HudSkin.S(5f)), c);
            }
            if (total > 1)
            {
                string status = skipping ? "Omitiendo…" : $"{votes} de {total} quieren omitir";
                GUI.Label(new Rect(right - bar - HudSkin.S(220f), y - HudSkin.S(10f), HudSkin.S(206f), HudSkin.S(24f)), status,
                    HudSkin.Label(15f, skipping ? HudSkin.Accent : HudSkin.TextDim, TextAnchor.MiddleRight, HudSkin.Weight.Medium));
            }
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
    }
}
