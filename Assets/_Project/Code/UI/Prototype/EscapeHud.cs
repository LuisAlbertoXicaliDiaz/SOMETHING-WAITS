using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Cinemática final en pantalla: bandas de cine, rótulos secos (respetando el tamaño de texto de Fase 1),
    /// votación para omitir y fundido a negro antes de los resultados. Solo dibuja; la imagen la pone <see cref="EscapeCamera"/>.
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

            float t = seq.Elapsed, d = seq.Duration;
            float band = h * 0.1f;
            HudSkin.Rect(new Rect(0, 0, w, band), Color.black);
            HudSkin.Rect(new Rect(0, h - band, w, band), Color.black);

            // Cortes limpios entre planos y fundido a negro final.
            float cut = 0f;
            bool road = MatchMaps.InForest;
            foreach (float at in road ? ForestEscapeFilm.Cuts : EscapeCamera.Cuts) cut = Mathf.Max(cut, 1f - Mathf.Abs(t - at) / 0.12f);
            float fade = Mathf.Max(1f - Mathf.Clamp01(t / FadeIn), Mathf.Clamp01((t - (d - seq.FadeOutSeconds)) / seq.FadeOutSeconds), cut);
            if (!road && t >= EscapeCamera.EndAt) fade = 1f; // corte seco con la criatura en la cabina
            if (fade > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, fade)));

            float x = HudSkin.S(76f);
            float lineH = HudSkin.TS(32f);
            Caption(road ? "MUESTRAS DEL 07 REUNIDAS · BARRERA LEVANTADA" : "MUESTRA VALIDADA · ASCENSOR EN MARCHA", t, 0.55f, (road ? ForestEscapeFilm.GateAt : EscapeCamera.CabinAt) - 0.25f, x, h - band - lineH - HudSkin.S(26f), lineH);

            int escaped = seq.EscapedCount;
            int total = Mathf.Max(escaped, seq.TotalPlayersAtEscape);
            string who = escaped <= 1
                ? (total > 1 ? $"Uno solo ha salido. Faltan {total - 1}." : "Uno solo ha salido.")
                : escaped >= total
                    ? "Habéis salido todos."
                    : $"Habéis salido {escaped}. Faltan {total - escaped}.";

            float subY = h - band - lineH - HudSkin.S(20f);
            float titleY = subY - lineH - HudSkin.S(6f);
            float outAt = road ? ForestEscapeFilm.CalmAt : EscapeCamera.YardAt, outTo = (road ? ForestEscapeFilm.EyesAt : EscapeCamera.CabinDarkAt) - 0.3f;
            Caption(road ? "CARRETERA FORESTAL · 04:52" : "SUPERFICIE · 04:52", t, outAt + 0.35f, outTo, x, titleY, lineH);
            Caption(who, t, outAt + 1.25f, outTo, x, subY, lineH, small: true);
            if (road)
                Caption("INSTALACIÓN 02 · EL BOSQUE NO TERMINA EN LA VALLA", t, ForestEscapeFilm.EyesAt + 3.1f, d - 0.6f, x, h - band - lineH - HudSkin.S(24f), lineH, small: true);

            else
                Caption("INSTALACIÓN 04 · EL ASCENSOR HA VUELTO A BAJAR", t, EscapeCamera.EndAt + 1.5f, d - 0.2f, x, h - band - lineH - HudSkin.S(24f), lineH, small: true);

            DrawVote(seq, w, h);
            return true;
        }

        private static void Caption(string text, float t, float from, float to, float x, float y, float height, bool small = false)
        {
            if (t < from || t > to) return;
            float a = Mathf.Clamp01((t - from) / CaptionFade) * Mathf.Clamp01((to - t) / CaptionFade);
            var color = small ? HudSkin.TextDim : HudSkin.Text;
            color.a *= a;
            GUI.Label(new Rect(x, y, Screen.width * 0.72f, height), text,
                HudSkin.Label(small ? 17f : 22f, color, TextAnchor.MiddleLeft, small ? HudSkin.Weight.Medium : HudSkin.Weight.Display));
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
