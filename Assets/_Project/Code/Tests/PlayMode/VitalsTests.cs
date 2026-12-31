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

        /// <summary>F5 (usuario, 2026-12-31): al anfitrión no lo derriban; a los demás, sí; y se puede quitar.</summary>
        [UnityTest]
        public IEnumerator GodModeProtectsOnlyTheHostAndCanBeTurnedOff()
        {
            yield return WaitGrounded();
            var other = SpawnOther(new Vector3(0f, 0.05f, 3f));
            yield return Frames(3);
            var settings = UnityEngine.InputSystem.InputSystem.settings;
            var (background, editor) = (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode);
            settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keys = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            IEnumerator F5()
            {
                keys.MakeCurrent();
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.F5));
                yield return Frames(2);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return Frames(2);
            }
            try
            {
                yield return F5();
                Assert.IsTrue(PlayerVitals.GodMode);
                Assert.IsFalse(Mine.ServerHit(Vector3.zero));
                Assert.IsFalse(Mine.IsDowned);
                Assert.IsTrue(other.ServerHit(Vector3.zero), "Al invitado no lo protege");
                yield return F5();
                Assert.IsFalse(PlayerVitals.GodMode);
                Assert.IsTrue(Mine.ServerHit(Vector3.zero));
            }
            finally
            {
                PlayerVitals.GodMode = false;
                UnityEngine.InputSystem.InputSystem.RemoveDevice(keys);
                (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode) = (background, editor);
            }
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
            player.GetComponent<PlayerInputReader>().Simulated = new PlayerInputFrame { Look = new Vector2(0f, -38f / motor.LookSensitivity) };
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

        [UnityTest]
        public IEnumerator MovingWhileHelpingInterruptsIt()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -14f));
            var other = SpawnOther(new Vector3(0f, 0.05f, -12.8f));
            yield return Frames(3);
            other.ServerHit(Vector3.zero);
            yield return Frames(3);
            Assert.AreEqual(InteractionResult.Ok, other.GetComponent<PlayerRevive>().ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Busy, RetryAfterCooldown(other), "Una reanimación cada vez");
            yield return TeleportLocal(new Vector3(0.9f, 0.05f, -13.6f));
            yield return Frames(3);
            Assert.IsFalse(other.IsBeingRevived, "Sigue cerca, pero se ha movido");
            Assert.IsTrue(other.IsDowned);
        }

        private InteractionResult RetryAfterCooldown(PlayerVitals other) => other.GetComponent<PlayerRevive>().ServerTryInteract(LocalClientId);

        [UnityTest]
        public IEnumerator TheThirdCaptureIsPermanentAndDropsEverything()
        {
            yield return WaitGrounded();
            var other = SpawnOther(new Vector3(0f, 0.05f, -12.8f));
            yield return Frames(3);
            var bag = other.GetComponent<PlayerInventory>();
            bag.ServerTryAdd(3);
            int carried = bag.SlotCount();
            for (int i = 1; i <= other.Settings.RecoverableDowns; i++)
            {
                Assert.IsTrue(other.ServerHit(Vector3.zero));
                Assert.AreEqual(i, other.Downs);
                Assert.IsFalse(other.IsDead);
                other.ServerRecover();
                yield return new WaitForSeconds(other.Settings.ProtectedSeconds + 0.1f);
                Assert.IsTrue(other.CanBeHunted, "La protección dura lo justo");
            }
            Assert.IsTrue(other.IsLastChance);
            Assert.IsTrue(other.ServerHit(Vector3.zero));
            Assert.IsTrue(other.IsDead);
            Assert.IsFalse(other.CanWatch);
            yield return Frames(3);
            other.ServerRecover();
            Assert.IsTrue(other.IsDead, "No se vuelve");
            var revive = other.GetComponent<PlayerRevive>();
            Assert.IsFalse(revive.IsAvailable);
            yield return TeleportLocal(new Vector3(0f, 0.05f, -14f));
            Assert.AreNotEqual(InteractionResult.Ok, revive.ServerTryInteract(LocalClientId));
            for (int i = 0; i < carried; i++) Assert.AreEqual(InventoryModel.Empty, bag.GetItem(i), "Lo que llevaba queda para el resto");
        }

        [UnityTest]
        public IEnumerator WithoutHelpTheTimeRunsOut()
        {
            yield return WaitGrounded();
            var other = SpawnOther(new Vector3(0f, 0.05f, -12.8f));
            yield return Frames(3);
            other.ServerHit(Vector3.zero);
            Assert.AreEqual(other.Settings.BleedOutSeconds, other.BleedLeft);
            Time.timeScale = 20f;
            try
            {
                yield return new WaitForSeconds(other.Settings.BleedOutSeconds - 6f);
                Assert.IsFalse(other.IsDead);
                Assert.Less(other.BleedLeft, 8f);
                yield return new WaitForSeconds(8f);
            }
            finally { Time.timeScale = 1f; }
            Assert.IsTrue(other.IsDead);
        }

        [UnityTest]
        public IEnumerator TheDeadWatchTheLivingAndDoNothingElse()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -20f));
            var other = SpawnOther(new Vector3(0f, 0.05f, -8f));
            yield return Frames(3);
            for (int i = 0; i <= Mine.Settings.RecoverableDowns; i++)
            {
                if (i > 0) { Mine.ServerRecover(); yield return new WaitForSeconds(Mine.Settings.ProtectedSeconds + 0.1f); }
                Assert.IsTrue(Mine.ServerHit(Vector3.zero));
            }
            Assert.IsTrue(Mine.IsDead);
            var spectator = player.GetComponent<PlayerSpectator>();
            Assert.IsFalse(spectator.IsSpectating, "Primero ve su propio final");
            yield return new WaitForSeconds(3.3f);
            Assert.AreEqual(other, spectator.Watching);
            yield return new WaitForSeconds(0.5f);
            var seen = player.gameObject.AddComponent<LateProbe>();
            yield return Frames(3);
            Assert.Less(Vector3.Distance(seen.CameraAt, other.Eyes), 2.9f);
            // Fija: el compañero no se mueve, así que la imagen tampoco, aunque el cuerpo muerto mirase a otro lado.
            Vector3 still = seen.CameraAt;
            seen.WorstTurn = 0f;
            yield return new WaitForSeconds(1f);
            Assert.Less(seen.WorstTurn, 0.05f, "La cámara no tiembla");
            Assert.Less(Vector3.Distance(still, seen.CameraAt), 0.02f);
            Assert.Less(Vector3.Angle(seen.CameraTurn * Vector3.forward, other.Eyes - seen.CameraAt), 25f, "Y lo mira a él");
            Vector3 body = player.transform.position;
            player.GetComponent<PlayerInputReader>().Simulated = new PlayerInputFrame { Move = Vector2.up };
            yield return new WaitForSeconds(0.5f);
            player.GetComponent<PlayerInputReader>().Simulated = null;
            Assert.Less(Vector3.Distance(body, player.transform.position), 0.05f, "El cuerpo se queda");
            var pickup = Object.FindAnyObjectByType<NetworkPickup>();
            Assert.AreEqual(InteractionResult.NotAllowed, pickup.ServerTryInteract(LocalClientId));
        }

        [UnityTest]
        public IEnumerator ClickingNeverTouchesTheTorch()
        {
            yield return WaitGrounded();
            var bag = player.GetComponent<PlayerInventory>();
            var torch = player.GetComponent<PlayerFlashlight>();
            Assert.IsTrue(torch.IsEquipped);
            int slot = 0;
            while (bag.GetItem(slot) == InventoryModel.Empty) slot++;
            var used = bag.ServerUseSlot(slot);
            Assert.AreEqual(ItemUseResult.Nothing, used);
            Assert.IsNull(PlayerInventory.Describe(used), "Ni un aviso en pantalla");
            Assert.IsFalse(torch.IsOn);
            torch.RequestToggle();
            yield return Frames(3);
            Assert.IsTrue(torch.IsOn, "F sí");
            bag.ServerUseSlot(slot);
            yield return Frames(3);
            Assert.IsTrue(torch.IsOn);
            Assert.That(torch.Settings.DurationSeconds, Is.InRange(240f, 420f));
        }
    }
}
