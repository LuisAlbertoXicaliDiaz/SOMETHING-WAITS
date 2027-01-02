using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Cinemática final en pantalla: bandas de cine, diálogos (FilmSubtitles), rótulos secos,
    /// votación para omitir y el remate en negro antes de los resultados. Solo dibuja; la imagen la pone <see cref="EscapeCamera"/>.
    /// </summary>
    internal static class EscapeHud
    {
        private const float FadeIn = 0.5f, CaptionFade = 0.65f;

        /// <summary>True mientras la cinemática tapa la pantalla (los resultados esperan).</summary>
        public static bool Draw()
        {
            var seq = EscapeSequence.Instance;
            var mission = LabMission.Instance;
            if (seq == null || mission == null || mission.Stage != MissionStage.Completed) return false;
            float w = Screen.width, h = Screen.height;
            if (seq.HasFinished)
            {
                HudSkin.Rect(new Rect(0, 0, w, h), Color.black);
                return false;
            }
            if (!EscapeSequence.IsPlaying || !EscapeCamera.IsActive)
            {
                HudSkin.Rect(new Rect(0, 0, w, h), Color.black);
                return true;
            }

            float t = seq.Elapsed;
            float band = h * 0.1f;
            bool road = MatchMaps.InForest;
            float end = road ? ForestEscapeFilm.EndAt : EscapeCamera.EndAt;
            HudSkin.Rect(new Rect(0, 0, w, band), Color.black);
            HudSkin.Rect(new Rect(0, h - band, w, band), Color.black);

            // Cortes limpios entre planos; al final, corte seco a negro.
            float fade = 1f - Mathf.Clamp01(t / FadeIn);
            foreach (float at in road ? ForestEscapeFilm.Cuts : EscapeCamera.Cuts) fade = Mathf.Max(fade, 1f - Mathf.Abs(t - at) / 0.12f);
            if (t >= end) fade = 1f;
            if (fade > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, fade)));

            FilmSubtitles.Draw(EscapeCamera.Script, t, band);
            FilmSubtitles.Caption(road ? "MUESTRAS DEL 07 REUNIDAS · BARRERA LEVANTADA" : "MUESTRA VALIDADA · ASCENSOR EN MARCHA", t, 0.55f, (road ? ForestEscapeFilm.GateAt : EscapeCamera.CabinAt) - 0.25f, band);

            int escaped = seq.EscapedCount, total = Mathf.Max(escaped, seq.TotalPlayersAtEscape), missing = total - escaped;
            string lost = missing <= 0 ? "" : missing == 1 ? " Falta uno." : $" Faltan {missing}.";
            string who = escaped <= 1 ? "Uno solo ha salido." + lost : missing <= 0 ? "Salieron todos." : $"Salieron {escaped}." + lost;
            float outAt = road ? ForestEscapeFilm.CalmAt : EscapeCamera.YardAt, outTo = (road ? ForestEscapeFilm.SignAt : EscapeCamera.RadioAt) - 0.4f;
            FilmSubtitles.Caption(road ? "CARRETERA FORESTAL · 04:52" : "SUPERFICIE · 04:52", t, outAt + 0.35f, outTo, band);
            FilmSubtitles.Caption(who, t, outAt + 1.25f, outTo, band, row: 1, small: true);

            // El remate, ya a negro y en el centro: no hay nada más que mirar.
            Ending(road ? "EL BOSQUE NO TERMINA EN LA VALLA" : "LE HEMOS ENSEÑADO A ENCONTRARNOS", road ? "INSTALACIÓN 02" : "INSTALACIÓN 04 · YA NO ESPERA NADIE ABAJO", t, end + 0.55f, seq.Duration);

            DrawVote(seq, w, h);
            return true;
        }

        private static void Ending(string title, string under, float t, float from, float to)
        {
            if (t < from) return;
            float a = Mathf.Clamp01((t - from) / CaptionFade) * Mathf.Clamp01((to - t) / 0.4f), later = Mathf.Clamp01((t - from - 0.9f) / CaptionFade) * a, h = Screen.height;
            GUI.Label(new Rect(0f, h * 0.44f, Screen.width, HudSkin.TS(48f)), title, HudSkin.Label(32f, FilmSubtitles.Fade(HudSkin.Text, a), TextAnchor.MiddleCenter, HudSkin.Weight.Display));
            GUI.Label(new Rect(0f, h * 0.44f + HudSkin.TS(54f), Screen.width, HudSkin.TS(30f)), under, HudSkin.Label(16f, FilmSubtitles.Fade(HudSkin.TextDim, later), TextAnchor.MiddleCenter, HudSkin.Weight.Medium));
        }

        private static void DrawVote(EscapeSequence seq, float w, float h)
        {
            int total = Mathf.Max(1, seq.Players), votes = seq.Votes;
            bool skipping = votes >= total;
            string label = skipping ? "Omitiendo…" : seq.LocalVoted ? "Cancelar voto" : "Omitir";
            float icon = HudSkin.S(32f), hint = InputPromptIcons.MeasureHint(icon, label, 15f);
            float right = w - HudSkin.S(64f), cy = h - HudSkin.S(54f);
            InputPromptIcons.DrawHint(right - hint, cy, icon, ControlInput.IsGamepad ? "Cancel" : "Submit", label, HudSkin.Accent, skipping ? HudSkin.Accent : HudSkin.TextDim, 15f);
            if (total > 1)
            {
                float countH = HudSkin.TS(32f);
                GUI.Label(new Rect(right - hint - HudSkin.S(216f), cy - countH * 0.5f, HudSkin.S(200f), countH), $"{votes} de {total}",
                    HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleRight, HudSkin.Weight.Medium));
            }
        }
    }
}
