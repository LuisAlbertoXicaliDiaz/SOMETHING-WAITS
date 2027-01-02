using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    public class SteamValveTests
    {
        [Test]
        public void ClockTransitionsThroughReadyActiveCooldownAndBackToReady()
        {
            double activeUntil = 0d;
            double cooldownUntil = 0d;

            Assert.AreEqual(SteamValveState.Ready, SteamValveClock.Evaluate(10d, activeUntil, cooldownUntil));
            Assert.IsTrue(SteamValveClock.CanActivate(10d, activeUntil, cooldownUntil));

            Assert.IsTrue(SteamValveClock.TryActivate(10d, cloudDuration: 7f, cooldownDuration: 20f, ref activeUntil, ref cooldownUntil));
            Assert.AreEqual(17d, activeUntil, 1e-4);
            Assert.AreEqual(37d, cooldownUntil, 1e-4);

            // Durante la nube
            Assert.AreEqual(SteamValveState.Active, SteamValveClock.Evaluate(12d, activeUntil, cooldownUntil));
            Assert.IsTrue(SteamValveClock.IsCloudActive(12d, activeUntil));
            Assert.AreEqual(5f, SteamValveClock.RemainingCloud(12d, activeUntil), 1e-3f);
            Assert.IsFalse(SteamValveClock.TryActivate(12d, 7f, 20f, ref activeUntil, ref cooldownUntil));

            // Durante el enfriamiento (tras acabar la nube)
            Assert.AreEqual(SteamValveState.Cooldown, SteamValveClock.Evaluate(20d, activeUntil, cooldownUntil));
            Assert.IsFalse(SteamValveClock.IsCloudActive(20d, activeUntil));
            Assert.AreEqual(17f, SteamValveClock.RemainingCooldown(20d, cooldownUntil), 1e-3f);
            Assert.IsFalse(SteamValveClock.TryActivate(20d, 7f, 20f, ref activeUntil, ref cooldownUntil));

            // Al terminar el enfriamiento vuelve a estar lista
            Assert.AreEqual(SteamValveState.Ready, SteamValveClock.Evaluate(37d, activeUntil, cooldownUntil));
            Assert.IsTrue(SteamValveClock.TryActivate(37d, 7f, 20f, ref activeUntil, ref cooldownUntil));
            Assert.AreEqual(44d, activeUntil, 1e-4);
        }

        [Test]
        public void CloudBlocksLineOfSightThroughInsideAndSymmetric()
        {
            var cloud = new SteamCloudVolume(center: new Vector3(0f, 1.2f, 0f), radius: 2.5f, clearSightDistance: 1.5f);

            // A través de la nube (ambos fuera)
            var a = new Vector3(-6f, 1.2f, 0f);
            var b = new Vector3(6f, 1.2f, 0f);
            Assert.IsTrue(SteamCloudGeometry.BlocksLineOfSight(a, b, in cloud), "Debe cortar la vista a través de la nube");
            Assert.IsTrue(SteamCloudGeometry.BlocksLineOfSight(b, a, in cloud), "Debe ser simétrico en ambos sentidos");

            // Objetivo dentro de la nube
            var inside = new Vector3(0.5f, 1.2f, 0.2f);
            Assert.IsTrue(SteamCloudGeometry.BlocksLineOfSight(a, inside, in cloud), "No debe ver a quien está dentro");

            // Observador dentro de la nube mirando hacia fuera
            Assert.IsTrue(SteamCloudGeometry.BlocksLineOfSight(inside, b, in cloud), "No debe ver desde dentro hacia fuera");
        }

        [Test]
        public void CloudDoesNotBlockBesideOrAtVeryCloseRange()
        {
            var cloud = new SteamCloudVolume(center: new Vector3(0f, 1.2f, 0f), radius: 2.5f, clearSightDistance: 1.6f);

            // Al lado de la nube (fuera del radio)
            var sideA = new Vector3(-5f, 1.2f, 3.2f);
            var sideB = new Vector3(5f, 1.2f, 3.2f);
            Assert.IsFalse(SteamCloudGeometry.BlocksLineOfSight(sideA, sideB, in cloud), "Pasando por al lado sí debe ver");

            // A muy poca distancia (<= ClearSightDistance), incluso dentro de la nube
            var closeA = new Vector3(0f, 1.2f, 0f);
            var closeB = new Vector3(1.4f, 1.2f, 0f);
            Assert.IsFalse(SteamCloudGeometry.BlocksLineOfSight(closeA, closeB, in cloud), "A muy poca distancia sí debe ver");
        }

        [Test]
        public void PlayerObscurationStaysZeroOutsideAndNeverBlindsCompletelyInside()
        {
            var cloud = new SteamCloudVolume(center: new Vector3(0f, 1.2f, 0f), radius: 2.5f, clearSightDistance: 1.6f, playerVeilMaxAlpha: 0.48f);

            Assert.AreEqual(0f, SteamCloudGeometry.PlayerObscuration(new Vector3(4f, 1.2f, 0f), in cloud), 1e-4f);
            float mid = SteamCloudGeometry.PlayerObscuration(new Vector3(1.5f, 1.2f, 0f), in cloud);
            float center = SteamCloudGeometry.PlayerObscuration(new Vector3(0f, 1.2f, 0f), in cloud);

            Assert.Greater(mid, 0f);
            Assert.GreaterOrEqual(center, mid);
            Assert.LessOrEqual(center, 0.48f + 1e-4f, "No debe tapar del todo la pantalla");
        }

        [Test]
        public void OnlyWhoStandsInTheCloudIsScalded()
        {
            var cloud = new SteamCloudVolume(new Vector3(0f, 1.2f, 0f), 2.5f, 1.5f);
            Assert.IsTrue(SteamCloudGeometry.Inside(new Vector3(0.5f, 0f, 0.5f), in cloud, 0.9f));
            Assert.IsFalse(SteamCloudGeometry.Inside(new Vector3(2.45f, 0f, 0f), in cloud, 0.9f), "Rozar el borde no quema");
            Assert.IsFalse(SteamCloudGeometry.Inside(new Vector3(6f, 0f, 0f), in cloud, 0.9f));
        }
    }
}
