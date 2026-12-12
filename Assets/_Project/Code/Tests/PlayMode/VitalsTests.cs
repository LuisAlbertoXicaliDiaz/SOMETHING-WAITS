using System.Collections;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Fase 2: derribo y reanimación en un host real.</summary>
    public class VitalsTests : HostSceneFixture
    {
        private PlayerVitals Mine => player.GetComponent<PlayerVitals>();

        private PlayerVitals SpawnOther(Vector3 at)
        {
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, at, Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            return go.GetComponent<PlayerVitals>();
        }

        [UnityTest]
        public IEnumerator ADownedPlayerCrawlsAndCannotInteract()
        {
            yield return WaitGrounded();
            Assert.IsTrue(Mine.ServerHit(Vector3.zero));
            Assert.IsFalse(Mine.ServerHit(Vector3.zero), "Ya está derribado");
            Assert.IsFalse(Mine.CanBeHunted);
            yield return new WaitForSeconds(0.8f);
            Assert.Less(player.GetComponent<PlayerCameraRig>().PlayerCamera.transform.position.y - player.transform.position.y, 0.6f, "La vista baja al suelo");

            var input = player.GetComponent<PlayerInputReader>();
            Vector3 before = player.transform.position;
            input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
            yield return new WaitForSeconds(1f);
            input.Simulated = null;
            float moved = Vector3.Distance(before, player.transform.position);
            Assert.Greater(moved, 0.2f, "Puede arrastrarse");
            Assert.Less(moved, 1.1f, "Pero despacio");

            var pickup = Object.FindAnyObjectByType<NetworkPickup>();
            yield return TeleportLocal(pickup.transform.position + new Vector3(0f, 0.05f, -0.6f));
            Assert.AreEqual(InteractionResult.NotAllowed, pickup.ServerTryInteract(LocalClientId));
            Assert.IsNull(player.GetComponent<PlayerInteractor>().Target);
        }

        [UnityTest]
        public IEnumerator ATeammateRevivesByStayingClose()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -14f));
            var other = SpawnOther(new Vector3(0f, 0.05f, -12.8f));
            var revive = other.GetComponent<PlayerRevive>();
            yield return Frames(3);
            Assert.AreNotEqual(InteractionResult.Ok, revive.ServerTryInteract(LocalClientId), "En pie no hace falta");
            Assert.IsFalse(revive.IsAvailable);

            Assert.IsTrue(other.ServerHit(Vector3.zero));
            yield return Frames(3);
            player.transform.rotation = Quaternion.identity;
            player.GetComponent<PlayerInputReader>().Simulated = new PlayerInputFrame { Look = new Vector2(0f, -38f / motor.Settings.LookSensitivity) };
            yield return null;
            player.GetComponent<PlayerInputReader>().Simulated = default(PlayerInputFrame);
            yield return Frames(3);
            Assert.AreEqual(revive, player.GetComponent<PlayerInteractor>().Target, "Se le puede apuntar en el suelo");

            Assert.AreEqual(InteractionResult.Ok, revive.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(other.Settings.ReviveSeconds * 0.5f);
            Assert.IsTrue(other.IsBeingRevived);
            Assert.That(other.ReviveProgress, Is.InRange(0.3f, 0.7f));

            yield return TeleportLocal(new Vector3(0f, 0.05f, -20f));
            yield return Frames(3);
            Assert.IsFalse(other.IsBeingRevived, "Alejarse lo interrumpe");
            Assert.Zero(other.ReviveProgress);

            yield return TeleportLocal(new Vector3(0f, 0.05f, -14f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, revive.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(other.Settings.ReviveSeconds + 0.3f);
            Assert.IsFalse(other.IsDowned);
            Assert.IsFalse(other.CanBeHunted, "Unos segundos a salvo al levantarse");
            Assert.IsFalse(other.ServerHit(Vector3.zero));
        }

        [UnityTest]
        public IEnumerator FallingDropsTheFuseButKeepsTheRest()
        {
            yield return WaitGrounded();
            var bag = player.GetComponent<PlayerInventory>();
            bag.ServerTryAdd(4);
            Assert.IsTrue(bag.CarriesObjective);
            int pickups = Object.FindObjectsByType<NetworkPickup>().Length;
            Mine.ServerHit(Vector3.zero);
            yield return Frames(3);
            Assert.IsFalse(bag.CarriesObjective);
            Assert.AreEqual(pickups + 1, Object.FindObjectsByType<NetworkPickup>().Length);
            Assert.AreEqual(1, bag.CountOfKind(ItemKind.Flashlight));
        }
    }
}
