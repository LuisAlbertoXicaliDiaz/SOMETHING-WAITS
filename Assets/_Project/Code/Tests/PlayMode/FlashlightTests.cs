using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Hito 4: linterna con batería autoritativa del host.</summary>
    public class FlashlightTests : HostSceneFixture
    {
        private PlayerFlashlight flashlight;
        private PlayerInventory inventory;
        private readonly List<string> messages = new();

        [UnitySetUp]
        public IEnumerator SetUpFlashlight()
        {
            flashlight = player.GetComponent<PlayerFlashlight>();
            inventory = player.GetComponent<PlayerInventory>();
            Assert.IsNotNull(flashlight);
            messages.Clear();
            PlayerFeedback.LocalMessage += messages.Add;
            yield return WaitGrounded();
        }

        [TearDown]
        public void StopListening() => PlayerFeedback.LocalMessage -= messages.Add;

        private IEnumerator Toggle()
        {
            yield return new WaitForSeconds(flashlight.Settings.ToggleCooldownSeconds + 0.05f);
            flashlight.RequestToggle();
            yield return Frames(3);
        }

        [UnityTest]
        public IEnumerator StartsOffAndTogglesThroughHost()
        {
            Assert.IsFalse(flashlight.IsOn);
            Assert.IsFalse(flashlight.Beam.enabled);
            Assert.AreEqual(1f, flashlight.Charge01);

            yield return Toggle();
            Assert.IsTrue(flashlight.IsOn);
            Assert.IsTrue(flashlight.Beam.enabled, "La luz se enciende");
            Assert.Greater(flashlight.Beam.intensity, 0f);

            yield return Toggle();
            Assert.IsFalse(flashlight.IsOn);
            Assert.IsFalse(flashlight.Beam.enabled);
        }

        [UnityTest]
        public IEnumerator DrainsOnlyWhileOn()
        {
            yield return Toggle();
            yield return new WaitForSeconds(2f);
            float afterOn = flashlight.Charge01;
            float expected = 1f - 2f / flashlight.Settings.DurationSeconds;
            Assert.That(afterOn, Is.InRange(expected - 0.004f, 0.9995f), "Gasta según la duración configurada");

            yield return Toggle();
            float atOff = flashlight.Charge01;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(atOff, flashlight.Charge01, 1e-4f, "Apagada no gasta");
        }

        [UnityTest]
        public IEnumerator EmptyBatteryTurnsOffAndBlocksTurningOn()
        {
            yield return Toggle();
            flashlight.ServerSetCharge(0.0005f);
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(0f, flashlight.Charge01);
            Assert.IsFalse(flashlight.IsOn, "Se apaga sola al vaciarse");
            Assert.IsFalse(flashlight.Beam.enabled);

            yield return Toggle();
            Assert.IsFalse(flashlight.IsOn, "Sin batería no se enciende");
            Assert.That(messages, Has.Some.Contains("Sin batería"));
        }

        [UnityTest]
        public IEnumerator BatteryFromInventoryRechargesAndIsConsumed()
        {
            // Sin baterías.
            inventory.RequestUseBattery();
            yield return Frames(3);
            Assert.That(messages, Has.Some.EqualTo("No tienes baterías"));

            // Coger una batería del suelo.
            var pickup = Find<NetworkPickup>("Pickup_Bateria_A");
            yield return TeleportLocal(new Vector3(pickup.transform.position.x, 0.05f, -11.2f));
            Assert.AreEqual(InteractionResult.Ok, pickup.ServerTryInteract(LocalClientId));
            yield return Frames(2);
            Assert.AreEqual(1, inventory.CountOfKind(ItemKind.Battery));

            // Con la linterna llena no se gasta.
            messages.Clear();
            inventory.RequestUseBattery();
            yield return Frames(3);
            Assert.AreEqual(1, inventory.CountOfKind(ItemKind.Battery), "Llena: la batería se conserva");
            Assert.That(messages, Has.Some.EqualTo("La linterna ya está cargada"));

            // Casi vacía: se recarga y la batería se gasta.
            flashlight.ServerSetCharge(0.1f);
            inventory.RequestUseBattery();
            yield return Frames(3);
            Assert.AreEqual(1f, flashlight.Charge01, 1e-4f);
            Assert.AreEqual(0, inventory.CountOfKind(ItemKind.Battery));
        }

        [UnityTest]
        public IEnumerator LookPitchIsReplicatedAndDrivesLightCone()
        {
            // Mirar hacia abajo ~30°: el ratón hacia abajo (y negativo) baja la vista.
            float sens = motor.Settings.LookSensitivity;
            motor.Simulate(new PlayerInputFrame { Look = new Vector2(0f, -30f / sens) }, Dt);
            yield return Frames(3);

            Assert.AreEqual(30f, motor.AimPitch, 0.6f, "La inclinación replicada coincide con la del propietario");

            yield return Toggle();
            Assert.IsTrue(flashlight.TryGetLightCone(out _, out var dir, out var range, out var angle));
            Assert.Less(dir.y, -0.4f, "El cono lógico apunta hacia donde mira el jugador");
            Assert.AreEqual(flashlight.Settings.Range, range);
            Assert.AreEqual(flashlight.Settings.SpotAngle, angle);
        }
    }
}
