using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    public class MotionSensorTests
    {
        [Test]
        public void TriggersWhenStandingWalkingOrRunningInsideZone()
        {
            double alarmUntil = 0d, cooldownUntil = 0d;
            var walking = new MotionSensorSample(insideZone: true, horizontalSpeed: 2.8f, isSneaking: false);
            Assert.IsTrue(MotionSensorModel.TryTrigger(in walking, isDisabled: false, now: 10d, minTriggerSpeed: 0.5f, alarmDuration: 2f, cooldownDuration: 10f, ref alarmUntil, ref cooldownUntil));
            Assert.AreEqual(MotionSensorState.Alarm, MotionSensorModel.EvaluateState(false, 11d, alarmUntil, cooldownUntil));
            Assert.AreEqual(MotionSensorState.Cooldown, MotionSensorModel.EvaluateState(false, 15d, alarmUntil, cooldownUntil));
            Assert.AreEqual(MotionSensorState.Armed, MotionSensorModel.EvaluateState(false, 22d, alarmUntil, cooldownUntil));

            var running = new MotionSensorSample(insideZone: true, horizontalSpeed: 5.5f, isSneaking: false);
            Assert.IsTrue(MotionSensorModel.TryTrigger(in running, isDisabled: false, now: 22.1d, minTriggerSpeed: 0.5f, alarmDuration: 2f, cooldownDuration: 10f, ref alarmUntil, ref cooldownUntil));
        }

        [Test]
        public void DoesNotTriggerWhenCrouchingStillOutsideDownedOrHidden()
        {
            double alarmUntil = 0d, cooldownUntil = 0d;

            var crouching = new MotionSensorSample(insideZone: true, horizontalSpeed: 2.2f, isSneaking: true);
            Assert.IsFalse(MotionSensorModel.ShouldTrigger(in crouching, false, 10d, alarmUntil, cooldownUntil, 0.5f), "Agachado no debe saltar");

            var still = new MotionSensorSample(insideZone: true, horizontalSpeed: 0.1f, isSneaking: false);
            Assert.IsFalse(MotionSensorModel.ShouldTrigger(in still, false, 10d, alarmUntil, cooldownUntil, 0.5f), "Quieto no debe saltar");

            var outside = new MotionSensorSample(insideZone: false, horizontalSpeed: 4f, isSneaking: false);
            Assert.IsFalse(MotionSensorModel.ShouldTrigger(in outside, false, 10d, alarmUntil, cooldownUntil, 0.5f));

            var downed = new MotionSensorSample(insideZone: true, horizontalSpeed: 2f, isSneaking: false, isDownedOrDead: true);
            Assert.IsFalse(MotionSensorModel.ShouldTrigger(in downed, false, 10d, alarmUntil, cooldownUntil, 0.5f));

            var hidden = new MotionSensorSample(insideZone: true, horizontalSpeed: 2f, isSneaking: false, isHidden: true);
            Assert.IsFalse(MotionSensorModel.ShouldTrigger(in hidden, false, 10d, alarmUntil, cooldownUntil, 0.5f));
        }

        [Test]
        public void DoesNotRetriggerDuringAlarmCooldownOrWhenDisabled()
        {
            double alarmUntil = 0d, cooldownUntil = 0d;
            var walking = new MotionSensorSample(insideZone: true, horizontalSpeed: 3f, isSneaking: false);

            Assert.IsTrue(MotionSensorModel.TryTrigger(in walking, false, 5d, 0.5f, 2f, 8f, ref alarmUntil, ref cooldownUntil));
            Assert.IsFalse(MotionSensorModel.TryTrigger(in walking, false, 6d, 0.5f, 2f, 8f, ref alarmUntil, ref cooldownUntil), "No salta durante la alarma");
            Assert.IsFalse(MotionSensorModel.TryTrigger(in walking, false, 10d, 0.5f, 2f, 8f, ref alarmUntil, ref cooldownUntil), "No salta durante el enfriamiento");
            Assert.IsFalse(MotionSensorModel.TryTrigger(in walking, isDisabled: true, 20d, 0.5f, 2f, 8f, ref alarmUntil, ref cooldownUntil), "Desactivado no salta nunca más");
            Assert.AreEqual(MotionSensorState.Disabled, MotionSensorModel.EvaluateState(true, 20d, alarmUntil, cooldownUntil));
        }

        [Test]
        public void ComputesHorizontalSpeedAndRejectsTeleports()
        {
            float walk = MotionSensorModel.ComputeHorizontalSpeed(Vector3.zero, new Vector3(0.3f, 5f, 0.4f), dt: 0.1f, maxPlausibleSpeed: 18f);
            Assert.AreEqual(5f, walk, 1e-3f, "Ignora el desplazamiento vertical");

            float teleport = MotionSensorModel.ComputeHorizontalSpeed(Vector3.zero, new Vector3(10f, 0f, 0f), dt: 0.05f, maxPlausibleSpeed: 18f);
            Assert.AreEqual(0f, teleport, 1e-4f, "Un teletransporte no cuenta como carrera");
        }

        [Test]
        public void LocalBoxContainmentChecksBounds()
        {
            var center = new Vector3(0f, 1f, 2f);
            var half = new Vector3(1.5f, 1.2f, 1.8f);
            Assert.IsTrue(MotionSensorModel.IsInsideLocalBox(new Vector3(0.5f, 1.1f, 2.5f), center, half));
            Assert.IsFalse(MotionSensorModel.IsInsideLocalBox(new Vector3(2.1f, 1.1f, 2.5f), center, half));
            Assert.IsFalse(MotionSensorModel.IsInsideLocalBox(new Vector3(0f, 1.1f, -0.2f), center, half));
        }
    }
}
