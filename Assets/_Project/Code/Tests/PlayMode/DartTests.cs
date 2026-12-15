using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Lanzadardos de un dardo: criatura quieta 10 s, jugador sin moverse 15 s (petición del usuario, 2026-12-14).</summary>
    public class DartTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private int GiveGun(out PlayerInventory bag)
        {
            var inv = player.GetComponent<PlayerInventory>();
            bag = inv;
            int id = Enumerable.Range(1, inv.Catalog.Count).First(i => inv.Catalog.Get(i).Kind == ItemKind.DartGun);
            Assert.GreaterOrEqual(bag.ServerTryAdd(id), 0);
            for (int s = 0; s < 4; s++) if (bag.GetItem(s) == id) return s;
            Assert.Fail("No está en el inventario");
            return -1;
        }

        private Vector3 Aim(Vector3 at) => (at - player.GetComponent<PlayerCameraRig>().PlayerCamera.transform.position).normalized;

        [UnityTest]
        public IEnumerator ADartStopsTheCreatureForTenSeconds()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -2f));
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, 5f), 3);
            yield return Frames(10);
            int slot = GiveGun(out var bag);
            int gun = bag.GetItem(slot);
            Assert.AreEqual(ItemUseResult.DartHit, bag.ServerFireDart(slot, Aim(agent.transform.position + Vector3.up * 0.6f)));
            Assert.IsFalse(bag.GetItem(slot) == gun, "Un solo dardo: el lanzadardos se gasta");
            Assert.IsTrue(agent.IsDarted);
            Vector3 at = agent.transform.position;
            StimulusService.TryEmit(StimulusType.StructureHit, player.transform.position, LocalClientId);
            yield return new WaitForSeconds(9.3f);
            Assert.IsTrue(agent.IsDarted, "A los 9 s sigue dormida");
            Assert.Less(Vector3.Distance(at, agent.transform.position), 0.3f, "Y no se ha movido");
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned, "Ni ha atacado");
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(agent.IsDarted, "A los 10 s despierta");
        }

        [UnityTest]
        public IEnumerator ADartKeepsAPlayerStillForFifteenSeconds()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -2f));
            var other = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.05f, 2f), Quaternion.identity);
            other.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            yield return Frames(10);
            int slot = GiveGun(out var bag);
            Assert.AreEqual(ItemUseResult.DartHit, bag.ServerFireDart(slot, Aim(other.transform.position + Vector3.up * 1.1f)));
            var hit = other.GetComponent<PlayerVitals>();
            Assert.IsTrue(hit.IsDarted);
            Assert.AreEqual(15f, hit.DartedSeconds, 0.5f);

            // El mismo efecto en uno mismo: no se mueve aunque empuje hacia delante.
            var me = player.GetComponent<PlayerVitals>();
            Assert.IsTrue(me.ServerDart(DartSettings.Or(null)));
            yield return null;
            Vector3 start = player.transform.position;
            var input = player.GetComponent<PlayerInputReader>();
            input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
            yield return new WaitForSeconds(1.5f);
            input.Simulated = null;
            Assert.Less(Vector3.Distance(start, player.transform.position), 0.1f, "Dormido no anda");
            other.GetComponent<NetworkObject>().Despawn();
        }

        [UnityTest]
        public IEnumerator AMissIsSpentToo()
        {
            yield return WaitGrounded();
            int slot = GiveGun(out var bag);
            Assert.AreEqual(ItemUseResult.DartMissed, bag.ServerFireDart(slot, Vector3.down + Vector3.forward * 0.2f));
            Assert.AreEqual(InventoryModel.Empty, bag.GetItem(slot));
        }
    }
}
