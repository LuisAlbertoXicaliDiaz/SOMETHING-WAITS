using NUnit.Framework;
using SomethingWaits.Inventory;

namespace SomethingWaits.Tests.EditMode.Inventory
{
    /// <summary>Mantener pulsado (candado de la celda): soltar, alejarse o caer empieza de cero.</summary>
    public class HoldModelTests
    {
        private HoldModel hold;

        [SetUp] public void SetUp() => hold = new HoldModel(3f);

        [Test]
        public void ThreeSecondsOpenItOnce()
        {
            Assert.IsTrue(hold.Begin(1));
            Assert.IsFalse(hold.Tick(2.9f, true));
            Assert.That(hold.Progress, Is.EqualTo(2.9f / 3f).Within(0.001f));
            Assert.IsTrue(hold.Tick(0.11f, true));
            Assert.IsFalse(hold.Tick(1f, true), "Solo avisa una vez");
            Assert.IsNull(hold.Holder);
        }

        [Test]
        public void LettingGoStartsOver()
        {
            hold.Begin(1);
            hold.Tick(2f, true);
            hold.Cancel(1);
            Assert.AreEqual(0f, hold.Progress);
            Assert.IsFalse(hold.Tick(2f, true), "Sin nadie pulsando no avanza");
            hold.Begin(1);
            Assert.IsFalse(hold.Tick(2f, true), "Los dos segundos de antes no cuentan");
        }

        [Test]
        public void ASecondPersonCannotTakeOver()
        {
            hold.Begin(1);
            hold.Tick(1f, true);
            Assert.IsFalse(hold.Begin(2));
            hold.Cancel(2);
            Assert.AreEqual(1ul, hold.Holder);
            Assert.Greater(hold.Progress, 0f);
        }

        [Test]
        public void BecomingInvalidCancels()
        {
            hold.Begin(1);
            hold.Tick(2.5f, true);
            Assert.IsFalse(hold.Tick(1f, false), "Lejos, caído o sin la llave no termina");
            Assert.IsNull(hold.Holder);
            Assert.AreEqual(0f, hold.Progress);
        }
    }
}
