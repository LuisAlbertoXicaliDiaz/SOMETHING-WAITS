using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Parámetros de balance del vial de muestra (detector en mano y análisis de 12 s en el escáner).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Muestra/Configuración del vial", fileName = "SampleVialSettings")]
    public sealed class SampleVialSettings : ScriptableObject
    {
        [Header("Distancias del detector (media / cerca, en metros)")]
        [SerializeField, Min(1f)] private float easyMedium = 18f;
        [SerializeField, Min(0.5f)] private float easyNear = 9f;
        [SerializeField, Min(1f)] private float normalMedium = 15f;
        [SerializeField, Min(0.5f)] private float normalNear = 7f;
        [SerializeField, Min(1f)] private float hardMedium = 12f;
        [SerializeField, Min(0.5f)] private float hardNear = 6f;
        [SerializeField, Min(1f)] private float nightmareMedium = 9f;
        [SerializeField, Min(0.5f)] private float nightmareNear = 5f;

        [Header("Estabilidad y sonido del vial")]
        [Tooltip("Margen en metros al alejarse para evitar parpadeos en el límite.")]
        [SerializeField, Min(0f)] private float hysteresisMeters = 1.5f;
        [Tooltip("Segundos que tarda el líquido en cambiar de estado (1–2 s).")]
        [SerializeField, Range(0.5f, 3f)] private float changeDelaySeconds = 1.4f;
        [Tooltip("Alcance audible del tintineo de cristal para jugadores y subtítulos (no es estímulo para criaturas).")]
        [SerializeField, Min(1f)] private float clinkAudibleRange = 7f;

        [Header("Análisis en el escáner de Dirección")]
        [Tooltip("Duración del análisis en el escáner (s).")]
        [SerializeField, Min(1f)] private float analysisSeconds = 12f;
        [Tooltip("Escala del estímulo Machinery al insertar el vial.")]
        [SerializeField, Range(0.1f, 2f)] private float scanStartNoiseScale = 1f;
        [Tooltip("Segundos entre los chirridos que atraen a las criaturas durante el análisis (0 = ninguno).")]
        [SerializeField, Min(0f)] private float scanNoiseInterval = 2.5f;
        [Tooltip("Escala del estímulo Machinery de cada chirrido (1,3 = unos 35 m sin paredes).")]
        [SerializeField, Range(0.1f, 2f)] private float scanPulseNoiseScale = 1.3f;
        [Tooltip("Escala del estímulo Machinery al completar el análisis.")]
        [SerializeField, Range(0.1f, 2f)] private float scanCompleteNoiseScale = 1.4f;

        private static SampleVialSettings fallback;

        public float HysteresisMeters => hysteresisMeters;
        public float ChangeDelaySeconds => changeDelaySeconds;
        public float ClinkAudibleRange => clinkAudibleRange;
        public float AnalysisSeconds => analysisSeconds;
        public float ScanStartNoiseScale => scanStartNoiseScale;
        public float ScanNoiseInterval => scanNoiseInterval;
        public float ScanPulseNoiseScale => scanPulseNoiseScale;
        public float ScanCompleteNoiseScale => scanCompleteNoiseScale;

        public float MediumDistance(MatchDifficulty difficulty) => difficulty switch
        {
            MatchDifficulty.Facil => easyMedium,
            MatchDifficulty.Dificil => hardMedium,
            MatchDifficulty.Pesadilla => nightmareMedium,
            _ => normalMedium,
        };

        public float NearDistance(MatchDifficulty difficulty) => difficulty switch
        {
            MatchDifficulty.Facil => easyNear,
            MatchDifficulty.Dificil => hardNear,
            MatchDifficulty.Pesadilla => nightmareNear,
            _ => normalNear,
        };

        public static SampleVialSettings Or(SampleVialSettings asset)
        {
            if (asset != null) return asset;
            if (fallback == null)
            {
                fallback = CreateInstance<SampleVialSettings>();
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }
            return fallback;
        }
    }
}
