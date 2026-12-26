using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Pantalla de quien consigue salir: el mismo parte de incidente que en la derrota (<see cref="DefeatHud"/>), sin sangre. Cada foto se sella
    /// «REGRESÓ», o «NO REGRESÓ» si se quedó atrás, y debajo va lo que pasó dentro, contado a palotes como lo llevaría a mano quien lo escribe.
    /// </summary>
    public static class ReturnHud
    {
        private static readonly Color pen = new Color(CaseFile.InkBlue.r, CaseFile.InkBlue.g, CaseFile.InkBlue.b, 0.85f);
        private static int stamped;
        private static System.Func<int, bool> pretend;
        private static IncidentReportData? pretendReport;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            stamped = 0;
            pretend = null;
            pretendReport = null;
        }

        /// <summary>Solo para las capturas: quién de los de mentira salió y qué dice el informe.</summary>
        public static void SetForCapture(System.Func<int, bool> cameBack, IncidentReportData? report)
        {
            pretend = cameBack;
            pretendReport = report;
        }

        public static string TitleFor(int back, int team) => team <= 1 ? "HAS\nSALIDO" : back >= team ? "TODOS\nHAN SALIDO" : "NO TODOS\nHAN SALIDO";

        public static string ReasonFor(int back, int team, float seconds, bool forest)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            string time = $"{s / 60}:{s % 60:00}", place = forest ? "en el bosque" : "en el laboratorio", how = forest ? "La camioneta arrancó a tiempo." : "El ascensor llegó arriba.";
            if (team <= 1) return $"{how} Estuviste {time} {place}.";
            if (back >= team) return $"{how} Estuvieron {time} {place}.";
            int left = team - back;
            return $"{(back == 1 ? "Salió" : "Salieron")} {back} de {team} después de {time} {place}. {(left == 1 ? "Alguien sigue allí." : "Los demás siguen allí.")}";
        }

        private static bool CameBack(int i)
        {
            if (pretend != null) return pretend(i);
            var seq = EscapeSequence.Instance;
            if (seq == null || seq.EscapedCount == 0) return true; // sin cinemática no se sabe quién iba dentro: ha ganado el equipo
            for (int k = 0; k < seq.EscapedCount; k++) if (seq.EscapedAt(k) == DefeatHud.Team[i].Client) return true;
            return false;
        }

        /// <summary>Dibuja la pantalla. Devuelve true al pulsar «Volver al menú».</summary>
        public static bool Draw(float since, float missionSeconds, AudioSource sound)
        {
            float w = Screen.width, h = Screen.height;
            int team = Mathf.Min(DefeatHud.Team.Count, DefeatHud.SessionMax), back = 0;
            for (int i = 0; i < team; i++) if (CameBack(i)) back++;
            var at = new DefeatHud.Layout(w, h, HudSkin.Scale, HudSkin.TextScale, team);
            if (since < DefeatHud.StampsAt) stamped = 0;

            HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.006f, 0.007f, 0.008f, 0.97f * Mathf.Clamp01(since / 1.1f)));
            float text = Mathf.InverseLerp(0.5f, 1.3f, since);
            if (text <= 0f) return false;

            var report = NetworkIncidentReport.Instance;
            var data = pretendReport ?? (report != null && report.HasReport ? report.CurrentReport : new IncidentReportData { DurationSeconds = missionSeconds });
            DrawSheet(at, since, team, in data, sound);

            CaseFile.Title(at.Title, TitleFor(back, team), back < team ? HudSkin.Text : HudSkin.Accent, text);
            HudSkin.Shadowed(at.Reason, ReasonFor(back, team, pretendReport?.DurationSeconds ?? missionSeconds, MatchMaps.InForest),
                HudSkin.Label(18f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.86f * text), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));

            bool leave = HudSkin.MenuItem(at.Button, "Volver al menú");
            InputPromptIcons.DrawHint(at.Title.x, h - HudSkin.S(38f), HudSkin.S(32f), "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
            return leave;
        }

        private static void DrawSheet(in DefeatHud.Layout at, float since, int team, in IncidentReportData data, AudioSource sound)
        {
            float k = Mathf.Clamp01((since - DefeatHud.SheetAt) / 0.7f);
            if (k <= 0f || Event.current.type != EventType.Repaint) return;
            k = 1f - (1f - k) * (1f - k);
            bool still = AccessibilityPreferences.ReduceCameraMotion;
            var matrix = GUI.matrix;
            if (!still) GUI.matrix = Matrix4x4.Translate(new Vector3(0f, Mathf.Round(HudSkin.S(26f) * (1f - k)), 0f)) * matrix;

            CaseFile.DrawSheet(at.Sheet, CaseFile.Clean, k);
            CaseFile.Write(at.Heading, "Parte de incidente", 27f, CaseFile.Ink, k, TextAnchor.UpperLeft, HudSkin.Weight.Display);
            CaseFile.Write(new Rect(at.Rows.x + at.Rows.width * 0.6f, at.Heading.y, at.Rows.width * 0.4f, at.Heading.height * 0.75f), MatchMaps.Installation, 15f, CaseFile.InkSoft, k, TextAnchor.MiddleRight, HudSkin.Weight.Medium);

            for (int i = 0; i < team; i++) DefeatHud.DrawMember(at, i, CameBack(i) ? 1f : 0.62f, k);
            DrawRows(at, in data, k);
            for (int i = 0; i < team; i++)
            {
                float t = (since - DefeatHud.StampsAt - i * DefeatHud.StampEvery) / DefeatHud.StampFall;
                if (t <= 0f) break;
                if (t >= 1f && stamped <= i)
                {
                    stamped = i + 1;
                    CaseFile.Thud(sound);
                }
                CaseFile.DrawStamp(at.PhotoAt(i), i, CameBack(i) ? CaseFile.Returned : CaseFile.NoReturn, t, still);
            }
            GUI.matrix = matrix;
        }

        private static void DrawRows(in DefeatHud.Layout at, in IncidentReportData data, float alpha)
        {
            var last = IncidentReportHud.FormatRows(in data)[^1];
            HudSkin.Rect(new Rect(at.Rows.x, at.Rows.y - HudSkin.S(8f), at.Rows.width, Mathf.Max(1f, HudSkin.S(1.5f))), new Color(CaseFile.InkSoft.r, CaseFile.InkSoft.g, CaseFile.InkSoft.b, 0.55f * alpha));
            Counted(at, 0, "Ruidos fuertes del equipo", data.LoudNoises, alpha);
            Counted(at, 1, "La criatura pasó a menos de 3 m sin ver a nadie", data.UnseenCloseEncounters, alpha);
            Counted(at, 2, "Caídas", data.Downs, alpha);
            Counted(at, 3, "Reanimaciones", data.Revives, alpha);
            Line(at, 4, last.Label, last.Value, alpha);
        }

        private static Rect Line(in DefeatHud.Layout at, int row, string label, string value, float alpha)
        {
            var r = new Rect(at.Rows.x, at.Rows.y + row * at.RowHeight, at.Rows.width, at.RowHeight);
            CaseFile.Write(r, label, 15f, CaseFile.InkSoft, alpha, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            CaseFile.Write(r, value, 16f, CaseFile.Ink, alpha, TextAnchor.MiddleRight, HudSkin.Weight.SemiBold);
            return r;
        }

        private static void Counted(in DefeatHud.Layout at, int row, string label, int count, float alpha)
        {
            var r = Line(at, row, label, count.ToString(), alpha);
            float from = r.x + HudSkin.MeasureWidth(label, HudSkin.Label(15f, CaseFile.InkSoft, TextAnchor.MiddleLeft, HudSkin.Weight.Medium)) + HudSkin.S(24f);
            CaseFile.Tally(Rect.MinMaxRect(from, r.y, r.xMax - HudSkin.TS(44f), r.yMax), count, pen, alpha);
        }
    }
}
