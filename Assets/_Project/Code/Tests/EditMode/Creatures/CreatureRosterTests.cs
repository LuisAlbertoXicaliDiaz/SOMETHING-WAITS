using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Reparto de criaturas por partida.</summary>
    public class CreatureRosterTests
    {
        [Test]
        public void TheSameSeedAlwaysGivesTheSameCreature()
        {
            float[] weights = { 1f, 1f, 1f };
            for (int seed = 1; seed < 50; seed++) Assert.AreEqual(CreatureRoster.Pick(weights, seed), CreatureRoster.Pick(weights, seed));
        }

        [Test]
        public void EveryCreatureComesUpAndWeightsAreRespected()
        {
            float[] weights = { 3f, 1f, 0f };
            var counts = new int[3];
            foreach (int seed in Enumerable.Range(1, 4000)) counts[CreatureRoster.Pick(weights, seed)]++;
            Assert.Zero(counts[2], "Peso cero: nunca");
            Assert.That(counts[0] / 4000f, Is.InRange(0.70f, 0.80f));
            Assert.Greater(counts[1], 800);
        }

        [Test]
        public void NothingAvailableGivesNone()
        {
            Assert.AreEqual(-1, CreatureRoster.Pick(new float[0], 5));
            Assert.AreEqual(-1, CreatureRoster.Pick(new[] { 0f, 0f }, 5));
        }
    }
}
