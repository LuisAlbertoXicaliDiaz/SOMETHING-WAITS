using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Parámetros de la linterna. Valores de PROTOTIPO (Fase 1), no decisiones de v1.0.
    /// Duración y tiempo de recarga: recarga, handoff 003 (3 s); duración, acortada a petición del usuario (antes 6 min). El resto: Claude Code (provisional).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Ajustes de linterna", fileName = "FlashlightSettings")]
    public sealed class FlashlightSettings : ScriptableObject
    {
        [Header("Batería")]
        [Min(1f)] public float DurationSeconds = 150f;
        [Min(0f)] public float RechargeSeconds = 3f;
        [Range(0f, 1f)] public float LowThreshold = 0.2f;
        [Range(0f, 1f)] public float CriticalThreshold = 0.08f;
        [Range(0f, 1f)] public float RechargeAmount = 1f;
        [Min(0f)] public float ToggleCooldownSeconds = 0.15f;

        [Header("Luz")]
        [Min(1f)] public float Range = 24f;
        [Range(10f, 120f)] public float SpotAngle = 65f;
        [Range(5f, 110f)] public float InnerSpotAngle = 25f;
        [Min(0f)] public float Intensity = 120f;
        [Tooltip("Al apuntar a algo más cerca de esta distancia, el foco baja para no quemar la imagen (solo presentación).")]
        [Min(0.1f)] public float FullPowerDistance = 8f;
        public Color Color = new Color(1f, 0.95f, 0.85f);
        [Range(0.1f, 1f)] public float DimmedIntensityFactor = 0.45f;
    }
}
