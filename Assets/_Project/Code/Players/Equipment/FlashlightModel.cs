using System;

namespace SomethingWaits.Players
{
    /// <summary>Batería de la linterna, sin Unity. Se gasta solo encendida; a 0 está vacía.</summary>
    public sealed class FlashlightModel
    {
        private readonly float durationSeconds;

        public FlashlightModel(float durationSeconds)
        {
            if (durationSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            this.durationSeconds = durationSeconds;
        }

        public float Charge { get; private set; } = 1f;
        public bool IsEmpty => Charge <= 0f;

        public void Tick(float deltaTime, bool on)
        {
            if (!on || IsEmpty || deltaTime <= 0f) return;
            Charge = Math.Max(0f, Charge - deltaTime / durationSeconds);
        }

        public void Recharge(float amount) => Charge = Clamp01(Charge + Math.Max(0f, amount));

        public void SetCharge(float value) => Charge = Clamp01(value);

        /// <summary>
        /// Factor de intensidad: plena por encima del umbral bajo; por debajo baja linealmente
        /// hasta <paramref name="dimmed"/>; vacía, 0.
        /// </summary>
        public static float IntensityFactor(float charge, float lowThreshold, float dimmed)
        {
            if (charge <= 0f) return 0f;
            if (lowThreshold <= 0f || charge >= lowThreshold) return 1f;
            return dimmed + (1f - dimmed) * (charge / lowThreshold);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
