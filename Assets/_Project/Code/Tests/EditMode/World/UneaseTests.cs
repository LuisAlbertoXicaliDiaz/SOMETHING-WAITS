using System.Linq;
using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public class UneaseTests
    {
        [Test]
        public void ItGrowsIsCutAndThenSomethingSounds()
        {
            var unease = new Unease();
            float before = 0f, time = 0f;
            while (!unease.IsHushed)
            {
                Assert.IsFalse(unease.Tick(0.1f, true, 0.5f));
                Assert.GreaterOrEqual(unease.Level, before);
                before = unease.Level;
                Assert.Less(time += 0.1f, Unease.LongBuild + 1f);
            }
            Assert.Greater(time, Unease.ShortBuild - 1f);
            for (int i = 0; i < 5; i++) Assert.IsFalse(unease.Tick(0.1f, true, 0.5f));
            Assert.Zero(unease.Level, "Se corta en menos de medio segundo");
            Assert.AreEqual(1, Enumerable.Range(0, 100).Count(_ => unease.Tick(0.1f, true, 0.5f)), "Un golpe, y vuelve a crecer");
            Assert.Greater(unease.Level, 0f);
        }

        [Test]
        public void WithRealDangerItStepsAsideAndNeverKnocks()
        {
            var unease = new Unease();
            while (!unease.IsHushed) unease.Tick(0.1f, true, 1f);
            for (int i = 0; i < 300; i++) Assert.IsFalse(unease.Tick(0.1f, false, 1f), "Nada falso mientras hay algo cerca");
            Assert.Zero(unease.Level);
            Assert.IsFalse(unease.IsHushed);
        }
    }
}
