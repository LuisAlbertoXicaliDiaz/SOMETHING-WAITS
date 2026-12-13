using NUnit.Framework;
using SomethingWaits.UI;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Navegación de Opciones con mando o flechas: un paso por pulsación y repetición solo al mantener.</summary>
    public class OptionsNavigationTests
    {
        [Test]
        public void PressStepsOnceAndHoldingRepeatsOnlyAfterTheDelay()
        {
            var held = new HeldDirection();
            Assert.That(held.Update(1, 0f, out bool repeat), Is.EqualTo(1), "La pulsación cuenta en el primer fotograma");
            Assert.That(repeat, Is.False);
            Assert.That(held.Update(1, 0.016f, out _), Is.EqualTo(0), "Mantener no da otro paso enseguida");
            Assert.That(held.Update(1, HeldDirection.FirstDelay - 0.01f, out _), Is.EqualTo(0));
            Assert.That(held.Update(1, HeldDirection.FirstDelay, out repeat), Is.EqualTo(1), "Tras la pausa, repite");
            Assert.That(repeat, Is.True, "Ese paso viene de mantener: Resolución lo descarta");
            Assert.That(held.Update(1, HeldDirection.FirstDelay + HeldDirection.RepeatDelay * 0.5f, out _), Is.EqualTo(0));
            Assert.That(held.Update(1, HeldDirection.FirstDelay + HeldDirection.RepeatDelay, out repeat), Is.EqualTo(1));
            Assert.That(repeat, Is.True);
        }

        [Test]
        public void EachNewPressIsNotARepeat()
        {
            var held = new HeldDirection();
            held.Update(1, 0f, out _);
            Assert.That(held.Update(0, 0.1f, out _), Is.EqualTo(0), "Soltar no da paso");
            Assert.That(held.Update(1, 0.2f, out bool repeat), Is.EqualTo(1), "Volver a pulsar sí, aunque no haya pasado la pausa");
            Assert.That(repeat, Is.False);
            Assert.That(held.Update(-1, 0.25f, out repeat), Is.EqualTo(-1), "Cambiar de sentido es una pulsación nueva");
            Assert.That(repeat, Is.False);
        }

        [Test]
        public void ResolutionRowGetsExactlyOneStepPerPressWhileHeld()
        {
            // Lo que hace Rows.Step con repeats: false: solo acepta pasos que no sean repetición.
            var held = new HeldDirection();
            int steps = 0;
            for (float t = 0f; t < 3f; t += 1f / 60f)
            {
                int step = held.Update(1, t, out bool repeat);
                if (!repeat) steps += step;
            }
            Assert.That(steps, Is.EqualTo(1), "Tres segundos manteniendo la dirección: un solo cambio de resolución");
        }
    }
}
