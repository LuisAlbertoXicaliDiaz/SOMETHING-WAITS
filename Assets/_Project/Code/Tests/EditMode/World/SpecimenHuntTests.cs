using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    /// <summary>Misión del bosque: seis muestras del 07, una en cada zona.</summary>
    public class SpecimenHuntTests
    {
        private static readonly (int, bool)[] Places = Enumerable.Range(0, 18).Select(i => (i / 3, i % 3 > 0)).ToArray();

        [Test]
        public void EverySeedGivesOnePerAreaAndFewBehindLocks()
        {
            var layouts = new System.Collections.Generic.HashSet<string>();
            for (int seed = 0; seed < 300; seed++)
            {
                var chosen = SpecimenHunt.Pick(Places, seed);
                Assert.AreEqual(SpecimenHunt.Required, chosen.Count);
                Assert.AreEqual(SpecimenHunt.Required, chosen.Select(i => Places[i].Item1).Distinct().Count(), "Una por zona");
                int lockedCount = chosen.Count(i => Places[i].Item2);
                Assert.GreaterOrEqual(lockedCount, SpecimenHunt.MinLocked, "Al menos tres tras puertas cerradas");
                Assert.LessOrEqual(lockedCount, SpecimenHunt.MaxLocked);
                CollectionAssert.AreEqual(chosen, SpecimenHunt.Pick(Places, seed), "La misma semilla, el mismo reparto");
                layouts.Add(string.Join(",", chosen.OrderBy(i => i)));
            }
            Assert.Greater(layouts.Count, 50, "Cada partida, en sitios distintos");
            Assert.IsEmpty(SpecimenHunt.Pick(Places.Where(p => p.Item1 != 3).ToArray(), 1), "Sin sitio en una zona no hay partida");
        }

        [Test]
        public void TheObjectiveCountsAndSaysWhatIsLeft()
        {
            Assert.AreEqual("Reúne las muestras del 07 (0/6) · faltan: estación, comedor, cabañas, lago, garaje, antena", SpecimenHunt.Describe(0));
            Assert.AreEqual("Reúne las muestras del 07 (5/6) · falta: lago", SpecimenHunt.Describe(0b110111));
            Assert.AreEqual("Reúne las muestras del 07 (6/6)", SpecimenHunt.Describe(0b111111));
        }

        [Test]
        public void WithTheAntennaTheObjectiveSaysTheBuilding()
        {
            Assert.AreEqual("Reúne las muestras del 07 (4/6) · la antena las oye en: cabaña 2, embarcadero", SpecimenHunt.DescribeExact(0b100111, new[] { "cabaña 2", "embarcadero" }));
            Assert.AreEqual("Reúne las muestras del 07 (6/6)", SpecimenHunt.DescribeExact(0b111111, new string[0]));
        }

        [Test]
        public void TheMissionGoesFromTheSamplesToTheWayOut()
        {
            var f = new MissionFacts { SpecimensRequired = 6 };
            Assert.AreEqual(MissionStage.Briefing, MissionModel.Evaluate(f));
            f.Started = true;
            Assert.AreEqual(MissionStage.CollectSpecimens, MissionModel.Evaluate(f));
            f.SpecimensFound = 6;
            Assert.AreEqual(MissionStage.ActivateExtraction, MissionModel.Evaluate(f));
            f.ExtractionActivated = true;
            Assert.AreEqual(MissionStage.WaitForElevator, MissionModel.Evaluate(f));
            f.ElevatorOpen = true;
            Assert.AreEqual(MissionStage.Gather, MissionModel.Evaluate(f));
            f.EveryoneDowned = true;
            Assert.AreEqual(MissionStage.Failed, MissionModel.Evaluate(f));
            f.Escaped = true;
            Assert.AreEqual(MissionStage.Completed, MissionModel.Evaluate(f));
        }

        [Test]
        public void WithGeneratorsTheSamplesAreNotEnough()
        {
            var f = new MissionFacts { SpecimensRequired = 6, SpecimensFound = 6, Started = true, RequiredGenerators = 3 };
            Assert.AreEqual(MissionStage.ActivateGenerators, MissionModel.Evaluate(f));
            f.ActiveGeneratorsRunning = 2;
            Assert.AreEqual(MissionStage.ActivateGenerators, MissionModel.Evaluate(f));
            f.Escaped = f.ExtractionActivated = true;
            Assert.AreNotEqual(MissionStage.Completed, MissionModel.Evaluate(f), "Nadie se va sin corriente");
            f.Escaped = f.ExtractionActivated = false;
            f.ActiveGeneratorsRunning = 3;
            Assert.AreEqual(MissionStage.ActivateExtraction, MissionModel.Evaluate(f));
            f.SpecimensFound = 5;
            Assert.AreEqual(MissionStage.CollectSpecimens, MissionModel.Evaluate(f), "Y las muestras siguen siendo lo primero");
        }

        [Test]
        public void TheObjectiveNamesTheGeneratorsLeft()
        {
            Assert.AreEqual("Enciende los generadores (1/3) · faltan el del garaje y el del comedor. Hacen ruido", MissionModel.DescribeOutdoorGenerators(1, 3, new[] { "el del garaje", "el del comedor" }));
            Assert.AreEqual("Enciende los generadores (2/3) · falta el de la antena. Hacen ruido", MissionModel.DescribeOutdoorGenerators(2, 3, new[] { "el de la antena" }));
        }
    }
}
