using NUnit.Framework;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Players
{
    public class FlashlightModelTests
    {
        private const float Dt = 0.05f;

        [Test]
        public void StartsFullAndDrainsOnlyWhenOn()
        {
            var m = new FlashlightModel(240f);
            Assert.AreEqual(1f, m.Charge);
            m.Tick(10f, on: false);
            Assert.AreEqual(1f, m.Charge, "Apagada no gasta");
            m.Tick(24f, on: true);
            Assert.AreEqual(0.9f, m.Charge, 1e-4f);
        }

        [Test]
        public void EmptiesAfterConfiguredDuration()
        {
            var m = new FlashlightModel(240f);
            int steps = 0;
            while (!m.IsEmpty && steps < 100000) { m.Tick(Dt, true); steps++; }
            Assert.That(steps * Dt, Is.InRange(239.9f, 240.1f));
            Assert.AreEqual(0f, m.Charge);
        }

        [Test]
        public void RechargeClampsToFull()
        {
            var m = new FlashlightModel(100f);
            m.SetCharge(0.3f);
            m.Recharge(1f);
            Assert.AreEqual(1f, m.Charge);
            m.Recharge(-5f);
            Assert.AreEqual(1f, m.Charge, "Una recarga negativa no descarga");
        }

        [Test]
        public void IntensityDimsBelowLowThreshold()
        {
            Assert.AreEqual(1f, FlashlightModel.IntensityFactor(0.5f, 0.2f, 0.45f));
            Assert.AreEqual(1f, FlashlightModel.IntensityFactor(0.2f, 0.2f, 0.45f));
            Assert.AreEqual(0.725f, FlashlightModel.IntensityFactor(0.1f, 0.2f, 0.45f), 1e-4f);
            Assert.AreEqual(0f, FlashlightModel.IntensityFactor(0f, 0.2f, 0.45f));
        }

        [Test]
        public void DefaultSettingsArePrototypeValues()
        {
            var s = ScriptableObject.CreateInstance<FlashlightSettings>();
            try
            {
                Assert.That(s.DurationSeconds, Is.InRange(240f, 420f), "Pedido del usuario 2026-12-15: unos 5 min (6 min y medio desde el 2026-12-22), para tener que recargar");
                Assert.AreEqual(3f, s.RechargeSeconds, "Handoff 003: recarga de 3 s");
                Assert.AreEqual(0.2f, s.LowThreshold);
                Assert.Less(s.CriticalThreshold, s.LowThreshold);
            }
            finally { Object.DestroyImmediate(s); }
        }

        [Test]
        public void InvalidDurationThrows() =>
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FlashlightModel(0f));
    }
}
