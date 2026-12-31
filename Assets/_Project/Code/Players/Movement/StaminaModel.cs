using System;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Resistencia del jugador (lógica pura, sin Unity). Valor normalizado 0..1.
    /// Se vacía en <see cref="runSeconds"/> corriendo y se recupera en <see cref="fullRecoverySeconds"/>.
    /// Al agotarse, no se puede volver a correr hasta superar el umbral de reanudación.
    /// </summary>
    public sealed class StaminaModel
    {
        private readonly float runSeconds;
        private readonly float fullRecoverySeconds;
        private readonly float resumeThreshold;

        public float Value { get; private set; } = 1f;
        public bool IsExhausted { get; private set; }

        public StaminaModel(float runSeconds, float fullRecoverySeconds, float resumeThreshold)
        {
            if (runSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(runSeconds));
            if (fullRecoverySeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(fullRecoverySeconds));
            this.runSeconds = runSeconds;
            this.fullRecoverySeconds = fullRecoverySeconds;
            this.resumeThreshold = Math.Clamp(resumeThreshold, 0f, 1f);
        }

        /// <summary>Puede empezar o seguir corriendo.</summary>
        public bool CanSprint => !IsExhausted && Value > 0f;

        /// <summary>
        /// Avanza el tiempo. <paramref name="sprinting"/> indica carrera efectiva (en movimiento).
        /// <paramref name="drain"/> y <paramref name="recovery"/>: cuánto cansa y con qué rapidez se recupera este jugador (1 = lo normal).
        /// </summary>
        public void Tick(float deltaTime, bool sprinting, float drain = 1f, float recovery = 1f)
        {
            if (deltaTime <= 0f) return;

            if (sprinting && CanSprint)
            {
                Value = Math.Max(0f, Value - deltaTime * drain / runSeconds);
                if (Value <= 0f) IsExhausted = true;
            }
            else
            {
                Value = Math.Min(1f, Value + deltaTime * recovery / fullRecoverySeconds);
                if (IsExhausted && Value >= resumeThreshold) IsExhausted = false;
            }
        }

        /// <summary>Gasto de golpe (un salto).</summary>
        public void Spend(float amount)
        {
            Value = Math.Max(0f, Value - Math.Max(0f, amount));
            if (Value <= 0f) IsExhausted = true;
        }

        public void Reset()
        {
            Value = 1f;
            IsExhausted = false;
        }
    }
}
