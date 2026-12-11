using NUnit.Framework;
using SomethingWaits.Players;

namespace SomethingWaits.Tests.EditMode.Players
{
    public class StaminaModelTests
    {
        private const float Dt = 0.02f;

        private static StaminaModel Create() => new StaminaModel(runSeconds: 7f, fullRecoverySeconds: 8f, resumeThreshold: 0.2f);

        private static void Run(StaminaModel m, float seconds, bool sprinting)
        {
            int steps = (int)System.Math.Round(seconds / Dt);
            for (int i = 0; i < steps; i++) m.Tick(Dt, sprinting);
        }

        [Test]
        public void StartsFull()
        {
            var m = Create();
            Assert.AreEqual(1f, m.Value, 1e-5f);
            Assert.IsTrue(m.CanSprint);
        }

        [Test]
        public void DrainsCompletelyAfterSevenSecondsOfRunning()
        {
            var m = Create();
            int steps = 0;
            while (!m.IsExhausted && steps < 10000)
            {
                m.Tick(Dt, true);
                steps++;
            }
            Assert.That(steps * Dt, Is.InRange(6.98f, 7.02f), "Se agota a los 7 s de carrera");
            Assert.AreEqual(0f, m.Value, 1e-5f);
            Assert.IsFalse(m.CanSprint);
        }

        private static void DrainUntilExhausted(StaminaModel m)
        {
            for (int i = 0; i < 10000 && !m.IsExhausted; i++) m.Tick(Dt, true);
            Assert.IsTrue(m.IsExhausted);
            Assert.AreEqual(0f, m.Value, 1e-5f);
        }

        [Test]
        public void RecoversFullyInEightSeconds()
        {
            var m = Create();
            DrainUntilExhausted(m);
            Run(m, 7.8f, sprinting: false);
            Assert.Less(m.Value, 1f);
            Run(m, 0.3f, sprinting: false);
            Assert.AreEqual(1f, m.Value, 1e-5f);
        }

        [Test]
        public void ExhaustionBlocksSprintUntilThreshold()
        {
            var m = Create();
            DrainUntilExhausted(m);

            // 20 % de 8 s = 1.6 s de recuperación.
            Run(m, 1.5f, sprinting: false);
            Assert.IsFalse(m.CanSprint, "Antes del umbral no se puede volver a correr");
            Run(m, 0.2f, sprinting: false);
            Assert.IsTrue(m.CanSprint, "Superado el umbral se puede volver a correr");
        }

        [Test]
        public void SprintIntentWhileExhaustedStillRecovers()
        {
            var m = Create();
            DrainUntilExhausted(m);
            float before = m.Value;
            Run(m, 0.5f, sprinting: true);
            Assert.Greater(m.Value, before, "Agotado, mantener Shift no debe impedir la recuperación");
        }

        [Test]
        public void InvalidConfigurationThrows()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StaminaModel(0f, 8f, 0.2f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StaminaModel(7f, 0f, 0.2f));
        }
    }
}
