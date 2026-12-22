using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Parámetros de balance del sensor de movimiento viejo (ScriptableObject).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Sensores/Ajustes de sensor de movimiento", fileName = "MotionSensorSettings")]
    public sealed class MotionSensorSettings : ScriptableObject
    {
        [Header("Detección")]
        [Tooltip("Velocidad horizontal mínima (m/s) para que el sensor salte si el jugador va de pie.")]
        [Min(0.05f)] public float MinTriggerSpeed = 0.5f;
        [Tooltip("Velocidad máxima plausible (m/s): saltos mayores se ignoran como teletransporte.")]
        [Min(5f)] public float MaxPlausibleSpeed = 18f;

        [Header("Alarma y enfriamiento")]
        [Tooltip("Duración en segundos del pitido/parpadeo de alarma al activarse.")]
        [Min(0.2f)] public float AlarmDurationSeconds = 2.2f;
        [Tooltip("Tiempo de espera en segundos tras la alarma antes de poder volver a saltar.")]
        [Min(0.5f)] public float CooldownSeconds = 12f;

        [Header("Ruido (tipo existente)")]
        [Tooltip("Tipo de estímulo emitido al saltar (no añadir nuevos valores al enum).")]
        public StimulusType AlarmStimulus = StimulusType.Machinery;
        [Tooltip("Escala sobre la intensidad del estímulo al sonar la alarma.")]
        [Range(0.2f, 2f)] public float AlarmNoiseScale = 1.1f;

        [Header("Luz de aviso")]
        [Tooltip("Color de la luz cuando el sensor está armado y visible para el jugador.")]
        public Color ArmedLightColor = new Color(1f, 0.55f, 0.14f, 1f);
        [Tooltip("Color de la luz durante la alarma.")]
        public Color AlarmLightColor = new Color(1f, 0.12f, 0.10f, 1f);
        [Tooltip("Color tenue durante el enfriamiento.")]
        public Color CooldownLightColor = new Color(0.55f, 0.35f, 0.12f, 1f);
        [Min(0f)] public float ArmedLightIntensity = 1.4f;
        [Min(0f)] public float AlarmLightIntensity = 3.2f;
        [Min(0f)] public float CooldownLightIntensity = 0.45f;
    }
}
