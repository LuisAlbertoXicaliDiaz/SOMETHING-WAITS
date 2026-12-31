using NUnit.Framework;
using SomethingWaits.UI;

namespace SomethingWaits.Tests.EditMode
{
    public sealed class BreathHudTests
    {
        [Test]
        public void TheRibsSayHowMuchBreathIsLeft()
        {
            Assert.AreEqual(BreathHud.Ribs, BreathHud.Lit(1f));
            Assert.AreEqual(0, BreathHud.Lit(0f));
            Assert.AreEqual(1, BreathHud.Lit(0.02f), "Con algo de aire queda una");
            Assert.Less(BreathHud.Lit(0.5f), BreathHud.Ribs);
        }

        [Test]
        public void TheMoreTiredTheFasterTheyBreathe()
        {
            Assert.Greater(BreathHud.Rate(0.2f, false), BreathHud.Rate(0.9f, false));
            Assert.Greater(BreathHud.Rate(0.1f, true), BreathHud.Rate(0f, false));
        }
    }
}
