using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Parámetros de conteo del informe de incidente al final de la partida (ScriptableObject).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Misión/Ajustes de informe de incidente", fileName = "IncidentReportSettings")]
    public sealed class IncidentReportSettings : ScriptableObject
    {
        [Header("Ruidos fuertes del equipo")]
        [Tooltip("Intensidad mínima de un estímulo causado por un jugador para contarlo como ruido fuerte (pasos excluidos).")]
        [Range(1f, 100f)] public float LoudNoiseThreshold = 20f;
        [Tooltip("Ventana en segundos para agrupar ruidos repetidos del mismo tipo y jugador como uno solo.")]
        [Min(0f)] public float LoudNoiseGroupWindowSeconds = 4f;

        [Header("Encuentros cercanos sin ser vistos")]
        [Tooltip("Distancia máxima (metros) para considerar que una criatura pasó muy cerca.")]
        [Min(0.5f)] public float CloseEncounterRadius = 3f;
        [Tooltip("Distancia de salida (metros) para cerrar un encuentro cercano y evitar dobles conteos en el borde.")]
        [Min(0.5f)] public float CloseEncounterExitRadius = 4.2f;
        [Tooltip("Segundos mínimos tras alejarse antes de volver a contar otro encuentro con la misma criatura y jugador.")]
        [Min(0f)] public float CloseEncounterCooldownSeconds = 4f;

        public IncidentReportRules ToRules() => new(
            LoudNoiseThreshold,
            LoudNoiseGroupWindowSeconds,
            CloseEncounterRadius,
            Mathf.Max(CloseEncounterRadius + 0.25f, CloseEncounterExitRadius),
            CloseEncounterCooldownSeconds);
    }
}
