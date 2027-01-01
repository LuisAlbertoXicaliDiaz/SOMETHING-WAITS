using SomethingWaits.World;
using NUnit.Framework;
using SomethingWaits.Missions;

namespace SomethingWaits.Tests.EditMode.Missions
{
    public class MissionModelTests
    {
        [Test]
        public void StagesFollowTheHandoffOrder()
        {
            var f = new MissionFacts();
            Assert.AreEqual(MissionStage.Briefing, MissionModel.Evaluate(f));
            f.Started = true;
            Assert.AreEqual(MissionStage.FindFuse, MissionModel.Evaluate(f));
            f.FuseCarried = true;
            Assert.AreEqual(MissionStage.DeliverFuse, MissionModel.Evaluate(f));
            f.FuseCarried = false;
            f.FuseInstalled = true;
            Assert.AreEqual(MissionStage.StartGenerator, MissionModel.Evaluate(f));
            f.Powered = true;
            Assert.AreEqual(MissionStage.RestoreSystems, MissionModel.Evaluate(f));
            f.SystemsRestored = true;
            Assert.AreEqual(MissionStage.ActivateExtraction, MissionModel.Evaluate(f));
            f.ExtractionActivated = true;
            Assert.AreEqual(MissionStage.WaitForElevator, MissionModel.Evaluate(f));
            f.ElevatorOpen = true;
            Assert.AreEqual(MissionStage.Gather, MissionModel.Evaluate(f));
            f.Escaped = true;
            Assert.AreEqual(MissionStage.Completed, MissionModel.Evaluate(f));
        }

        [Test]
        public void LosingTheFuseReturnsToSearching()
        {
            Assert.AreEqual(MissionStage.DeliverFuse, MissionModel.Evaluate(new MissionFacts { Started = true, FuseCarried = true }));
            Assert.AreEqual(MissionStage.FindFuse, MissionModel.Evaluate(new MissionFacts { Started = true }));
        }

        [Test]
        public void EveryoneDownedLosesUnlessTheyAlreadyEscaped()
        {
            Assert.AreEqual(MissionStage.Failed, MissionModel.Evaluate(new MissionFacts { Started = true, Powered = true, EveryoneDowned = true }));
            Assert.AreEqual(MissionStage.Completed, MissionModel.Evaluate(new MissionFacts { Started = true, Escaped = true, EveryoneDowned = true }));
            Assert.IsTrue(MissionModel.IsOver(MissionStage.Failed));
            Assert.IsFalse(MissionModel.IsOver(MissionStage.Gather));
        }

        [Test]
        public void NothingAdvancesBeforeStarting() =>
            Assert.AreEqual(MissionStage.Briefing, MissionModel.Evaluate(new MissionFacts { FuseCarried = true, Powered = true, Escaped = true }));

        [TestCase(0, 0, false)]
        [TestCase(1, 1, true)]
        [TestCase(1, 2, false)]
        [TestCase(2, 2, true)]
        [TestCase(5, 6, false)]
        [TestCase(6, 6, true)]
        public void ExtractionNeedsEveryone(int inside, int connected, bool expected) =>
            Assert.AreEqual(expected, MissionModel.EveryoneInside(inside, connected));

        [Test]
        public void EveryStageHasAnObjectiveText()
        {
            foreach (MissionStage stage in System.Enum.GetValues(typeof(MissionStage)))
                Assert.IsNotEmpty(MissionModel.Describe(stage, 1, 2));
            StringAssert.Contains("1/2", MissionModel.Describe(MissionStage.Gather, 1, 2));
            StringAssert.Contains("2/3", MissionModel.DescribeGenerators(2, 3));
        }

