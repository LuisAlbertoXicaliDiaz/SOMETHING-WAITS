using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Los chaparrones del bosque: de vez en cuando, los mismos para todos y sin cortes bruscos.</summary>
    public class ForestRainTests
    {
        [Test]
        public void ItRainsNowAndThen()
        {
            const int spells = 60;
            int wet = 0, total = (int)(ForestRain.Spell * spells);
            for (int s = 0; s < total; s++)
            {
                float now = ForestRain.Amount(s);
                Assert.That(now, Is.InRange(0f, 1f));
                Assert.Less(System.Math.Abs(ForestRain.Amount(s + 0.1) - now), 0.05f, "Empieza y acaba poco a poco");
                if (now > 0.05f) wet++;
            }
            Assert.That(wet / (float)total, Is.InRange(0.10f, 0.40f), "La mayor parte del tiempo no llueve");
        }

        [Test]
        public void TheFirstMinuteIsDryAndTheFirstSpellBringsRain()
        {
            bool rained = false;
            for (int s = 0; s < ForestRain.Spell; s++)
            {
                if (s < 60) Assert.AreEqual(0f, ForestRain.Amount(s));
                rained |= ForestRain.Amount(s) > 0.5f;
            }
            Assert.IsTrue(rained);
            Assert.AreEqual(0f, ForestRain.Amount(-1));
        }
    }
}
