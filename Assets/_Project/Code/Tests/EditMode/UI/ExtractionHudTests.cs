using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.UI;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Aviso de la fase final (punto 9 de las mejoras de Gemini): qué dice en cada momento.</summary>
    public sealed class ExtractionHudTests
    {
        private static ExtractionFacts Open(bool inside, int playersInside = 1, int total = 2) => new()
        {
            Stage = MissionStage.Gather, Elevator = ElevatorState.Open, CloseIn = -1f, SinceReopened = 999f,
            Inside = inside, PlayersInside = playersInside, PlayersTotal = total, Distance = 12.4f, Bearing = -80f,
        };

        [Test]
        public void WhileArrivingItCountsDown()
        {
            var lines = ExtractionHud.Describe(new ExtractionFacts { Stage = MissionStage.WaitForElevator, Elevator = ElevatorState.Arriving, ArrivalLeft = 5.2f, ArrivalTotal = 8f, SinceReopened = 999f });
            Assert.AreEqual("EL ASCENSOR LLEGA EN 0:06", lines.Title);
            Assert.AreEqual(0.35f, lines.Progress, 0.01f);
        }

        [Test]
        public void InTheForestItTalksAboutTheTruck()
        {
            var f = new ExtractionFacts { ByRoad = true, Stage = MissionStage.WaitForElevator, Elevator = ElevatorState.Arriving, ArrivalLeft = 5.2f, ArrivalTotal = 20f, SinceReopened = 999f };
            Assert.AreEqual("LA BARRERA SE ABRE EN 0:06", ExtractionHud.Describe(f).Title);
            f = Open(inside: false);
            f.ByRoad = true;
            Assert.AreEqual("SUBE A LA CAMIONETA", ExtractionHud.Describe(f).Title);
            f = Open(inside: true);
            f.ByRoad = true;
            StringAssert.Contains("Falta 1 jugador", ExtractionHud.Describe(f).Detail);
        }

        [Test]
        public void OutsideTellsYouWhereTheCabinIs()
        {
            var lines = ExtractionHud.Describe(Open(inside: false));
            Assert.AreEqual("ENTRA EN EL ASCENSOR", lines.Title);
            StringAssert.Contains("Dentro 1/2", lines.Detail);
            StringAssert.Contains("12 m a tu izquierda", lines.Detail);
            Assert.IsFalse(lines.Good);
        }

        [Test]
        public void InsideSaysWhoIsMissingAndWhenDoorsClose()
        {
            var waiting = ExtractionHud.Describe(Open(inside: true));
            Assert.AreEqual("ESTÁS DENTRO", waiting.Title);
            StringAssert.Contains("Falta 1 jugador", waiting.Detail);

            var all = Open(inside: true, playersInside: 2);
            all.CloseIn = 1.3f;
            StringAssert.Contains("se cierran en 2", ExtractionHud.Describe(all).Detail);

            all.Elevator = ElevatorState.Closing;
            all.CloseIn = -1f;
            StringAssert.Contains("CERRANDO PUERTAS", ExtractionHud.Describe(all).Title);
        }

        [Test]
        public void OutsideWhileClosingIsUrgent()
        {
            var f = Open(inside: false, playersInside: 1);
            f.Elevator = ElevatorState.Closing;
            Assert.IsTrue(ExtractionHud.Describe(f).Urgent);
        }

        [Test]
        public void ReopeningIsExplainedForAFewSeconds()
        {
            var f = Open(inside: true);
            f.SinceReopened = 1f;
            StringAssert.Contains("Alguien ha salido", ExtractionHud.Describe(f).Alert);
            f.SinceReopened = ExtractionHud.ReopenNoticeSeconds + 0.1f;
            Assert.IsNull(ExtractionHud.Describe(f).Alert);
        }

        [TestCase(0f, "delante")]
        [TestCase(170f, "detrás de ti")]
        [TestCase(-60f, "a tu izquierda")]
        [TestCase(90f, "a tu derecha")]
        public void SaysWhichWayToGo(float bearing, string expected) => StringAssert.EndsWith(expected, ExtractionHud.Where(3f, bearing));
    }
}
