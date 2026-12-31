using NUnit.Framework;
using SomethingWaits.Players;

namespace SomethingWaits.Tests.EditMode.Players
{
    public class JumpModelTests
    {
        private const float Dt = 0.02f, Rest = 0.2f;

        [Test]
        public void LaunchSpeedReachesTheHeight()
        {
            float v = JumpModel.LaunchSpeed(0.55f, -20f);
            Assert.AreEqual(0.55f, v * v / 40f, 1e-4f);
        }

        [Test]
        public void JumpsOnceAndRestsAfterLanding()
        {
            var j = new JumpModel();
            Assert.IsTrue(j.Tick(Dt, true, true, true, Rest, out _));
            Assert.IsTrue(j.InAir);
            for (int i = 0; i < 20; i++) Assert.IsFalse(j.Tick(Dt, true, false, true, Rest, out _), "En el aire no hay segundo salto");
            Assert.IsFalse(j.Tick(Dt, false, true, true, Rest, out bool landed));
            Assert.IsTrue(landed);
            for (int i = 0; i < 6; i++) Assert.IsFalse(j.Tick(Dt, false, true, true, Rest, out _));
        }

        [Test]
        public void ForgivesATapJustBeforeLandingAndJustAfterAnEdge()
        {
            var late = new JumpModel();
            late.Tick(Dt, false, true, true, Rest, out _);
            late.Tick(Dt, false, false, true, Rest, out _);
            Assert.IsTrue(late.Tick(Dt, true, false, true, Rest, out _), "Acaba de dejar el borde");
            var tooLate = new JumpModel();
            for (int i = 0; i < 12; i++) tooLate.Tick(Dt, false, false, true, Rest, out _);
            Assert.IsFalse(tooLate.Tick(Dt, true, false, true, Rest, out _), "Cayendo no se salta");
            Assert.IsTrue(tooLate.Tick(Dt, false, true, true, Rest, out _), "Lo pidió justo antes de tocar suelo");
        }

        [Test]
        public void SomethingStoppingItCancelsTheRequest()
        {
            var j = new JumpModel();
            Assert.IsFalse(j.Tick(Dt, true, true, false, Rest, out _), "Agachado, derribado o sin aliento");
            Assert.IsFalse(j.Tick(Dt, false, true, true, Rest, out _), "Y no salta solo después");
        }

        [Test]
        public void SpendingAllTheBreathExhausts()
        {
            var m = new StaminaModel(7f, 8f, 0.2f);
            m.Spend(0.1f);
            Assert.AreEqual(0.9f, m.Value, 1e-4f);
            m.Spend(2f);
            Assert.IsTrue(m.IsExhausted);
        }
    }
}
