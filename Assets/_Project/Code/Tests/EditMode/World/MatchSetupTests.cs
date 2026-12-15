using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>Lo que se elige al crear partida y las reglas que lo limitan (D-06, D-14).</summary>
    public class MatchSetupTests
    {
        [SetUp, TearDown]
        public void Clean() => MatchSetup.Reset();

        [Test]
        public void ByDefaultItIsRandomAndNormal()
        {
            Assert.IsTrue(MatchSetup.IsRandom);
            Assert.AreEqual(MatchDifficulty.Normal, MatchSetup.Difficulty);
            Assert.IsEmpty(MatchSetup.Resolve(4));
        }

        [Test]
        public void UpToTwoAndAThirdReplacesTheOldest()
        {
            Assert.IsTrue(MatchSetup.Toggle("cabrio"));
            Assert.IsTrue(MatchSetup.Toggle("observador"));
            Assert.IsTrue(MatchSetup.Toggle("huesped"));
            CollectionAssert.AreEqual(new[] { "observador", "huesped" }, MatchSetup.Chosen);
            Assert.IsTrue(MatchSetup.Toggle("observador"), "Pulsar otra vez la quita");
            CollectionAssert.AreEqual(new[] { "huesped" }, MatchSetup.Chosen);
        }

        [Test]
        public void EasyIsOnlyOne()
        {
            MatchSetup.Toggle("cabrio");
            MatchSetup.Toggle("observador");
            MatchSetup.SetDifficulty(MatchDifficulty.Facil);
            CollectionAssert.AreEqual(new[] { "cabrio" }, MatchSetup.Chosen, "Al bajar a Fácil sobra la segunda");
            MatchSetup.Toggle("rastreador");
            CollectionAssert.AreEqual(new[] { "rastreador" }, MatchSetup.Chosen, "En Fácil la nueva sustituye a la anterior");
        }

        [Test]
        public void ResidentAndClimberNeverTogether()
        {
            MatchSetup.Toggle("residente");
            Assert.IsNotNull(MatchSetup.WhyNot("trepador"));
            Assert.IsFalse(MatchSetup.Toggle("trepador"));
            CollectionAssert.AreEqual(new[] { "residente" }, MatchSetup.Chosen);
            Assert.IsTrue(MatchSetup.Forbidden("trepador", "residente"));
            Assert.IsFalse(MatchSetup.Forbidden("trepador", "cabrio"));
        }

        [Test]
        public void AloneOnlyTheFirstComes()
        {
            MatchSetup.Toggle("cabrio");
            MatchSetup.Toggle("observador");
            CollectionAssert.AreEqual(new[] { "cabrio" }, MatchSetup.Resolve(1), "D-06: en solitario, una");
            CollectionAssert.AreEqual(new[] { "cabrio", "observador" }, MatchSetup.Resolve(2));
        }

        [Test]
        public void RandomGivesTwoOnlyOnHardWithCompany()
        {
            Assert.AreEqual(1, MatchSetup.RandomCount(MatchDifficulty.Normal, 4));
            Assert.AreEqual(1, MatchSetup.RandomCount(MatchDifficulty.Dificil, 1));
            Assert.AreEqual(2, MatchSetup.RandomCount(MatchDifficulty.Dificil, 2));
            Assert.AreEqual(1, MatchSetup.RandomCount(MatchDifficulty.Facil, 6));
        }

        [Test]
        public void HarderMeansFasterAndSooner()
        {
            var easy = MatchDifficultySettings.Default(MatchDifficulty.Facil);
            var normal = MatchDifficultySettings.Default(MatchDifficulty.Normal);
            var hard = MatchDifficultySettings.Default(MatchDifficulty.Dificil);
            Assert.AreEqual(1f, normal.CreatureSpeed, "Normal no cambia a las criaturas");
            Assert.Less(easy.CreatureSpeed, hard.CreatureSpeed);
            Assert.Greater(easy.FirstDelay, hard.FirstDelay);
        }
    }
}
