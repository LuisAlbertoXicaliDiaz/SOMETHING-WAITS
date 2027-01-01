using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public class PressureModelTests
    {
        private const float Tolerance = 2f, Hold = 8f, Red = 15f, RedSeconds = 4f;

        private static PressureModel Dealt(int seed)
        {
            var m = new PressureModel();
            m.Deal(seed);
            return m;
        }

        [Test]
        public void EverySeedHasASolutionEvenOnNightmareAndNeverStartsDone()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                var m = Dealt(seed);
                Assert.IsFalse(m.InGreen(6f), $"Semilla {seed}: empieza en lo verde");
                int pushes = m.PushOf(0) * m.PushOf(1) * m.PushOf(2);
                Assert.AreEqual(4 * 7 * 11, pushes, "Las tres válvulas empujan distinto");
                // Siguiendo lo que piden los avisadores siempre se llega, y en pocas vueltas.
                int turns = 0;
                for (; turns < 12 && !m.InGreen(Tolerance); turns++)
                    for (int v = 0; v < PressureModel.Valves; v++)
                    {
                        var ask = m.Ask(v, Tolerance);
                        if (ask == ValveSignal.Hold) continue;
                        Assert.IsTrue(m.Turn(v, ask == ValveSignal.More ? 1 : -1));
                        break;
                    }
                Assert.IsTrue(m.InGreen(Tolerance), $"Semilla {seed}");
                for (int v = 0; v < PressureModel.Valves; v++) Assert.AreEqual(ValveSignal.Hold, m.Ask(v, Tolerance));
                Assert.Less(m.Target, PressureModel.FullScale);
            }
        }

        [Test]
        public void GreenMustLastWithoutInterruption()
        {
            var m = Dealt(3);
            Solve(m);
            Assert.AreEqual(PressureEvent.None, m.Tick(7.9f, Tolerance, Hold, Red, RedSeconds));
            int moved = m.PositionOf(0) > 0 ? -1 : 1;
            Assert.IsTrue(m.Turn(0, moved));
            m.Tick(0.1f, Tolerance, Hold, Red, RedSeconds);
            Assert.IsTrue(m.Turn(0, -moved));
            Assert.AreEqual(PressureEvent.None, m.Tick(7.9f, Tolerance, Hold, Red, RedSeconds), "La cuenta empezó otra vez");
            Assert.AreEqual(PressureEvent.Stable, m.Tick(0.2f, Tolerance, Hold, Red, RedSeconds));
            Assert.IsTrue(m.IsStable);
            Assert.IsFalse(m.Turn(0, 1), "Hecho: ya no se mueve");
        }

        [Test]
        public void TooLongInTheRedBurstsAndClosesEverything()
        {
            var m = Dealt(5);
            for (int v = 0; v < 3; v++) for (int i = 0; i < 4; i++) m.Turn(v, 1);
            Assert.IsTrue(m.InRed(Red));
            Assert.AreEqual(PressureEvent.None, m.Tick(3.9f, Tolerance, Hold, Red, RedSeconds));
            Assert.AreEqual(PressureEvent.Burst, m.Tick(0.2f, Tolerance, Hold, Red, RedSeconds));
            Assert.AreEqual(0, m.Pressure);
            Assert.IsFalse(m.IsStable);
        }

        [Test]
        public void ValvesStopAtBothEnds()
        {
            var m = Dealt(1);
            Assert.IsFalse(m.Turn(0, -1));
            for (int i = 0; i < 4; i++) Assert.IsTrue(m.Turn(0, 1));
            Assert.IsFalse(m.Turn(0, 1));
            Assert.IsFalse(m.Turn(3, 1));
        }

        [Test]
        public void ForceLeavesTheNeedleInTheGreen()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var m = Dealt(seed);
                m.ForceStable();
                Assert.IsTrue(m.IsStable);
                Assert.IsTrue(m.InGreen(Tolerance), $"Semilla {seed}: {m.Pressure} de {m.Target}");
            }
        }

        private static void Solve(PressureModel m)
        {
            for (int guard = 0; guard < 12 && !m.InGreen(Tolerance); guard++)
                for (int v = 0; v < 3; v++)
                    if (m.Ask(v, Tolerance) is not ValveSignal.Hold and var ask) { m.Turn(v, ask == ValveSignal.More ? 1 : -1); break; }
            Assert.IsTrue(m.InGreen(Tolerance));
        }
    }
}
