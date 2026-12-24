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
            Assert.AreEqual(("Activa los generadores (1/3) para devolver la luz", "2 en Planta Baja, testigo ámbar"),
                ObjectiveHud.Split("Activa los generadores (1/3) para devolver la luz (2 en Planta Baja · testigo ámbar)"));
            Assert.AreEqual(("Reuníos en el ascensor (1/4)", ""), ObjectiveHud.Split("Reuníos en el ascensor (1/4)"));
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
    }
}
