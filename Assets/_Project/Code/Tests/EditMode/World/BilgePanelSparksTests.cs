using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public class BilgePanelSparksTests
    {
        [Test]
        public void SparksOnlyActivateWhenWaterDropsBelowFiftyPercent()
        {
            Assert.IsFalse(BilgePanelSparkLogic.ShouldSpark(1.0f));
            Assert.IsFalse(BilgePanelSparkLogic.ShouldSpark(0.75f));
            Assert.IsFalse(BilgePanelSparkLogic.ShouldSpark(0.50f));
            Assert.IsTrue(BilgePanelSparkLogic.ShouldSpark(0.49f));
            Assert.IsTrue(BilgePanelSparkLogic.ShouldSpark(0.20f));
            Assert.IsTrue(BilgePanelSparkLogic.ShouldSpark(0.0f));
        }

        [Test]
        public void GlowCurveIsSmoothAndBoundedWithoutFastFlashes()
        {
            Assert.AreEqual(0f, BilgePanelSparkLogic.GlowIntensity(0f, 1.6f), 1e-4f);
            Assert.AreEqual(0f, BilgePanelSparkLogic.GlowIntensity(1f, 1.6f), 1e-4f);
            float mid = BilgePanelSparkLogic.GlowIntensity(0.5f, 1.6f);
            float quarter = BilgePanelSparkLogic.GlowIntensity(0.25f, 1.6f);
            Assert.AreEqual(1.6f, mid, 1e-3f);
            Assert.Greater(quarter, 0f);
            Assert.Less(quarter, mid);
        }
    }
}
