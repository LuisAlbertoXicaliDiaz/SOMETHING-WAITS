using NUnit.Framework;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Players
{
    public class MovementModelTests
    {
        private MovementSettings settings;

        [SetUp]
        public void SetUp() => settings = ScriptableObject.CreateInstance<MovementSettings>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(settings);

        [Test]
        public void DefaultsMatchPrototypeValues()
        {
            Assert.AreEqual(3.2f, settings.WalkSpeed, 1e-5f);
            Assert.AreEqual(5.2f, settings.RunSpeed, 1e-5f);
            Assert.AreEqual(1.8f, settings.CrouchSpeed, 1e-5f);
            Assert.AreEqual(7f, settings.StaminaRunSeconds, 1e-5f);
            Assert.AreEqual(8f, settings.StaminaFullRecoverySeconds, 1e-5f);
        }

        [TestCase(0f, false, false, true, MovementMode.Idle)]
        [TestCase(1f, false, false, true, MovementMode.Walk)]
        [TestCase(1f, true, false, true, MovementMode.Run)]
        [TestCase(1f, true, false, false, MovementMode.Walk)]   // sin resistencia: camina
        [TestCase(1f, true, true, true, MovementMode.Crouch)]   // agachado no corre
        [TestCase(0f, true, true, true, MovementMode.Idle)]
        [TestCase(0.05f, true, false, true, MovementMode.Idle)] // zona muerta
        public void ResolvesMode(float magnitude, bool sprint, bool crouch, bool canSprint, MovementMode expected)
        {
            var intent = new MovementIntent { MoveMagnitude = magnitude, SprintHeld = sprint, CrouchActive = crouch };
            Assert.AreEqual(expected, MovementModel.ResolveMode(intent, canSprint));
        }

        [Test]
        public void TargetSpeedsComeFromSettings()
        {
            Assert.AreEqual(0f, MovementModel.TargetSpeed(MovementMode.Idle, settings));
            Assert.AreEqual(3.2f, MovementModel.TargetSpeed(MovementMode.Walk, settings), 1e-5f);
            Assert.AreEqual(5.2f, MovementModel.TargetSpeed(MovementMode.Run, settings), 1e-5f);
            Assert.AreEqual(1.8f, MovementModel.TargetSpeed(MovementMode.Crouch, settings), 1e-5f);
        }

        [Test]
        public void TargetSpeedFollowsConfigurationChanges()
        {
            settings.RunSpeed = 6.5f;
            Assert.AreEqual(6.5f, MovementModel.TargetSpeed(MovementMode.Run, settings), 1e-5f);
            Assert.AreEqual(6.5f, MovementModel.MaxLegalSpeed(settings), 1e-5f);
        }
    }

    public class MovementValidatorTests
    {
        [Test]
        public void AcceptsLegalRunDistance()
        {
            // 5.2 m/s durante 0.25 s = 1.3 m.
            Assert.IsTrue(MovementValidator.IsPlausible(Vector3.zero, new Vector3(1.3f, 0f, 0f), 0.25f, 5.2f, 1.35f));
        }

        [Test]
        public void RejectsTeleport()
        {
            Assert.IsFalse(MovementValidator.IsPlausible(Vector3.zero, new Vector3(10f, 0f, 0f), 0.25f, 5.2f, 1.35f));
        }

        [Test]
        public void IgnoresVerticalFall()
        {
            Assert.IsTrue(MovementValidator.IsPlausible(Vector3.zero, new Vector3(0f, -8f, 0f), 0.25f, 5.2f, 1.35f));
        }

        [Test]
        public void RejectsSpeedHackJustAboveTolerance()
        {
            // Tolerancia: 5.2*1.35*0.25 + 0.35 = 2.105 m.
            Assert.IsFalse(MovementValidator.IsPlausible(Vector3.zero, new Vector3(0f, 0f, 2.2f), 0.25f, 5.2f, 1.35f));
        }
    }
}
