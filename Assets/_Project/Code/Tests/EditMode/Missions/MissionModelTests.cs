using NUnit.Framework;
using SomethingWaits.Missions;

namespace SomethingWaits.Tests.EditMode.Missions
{
    public class MissionModelTests
    {
        [Test]
        public void StagesFollowTheHandoffOrder()
        {
            var f = new MissionFacts();
            Assert.AreEqual(MissionStage.Briefing, MissionModel.Evaluate(f));
            f.Started = true;
            Assert.AreEqual(MissionStage.FindFuse, MissionModel.Evaluate(f));
            f.FuseCarried = true;
            Assert.AreEqual(MissionStage.DeliverFuse, MissionModel.Evaluate(f));
            f.FuseCarried = false;
            f.FuseInstalled = true;
            Assert.AreEqual(MissionStage.StartGenerator, MissionModel.Evaluate(f));
            f.Powered = true;
            Assert.AreEqual(MissionStage.RestoreSystems, MissionModel.Evaluate(f));
            f.SystemsRestored = true;
            Assert.AreEqual(MissionStage.ActivateExtraction, MissionModel.Evaluate(f));
            f.ExtractionActivated = true;
            Assert.AreEqual(MissionStage.WaitForElevator, MissionModel.Evaluate(f));
            f.ElevatorOpen = true;
            Assert.AreEqual(MissionStage.Gather, MissionModel.Evaluate(f));
            f.Escaped = true;
            Assert.AreEqual(MissionStage.Completed, MissionModel.Evaluate(f));
        }

        [Test]
        public void LosingTheFuseReturnsToSearching()
        {
            Assert.AreEqual(MissionStage.DeliverFuse, MissionModel.Evaluate(new MissionFacts { Started = true, FuseCarried = true }));
            Assert.AreEqual(MissionStage.FindFuse, MissionModel.Evaluate(new MissionFacts { Started = true }));
        }

        [Test]
        public void EveryoneDownedLosesUnlessTheyAlreadyEscaped()
        {
            Assert.AreEqual(MissionStage.Failed, MissionModel.Evaluate(new MissionFacts { Started = true, Powered = true, EveryoneDowned = true }));
            Assert.AreEqual(MissionStage.Completed, MissionModel.Evaluate(new MissionFacts { Started = true, Escaped = true, EveryoneDowned = true }));
            Assert.IsTrue(MissionModel.IsOver(MissionStage.Failed));
            Assert.IsFalse(MissionModel.IsOver(MissionStage.Gather));
        }

        [Test]
        public void NothingAdvancesBeforeStarting() =>
            Assert.AreEqual(MissionStage.Briefing, MissionModel.Evaluate(new MissionFacts { FuseCarried = true, Powered = true, Escaped = true }));

        [TestCase(0, 0, false)]
        [TestCase(1, 1, true)]
        [TestCase(1, 2, false)]
        [TestCase(2, 2, true)]
        [TestCase(5, 6, false)]
        [TestCase(6, 6, true)]
        public void ExtractionNeedsEveryone(int inside, int connected, bool expected) =>
            Assert.AreEqual(expected, MissionModel.EveryoneInside(inside, connected));

        [Test]
        public void EveryStageHasAnObjectiveText()
        {
            foreach (MissionStage stage in System.Enum.GetValues(typeof(MissionStage)))
                Assert.IsNotEmpty(MissionModel.Describe(stage, 1, 2));
            StringAssert.Contains("1/2", MissionModel.Describe(MissionStage.Gather, 1, 2));
        }
    }
}
