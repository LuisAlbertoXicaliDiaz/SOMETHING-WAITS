using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Ajustes de la bengala de emergencia (un solo uso). Arde 30 s en total desde que se enciende,
    /// se apaga poco a poco al final y alumbra de verdad a las criaturas en un radio de unos 6 m.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Objetos/Bengala", fileName = "FlareSettings")]
    public sealed class FlareSettings : ScriptableObject
    {
        [Header("Combustión")]
        [Tooltip("Segundos totales que arde desde que se enciende (en mano o en el suelo).")]
        [Min(1f)] public float BurnSeconds = 30f;
        [Tooltip("Últimos segundos en los que la llama y la luz se van apagando poco a poco.")]
        [Min(0.5f)] public float FadeSeconds = 4f;

        [Header("Luz y percepción")]
        [Tooltip("Alcance de la luz directa sobre las criaturas (m).")]
        [Min(1f)] public float LightRadius = 6f;
        [Tooltip("Distancia máxima a la que una criatura puede ver la llama a lo lejos e ir a investigar (m).")]
        [Min(2f)] public float AttractRadius = 18f;
        [Tooltip("Pausa entre avisos de atracción visual para una misma criatura (s).")]
        [Min(0.5f)] public float AttractCooldown = 3f;
        [Tooltip("Intensidad máxima de la luz roja puntual.")]
        [Min(0.5f)] public float LightIntensity = 7.5f;
        [Tooltip("Rango visual de la luz roja puntual (m).")]
        [Min(1f)] public float VisualRange = 10f;

        [Header("Lanzamiento")]
        [Min(0.5f)] public float ThrowSpeed = 7.5f;
        [Min(0f)] public float ThrowLift = 2.4f;
        [Range(0f, 1f)] public float Bounce = 0.30f;
        [Min(0.02f)] public float Radius = 0.055f;

        private static FlareSettings defaults;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefaults() => defaults = null;

        public static FlareSettings Or(FlareSettings s) => s != null ? s : defaults != null ? defaults : defaults = CreateInstance<FlareSettings>();

        public float FullSeconds => Mathf.Max(0f, BurnSeconds - Mathf.Min(FadeSeconds, BurnSeconds));

        public bool IsBurning(float elapsed) => elapsed >= 0f && elapsed < BurnSeconds;

        /// <summary>Intensidad normalizada de la llama (1 a plena combustión, baja suavemente al final, 0 apagada).</summary>
        public float Intensity(float elapsed)
        {
            if (elapsed < 0f || elapsed >= BurnSeconds) return 0f;
            float fade = Mathf.Min(FadeSeconds, BurnSeconds);
            if (fade <= 0f || elapsed <= FullSeconds) return 1f;
            float t = Mathf.Clamp01((elapsed - FullSeconds) / fade);
            return 1f - t * t;
        }
    }
}
