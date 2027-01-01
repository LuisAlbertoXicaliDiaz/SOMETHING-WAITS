using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    public class DistressModelTests
    {
        private const float Tolerance = 5f;

        private static DistressModel Aligned(int seed, float seconds = 60f, int drops = 2)
        {
            var m = new DistressModel();
            m.Deal(seed, seconds, drops);
            m.Turn(m.Target - m.Heading);
            Assert.IsTrue(m.IsAligned(Tolerance));
            return m;
        }

        [Test]
        public void TheAntennaAlwaysStartsDeaf()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                var m = new DistressModel();
                m.Deal(seed, 60f, 2);
                Assert.That(m.Target, Is.InRange(15f, 165f));
                Assert.That(m.Heading, Is.InRange(0f, DistressModel.Sweep));
                Assert.AreEqual(0f, DistressModel.Signal(m.Heading, m.Target, Tolerance), $"Semilla {seed}");
                Assert.IsFalse(m.Begin(Tolerance), "Sin señal no se transmite");
            }
        }

        [Test]
        public void TheSignalGrowsAsItGetsCloser()
        {
            Assert.AreEqual(1f, DistressModel.Signal(92f, 90f, Tolerance));
            Assert.Greater(DistressModel.Signal(70f, 90f, Tolerance), DistressModel.Signal(50f, 90f, Tolerance));
            Assert.AreEqual(0f, DistressModel.Signal(0f, 90f, Tolerance));
        }

        [TestCase(2, false, 2)]
        [TestCase(3, false, 3)]
        [TestCase(2, true, 1)]
        [TestCase(3, true, 2)]
        public void TheLineDropsAsManyTimesAsAgreedAndNothingSentIsLost(int drops, bool alone, int expected)
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var m = Aligned(seed, 60f, drops);
                Assert.IsTrue(m.Begin(Tolerance));
                int seen = 0, last = -1;
                for (int i = 0; i < 10000 && !m.IsSent; i++)
                {
                    if (m.Tick(0.1f, alone) != DistressEvent.LineDropped) continue;
                    seen++;
                    float sent = m.Sent;
                    Assert.That(m.Tripped, Is.InRange(0, DistressModel.Breakers - 1));
                    Assert.AreNotEqual(last, m.Tripped, "Nunca el mismo dos veces seguidas");
                    last = m.Tripped;
                    m.Tick(30f, alone);
                    Assert.AreEqual(sent, m.Sent, "Con la línea caída ni avanza ni se pierde");
                    Assert.IsFalse(m.Reset((m.Tripped + 1) % DistressModel.Breakers), "Ese no es");
                    Assert.IsTrue(m.Reset(m.Tripped));
                }
                Assert.IsTrue(m.IsSent, $"Semilla {seed}");
                Assert.AreEqual(expected, seen, $"Semilla {seed}");
            }
        }

        [Test]
        public void TheAntennaDoesNotTurnWhileTransmitting()
        {
            var m = Aligned(4);
            m.Begin(Tolerance);
            Assert.IsFalse(m.Turn(10f));
            Assert.IsFalse(m.Begin(Tolerance), "Ya está transmitiendo");
        }

        [Test]
        public void TheAntennaStopsAtItsEnds()
        {
            var m = new DistressModel();
            m.Deal(9, 60f, 2);
            m.Turn(-500f);
            Assert.AreEqual(0f, m.Heading);
            Assert.IsFalse(m.Turn(-1f));
            m.Turn(500f);
            Assert.AreEqual(DistressModel.Sweep, m.Heading);
        }
    }
}
