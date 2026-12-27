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

        /// <summary>Pesadilla (usuario, 2026-12-15): las seis juntas, también en solitario; excepción a D-06 y D-14.</summary>
        [Test]
        public void NightmareBringsAllSixEvenAlone()
        {
            MatchSetup.Toggle("cabrio");
            MatchSetup.SetDifficulty(MatchDifficulty.Pesadilla);
            Assert.IsTrue(MatchSetup.IsRandom, "En Pesadilla no se elige");
            var all = MatchSetup.Resolve(1);
            Assert.AreEqual(6, all.Length, "Las seis, aunque se juegue en solitario");
            CollectionAssert.Contains(all, "residente");
            CollectionAssert.Contains(all, "trepador");
            Assert.IsFalse(MatchSetup.Toggle("huesped"), "No se pueden quitar ni elegir");
            var level = MatchDifficultySettings.Default(MatchDifficulty.Pesadilla);
            Assert.Greater(level.CreatureSpeed, MatchDifficultySettings.DefaultHard.CreatureSpeed, "Más rápidas que en Difícil");
            Assert.Less(level.FirstDelay, MatchDifficultySettings.DefaultHard.FirstDelay, "Aparecen antes que en Difícil");
            MatchSetup.SetDifficulty(MatchDifficulty.Normal);
            Assert.IsTrue(MatchSetup.Forbidden("residente", "trepador"), "Fuera de Pesadilla, D-14 sigue igual");
        }

        /// <summary>El Carnicero es del bosque (usuario, 2026-12-24): en el laboratorio ni se elige ni sale en Pesadilla.</summary>
        [Test]
        public void TheButcherOnlyLivesInTheForest()
        {
            Assert.IsFalse(MatchSetup.Toggle(MatchSetup.ForestOnly));
            MatchSetup.Map = MatchMap.Bosque;
            Assert.IsTrue(MatchSetup.Toggle(MatchSetup.ForestOnly));
            CollectionAssert.AreEqual(new[] { MatchSetup.ForestOnly }, MatchSetup.Resolve(1));
            Assert.IsEmpty(MatchSetup.Resolve(1, MatchMap.Laboratorio));
            MatchSetup.SetDifficulty(MatchDifficulty.Pesadilla);
            Assert.AreEqual(7, MatchSetup.Resolve(1).Length);
            Assert.AreEqual(6, MatchSetup.Resolve(1, MatchMap.Laboratorio).Length);
            MatchSetup.SetDifficulty(MatchDifficulty.Normal);
            MatchSetup.Toggle(MatchSetup.ForestOnly);
            MatchSetup.Map = MatchMap.Laboratorio;
            Assert.IsTrue(MatchSetup.IsRandom, "Al cambiar de mapa se quita la marca");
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

        [Test]
        public void DogdiIsNeitherChosenNorDrawnNorFilmed()
        {
            Assert.AreEqual("The Hound", MatchSetup.NameOf(MatchSetup.HoundId));
            Assert.AreEqual("The Hound", MatchSetup.CreatureName(MatchSetup.HoundId));
            foreach (var (id, _) in MatchSetup.Creatures) Assert.AreNotEqual(MatchSetup.HoundId, id);
            MatchSetup.SetDifficulty(MatchDifficulty.Pesadilla);
            CollectionAssert.DoesNotContain(MatchSetup.Resolve(4, MatchMap.Laboratorio), MatchSetup.HoundId);
            Assert.AreEqual(6, MatchSetup.Resolve(4, MatchMap.Laboratorio).Length, "Pesadilla: las seis de siempre");
            MatchSetup.Reset();

            EscapeCreatureTracker.Reset();
            EscapeCreatureTracker.ReportSpawned(MatchSetup.HoundId);
            EscapeCreatureTracker.ReportSpawned("observador");
            EscapeCreatureTracker.ReportChased("huesped");
            EscapeCreatureTracker.ReportChased(MatchSetup.HoundId);
            Assert.AreEqual(1, EscapeCreatureTracker.PickCreatureIndex(), "La última que persiguió de las que tienen plano");
            EscapeCreatureTracker.Reset();
        }
    }
}
