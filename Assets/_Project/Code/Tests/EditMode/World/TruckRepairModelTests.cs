using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public class TruckRepairModelTests
    {
        [Test]
        public void TheBatteryNeedsLightAndTwentyFiveSeconds()
        {
            var m = new TruckRepairModel();
            m.Found(MissionPieceId.Battery);
            Assert.IsFalse(m.BeginCharge(false, 0, 25f));
            Assert.IsTrue(m.BeginCharge(true, 0, 25f));
            Assert.IsFalse(m.TakeCharged(24.9));
            Assert.AreEqual(MissionPieceId.None, m.NextToMount);
            Assert.IsTrue(m.TakeCharged(25));
            Assert.AreEqual(MissionPieceId.Battery, m.NextToMount);
        }

        [Test]
        public void HoseAndFuelCanGoInBeforeTheLight()
        {
            var m = new TruckRepairModel();
            m.Found(MissionPieceId.Hose);
            m.Found(MissionPieceId.Jerrycan);
            Assert.AreEqual(MissionPieceId.Hose, m.NextToMount);
            Assert.IsTrue(m.Mount(MissionPieceId.Hose));
            Assert.AreEqual(MissionPieceId.Jerrycan, m.NextToMount);
            Assert.IsTrue(m.Mount(MissionPieceId.Jerrycan));
            Assert.AreEqual(MissionPieceId.None, m.NextToMount);
        }

        [Test]
        public void NothingIsMountedTwiceNorWithoutFindingIt()
        {
            var m = new TruckRepairModel();
            Assert.IsFalse(m.Mount(MissionPieceId.Hose));
            m.Found(MissionPieceId.Hose);
            Assert.IsTrue(m.Mount(MissionPieceId.Hose));
            Assert.IsFalse(m.Mount(MissionPieceId.Hose));
            m.Found(MissionPieceId.Battery);
            Assert.IsFalse(m.Mount(MissionPieceId.Battery), "La batería necesita cargarse primero");
        }

        [Test]
        public void ItIsCompleteOnlyWithTheThree()
        {
            var m = new TruckRepairModel();
            m.Found(MissionPieceId.Hose);
            m.Found(MissionPieceId.Jerrycan);
            m.Found(MissionPieceId.Battery);
            Assert.IsTrue(m.Mount(MissionPieceId.Hose));
            Assert.IsTrue(m.Mount(MissionPieceId.Jerrycan));
            Assert.IsFalse(m.IsComplete);
            Assert.IsTrue(m.BeginCharge(true, 0, 25f));
            Assert.IsTrue(m.TakeCharged(25));
            Assert.IsFalse(m.IsComplete);
            Assert.IsTrue(m.Mount(MissionPieceId.Battery));
            Assert.IsTrue(m.IsComplete);
        }

        [Test]
        public void ItSaysWhatIsMissingAndNeverWhere()
        {
            var m = new TruckRepairModel();
            Assert.AreEqual("Deja lista la camioneta · Falta encontrar la batería, la manguera y el bidón.", m.Describe(0, false));
            m.Found(MissionPieceId.Battery);
            m.Found(MissionPieceId.Hose);
            m.Found(MissionPieceId.Jerrycan);
            Assert.AreEqual("Deja lista la camioneta · Falta cargar la batería y montar la manguera y el bidón.", m.Describe(0, false));
            Assert.AreEqual("Deja lista la camioneta · Falta cargar la batería y montar la manguera y el bidón. La barrera ya está abierta.", m.Describe(0, true));
            string[] forbidden = { "garaje", "cabaña", "lago", "comedor", "antena", "estación", "torre", "garita" };
            string lower = m.Describe(0, true).ToLowerInvariant();
            foreach (string word in forbidden) StringAssert.DoesNotContain(word, lower);
        }
    }
}
