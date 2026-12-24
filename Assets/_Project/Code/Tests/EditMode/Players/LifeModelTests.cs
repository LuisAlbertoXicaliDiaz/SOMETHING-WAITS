using NUnit.Framework;
using SomethingWaits.Players;

namespace SomethingWaits.Tests.EditMode.Players
{
    /// <summary>Dos derribos recuperables, 60 s para ayudar y muerte definitiva en el tercero (handoff 004 §3).</summary>
    public class LifeModelTests
    {
        [Test]
        public void TheThirdCaptureKills()
        {
            var m = new LifeModel(2, 60f);
            for (int i = 1; i <= 2; i++)
            {
                Assert.IsTrue(m.Hit());
                Assert.AreEqual(LifeState.Downed, m.State);
                Assert.AreEqual(i, m.Downs);
                Assert.AreEqual(60f, m.BleedLeft);
                Assert.IsFalse(m.Hit(), "En el suelo no se le remata");
                Assert.IsTrue(m.Recover());
            }
            Assert.IsTrue(m.Hit());
            Assert.AreEqual(LifeState.Dead, m.State);
            Assert.IsFalse(m.Recover(), "Nadie vuelve de ahí");
            Assert.IsFalse(m.Hit());
        }

        [Test]
        public void TimeRunsOutOnlyWhileNobodyHelps()
        {
            var m = new LifeModel(2, 60f);
            Assert.IsFalse(m.Tick(100f, false), "De pie no corre");
            m.Hit();
            Assert.IsFalse(m.Tick(59f, false));
            Assert.IsFalse(m.Tick(30f, true), "Mientras lo levantan, el tiempo se para");
            Assert.AreEqual(1f, m.BleedLeft, 0.001f);
            Assert.IsTrue(m.Tick(1.1f, false));
            Assert.AreEqual(LifeState.Dead, m.State);
            Assert.IsFalse(m.Tick(1f, false), "Solo avisa una vez");
        }

        [Test]
        public void HealingGivesBackOneFall()
        {
            var m = new LifeModel(1, 60f);
            Assert.IsFalse(m.Heal(), "Sin heridas");
            m.Hit();
            Assert.IsFalse(m.Heal(), "Caído, primero hay que levantarlo");
            m.Recover();
            Assert.IsTrue(m.Heal());
            Assert.AreEqual(0, m.Downs);
            m.Hit();
            Assert.AreEqual(LifeState.Downed, m.State, "Vuelve a aguantar esa caída");
        }

        [Test]
        public void ZeroRecoverableDownsMeansTheFirstKills()
        {
            var m = new LifeModel(0, 60f);
            m.Hit();
            Assert.AreEqual(LifeState.Dead, m.State);
        }
    }
}
