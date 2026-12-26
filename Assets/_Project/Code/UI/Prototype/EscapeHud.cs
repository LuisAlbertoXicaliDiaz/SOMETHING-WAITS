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
        private static readonly float[] Cuts =
        {
            EscapeCamera.CabinAt, EscapeCamera.InsideAt, EscapeCamera.ShaftAt,
            EscapeCamera.PitAt, EscapeCamera.SurfaceAt, EscapeCamera.FinaleAt,
        };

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
            for (int i = 0; i < Cuts.Length; i++)
                cut = Mathf.Max(cut, 1f - Mathf.Abs(t - Cuts[i]) / 0.12f);
            float fade = Mathf.Max(1f - Mathf.Clamp01(t / FadeIn), Mathf.Clamp01((t - (d - seq.FadeOutSeconds)) / seq.FadeOutSeconds), cut);
            if (fade > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, fade)));

            float x = HudSkin.S(76f);
            float lineH = HudSkin.TS(32f);
            Caption(MatchMaps.InForest ? "MUESTRAS DEL 07 REUNIDAS · TELEFÉRICO EN MARCHA" : "MUESTRA VALIDADA · ASCENSOR EN MARCHA", t, 0.55f, EscapeCamera.CabinAt - 0.25f, x, h - band - lineH - HudSkin.S(26f), lineH);

            int escaped = seq.EscapedCount;
            int total = Mathf.Max(escaped, seq.TotalPlayersAtEscape);
            string who = escaped <= 1
                ? (total > 1 ? $"Uno solo ha salido. Faltan {total - 1}." : "Uno solo ha salido.")
                : escaped >= total
                    ? "Habéis salido todos."
                    : $"Habéis salido {escaped}. Faltan {total - escaped}.";

            float subY = h - band - lineH - HudSkin.S(20f);
            float titleY = subY - lineH - HudSkin.S(6f);
            Caption(MatchMaps.InForest ? "CRESTA NORTE · CARRETERA FORESTAL · 04:52" : "SUPERFICIE · 04:52", t, EscapeCamera.DoorsOpenTo + 0.35f, EscapeCamera.FinaleAt - 0.3f, x, titleY, lineH);
            Caption(who, t, EscapeCamera.DoorsOpenTo + 1.25f, EscapeCamera.FinaleAt - 0.3f, x, subY, lineH, small: true);
            if (MatchMaps.InForest)
                Caption("INSTALACIÓN 02 · NO ESTABAN SOLOS EN LA CRESTA", t, EscapeCamera.FinaleWindowAt + 0.3f, d - 0.6f, x, h - band - lineH - HudSkin.S(24f), lineH, small: true);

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
