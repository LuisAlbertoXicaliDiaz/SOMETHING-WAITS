using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Cinemática final en pantalla: bandas de cine, dos rótulos secos, votación para omitir y fundido a negro antes de los
    /// resultados. Solo dibuja; la imagen la pone <see cref="EscapeCamera"/>.
    /// </summary>
    internal static class EscapeHud
    {
        private const float FadeIn = 0.5f, CaptionFade = 0.7f;

        /// <summary>True mientras la cinemática tapa la pantalla (los resultados esperan).</summary>
        public static bool Draw()
        {
            var seq = EscapeSequence.Instance;
            var mission = LabMission.Instance;
            if (seq == null || mission == null || mission.Stage != MissionStage.Completed) return false;
            float w = Screen.width, h = Screen.height;
            if (seq.HasFinished)
            {
                // Negro de fondo: los resultados se encienden encima, sin que asome la cabina del laboratorio.
                HudSkin.Rect(new Rect(0, 0, w, h), Color.black);
                return false;
            }
            if (!EscapeSequence.IsPlaying || !EscapeCamera.IsActive)
            {
                HudSkin.Rect(new Rect(0, 0, w, h), Color.black);
                return true;
            }

            float t = seq.Elapsed, d = seq.Duration;
            // Bandas de cine.
            float band = h * 0.1f;
            HudSkin.Rect(new Rect(0, 0, w, band), Color.black);
            HudSkin.Rect(new Rect(0, h - band, w, band), Color.black);

            // Cortes: un instante a negro entre planos.
            float cut = 0f;
            foreach (float at in new[] { EscapeCamera.CabinAt, EscapeCamera.InsideAt, EscapeCamera.ShaftAt, EscapeCamera.PitAt, EscapeCamera.SurfaceAt })
                cut = Mathf.Max(cut, 1f - Mathf.Abs(t - at) / 0.12f);
            float fade = Mathf.Max(1f - Mathf.Clamp01(t / FadeIn), Mathf.Clamp01((t - (d - seq.FadeOutSeconds)) / seq.FadeOutSeconds), cut);
            if (fade > 0f) HudSkin.Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, fade)));

            float x = HudSkin.S(76f);
            Caption("MUESTRA VALIDADA · ASCENSOR EN MARCHA", t, 0.6f, EscapeCamera.CabinAt - 0.3f, x, h - band - HudSkin.S(64f));
            int escaped = seq.EscapedCount, total = Mathf.Max(escaped, mission.PlayersTotal);
            string who = escaped <= 1 ? "Uno solo ha salido." : escaped >= total ? "Habéis salido todos." : $"Habéis salido {escaped}. Faltan {total - escaped}.";
            Caption("SUPERFICIE · 04:52", t, EscapeCamera.DoorsOpenTo + 0.4f, d - 0.6f, x, h - band - HudSkin.S(92f));
            Caption(who, t, EscapeCamera.DoorsOpenTo + 1.4f, d - 0.6f, x, h - band - HudSkin.S(58f), small: true);

            DrawVote(seq, w, h);
            return true;
        }

        private static void Caption(string text, float t, float from, float to, float x, float y, bool small = false)
        {
            if (t < from || t > to) return;
            float a = Mathf.Clamp01((t - from) / CaptionFade) * Mathf.Clamp01((to - t) / CaptionFade);
            var color = small ? HudSkin.TextDim : HudSkin.Text;
            color.a *= a;
            GUI.Label(new Rect(x, y, Screen.width * 0.7f, HudSkin.S(30f)), text,
                HudSkin.Label(small ? 17f : 22f, color, TextAnchor.MiddleLeft, small ? HudSkin.Weight.Medium : HudSkin.Weight.Display));
        }

        private static void DrawVote(EscapeSequence seq, float w, float h)
        {
            int total = Mathf.Max(1, seq.Players), votes = seq.Votes;
            bool skipping = votes >= total;
            string label = skipping ? "Omitiendo…" : seq.LocalVoted ? "Cancelar voto" : "Omitir";
            float icon = HudSkin.S(32f), hint = InputPromptIcons.MeasureHint(icon, label, 15f);
            float right = w - HudSkin.S(64f), cy = h - HudSkin.S(70f);
            InputPromptIcons.DrawHint(right - hint, cy, icon, ControlInput.IsGamepad ? "Cancel" : "Submit", label, HudSkin.Accent, skipping ? HudSkin.Accent : HudSkin.TextDim, 15f);
            if (total > 1)
                GUI.Label(new Rect(right - HudSkin.S(420f), cy, HudSkin.S(200f), HudSkin.S(32f)), $"{votes} de {total}",
                    HudSkin.Label(14f, HudSkin.TextDim, TextAnchor.MiddleRight, HudSkin.Weight.Medium));
        }
    }
}
