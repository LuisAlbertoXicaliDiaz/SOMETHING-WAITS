using System.Collections.Generic;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Los diálogos de las cinemáticas: quién habla y qué dice, abajo y en el centro. Solo dibuja el guion de <see cref="FilmScript"/>.</summary>
    internal static class FilmSubtitles
    {
        private const float In = 0.22f, Out = 0.2f;

        public static void Draw(IReadOnlyList<FilmLine> script, float t, float band)
        {
            if (script == null) return;
            float w = Screen.width, h = Screen.height, column = Mathf.Min(HudSkin.S(1100f), w * 0.8f), x = (w - column) * 0.5f;
            for (int i = 0; i < script.Count; i++)
            {
                var line = script[i];
                if (t < line.At || t > line.Until) continue;
                float a = Mathf.Clamp01((t - line.At) / In) * Mathf.Clamp01((line.Until - t) / Out);
                var style = HudSkin.Label(24f, Fade(HudSkin.Text, a), TextAnchor.UpperCenter, HudSkin.Weight.Medium, wrap: true);
                float tall = style.CalcHeight(new GUIContent(line.Text), column), wide = Mathf.Min(column, style.CalcSize(new GUIContent(line.Text)).x);
                float y = h - Mathf.Max(band, HudSkin.S(40f)) - tall - HudSkin.S(30f), box = Mathf.Max(wide, HudSkin.S(260f)) + HudSkin.S(44f);
                HudSkin.Rect(new Rect((w - box) * 0.5f, y - HudSkin.S(30f), box, tall + HudSkin.S(40f)), new Color(0f, 0f, 0f, 0.58f * a));
                GUI.Label(new Rect(x, y - HudSkin.S(24f), column, HudSkin.S(20f)), NameOf(line.Who),
                    HudSkin.Label(13f, Fade(line.Who < 0 ? HudSkin.Accent : HudSkin.TextDim, a), TextAnchor.UpperCenter, HudSkin.Weight.SemiBold));
                GUI.Label(new Rect(x, y, column, tall), line.Text, style);
            }
        }

        /// <summary>Rótulo de sitio y hora: arriba a la izquierda, dentro de la banda libre, para no pisar los diálogos.</summary>
        public static void Caption(string text, float t, float from, float to, float band, int row = 0, bool small = false)
        {
            if (t < from || t > to) return;
            float a = Mathf.Clamp01((t - from) / 0.5f) * Mathf.Clamp01((to - t) / 0.4f), tall = HudSkin.TS(30f);
            GUI.Label(new Rect(HudSkin.S(76f), band + HudSkin.S(24f) + row * (tall + HudSkin.S(4f)), Screen.width * 0.8f, tall), text,
                HudSkin.Label(small ? 16f : 20f, Fade(small ? HudSkin.TextDim : HudSkin.Text, a), TextAnchor.MiddleLeft, small ? HudSkin.Weight.Medium : HudSkin.Weight.Display));
        }

        private static string NameOf(int who) => who switch
        {
            FilmScript.Central => "RADIO · CENTRAL",
            FilmScript.Report => "INFORME DE OBRA · PRIMER DÍA",
            FilmScript.Nina => "VANESA, A LOS OCHO AÑOS",
            _ => PlayerAppearance.PersonOf((PlayerLook)who).ToUpperInvariant(),
        };

        internal static Color Fade(Color c, float a) => new(c.r, c.g, c.b, c.a * a);
    }
}
