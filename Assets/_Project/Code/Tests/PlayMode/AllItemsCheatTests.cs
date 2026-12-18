using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.DebugTools;
using SomethingWaits.Inventory;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>F4 de prueba (2026-12-15): uno de cada objeto delante del host, en el suelo y a su alcance.</summary>
    public class AllItemsCheatTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator EveryItemAppearsOnTheFloorWithinReach()
        {
            yield return WaitGrounded();
            // Junto a la pared del pasillo (hay un banco): algunos tienen que acortar o quedan encima.
            yield return TeleportLocal(new Vector3(1.2f, 0.05f, -10f));
            var inventory = player.GetComponent<PlayerInventory>();
            Vector3 feet = player.transform.position;
            var before = Object.FindObjectsByType<NetworkPickup>().Where(p => p.IsSpawned).ToHashSet();
            int made = AllItemsCheat.ServerSpawnAll(inventory);
            yield return Frames(3);
            Assert.AreEqual(inventory.Catalog.Count, made, "Uno de cada objeto del catálogo");
            var fresh = Object.FindObjectsByType<NetworkPickup>().Where(p => p.IsSpawned && !before.Contains(p)).ToArray();
            Assert.AreEqual(made, fresh.Length);
            CollectionAssert.AreEquivalent(Enumerable.Range(1, inventory.Catalog.Count), fresh.Select(p => p.ItemId), "Todos distintos");
            foreach (var p in fresh)
            {
                Vector3 at = p.transform.position;
                Assert.Less(Vector3.Distance(new Vector3(at.x, 0f, at.z), new Vector3(feet.x, 0f, feet.z)), AllItemsCheat.Radius + 0.05f, $"{p.Item.DisplayName} al alcance");
                Assert.Less(at.x, 2f, $"{p.Item.DisplayName} no atraviesa la pared");
                Assert.That(at.y, Is.InRange(-0.1f, 1.2f), $"{p.Item.DisplayName} en el suelo o sobre un mueble");
                bool outlined = false;
                foreach (var r in p.GetComponentsInChildren<MeshRenderer>()) outlined |= r.name == "Contorno";
                Assert.IsTrue(outlined, $"{p.Item.DisplayName} con contorno");
            }
        }
    }
}
