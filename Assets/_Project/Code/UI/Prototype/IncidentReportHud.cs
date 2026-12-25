using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Filas formateadas del informe final de incidente (separadas del dibujo para pruebas en EditMode).
    /// </summary>
    public readonly struct IncidentReportRow
    {
        public readonly string Label;
        public readonly string Value;

        public IncidentReportRow(string label, string value)
        {
            Label = label;
            Value = value;
        }
    }

    /// <summary>
    /// Dibujo del informe de incidente al final de la partida, con el estilo sobrio de <see cref="HudSkin"/>
    /// y legible en 16:9 (720p, 1080p y superiores). No se muestra nunca durante la partida (D-07, D-16).
    /// </summary>
    public static class IncidentReportHud
    {
        public static IncidentReportRow[] FormatRows(in IncidentReportData data)
        {
            int totalSeconds = Mathf.Max(0, Mathf.RoundToInt(data.DurationSeconds));
            int mins = totalSeconds / 60;
            int secs = totalSeconds % 60;
            string analyzer = string.IsNullOrEmpty(data.SampleAnalyzedBy) ? "Sin analizar" : data.SampleAnalyzedBy;
            // En el bosque no hay escáner: cuenta cuántas se llevaron.
            var hunt = MatchMaps.InForest ? LabMission.Instance : null;
            var last = hunt != null
                ? new IncidentReportRow("Muestras del 07 reunidas", $"{CountBits(hunt.SpecimenMask)} de {SpecimenHunt.Required}")
                : new IncidentReportRow("Muestra 07 analizada por", analyzer);
            return new[]
            {
                new IncidentReportRow("Duración de la incursión", $"{mins:00}:{secs:00}"),
                new IncidentReportRow("Ruidos fuertes del equipo", data.LoudNoises.ToString()),
                new IncidentReportRow("Derribos / Reanimaciones", $"{data.Downs} / {data.Revives}"),
                new IncidentReportRow("Encuentros cercanos sin ser vistos (< 3 m)", data.UnseenCloseEncounters.ToString()),
                last,
            };
        }

        private static int CountBits(int mask)
        {
            int n = 0;
            for (; mask != 0; mask &= mask - 1) n++;
            return n;
        }

        /// <summary>
        /// Dibuja el informe debajo del botón «Volver al menú» en la pantalla de cierre.
        /// Llamar desde <c>ConnectionMenu.DrawEnding</c> pasando el mismo <paramref name="alpha"/> del texto.
        /// </summary>
        public static void Draw(float alpha)
        {
            var report = NetworkIncidentReport.Instance;
            if (report == null || !report.HasReport || alpha <= 0.01f) return;
            DrawData(report.CurrentReport, alpha);
        }

        /// <summary>Calcula el rectángulo del informe en pantalla (testeable en 1280x720 y 1920x1080 con los 3 tamaños de texto).</summary>
        public static Rect ComputeCardRect(float screenWidth, float screenHeight, float scale, float textScale = 1f)
        {
            float ts = Mathf.Max(1f, textScale);
            float cardW = Mathf.Min(screenWidth * 0.72f, 640f * scale * ts);
            float cardH = (52f + 5f * 26f * ts) * scale;
            float x = (screenWidth - cardW) * 0.5f;
            float buttonBottom = screenHeight * 0.30f + (154f + 54f * ts) * scale;
            float desiredTop = buttonBottom + 18f * scale;
            float maxTop = screenHeight - cardH - 52f * scale;
            float top = Mathf.Max(buttonBottom + 10f * scale, Mathf.Min(desiredTop, maxTop));
            return new Rect(x, top, cardW, cardH);
        }

        public static void DrawData(in IncidentReportData data, float alpha)
        {
            if (alpha <= 0.01f) return;

            var panel = ComputeCardRect(Screen.width, Screen.height, HudSkin.Scale, HudSkin.TextScale);
            float x = panel.x, top = panel.y, cardW = panel.width;

            HudSkin.IndustrialPanel(panel, alpha * 0.92f, accentLeft: true, danger: false);

            var headerColor = new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, alpha);
            var labelColor = new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, alpha);
            var valueColor = new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, alpha);
            var lineColor = new Color(HudSkin.Hairline.r, HudSkin.Hairline.g, HudSkin.Hairline.b, HudSkin.Hairline.a * alpha);

            float padX = HudSkin.S(22f);
            HudSkin.Shadowed(
                new Rect(x + padX, top + HudSkin.S(10f), cardW - padX * 2f, HudSkin.TS(24f)),
                "INFORME DE INCIDENTE",
                HudSkin.Label(15f, headerColor, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));

            float lineY = top + HudSkin.S(14f) + HudSkin.TS(24f);
            HudSkin.Rect(new Rect(x + padX, lineY, cardW - padX * 2f, 1f), lineColor);

            var rows = FormatRows(in data);
            float rowY = lineY + HudSkin.S(6f);
            float rowH = HudSkin.TS(26f);
            float innerW = cardW - padX * 2f;

            var leftStyle = HudSkin.Label(14f, labelColor, TextAnchor.MiddleLeft, HudSkin.Weight.Regular);
            var rightStyle = HudSkin.Label(15f, valueColor, TextAnchor.MiddleRight, HudSkin.Weight.SemiBold);

            for (int i = 0; i < rows.Length; i++)
            {
                var r = new Rect(x + padX, rowY + i * rowH, innerW, rowH);
                HudSkin.Shadowed(r, rows[i].Label, leftStyle);
                HudSkin.Shadowed(r, rows[i].Value, rightStyle);
            }
        }
    }
}
