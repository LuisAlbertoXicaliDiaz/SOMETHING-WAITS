using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Subir y bajar andando de verdad, y la llave de dirección.</summary>
    public class UpperFloorTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private IEnumerator Walk(bool sprint, params Vector3[] route)
        {
            var input = player.GetComponent<PlayerInputReader>();
            foreach (var to in route)
            {
                float end = Time.time + 9f;
                while (true)
                {
                    Vector3 flat = to - player.transform.position;
                    flat.y = 0f;
                    if (flat.magnitude < 0.3f) break;
                    Assert.Less(Time.time, end, $"Se atasca en {player.transform.position} camino de {to}");
                    player.transform.rotation = Quaternion.LookRotation(flat);
                    input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = sprint };
                    yield return null;
                }
            }
            input.Simulated = null;
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTest]
        public IEnumerator BothStairsCanBeClimbedAndDescended()
        {
            yield return WaitGrounded();
            var guard = player.GetComponent<ServerMovementGuard>();
            int violations = guard.Violations;
            foreach (var corner in new[] { new Vector3(6.15f, 0f, -23.85f), new Vector3(30.15f, 0f, 0.15f) })
            {
                Vector3 foot = corner + new Vector3(1.4f, 0.05f, 1.6f), turn1 = corner + new Vector3(1.4f, 2f, 7.6f), turn2 = corner + new Vector3(4.3f, 2f, 7.6f), top = corner + new Vector3(4.3f, 4f, 1.6f);
                yield return TeleportLocal(foot);
                yield return Walk(false, turn1, turn2, top);
                Assert.AreEqual(4f, player.transform.position.y, 0.15f, "Llega arriba");
                yield return Walk(true, turn2, turn1, foot);
                Assert.AreEqual(0f, player.transform.position.y, 0.15f, "Y vuelve abajo");
            }
            Assert.AreEqual(violations, guard.Violations, "Las escaleras no son movimiento ilegal");
        }

        [UnityTest]
        public IEnumerator TheSameKeyOpensBothRedDoorsAndIsKept()
        {
            yield return WaitGrounded();
            var bag = player.GetComponent<PlayerInventory>();
            var office = Find<NetworkDoor>("Puerta_Alta_Direccion");
            yield return TeleportLocal(new Vector3(26f, 4.05f, 1.8f));
            Assert.AreEqual(InteractionResult.Locked, office.ServerTryInteract(LocalClientId));
            int key = Enumerable.Range(1, 8).First(id => bag.Catalog.Get(id) != null && bag.Catalog.Get(id).Kind == ItemKind.Key);
            bag.ServerTryAdd(key);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, office.ServerTryInteract(LocalClientId));
            Assert.IsTrue(office.IsOpen);
            Assert.IsTrue(bag.ServerHas(key), "No se gasta");
            yield return TeleportLocal(new Vector3(9f, 0.05f, -3.2f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, Find<NetworkDoor>("Puerta_D-E_Llave").ServerTryInteract(LocalClientId));
        }
    }

    /// <summary>Reparto al azar: cada partida es distinta y siempre se puede terminar.</summary>
    public class ItemScatterSceneTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override bool ScatterEnabled => true;

        private static string Zone(ItemScatter scatter, NetworkPickup item) => scatter.Spots.First(s => Vector3.Distance(s.Position, item.transform.position) < 0.01f).Zone;

        [UnityTest]
        public IEnumerator ItemsAreSomewhereElseAndInDifferentZones()
        {
            yield return WaitGrounded();
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            Assert.AreEqual(5, scatter.Items.Count);
            Assert.AreEqual(5, scatter.Items.Select(i => Zone(scatter, i)).Distinct().Count());
            foreach (var i in scatter.Items) Assert.IsTrue(i.IsSpawned);
        }

        /// <summary>El fusible es lo que trae la energía y la llave abre lo cerrado: ningún sitio sin llave puede exigir ninguna de las dos.</summary>
        [UnityTest]
        public IEnumerator EveryUnlockedSpotIsReachableWithoutPowerOrKey()
        {
            yield return WaitGrounded();
            yield return new WaitForSeconds(0.5f); // las puertas cerradas con llave o sin energía recortan la navegación
            Vector3 hall = new Vector3(0f, 0f, 4f);
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(hall, out var from, 1f, UnityEngine.AI.NavMesh.AllAreas));
            Assert.IsFalse(Reaches(new Vector3(0f, 0f, 20f)), "Contención exige energía");
            Assert.IsFalse(Reaches(new Vector3(25f, 4f, 5.4f)), "Dirección exige la llave");
            var bad = new List<string>();
            // Desde ese mismo sitio de pie, la prueba siguiente comprueba que el objeto se coge.
            foreach (var spot in Object.FindAnyObjectByType<ItemScatter>().Spots.Where(s => !s.Locked))
                if (!Reaches(new Vector3(spot.Position.x, spot.Position.y > 3.5f ? 4f : 0f, spot.Position.z))) bad.Add($"{spot.Zone} {spot.Position}");

            bool Reaches(Vector3 to)
            {
                var path = new UnityEngine.AI.NavMeshPath();
                return UnityEngine.AI.NavMesh.SamplePosition(to, out var stand, 1.2f, UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.CalculatePath(from.position, stand.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
            }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [UnityTest]
        public IEnumerator EverySpotIsSolidAndCanBePickedUpStandingNextToIt()
        {
            yield return WaitGrounded();
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            Assert.Greater(scatter.Spots.Count, 90);
            Assert.GreaterOrEqual(scatter.Spots.Select(s => s.Zone).Distinct().Count(), 16);
            var item = scatter.Items.First(i => i.InitialKind == ItemKind.Objective);
            var interactor = player.GetComponent<PlayerInteractor>();
            var eyes = (Transform)typeof(PlayerInteractor).GetField("viewPoint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(interactor);
            // Los demás, fuera: el reparto es al azar y podrían ocupar el sitio que se prueba.
            foreach (var other in scatter.Items) if (other != item) other.transform.position = new Vector3(0f, -50f, 0f);
            var bad = new List<string>();
            foreach (var spot in scatter.Spots)
            {
                item.transform.position = spot.Position;
                float floor = spot.Position.y > 3.5f ? 4f : 0f;
                Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(new Vector3(spot.Position.x, floor, spot.Position.z), out var stand, 1.2f, UnityEngine.AI.NavMesh.AllAreas));
                yield return TeleportLocal(stand.position + Vector3.up * 0.05f);
                Physics.SyncTransforms();
                // Con mirar al objeto debe bastar, también si está sobre un mueble cuya colisión es más alta.
                bool found = false;
                foreach (float lift in new[] { 0.10f, 0.22f })
                {
                    eyes.rotation = Quaternion.LookRotation(spot.Position + Vector3.up * lift - eyes.position);
                    found |= interactor.FindTarget() == item;
                }
                if (!found) bad.Add($"{spot.Zone} {spot.Position} desde {eyes.position} -> {interactor.FindTarget()}");
            }
            Assert.IsEmpty(bad, $"{bad.Count} sitios no se alcanzan: {string.Join("; ", bad)}");
        }
    }
}
