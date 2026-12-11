using NUnit.Framework;
using SomethingWaits.Net;

namespace SomethingWaits.Tests.EditMode.Net
{
    public class ConnectionRulesTests
    {
        [Test]
        public void HostIsAlwaysApproved()
        {
            Assert.IsTrue(ConnectionRules.Evaluate(0, SessionPhase.Lobby, isHostSelf: true).Approved);
            Assert.IsTrue(ConnectionRules.Evaluate(0, SessionPhase.InMatch, isHostSelf: true).Approved);
        }

        [Test]
        public void ApprovesUpToSixPlayersInLobby()
        {
            for (int connected = 1; connected < ConnectionRules.MaxPlayers; connected++)
            {
                Assert.IsTrue(ConnectionRules.Evaluate(connected, SessionPhase.Lobby, false).Approved, $"conectados={connected}");
            }
        }

        [Test]
        public void RejectsSeventhPlayer()
        {
            var r = ConnectionRules.Evaluate(6, SessionPhase.Lobby, false);
            Assert.IsFalse(r.Approved);
            Assert.AreEqual(ConnectionRules.ReasonFull, r.Reason);
        }

        [Test]
        public void RejectsLateJoinDuringMatch()
        {
            var r = ConnectionRules.Evaluate(2, SessionPhase.InMatch, false);
            Assert.IsFalse(r.Approved);
            Assert.AreEqual(ConnectionRules.ReasonInMatch, r.Reason);
        }
    }

    public class PlayerSlotAllocatorTests
    {
        [Test]
        public void AssignsLowestFreeSlot()
        {
            var a = new PlayerSlotAllocator();
            Assert.AreEqual(0, a.Allocate(0));
            Assert.AreEqual(1, a.Allocate(5));
            Assert.AreEqual(2, a.Allocate(9));
            a.Release(5);
            Assert.AreEqual(1, a.Allocate(12), "La plaza liberada se reutiliza");
        }

        [Test]
        public void SameClientKeepsSlot()
        {
            var a = new PlayerSlotAllocator();
            a.Allocate(3);
            Assert.AreEqual(0, a.Allocate(3));
            Assert.AreEqual(1, a.Count);
        }

        [Test]
        public void ReturnsMinusOneWhenFull()
        {
            var a = new PlayerSlotAllocator(capacity: 2);
            a.Allocate(1);
            a.Allocate(2);
            Assert.AreEqual(-1, a.Allocate(3));
        }
    }
}
