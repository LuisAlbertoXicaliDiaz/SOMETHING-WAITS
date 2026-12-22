using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Balance del Sótano inundado (Parte 4): duración del achique, ruido de las bombas
    /// y multiplicadores de ruido de pasos en agua frente a suelo seco.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Mundo/Sótano inundado", fileName = "BasementWaterSettings")]
    public sealed class BasementWaterSettings : ScriptableObject
    {
        [Tooltip("Segundos que tardan las bombas en vaciar el agua del sótano.")]
        [SerializeField, Min(1f)] private float drainDurationSeconds = 40f;
        [Tooltip("Intervalo entre pulsos de ruido fuerte de las bombas mientras achican.")]
        [SerializeField, Min(0.3f)] private float pumpPulseIntervalSeconds = 2.0f;
        [Tooltip("Altura del agua inundada sobre el suelo (unos 0,15 m = hasta los tobillos).")]
        [SerializeField, Min(0.02f)] private float floodedHeight = 0.15f;
        [Tooltip("Factor de ruido al caminar por agua (más ruidoso que en seco).")]
        [SerializeField, Min(1f)] private float walkWaterFactor = 1.45f;
        [Tooltip("Factor de ruido al correr por agua (mucho más ruidoso).")]
        [SerializeField, Min(1f)] private float runWaterFactor = 1.85f;
        [Tooltip("Factor de ruido al ir agachado por agua (poco ruido).")]
        [SerializeField, Range(0.2f, 1.2f)] private float crouchWaterFactor = 0.85f;
        [Tooltip("Volumen local del zumbido/golpe de las bombas de achique.")]
        [SerializeField, Range(0f, 1f)] private float pumpSoundVolume = 0.90f;

        public float DrainDurationSeconds => drainDurationSeconds;
        public float PumpPulseIntervalSeconds => pumpPulseIntervalSeconds;
        public float FloodedHeight => floodedHeight;
        public float WalkWaterFactor => walkWaterFactor;
        public float RunWaterFactor => runWaterFactor;
        public float CrouchWaterFactor => crouchWaterFactor;
        public float PumpSoundVolume => pumpSoundVolume;
    }
}
