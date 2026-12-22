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
            return new[]
            {
                new IncidentReportRow("Duración de la incursión", $"{mins:00}:{secs:00}"),
                new IncidentReportRow("Ruidos fuertes del equipo", data.LoudNoises.ToString()),
                new IncidentReportRow("Derribos / Reanimaciones", $"{data.Downs} / {data.Revives}"),
                new IncidentReportRow("Encuentros cercanos sin ser vistos (< 3 m)", data.UnseenCloseEncounters.ToString()),
            };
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

        public static void DrawData(in IncidentReportData data, float alpha)
        {
            if (alpha <= 0.01f) return;

            float w = Screen.width;
            float h = Screen.height;
            float cardW = Mathf.Min(w * 0.56f, HudSkin.S(640f));
            float cardH = HudSkin.S(184f);
            float x = (w - cardW) * 0.5f;
            // En DrawEnding, el botón «Volver al menú» termina en h * 0.34 + S(208).
            float top = Mathf.Min(h * 0.34f + HudSkin.S(230f), h - cardH - HudSkin.S(56f));
            var panel = new Rect(x, top, cardW, cardH);

            HudSkin.IndustrialPanel(panel, alpha * 0.92f, accentLeft: true, danger: false);

            var headerColor = new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, alpha);
            var labelColor = new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, alpha);
            var valueColor = new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, alpha);
            var lineColor = new Color(HudSkin.Hairline.r, HudSkin.Hairline.g, HudSkin.Hairline.b, HudSkin.Hairline.a * alpha);

            float padX = HudSkin.S(22f);
            HudSkin.Shadowed(
                new Rect(x + padX, top + HudSkin.S(12f), cardW - padX * 2f, HudSkin.S(24f)),
                "INFORME DE INCIDENTE",
                HudSkin.Label(15f, headerColor, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));

            HudSkin.Rect(new Rect(x + padX, top + HudSkin.S(40f), cardW - padX * 2f, 1f), lineColor);

            var rows = FormatRows(in data);
            float rowY = top + HudSkin.S(48f);
            float rowH = HudSkin.S(30f);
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