        /// <summary>Usuario, 2026-12-27: la misión dice qué falta, no dónde está; y de la celda solo se habla cuando alguien ha dado con ella.</summary>
        [Test]
        public void TheMissionNeverSaysWhereThingsAre()
        {
            var texts = new System.Collections.Generic.List<string> { MissionModel.DescribeGenerators(1, 3), MissionModel.DescribeFuses(1, 2) };
            foreach (MissionStage stage in System.Enum.GetValues(typeof(MissionStage))) texts.Add(MissionModel.Describe(stage, 1, 2));
            foreach (CellClue cell in System.Enum.GetValues(typeof(CellClue)))
                for (byte mask = 0; mask < 4; mask++) texts.Add(MissionModel.DescribeCredentials(mask, cell));
            foreach (string text in texts)
                foreach (string place in new[] { "Bioterio", "Planta", "Sótano", "salas de al lado", "Dogdi", "linterna" })
                    StringAssert.DoesNotContain(place, text);
            for (byte mask = 0; mask < 4; mask++) StringAssert.DoesNotContain("celda", MissionModel.DescribeCredentials(mask, CellClue.None));
            StringAssert.Contains("llave", MissionModel.DescribeCredentials(1, CellClue.Found));
            StringAssert.DoesNotContain("celda", MissionModel.DescribeCredentials(2, CellClue.Open), "Con la credencial en la mano ya no importa");
        }

        [Test]
        public void TheCellIsRememberedOnceSeen()
        {
            Assert.AreEqual(CellClue.None, LabMission.Clue(CellClue.None, near: false, key: true, open: false), "La llave sola no dice nada");
            Assert.AreEqual(CellClue.Found, LabMission.Clue(CellClue.None, near: true, key: false, open: false));
            Assert.AreEqual(CellClue.KeyInHand, LabMission.Clue(CellClue.Found, near: false, key: true, open: false));
            Assert.AreEqual(CellClue.Found, LabMission.Clue(CellClue.KeyInHand, near: false, key: false, open: false), "La han soltado");
            Assert.AreEqual(CellClue.Open, LabMission.Clue(CellClue.None, near: false, key: false, open: true));
        }

        [Test]
        public void TheLabMissionHasThreeParts()
        {
            Assert.AreEqual((1, "Entrar en Dirección"), MissionModel.Chapter(MissionStage.FindCredentials, false));
            Assert.AreEqual((2, "Devolver la luz"), MissionModel.Chapter(MissionStage.DeliverFuse, false));
            Assert.AreEqual((3, "Salir de aquí"), MissionModel.Chapter(MissionStage.ScanSample, false));
            Assert.Zero(MissionModel.Chapter(MissionStage.Briefing, false).Number);
        }

        [Test]
        public void VariableFlowFollowsApprovedLabProgression()
        {
            var f = new MissionFacts { UseVariableFlow = true, RequiredGenerators = 3 };
            Assert.AreEqual(MissionStage.Briefing, MissionModel.Evaluate(f));

            f.Started = true;
            Assert.AreEqual(MissionStage.FindRedKeycard, MissionModel.Evaluate(f));

            f.RedKeycardAcquired = true;
            Assert.AreEqual(MissionStage.FindCredentials, MissionModel.Evaluate(f));

            f.BlackKeycardAcquired = true;
            Assert.AreEqual(MissionStage.FindCredentials, MissionModel.Evaluate(f), "Falta la credencial");

            f.CredentialAcquired = true;
            Assert.AreEqual(MissionStage.FindFuse, MissionModel.Evaluate(f));

            f.FuseCarried = true;
            Assert.AreEqual(MissionStage.DeliverFuse, MissionModel.Evaluate(f));

            f.FuseCarried = false;
            f.FuseInstalled = true;
            Assert.AreEqual(MissionStage.ActivateGenerators, MissionModel.Evaluate(f));

            f.ActiveGeneratorsRunning = 2;
            Assert.AreEqual(MissionStage.ActivateGenerators, MissionModel.Evaluate(f), "Aún falta el tercer generador");

            f.ActiveGeneratorsRunning = 3;
            Assert.AreEqual(MissionStage.ActivateExtraction, MissionModel.Evaluate(f));

            f.ExtractionActivated = true;
            Assert.AreEqual(MissionStage.WaitForElevator, MissionModel.Evaluate(f));

            f.ElevatorOpen = true;
            Assert.AreEqual(MissionStage.Gather, MissionModel.Evaluate(f));

            f.Escaped = true;
            Assert.AreEqual(MissionStage.Completed, MissionModel.Evaluate(f));
        }

