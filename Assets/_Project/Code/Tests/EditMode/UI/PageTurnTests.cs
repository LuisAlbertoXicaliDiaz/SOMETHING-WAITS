using NUnit.Framework;
using SomethingWaits.UI;

namespace SomethingWaits.Tests.EditMode.UI
{
    /// <summary>La transición entre las criaturas y los personajes: cambia a oscuras y nunca se queda así.</summary>
    public class PageTurnTests
    {
        [SetUp, TearDown]
        public void Finish()
        {
            PageTurn.Arrive();
            Run(1f);
        }

        private static void Run(float seconds)
        {
            for (float at = 0f; at < seconds; at += 0.02f) PageTurn.Tick(0.02f);
        }

        [Test]
        public void TheCurvesStartAndEndWhereTheyShould([Values] bool smooth)
        {
            Assert.AreEqual(0f, PageTurn.Out(0f, smooth), 0.001f);
            Assert.AreEqual(1f, PageTurn.Out(1f, smooth), 0.001f);
            Assert.AreEqual(1f, PageTurn.In(0f, smooth), 0.001f);
            Assert.AreEqual(0f, PageTurn.In(1f, smooth), 0.001f);
        }

        [Test]
        public void ItChangesOnceInTheDarkAndTheLightComesBack()
        {
            int changes = 0;
            float seen = 0f;
            PageTurn.Leave(() => { changes++; seen = PageTurn.Darkness; return true; });
            PageTurn.Leave(() => { changes += 10; return true; }); // pulsar dos veces no crea dos partidas
            Run(1.2f);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(1f, seen);
            Assert.IsTrue(PageTurn.Leaving, "Espera a la pantalla nueva");
            PageTurn.Arrive();
            Run(PageTurn.InSeconds + 0.1f);
            Assert.AreEqual(0f, PageTurn.Darkness);
        }

        [Test]
        public void IfItFailsOrNobodyAnswersTheLightReturns()
        {
            PageTurn.Leave(() => false);
            Run(2f);
            Assert.AreEqual(0f, PageTurn.Darkness);
            PageTurn.Leave(() => true);
            Run(1f + PageTurn.HoldSeconds + PageTurn.InSeconds + 0.1f);
            Assert.AreEqual(0f, PageTurn.Darkness);
            Assert.IsFalse(PageTurn.Leaving);
        }
    }
}
