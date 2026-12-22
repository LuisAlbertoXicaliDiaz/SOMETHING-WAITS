using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    /// <summary>Encargo 011 Fase 3: selección de criatura para la cinemática final y límites de duración.</summary>
    public class Phase3EscapeTests
    {
        [SetUp]
        public void SetUp() => EscapeCreatureTracker.Reset();

        [TearDown]
        public void TearDown() => EscapeCreatureTracker.Reset();

        [Test]
        public void PicksLastChasedOverFirstSpawnedAndFallsBackToFirstOrTracker()
        {
            Assert.AreEqual(0, EscapeCreatureTracker.PickCreatureIndex(), "Sin datos usa Rastreador (0)");

            EscapeCreatureTracker.ReportSpawned("observador");
            EscapeCreatureTracker.ReportSpawned("cabrio");
            Assert.AreEqual(2, EscapeCreatureTracker.PickCreatureIndex(), "Sin persecución usa la primera que salió");

            EscapeCreatureTracker.ReportChased("cabrio");
            Assert.AreEqual(5, EscapeCreatureTracker.PickCreatureIndex(), "Si persiguió, sale la que persiguió");

            EscapeCreatureTracker.ReportChased("residente");
            Assert.AreEqual(4, EscapeCreatureTracker.PickCreatureIndex(), "Si varias persiguieron, sale la última");
        }

        [Test]
        public void AllSixCreaturesMapToUniqueIndices()
        {
            for (int i = 0; i < MatchSetup.Creatures.Length; i++)
            {
                string id = MatchSetup.Creatures[i].Id;
                Assert.IsTrue(EscapeCreatureTracker.TryIndexOf(id, out byte idx), $"Debe reconocer {id}");
                Assert.AreEqual(i, idx);
                Assert.AreEqual(id, EscapeCreatureTracker.IdOf(idx));
            }
        }
    }
}
