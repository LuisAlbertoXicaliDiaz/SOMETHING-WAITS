using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Introducción en pantalla: bandas de cine, fundidos entre escenas, los diálogos como subtítulos (FilmSubtitles),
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
                // De un sitio a otro, fundido a negro; dentro de la misma escena («caras_1», «caras_2»), corte limpio.
                float sinceCut = t - shot.Start;
                int now = IntroCamera.ShotAt(t);
                bool last = now == IntroCamera.Shots.Length - 1, same = now > 0 && SameScene(IntroCamera.Shots[now - 1].Name, shot.Name), next = !last && SameScene(shot.Name, IntroCamera.Shots[now + 1].Name);
                float veil = Mathf.Max(same ? 0f : 1f - Mathf.Clamp01(sinceCut / 0.45f), last || next ? 0f : 1f - Mathf.Clamp01((shot.End - t) / 0.3f));
                float dark = Mathf.Max(Mathf.SmoothStep(0f, 1f, veil), IntroCamera.Blackout(t));
                if (dark > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, dark));
            }
            else HudSkin.Rect(new Rect(0, 0, w, h), new Color(0.004f, 0.005f, 0.007f, 0.96f));
            if (openFade > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, openFade));

            FilmSubtitles.Draw(IntroCamera.Script, t, band);
            float column = Mathf.Min(HudSkin.S(1100f), w * 0.8f), x = (w - column) * 0.5f;
            if (MatchMaps.InForest) Flashback(t, w, h, band);
            else FilmSubtitles.Caption("MONTAÑA DEL NORTE · 04:12", t, 0.6f, IntroCamera.ShotNamed("valla").End - 0.3f, band);

            float objective = Mathf.Clamp01((t - IntroCamera.ObjectiveAt) / LineFade);
            if (objective > 0f)
            {
                float y = h * 0.62f;
                if (MatchMaps.InForest) // aquí no hay negro detrás: va abajo, donde los diálogos, y con fondo
                {
                    y = h - Mathf.Max(band, HudSkin.S(40f)) - HudSkin.S(96f);
                    HudSkin.Rect(new Rect((w - HudSkin.S(640f)) * 0.5f, y - HudSkin.S(10f), HudSkin.S(640f), HudSkin.S(84f)), new Color(0f, 0f, 0f, 0.5f * objective));
                }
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

        /// <summary>La torre, hoy y hace doce años. Entre una y otra, la imagen se quema y los años corren.</summary>
        private static void Flashback(float t, float w, float h, float band)
        {
            float past = IntroCamera.ShotNamed("recuerdo").Start, back = IntroCamera.ShotNamed("recuerdo_vuelta").Start, end = IntroCamera.ShotNamed("recuerdo_vuelta").End;
            FilmSubtitles.Caption("TORRE DE VIGILANCIA · ESTA NOCHE", t, 0.5f, 5.0f, band);
            FilmSubtitles.Caption("LA MISMA TORRE · HACE DOCE AÑOS", t, past + 0.9f, past + 5.2f, band);
            FilmSubtitles.Caption("ESTA NOCHE", t, back + 0.5f, end - 0.5f, band);
            float burn = IntroCamera.Crossing(t);
            if (burn > 0.01f) HudSkin.Rect(new Rect(0f, band, w, h - band * 2f), new Color(1f, 0.90f, 0.74f, 0.86f * burn * burn));
            // Los años, hacia atrás: cada vez más deprisa y hasta el que es.
            const float from = -1.25f, to = 0.55f;
            float into = t - past;
            if (into < from || into > to + 0.7f) return;
            int years = Mathf.Clamp(1 + Mathf.FloorToInt(Mathf.Pow(Mathf.InverseLerp(from, 0.15f, into), 1.5f) * 11.99f), 1, 12);
            float a = Mathf.Clamp01((into - from) / 0.15f) * Mathf.Clamp01((to + 0.7f - into) / 0.5f);
            GUI.Label(new Rect(0f, h * 0.5f - HudSkin.TS(40f), w, HudSkin.TS(80f)), years == 1 ? "HACE 1 AÑO" : $"HACE {years} AÑOS",
                HudSkin.Label(54f, WithAlpha(Color.Lerp(HudSkin.Text, new Color(0.16f, 0.09f, 0.05f), burn), a), TextAnchor.MiddleCenter, HudSkin.Weight.Display));
        }

        private static bool SameScene(string a, string b) => a.Split('_')[0] == b.Split('_')[0];

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
    }
}
