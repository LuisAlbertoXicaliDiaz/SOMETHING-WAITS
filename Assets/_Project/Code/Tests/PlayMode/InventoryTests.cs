using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Hito 3: inventario de 4 huecos validado por el host.</summary>
    public class InventoryTests : HostSceneFixture
    {
        private const int Flashlight = 1, Battery = 2, Key = 3, Fuse = 4; // ids del catálogo de prototipo (handoff 003)
        private const float PickupZ = -11.2f;

        private PlayerInventory inventory;
        private readonly List<InteractionResult> rejections = new();

        [UnitySetUp]
        public IEnumerator SetUpInventory()
        {
            inventory = player.GetComponent<PlayerInventory>();
            Assert.IsNotNull(inventory);
            rejections.Clear();
            NetworkInteractable.LocalInteractionRejected += rejections.Add;
            yield return WaitGrounded();
        }

        [TearDown]
        public void StopListening() => NetworkInteractable.LocalInteractionRejected -= rejections.Add;

        private IEnumerator GoTo(string pickupName)
        {
            var p = Find<NetworkPickup>(pickupName);
            yield return TeleportLocal(new Vector3(p.transform.position.x, 0.05f, PickupZ));
        }

        private int CountOf(int itemId)
        {
            int n = 0;
            for (int i = 0; i < inventory.Capacity; i++) if (inventory.GetItem(i) == itemId) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator PlayerStartsWithFlashlightAndSpareBattery()
        {
            // Handoff 003 §1.4: linterna y una batería de repuesto.
            Assert.AreEqual(4, inventory.Capacity);
            Assert.AreEqual(Flashlight, inventory.GetItem(0));
            Assert.AreEqual(Battery, inventory.GetItem(1));
            Assert.AreEqual(InventoryModel.Empty, inventory.GetItem(2));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PickingUpMovesItemToInventoryAndRemovesItFromWorld()
        {
            yield return GoTo("Pickup_Bateria_A");
            var pickup = Find<NetworkPickup>("Pickup_Bateria_A");
            Assert.AreEqual(Battery, pickup.ItemId);

            pickup.RequestInteract();
            yield return Frames(3);

            Assert.AreEqual(Battery, inventory.GetItem(2), "Va al primer hueco libre");
            Assert.IsFalse(pickup.IsSpawned, "El objeto deja de existir en la red");
            Assert.IsFalse(pickup.gameObject.activeInHierarchy, "y desaparece del suelo");
            CollectionAssert.IsEmpty(rejections);
        }

        /// <summary>Apunta la cámara del jugador local a un punto del mundo (solo en este fotograma).</summary>
        private Transform AimAt(Vector3 worldPoint)
        {
            var pivot = player.GetComponent<SomethingWaits.Players.PlayerCameraRig>().PlayerCamera.transform;
            pivot.rotation = Quaternion.LookRotation(worldPoint - pivot.position);
            return pivot;
        }

        [UnityTest]
        public IEnumerator FloorItemIsDetectedWhenAimingNearIt()
        {
            yield return GoTo("Pickup_Bateria_A");
            var pickup = Find<NetworkPickup>("Pickup_Bateria_A");
            var interactor = player.GetComponent<SomethingWaits.Players.PlayerInteractor>();
            Vector3 p = pickup.transform.position;

            // Justo encima, al lado (0.35 m) y algo más lejos (0.6 m): todo cuenta como apuntar al objeto.
            foreach (var offset in new[] { new Vector3(0f, 0.18f, 0f), new Vector3(0.35f, 0f, 0f), new Vector3(-0.6f, 0f, 0.1f), new Vector3(0f, 0f, 0.6f) })
            {
                AimAt(p + offset);
                Assert.AreSame(pickup, interactor.FindTarget(), $"Apuntando con desvío {offset}");
            }

            // Muy lejos del objeto (1.5 m) no se selecciona.
            AimAt(p + new Vector3(1.5f, 0f, 0f));
            Assert.AreNotSame(pickup, interactor.FindTarget());
        }

        [UnityTest]
        public IEnumerator AimAssistDoesNotSeeThroughWalls()
        {
            yield return GoTo("Pickup_Fusible_A");
            var pickup = Find<NetworkPickup>("Pickup_Fusible_A");
            var interactor = player.GetComponent<SomethingWaits.Players.PlayerInteractor>();

            // Muro bajo entre el jugador y el objeto, colocado solo para la prueba.
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = Vector3.Lerp(player.transform.position, pickup.transform.position, 0.5f) + Vector3.up * 0.5f;
            wall.transform.localScale = new Vector3(2f, 1.2f, 0.2f);
            Physics.SyncTransforms();
            AimAt(pickup.transform.position + new Vector3(0.4f, 0f, 0f));
            Assert.IsNull(interactor.FindTarget(), "Con una pared delante no se detecta el objeto");
            Object.Destroy(wall);
        }

        [UnityTest]
        public IEnumerator SimultaneousRequestsDoNotDuplicate()
        {
            yield return GoTo("Pickup_Fusible_A");
            var pickup = Find<NetworkPickup>("Pickup_Fusible_A");

            var first = pickup.ServerTryInteract(LocalClientId);
            var second = pickup.ServerTryInteract(LocalClientId);
            yield return Frames(2);

            Assert.AreEqual(InteractionResult.Ok, first);
            Assert.AreNotEqual(InteractionResult.Ok, second);
            Assert.AreEqual(1, CountOf(Fuse), "Un objeto nunca acaba dos veces en el inventario");
        }

        [UnityTest]
        public IEnumerator FullInventoryRejectsFifthItem()
        {
            // Ya lleva linterna y batería: caben dos más.
            foreach (var name in new[] { "Pickup_Llave", "Pickup_Fusible_A" })
            {
                yield return GoTo(name);
                Assert.AreEqual(InteractionResult.Ok, Find<NetworkPickup>(name).ServerTryInteract(LocalClientId), name);
                yield return null;
            }
            Assert.IsTrue(inventory.IsFull);

            yield return GoTo("Pickup_Fusible_B");
            var fifth = Find<NetworkPickup>("Pickup_Fusible_B");
            fifth.RequestInteract();
            yield return Frames(3);

            Assert.IsTrue(fifth != null && fifth.IsSpawned, "El objeto que no cabe sigue en el suelo");
            CollectionAssert.AreEqual(new[] { InteractionResult.InventoryFull }, rejections);
        }

        [UnityTest]
        public IEnumerator DroppingCreatesPickupThatCanBeTakenAgain()
        {
            yield return GoTo("Pickup_Fusible_B");
            Find<NetworkPickup>("Pickup_Fusible_B").ServerTryInteract(LocalClientId);
            yield return Frames(2);
            Assert.AreEqual(Fuse, inventory.GetItem(2));

            inventory.Select(2);
            inventory.RequestDrop(2);
            yield return Frames(3);

            Assert.AreEqual(InventoryModel.Empty, inventory.GetItem(2), "El hueco queda vacío");
            var dropped = Object.FindObjectsByType<NetworkPickup>(FindObjectsSortMode.None)
                .Where(p => p.IsSpawned && p.ItemId == Fuse && p.name != "Pickup_Fusible_A")
                .OrderBy(p => Vector3.Distance(p.transform.position, player.transform.position))
                .FirstOrDefault();
            Assert.IsNotNull(dropped, "Aparece un objeto de red con el mismo fusible");
            Assert.Less(Vector3.Distance(dropped.transform.position, player.transform.position), 1.5f, "Cae delante del jugador");
            Assert.Less(Mathf.Abs(dropped.transform.position.y), 0.05f, "Cae al suelo");

            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, dropped.ServerTryInteract(LocalClientId));
            yield return Frames(2);
            Assert.AreEqual(1, CountOf(Fuse));
        }

        [UnityTest]
        public IEnumerator RedKeyOpensLockedDoorAndIsConsumed()
        {
            yield return GoTo("Pickup_Llave");
            Find<NetworkPickup>("Pickup_Llave").ServerTryInteract(LocalClientId);
            yield return Frames(2);
            Assert.AreEqual(1, CountOf(Key));

            yield return TeleportLocal(new Vector3(0f, 0.05f, 14.8f));
            var door = Find<NetworkDoor>("Door_Locked");
            Assert.IsTrue(door.IsLocked);

            door.RequestInteract();
            yield return Frames(3);

            Assert.IsFalse(door.IsLocked, "La llave abre la cerradura");
            Assert.IsTrue(door.IsOpen, "y la puerta se abre en la misma acción");
            Assert.AreEqual(0, CountOf(Key), "La llave se gasta");
            CollectionAssert.IsEmpty(rejections);
        }

        [UnityTest]
        public IEnumerator ClientsCannotWriteAuthoritativeState()
        {
            // Criterio 12: todo estado replicado lo escribe solo el host, salvo el agachado y los saltos del propio jugador
            // y la inclinación de su mirada (movimiento con autoridad del propietario, propuesta T-22).
            var allowedOwnerWrite = new HashSet<string> { "PlayerMotor.crouching", "PlayerMotor.aimPitch", "PlayerMotor.leaps", "PlayerInventory.aiming" };
            var checkedFields = new List<string>();

            foreach (var behaviour in Object.FindObjectsByType<NetworkBehaviour>(FindObjectsSortMode.None))
            {
                for (var type = behaviour.GetType(); type != null && type != typeof(NetworkBehaviour); type = type.BaseType)
                {
                    foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    {
                        if (!typeof(NetworkVariableBase).IsAssignableFrom(field.FieldType)) continue;
                        var variable = (NetworkVariableBase)field.GetValue(behaviour);
                        string id = $"{type.Name}.{field.Name}";
                        checkedFields.Add(id);
                        if (allowedOwnerWrite.Contains(id)) continue;
                        Assert.AreEqual(NetworkVariableWritePermission.Server, variable.WritePerm, $"{id} debe escribirlo solo el host");
                    }
                }
            }

            CollectionAssert.IsSupersetOf(checkedFields.Distinct().ToList(), new[]
            {
                "PlayerInventory.slots", "PlayerInventory.heldSlot", "NetworkPickup.itemId", "NetworkDoor.isOpen", "NetworkDoor.isLocked",
                "NetworkSwitch.isOn", "NetworkGenerator.state", "PlayerFlashlight.isOn", "PlayerFlashlight.charge",
                "PlayerFlashlight.equipped", "PlayerFlashlight.rechargeRemaining", "NetworkDoor.movedSlowly",
            });
            yield return null;
        }
    }
}
