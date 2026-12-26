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
    /// Lo que dice el informe de incidente al final de la partida; lo escriben <see cref="DefeatHud"/> y <see cref="ReturnHud"/> en su hoja.
    /// No se muestra nunca durante la partida (D-07, D-16).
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

        internal static int CountBits(int mask)
        {
            int n = 0;
            for (; mask != 0; mask &= mask - 1) n++;
            return n;
        }
    }
}
