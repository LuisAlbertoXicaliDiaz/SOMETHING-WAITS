using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Hito 2: interacción validada por el host sobre la zona de puertas de Proto_NetworkTest.</summary>
    public class InteractionTests : HostSceneFixture
    {
        private static readonly Vector3 InFrontOfNormalDoor = new Vector3(-4f, 0.05f, 14.8f);
        private static readonly Vector3 InFrontOfLockedDoor = new Vector3(0f, 0.05f, 14.8f);
        private static readonly Vector3 InFrontOfPoweredDoor = new Vector3(4f, 0.05f, 14.8f);
        private static readonly Vector3 InNormalDoorway = new Vector3(-4f, 0.05f, 16f);
        private static readonly Vector3 NextToGenerator = new Vector3(11.6f, 0.05f, 13f);
        private static readonly Vector3 InFrontOfSwitch = new Vector3(-8f, 0.05f, 14.8f);

        private readonly List<InteractionResult> rejections = new();

        [SetUp]
        public void Listen()
        {
            rejections.Clear();
            NetworkInteractable.LocalInteractionRejected += rejections.Add;
        }

        [TearDown]
        public void StopListening() => NetworkInteractable.LocalInteractionRejected -= rejections.Add;

        [UnityTest]
        public IEnumerator AimingAtDoorShowsPromptAndOpensThroughHost()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(InFrontOfNormalDoor);
            var door = Find<NetworkDoor>("Door_Normal");
            var interactor = player.GetComponent<PlayerInteractor>();

            Assert.AreSame(door, interactor.Target, "Al mirar la puerta se detecta como objetivo");
            Assert.AreEqual("Abrir puerta", interactor.Prompt);

            Assert.IsTrue(interactor.TryInteract());
            yield return Frames(3);
            Assert.IsTrue(door.IsOpen, "El host acepta la solicitud y la puerta queda abierta");
            CollectionAssert.IsEmpty(rejections);

            yield return new WaitForSeconds(1f); // termina de girar
            Assert.AreEqual("Cerrar puerta", door.GetPrompt());
        }

        [UnityTest]
        public IEnumerator HostRejectsRequestFromTooFar()
        {
            yield return WaitGrounded(); // en el punto de aparición, a más de 30 m
            var door = Find<NetworkDoor>("Door_Normal");

            door.RequestInteract();
            yield return Frames(3);

            Assert.IsFalse(door.IsOpen, "El host no aplica una interacción imposible");
            CollectionAssert.AreEqual(new[] { InteractionResult.TooFar }, rejections, "Se avisa al que lo pidió");
        }

        [UnityTest]
        public IEnumerator LockedDoorStaysClosed()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(InFrontOfLockedDoor);
            var door = Find<NetworkDoor>("Door_Locked");
            Assert.IsTrue(door.IsLocked);

            door.RequestInteract();
            yield return Frames(3);
            Assert.IsFalse(door.IsOpen);
            CollectionAssert.AreEqual(new[] { InteractionResult.Locked }, rejections);

            door.ServerSetLocked(false);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId), "Sin llave, se abre");
        }

        [UnityTest]
        public IEnumerator RepeatedRequestsWithinCooldownAreIgnored()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(InFrontOfNormalDoor);
            var door = Find<NetworkDoor>("Door_Normal");

            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId));
            Assert.AreEqual(InteractionResult.Busy, door.ServerTryInteract(LocalClientId));
            Assert.IsTrue(door.IsOpen, "Dos pulsaciones simultáneas no abren y cierran a la vez");
        }

        [UnityTest]
        public IEnumerator DoorDoesNotCloseOnPlayerInDoorway()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(InFrontOfNormalDoor);
            var door = Find<NetworkDoor>("Door_Normal");
            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(1f);

            yield return TeleportLocal(InNormalDoorway);
            Assert.AreEqual(InteractionResult.Blocked, door.ServerTryInteract(LocalClientId));
            Assert.IsTrue(door.IsOpen);

            yield return TeleportLocal(InFrontOfNormalDoor);
            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId));
            Assert.IsFalse(door.IsOpen);
        }

        [UnityTest]
        public IEnumerator GeneratorPowersDoorAfterStartup()
        {
            yield return WaitGrounded();
            var door = Find<NetworkDoor>("Door_Powered");
            var generator = Find<NetworkGenerator>("Generator");
            var lamp = Find<PoweredLights>("Lamp_PoweredDoor");

            yield return TeleportLocal(InFrontOfPoweredDoor);
            Assert.AreEqual(InteractionResult.NoPower, door.ServerTryInteract(LocalClientId));
            Assert.IsFalse(lamp.IsLit);

            yield return TeleportLocal(NextToGenerator);
            Assert.AreEqual(InteractionResult.Ok, generator.ServerTryInteract(LocalClientId));
            Assert.AreEqual(GeneratorState.Starting, generator.State);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(InteractionResult.Busy, generator.ServerTryInteract(LocalClientId), "Arrancando no se puede tocar");

            yield return new WaitForSeconds(generator.StartupSeconds);
            Assert.AreEqual(GeneratorState.Running, generator.State);
            Assert.IsTrue(lamp.IsLit, "La luz conectada al generador se enciende");

            yield return TeleportLocal(InFrontOfPoweredDoor);
            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId));
            Assert.IsTrue(door.IsOpen);
        }

        [UnityTest]
        public IEnumerator SwitchTogglesItsLamp()
        {
            yield return WaitGrounded();
            var sw = Find<NetworkSwitch>("Switch_Lights");
            var lamp = Find<PoweredLights>("Lamp_Switch");
            Assert.IsFalse(lamp.IsLit);

            yield return TeleportLocal(InFrontOfSwitch);
            Assert.AreEqual(InteractionResult.Ok, sw.ServerTryInteract(LocalClientId));
            yield return null;
            Assert.IsTrue(sw.IsOn);
            Assert.IsTrue(lamp.IsLit);

            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, sw.ServerTryInteract(LocalClientId));
            yield return null;
            Assert.IsFalse(lamp.IsLit);
        }
    }
}
