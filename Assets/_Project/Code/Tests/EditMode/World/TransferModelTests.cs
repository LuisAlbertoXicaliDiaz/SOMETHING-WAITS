using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public class TransferModelTests
    {
        private const float Fast = 12f, Wild = 25f, Calm = 6f;
        private TransferModel m;

        [SetUp]
        public void Setup()
        {
            m = new TransferModel();
            m.Reset();
        }

        [Test]
        public void ItLeavesTheWallInTheHandsOfWhoeverReleasesIt()
        {
            Assert.IsFalse(m.Take(1), "Anclada no se coge");
            Assert.IsTrue(m.Release(1));
            Assert.AreEqual(CapsuleState.Carried, m.State);
            Assert.AreEqual(1ul, m.Holder);
            Assert.IsFalse(m.Release(2));
        }

        [Test]
        public void TheSamePersonMakesItBeatFasterAndPassingItCalmsIt()
        {
            m.Release(1);
            Assert.AreEqual(0, m.Beat(Fast, Wild));
            m.Tick(12f, Calm);
            Assert.AreEqual(1, m.Beat(Fast, Wild));
            m.Tick(13f, Calm);
            Assert.AreEqual(2, m.Beat(Fast, Wild));
            Assert.IsTrue(m.Take(2), "Se pasa de mano en mano");
            Assert.AreEqual(0, m.Beat(Fast, Wild));
        }

        [Test]
        public void PuttingItDownForAMomentDoesNotCheatTheHeart()
        {
            m.Release(1);
            m.Tick(20f, Calm);
            Assert.IsTrue(m.PutDown(1));
            m.Tick(2f, Calm);
            Assert.IsTrue(m.Take(1));
            Assert.AreEqual(1, m.Beat(Fast, Wild), "La vuelve a coger enseguida: sigue donde iba");
            m.PutDown(1);
            m.Tick(Calm, Calm);
            Assert.AreEqual(0, m.Beat(Fast, Wild));
            m.Take(1);
            Assert.AreEqual(0, m.Beat(Fast, Wild), "Descansó lo suficiente");
        }

        [Test]
        public void OnlyWhoCarriesItCanPutItDownOrDeliverIt()
        {
            m.Release(1);
            Assert.IsFalse(m.PutDown(2));
            Assert.IsFalse(m.Deliver(2));
            Assert.IsTrue(m.Deliver(1));
            Assert.AreEqual(CapsuleState.Delivered, m.State);
            Assert.IsNull(m.Holder);
            Assert.IsFalse(m.Take(3), "Entregada ya no se mueve");
        }

        [Test]
        public void WithNowhereToLieItGoesBackToItsOpenAnchor()
        {
            m.Release(1);
            m.ReturnToAnchor();
            Assert.AreEqual(CapsuleState.Anchored, m.State);
            Assert.IsNull(m.Holder);
            Assert.IsTrue(m.Take(2), "El anclaje sigue abierto: no hay que volver a soltarla");
        }
    }
}
