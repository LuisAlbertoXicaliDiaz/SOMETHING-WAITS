using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public class BasementWaterTests
    {
        [Test]
        public void DrainProgressesOverFortySecondsAndDriesBelowThreshold()
        {
            float level = 1f;
            Assert.IsTrue(BasementWaterLogic.IsFlooded(level));
            level = BasementWaterLogic.AdvanceDrain(level, 20f, 40f);
            Assert.AreEqual(0.5f, level, 0.001f);
            Assert.IsTrue(BasementWaterLogic.IsFlooded(level));
            level = BasementWaterLogic.AdvanceDrain(level, 20f, 40f);
            Assert.AreEqual(0f, level, 0.001f);
            Assert.IsFalse(BasementWaterLogic.IsFlooded(level));
        }

        [Test]
        public void WaterAmplifiesWalkAndRunNoiseAndReturnsToOneWhenDry()
        {
            float walkWet = BasementWaterLogic.StepNoiseFactor(StimulusType.Walk, true, 1.45f, 1.85f, 0.85f);
            float runWet = BasementWaterLogic.StepNoiseFactor(StimulusType.Run, true, 1.45f, 1.85f, 0.85f);
            float crouchWet = BasementWaterLogic.StepNoiseFactor(StimulusType.Crouch, true, 1.45f, 1.85f, 0.85f);
            Assert.Greater(walkWet, 1f);
            Assert.Greater(runWet, walkWet);
            Assert.Less(crouchWet, walkWet);
            Assert.AreEqual(1f, BasementWaterLogic.StepNoiseFactor(StimulusType.Walk, false, 1.45f, 1.85f, 0.85f));
            Assert.AreEqual(1f, BasementWaterLogic.StepNoiseFactor(StimulusType.Run, false, 1.45f, 1.85f, 0.85f));
        }
    }
}
