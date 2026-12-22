using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public class FeedDispenserTests
    {
        [Test]
        public void LogicBlocksRetriggerDuringNoiseAndCooldown()
        {
            float start = 10f, activeUntil = 15.5f, readyAt = 40.5f;
            Assert.IsTrue(FeedDispenserLogic.CanTrigger(start, float.NegativeInfinity, float.NegativeInfinity));
            Assert.IsFalse(FeedDispenserLogic.CanTrigger(12f, activeUntil, readyAt), "No puede reactivarse mientras suena");
            Assert.Greater(FeedDispenserLogic.ActiveRemaining(12f, activeUntil), 0f);
            Assert.AreEqual(0f, FeedDispenserLogic.CooldownRemaining(12f, activeUntil, readyAt));

            Assert.IsFalse(FeedDispenserLogic.CanTrigger(20f, activeUntil, readyAt), "No puede reactivarse en enfriamiento");
            Assert.AreEqual(20.5f, FeedDispenserLogic.CooldownRemaining(20f, activeUntil, readyAt), 0.01f);

            Assert.IsTrue(FeedDispenserLogic.CanTrigger(40.5f, activeUntil, readyAt), "Disponible al terminar la espera");
            Assert.AreEqual(0f, FeedDispenserLogic.CooldownRemaining(45f, activeUntil, readyAt));
        }
    }
}
