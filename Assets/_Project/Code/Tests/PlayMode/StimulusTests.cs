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
    /// <summary>Hito 5: estímulos de ruido procesados por el host.</summary>
    public class StimulusTests : HostSceneFixture
    {
        private static readonly Vector3 InFrontOfNormalDoor = new Vector3(-4f, 0.05f, 14.8f);
        private static readonly Vector3 NextToGenerator = new Vector3(11.6f, 0.05f, 13f);
        private static readonly Vector3 InFrontOfPanel = new Vector3(-12f, 0.05f, 14.8f);

        private readonly List<Stimulus> emitted = new();
        private StimulusService service;

        [UnitySetUp]
        public IEnumerator SetUpStimuli()
        {
            service = StimulusService.Instance;
            Assert.IsNotNull(service, "La escena de prueba debe tener un StimulusService");
            emitted.Clear();
            StimulusService.Emitted += emitted.Add;
            yield return WaitGrounded();
            emitted.Clear(); // los pasos del aterrizaje no cuentan
        }

        [TearDown]
        public void StopListening()
        {
            StimulusService.Emitted -= emitted.Add;
            if (motor != null) motor.enabled = true;
        }

        private Stimulus Single(StimulusType type)
        {
            var found = emitted.FindAll(s => s.Type == type);
            Assert.AreEqual(1, found.Count, $"Un estímulo {type}. Emitidos: {string.Join(", ", emitted)}");
            return found[0];
        }

        [UnityTest]
        public IEnumerator DoorOpenedNormallyIsFastAndAttributed()
        {
            yield return TeleportLocal(InFrontOfNormalDoor);
            emitted.Clear();
            var door = Find<NetworkDoor>("Door_Normal");
            door.ServerTryInteract(LocalClientId);
            yield return Frames(2);

            var s = Single(StimulusType.DoorFast);
            Assert.AreEqual(20f, s.Intensity);
            Assert.AreEqual(LocalClientId, s.SourceClientId, "Se registra el jugador responsable");
            Assert.Less(Vector3.Distance(s.Position, door.DoorwayCenter), 0.01f, "Origen en la puerta");
            Assert.IsFalse(door.MovedSlowly);
        }

        [UnityTest]
        public IEnumerator DoorOpenedWhileCrouchedIsSlowAndQuieter()
        {
            yield return TeleportLocal(InFrontOfNormalDoor);
            motor.enabled = false;
            for (int i = 0; i < 10; i++) motor.Simulate(new PlayerInputFrame { CrouchHeld = true }, Dt);
            Assert.IsTrue(motor.IsCrouching);
            emitted.Clear();

            var door = Find<NetworkDoor>("Door_Normal");
            door.ServerTryInteract(LocalClientId);
            yield return Frames(2);

            Assert.AreEqual(8f, Single(StimulusType.DoorSlow).Intensity);
            Assert.IsTrue(door.MovedSlowly, "La puerta gira despacio");
            Assert.AreEqual(0, emitted.FindAll(s => s.Type == StimulusType.DoorFast).Count);
        }

        [UnityTest]
        public IEnumerator PickingUpAndDroppingProduceStimuli()
        {
            var pickup = Find<NetworkPickup>("Pickup_Llave");
            yield return TeleportLocal(pickup.transform.position + new Vector3(0f, 0f, -1f));
            emitted.Clear();
            pickup.ServerTryInteract(LocalClientId);
            yield return Frames(2);
            var s = Single(StimulusType.PickupItem);
            Assert.AreEqual(5f, s.Intensity);
            Assert.AreEqual(LocalClientId, s.SourceClientId);

            var inventory = player.GetComponent<PlayerInventory>();
            inventory.RequestDrop(2);
            yield return Frames(3);
            Assert.AreEqual(LocalClientId, Single(StimulusType.DropItem).SourceClientId);
        }

        [UnityTest]
        public IEnumerator StartingTheGeneratorIsMachinery()
        {
            yield return TeleportLocal(NextToGenerator);
            emitted.Clear();
            var generator = Find<NetworkGenerator>("Generator");
            generator.ServerTryInteract(LocalClientId);
            yield return Frames(2);
            Assert.AreEqual(45f, Single(StimulusType.Machinery).Intensity);
        }

        [UnityTest]
        public IEnumerator HittingThePanelIsStructureHit()
        {
            yield return TeleportLocal(InFrontOfPanel);
            emitted.Clear();
            var panel = Find<NetworkNoiseMaker>("Panel_Metalico");
            Assert.AreEqual("Golpear panel", panel.GetPrompt());
            panel.ServerTryInteract(LocalClientId);
            yield return Frames(2);
            Assert.AreEqual(35f, Single(StimulusType.StructureHit).Intensity);
            Assert.IsTrue(service.Log.TryGetLatest(out var latest), "Queda en el registro consultable");
            Assert.AreEqual(StimulusType.StructureHit, latest.Type);
        }

        [UnityTest]
        public IEnumerator FootstepsDependOnObservedMovement()
        {
            motor.enabled = false;

            yield return Move(new PlayerInputFrame(), 1f);
            Assert.AreEqual(0, emitted.Count, "Quieto no hace ruido");

            yield return Move(new PlayerInputFrame { Move = Vector2.up }, 2f);
            Assert.Greater(Count(StimulusType.Walk), 0, "Caminar emite pasos");

            emitted.Clear();
            yield return Move(new PlayerInputFrame { Move = Vector2.up, SprintHeld = true }, 2f);
            Assert.Greater(Count(StimulusType.Run), 0, "Correr emite pasos de carrera");

            emitted.Clear();
            yield return Move(new PlayerInputFrame { Move = Vector2.up, CrouchHeld = true }, 3f);
            Assert.Greater(Count(StimulusType.Crouch), 0, "Agachado emite pasos suaves");
            Assert.AreEqual(0, Count(StimulusType.Run));
            foreach (var s in emitted) Assert.AreEqual(LocalClientId, s.SourceClientId);
        }

        private int Count(StimulusType type) => emitted.FindAll(s => s.Type == type).Count;

        /// <summary>Mueve al jugador en círculo (para no chocar) con frames reales: el host observa la posición.</summary>
        private IEnumerator Move(PlayerInputFrame frame, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (frame.Move != Vector2.zero) frame.Look = new Vector2(600f * Time.deltaTime, 0f);
                motor.Simulate(frame, Time.deltaTime);
                yield return null;
            }
        }
    }
}
