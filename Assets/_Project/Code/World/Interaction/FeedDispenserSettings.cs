using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Balance del dispensador de pienso del Bioterio (Parte 3): duración del ruido,
    /// frecuencia de pulsos de estímulo y espera entre usos.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Mundo/Dispensador de pienso", fileName = "FeedDispenserSettings")]
    public sealed class FeedDispenserSettings : ScriptableObject
    {
        [Tooltip("Segundos que el dispensador hace ruido atrayendo criaturas.")]
        [SerializeField, Min(0.5f)] private float noiseDurationSeconds = 5.5f;
        [Tooltip("Intervalo en segundos entre cada pulso de estímulo sonoro mientras funciona.")]
        [SerializeField, Min(0.2f)] private float pulseIntervalSeconds = 1.4f;
        [Tooltip("Segundos de espera obligatoria tras terminar antes de poder volver a accionarlo.")]
        [SerializeField, Min(1f)] private float cooldownSeconds = 25f;
        [Tooltip("Tipo de estímulo sonoro que emite para las criaturas.")]
        [SerializeField] private StimulusType stimulus = StimulusType.Machinery;
        [Tooltip("Volumen local del efecto de audio mecánico.")]
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.85f;

        public float NoiseDurationSeconds => noiseDurationSeconds;
        public float PulseIntervalSeconds => pulseIntervalSeconds;
        public float CooldownSeconds => cooldownSeconds;
        public StimulusType Stimulus => stimulus;
        public float SoundVolume => soundVolume;
    }
}