        [Test]
        public void VariableFlowPreventsFalseCompletionWithoutRequirementsOrOnLayoutError()
        {
            var premature = new MissionFacts
            {
                UseVariableFlow = true,
                Started = true,
                FuseInstalled = true,
                RequiredGenerators = 3,
                ActiveGeneratorsRunning = 2,
                ExtractionActivated = true,
                Escaped = true,
            };
            Assert.AreEqual(MissionStage.ActivateGenerators, MissionModel.Evaluate(premature));

            var zeroReq = new MissionFacts
            {
                UseVariableFlow = true,
                Started = true,
                FuseInstalled = true,
                RequiredGenerators = 0,
                ActiveGeneratorsRunning = 0,
                ExtractionActivated = true,
                Escaped = true,
            };
            Assert.AreEqual(MissionStage.ActivateGenerators, MissionModel.Evaluate(zeroReq));

            var broken = new MissionFacts
            {
                UseVariableFlow = true,
                Started = true,
                LayoutFailed = true,
                Escaped = true,
            };
            Assert.AreEqual(MissionStage.LayoutError, MissionModel.Evaluate(broken));
            Assert.IsTrue(MissionModel.IsOver(MissionStage.LayoutError));
        }

        private static MissionFacts Forest(bool pending) => new()
        {
            Started = true,
            SpecimensRequired = 6,
            SpecimensFound = 6,
            RequiredGenerators = 3,
            ActiveGeneratorsRunning = 3,
            SurprisePending = pending,
        };

        [Test]
        public void TheSurpriseComesAfterTheLightAndBeforeLeaving()
        {
            Assert.AreEqual(MissionStage.Surprise, MissionModel.Evaluate(Forest(true)));
            Assert.AreEqual(MissionStage.ActivateExtraction, MissionModel.Evaluate(Forest(false)));
        }

        [Test]
        public void WithTheBarrierOpenTheSurpriseStillShows()
        {
            var f = Forest(true);
            f.ExtractionActivated = true;
            f.ElevatorOpen = true;
            Assert.AreEqual(MissionStage.Surprise, MissionModel.Evaluate(f));
        }

        [Test]
        public void NobodyEscapesWithTheSurprisePending()
        {
            var f = Forest(true);
            f.ExtractionActivated = true;
            f.ElevatorOpen = true;
            f.Escaped = true;
            Assert.AreNotEqual(MissionStage.Completed, MissionModel.Evaluate(f));
        }

        [Test]
        public void EveryoneDownedStillLosesWithTheSurprisePending()
        {
            var f = Forest(true);
            f.EveryoneDowned = true;
            Assert.AreEqual(MissionStage.Failed, MissionModel.Evaluate(f));
        }

        [Test]
        public void WithoutLightTheSurpriseWaits()
        {
            var f = Forest(true);
            f.ActiveGeneratorsRunning = 2;
            Assert.AreEqual(MissionStage.ActivateGenerators, MissionModel.Evaluate(f));
        }

        [Test]
        public void InTheLabItComesBeforeTheScan()
        {
            var f = new MissionFacts
            {
                Started = true,
                UseVariableFlow = true,
                FuseInstalled = true,
                RequiredGenerators = 3,
                ActiveGeneratorsRunning = 3,
                SampleMissing = true,
                SurprisePending = true,
            };
            Assert.AreEqual(MissionStage.Surprise, MissionModel.Evaluate(f));
        }

        [Test]
        public void WithASurpriseThereAreFourParts()
        {
            Assert.AreEqual((3, "La camioneta no arranca"), MissionModel.Chapter(MissionStage.Surprise, true, "La camioneta no arranca"));
            Assert.AreEqual((4, "Salir del bosque"), MissionModel.Chapter(MissionStage.Gather, true, "La camioneta no arranca"));
            Assert.AreEqual((3, "Salir del bosque"), MissionModel.Chapter(MissionStage.Gather, true));
            Assert.AreEqual(4, MissionModel.ChaptersOf(true));
            Assert.AreEqual(3, MissionModel.ChaptersOf(false));
        }
    }
}
