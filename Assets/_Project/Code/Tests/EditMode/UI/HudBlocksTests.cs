using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.UI;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>Lo que dicen los bloques del HUD: cuántas caídas quedan, qué paso de la misión es y cómo se reparte el texto del objetivo.</summary>
    public class HudBlocksTests
    {
        [Test]
        public void LifeSaysHowManyFallsAreLeft()
        {
            Assert.AreEqual(("Sin heridas", "Aguantas 2 caídas"), VitalsHud.Describe(0, 2));
            Assert.AreEqual(("Con heridas", "Aguantas 1 caída más"), VitalsHud.Describe(1, 1));
            Assert.AreEqual(("Última oportunidad", "La próxima caída es la última"), VitalsHud.Describe(2, 0));
        }

        [Test]
        public void AloneOnlyTheSecondWindGetsYouUp()
        {
            Assert.AreEqual(2, VitalsHud.FallsLeft(0, 2, mates: 3, matesAlive: 1, secondWind: true));
            Assert.AreEqual(1, VitalsHud.FallsLeft(0, 2, mates: 0, matesAlive: 0, secondWind: true), "En solitario, una vez");
            Assert.AreEqual(0, VitalsHud.FallsLeft(1, 2, mates: 0, matesAlive: 0, secondWind: true));
            Assert.AreEqual(0, VitalsHud.FallsLeft(0, 2, mates: 3, matesAlive: 0, secondWind: true), "Sin nadie vivo que reanime");
        }

        [Test]
        public void TheObjectiveSplitsItsClarification()
        {
            Assert.AreEqual(("Encuentra la tarjeta roja de seguridad", ""), ObjectiveHud.Split("Encuentra la tarjeta roja de seguridad"));
            Assert.AreEqual(("Enciende los generadores (1/3)", "Sin luz, el ascensor no responde. Se va a oír."), ObjectiveHud.Split(SomethingWaits.Missions.MissionModel.DescribeGenerators(1, 3)));
            Assert.AreEqual(("Reúnanse en el ascensor (1/4)", ""), ObjectiveHud.Split("Reúnanse en el ascensor (1/4)"));
            Assert.AreEqual(("Coloca los fusibles (0/2)", "Uno está en la zona final"), ObjectiveHud.Split("Coloca los fusibles (0/2) · uno está en la zona final"));
        }

        [Test]
        public void StepsAdvanceThroughTheMission()
        {
            Assert.IsTrue(ObjectiveHud.TryStep(MissionStage.FindRedKeycard, true, out int step, out int total));
            Assert.AreEqual((1, 9), (step, total));
            Assert.IsTrue(ObjectiveHud.TryStep(MissionStage.Gather, true, out step, out total));
            Assert.AreEqual(total, step);
            Assert.IsFalse(ObjectiveHud.TryStep(MissionStage.Briefing, true, out _, out _));
        }

        [Test]
        public void TheSurpriseIsOneMoreStepOnlyWhenThereIsOne()
        {
            Assert.IsTrue(ObjectiveHud.TryStep(MissionStage.Surprise, false, out int step, out int total, hunt: true, surprise: true));
            Assert.AreEqual((3, 6), (step, total));
            Assert.IsFalse(ObjectiveHud.TryStep(MissionStage.Surprise, false, out _, out _, hunt: true, surprise: false));
            Assert.IsTrue(ObjectiveHud.TryStep(MissionStage.Gather, false, out step, out total, hunt: true, surprise: false));
            Assert.AreEqual((5, 5), (step, total));
        }

        /// <summary>Usuario, 2026-12-31: los avisos, fuera del centro de la pantalla.</summary>
        [Test]
        public void ANoticeIsSplitIntoItsNewsAndTheRest()
        {
            var (main, more) = NoticeHud.Split("Pasó hace 1 s, hacia tu espalda. Es The Watcher · 2 señales clave detectadas cerca");
            Assert.AreEqual("Pasó hace 1 s, hacia tu espalda", main);
            CollectionAssert.AreEqual(new[] { "Es The Watcher", "2 señales clave detectadas cerca" }, more);
            (main, more) = NoticeHud.Split("No tienes baterías");
            Assert.AreEqual("No tienes baterías", main);
            Assert.IsEmpty(more);
        }

        [Test]
        public void NoticesDoNotPileUp()
        {
            NoticeHud.Clear();
            try
            {
                for (int i = 0; i < 5; i++) NoticeHud.Push("Está cerrada", null, null, NoticeHud.Kind.Refusal, i);
                Assert.AreEqual(1, NoticeHud.Shown.Count, "Insistir no llena la pantalla");
                Assert.Greater(NoticeHud.Shown[0].Until, 6f, "pero lo mantiene a la vista");
                NoticeHud.Push("Falta la tarjeta roja", null, null, NoticeHud.Kind.Refusal, 5f);
                Assert.AreEqual(1, NoticeHud.Shown.Count, "Solo cuenta el último rechazo");
                Assert.AreEqual("Falta la tarjeta roja", NoticeHud.Shown[0].Main);
                for (int i = 0; i < 6; i++) NoticeHud.Push("Aviso " + i, "Equipo", null, NoticeHud.Kind.Info, 5f + i);
                Assert.AreEqual(3, NoticeHud.Shown.Count);
                Assert.AreEqual("Aviso 5", NoticeHud.Shown[0].Main, "El más nuevo, arriba");
            }
            finally { NoticeHud.Clear(); }
        }
    }
}
