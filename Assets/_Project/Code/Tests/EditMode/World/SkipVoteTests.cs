using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode
{
    public class SkipVoteTests
    {
        [Test]
        public void OnlyEverybodyTogetherSkips()
        {
            var vote = new SkipVote();
            Assert.IsFalse(vote.IsUnanimous(0), "Sin jugadores no hay nada que votar");
            Assert.IsTrue(vote.Toggle(0));
            Assert.IsTrue(vote.Toggle(7));
            Assert.IsFalse(vote.IsUnanimous(3), "Falta uno");
            vote.Toggle(9);
            Assert.IsTrue(vote.IsUnanimous(3));
        }

        [Test]
        public void VotingAgainTakesTheVoteBack()
        {
            var vote = new SkipVote();
            vote.Toggle(1);
            Assert.IsFalse(vote.Toggle(1));
            Assert.AreEqual(0, vote.Count);
            Assert.IsFalse(vote.IsUnanimous(1));
        }

        [Test]
        public void WhoLeavesNeitherCountsNorBlocks()
        {
            var vote = new SkipVote();
            vote.Toggle(1);
            vote.Toggle(2);
            vote.KeepOnly(new ulong[] { 1, 3 });
            Assert.AreEqual(1, vote.Count);
            Assert.IsFalse(vote.IsUnanimous(2), "El 3 no ha votado");
            vote.KeepOnly(new ulong[] { 1 });
            Assert.IsTrue(vote.IsUnanimous(1), "Los que quedan ya habían votado");
        }
    }
}
