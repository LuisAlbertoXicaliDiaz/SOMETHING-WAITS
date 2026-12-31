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
    /// <summary>Escopeta: la criatura queda aturdida al menos 10 s; el compañero cae sin perder vida y se levanta solo (usuario, 2026-12-30 y 31).</summary>
    public class ShotgunTests : HostSceneFixture
    {
        [TearDown] public void WallBack() => SomethingWaits.Creatures.Resident.ResidentWallBody.ForceOff = false;

        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private PlayerInventory bag;
        private int slot;

        private static int Id(PlayerInventory b, ItemKind kind) => Enumerable.Range(1, b.Catalog.Count).First(i => b.Catalog.Get(i).Kind == kind);

        private void GiveGun(int shells = 0)
        {
            bag = player.GetComponent<PlayerInventory>();
            slot = bag.ServerTryAdd(Id(bag, ItemKind.Shotgun));
            Assert.GreaterOrEqual(slot, 0);
            for (int i = 0; i < shells; i++) Assert.GreaterOrEqual(bag.ServerTryAdd(Id(bag, ItemKind.Shells)), 0);
            bag.Select(slot);
            Assert.AreEqual(slot, bag.ReplicatedSlot);
        }

        private Vector3 Aim(Vector3 at) => (at - player.GetComponent<PlayerCameraRig>().PlayerCamera.transform.position).normalized;

        private GameObject Mate(Vector3 at)
        {
            var other = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, at, Quaternion.Euler(0f, 180f, 0f));
            other.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            return other;
        }

        [UnityTest]
        public IEnumerator TheCreatureIsStunnedForTenSecondsWithoutADart()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -1f));
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, 3.5f), 3);
            yield return Frames(10);
            GiveGun();
            Assert.AreEqual(2, bag.RoundsIn(slot), "Se encuentra cargada");
            Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, Aim(agent.transform.position + Vector3.up * 0.6f)));
            Assert.AreEqual(1, bag.RoundsIn(slot));
            Assert.AreEqual(ItemKind.Shotgun, bag.Catalog.Get(bag.GetItem(slot)).Kind, "No se gasta");
            Assert.IsTrue(agent.IsDarted, "Aturdida");
            var pose = agent.GetComponent<CreatureBodyPose>();
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1f, pose.StunAmount, 0.01f, "Se ha venido abajo");
            Assert.IsFalse(pose.DartShown, "Sin ningún dardo clavado");
            Vector3 at = agent.transform.position;
            yield return new WaitForSeconds(8.6f);
            Assert.IsTrue(agent.IsDarted, "A los 9,6 s sigue en el suelo");
            Assert.Less(Vector3.Distance(at, agent.transform.position), 0.3f);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(agent.IsDarted, "Y luego se rehace: no muere");
        }

        [UnityTest]
        public IEnumerator EveryCreatureCanBeStunned()
        {
            SomethingWaits.Creatures.Resident.ResidentWallBody.ForceOff = true;
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -1f));
            GiveGun();
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            foreach (var (id, name) in MatchSetup.Creatures)
            {
                var agent = spawner.ServerSpawn(new Vector3(0f, 0f, 2.6f), 3, id);
                yield return Frames(12);
                bag.ServerSetRounds(slot, 2);
                yield return new WaitForSeconds(0.5f);
                var body = agent.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger).Select(c => c.bounds.center).DefaultIfEmpty(agent.transform.position + Vector3.up * 0.8f).First();
                bag.ServerFireShotgun(slot, Aim(body));
                Assert.IsTrue(agent.IsDarted, name + " queda aturdida");
                agent.GetComponent<NetworkObject>().Despawn();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AMateFallsUnhurtDropsWhatItHeldAndStandsUp()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -1f));
            var other = Mate(new Vector3(0f, 0.05f, 1.5f));
            yield return Frames(10);
            var its = other.GetComponent<PlayerInventory>();
            int fuse = Id(its, ItemKind.Objective), at = its.ServerTryAdd(fuse);
            its.ServerSelect(at);
            GiveGun();
            Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, Aim(other.transform.position + Vector3.up * 1.1f)));
            var hit = other.GetComponent<PlayerVitals>();
            Assert.IsTrue(hit.IsKnocked);
            Assert.IsTrue(hit.IsDarted, "En el suelo no puede hacer nada");
            Assert.Zero(hit.DartedSeconds, "Pero no está dormido");
            Assert.IsFalse(hit.IsDowned, "Ni herido");
            Assert.AreEqual(InventoryModel.Empty, its.GetItem(at), "Se le cae lo que llevaba en la mano");
            Assert.IsTrue(hit.TryGetKnock(out _, out _, out Vector3 push) && push.z > 3f, "Sale despedido hacia atrás");
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsKnocked, "Quien dispara, no");
            yield return new WaitForSeconds(1.2f);
            var body = other.GetComponentInChildren<CharacterAnimator>();
            Assert.Greater(body.Knocked, 0.95f, "Se le ve caído");
            Transform head = other.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
            Assert.Less(head.position.y - other.transform.position.y, 0.55f, "Tendido en el suelo");
            Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, Aim(other.transform.position + Vector3.up * 0.4f)));
            Assert.IsTrue(hit.TryGetKnock(out float elapsed, out _, out _) && elapsed > 1f, "En el suelo no se le vuelve a tirar");
            yield return new WaitForSeconds(2.1f);
            Assert.IsFalse(hit.IsKnocked, "A los 3 s, de pie");
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(head.position.y - other.transform.position.y, 1.2f);
            Assert.IsFalse(hit.ServerKnock(player.transform.position, bag.ShotgunConfig), "Unos segundos sin que se le pueda volver a tirar");
            other.GetComponent<NetworkObject>().Despawn();
        }

        [UnityTest]
        public IEnumerator TheOneWhoFallsSlidesAndTheHostDoesNotCorrectIt()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -1f));
            var me = player.GetComponent<PlayerVitals>();
            var guard = player.GetComponent<ServerMovementGuard>();
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera.transform;
            float stand = cam.position.y;
            int before = guard.Violations;
            Vector3 start = player.transform.position;
            Assert.IsTrue(me.ServerKnock(start - Vector3.forward, ShotgunSettings.Or(null)));
            yield return new WaitForSeconds(1.2f);
            float slid = player.transform.position.z - start.z;
            Assert.Greater(slid, 0.8f, "Sale despedido");
            Assert.Less(slid, 3f, "Pero no cruza la sala");
            Assert.Less(cam.position.y, stand - 0.6f, "Ve desde el suelo");
            yield return new WaitForSeconds(2.6f);
            Assert.AreEqual(stand, cam.position.y, 0.12f, "Y vuelve a estar de pie");
            Assert.AreEqual(before, guard.Violations, "El host lo da por bueno");
        }

        [UnityTest]
        public IEnumerator WallsAndDistanceStopIt()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -4f));
            var far = Mate(new Vector3(0f, 0.05f, 4f));
            yield return Frames(10);
            GiveGun();
            bag.ServerFireShotgun(slot, Aim(far.transform.position + Vector3.up * 1.1f));
            Assert.IsFalse(far.GetComponent<PlayerVitals>().IsKnocked, "A 8 m no llega");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, -2.6f), Quaternion.identity);
            wall.transform.localScale = new Vector3(6f, 3f, 0.1f);
            var near = Mate(new Vector3(0f, 0.05f, -1.5f));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, Aim(near.transform.position + Vector3.up * 1.1f)));
            Assert.IsFalse(near.GetComponent<PlayerVitals>().IsKnocked, "Ni atraviesa paredes");
            Object.Destroy(wall);
        }

        [UnityTest]
        public IEnumerator ReloadingSpendsAPairAndTakesItsTime()
        {
            yield return WaitGrounded();
            GiveGun(shells: 1);
            Vector3 up = new Vector3(0f, 0.9f, 0.4f).normalized;
            Assert.AreEqual(ItemUseResult.ShotgunStillLoaded, bag.ServerReloadShotgun());
            Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, up));
            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireShotgun(slot, up), "Entre los dos disparos pasa un momento");
            yield return new WaitForSeconds(0.55f);
            Assert.AreEqual(ItemUseResult.ShotgunStillLoaded, bag.ServerReloadShotgun(), "Con uno dentro no se tira");
            Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, up));
            yield return new WaitForSeconds(0.55f);
            Assert.AreEqual(ItemUseResult.ShotgunEmpty, bag.ServerFireShotgun(slot, up));
            Assert.AreEqual(1, bag.CountOfKind(ItemKind.Shells));
            Assert.AreEqual(ItemUseResult.ShotgunReloaded, bag.ServerReloadShotgun());
            Assert.Zero(bag.CountOfKind(ItemKind.Shells));
            var gun = player.GetComponent<HeldItemVisuals>();
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(1f, gun.Gun.Opened, 0.01f, "Se abre");
            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireShotgun(slot, up), "Abierta no dispara");
            Assert.AreEqual(2, Object.FindObjectsByType<SpentShell>().Length, "Saltan las dos vainas gastadas");
            yield return new WaitForSeconds(1.5f);
            Assert.Zero(gun.Gun.Opened);
            Assert.AreEqual(2, bag.RoundsIn(slot));
            Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, up));
            yield return new WaitForSeconds(0.55f);
            bag.ServerFireShotgun(slot, up);
            Assert.AreEqual(ItemUseResult.ShotgunNoShells, bag.ServerReloadShotgun());
        }

        [UnityTest]
        public IEnumerator TheRoundsGoWithTheGun()
        {
            yield return WaitGrounded();
            GiveGun();
            bag.ServerFireShotgun(slot, Vector3.up + Vector3.forward * 0.3f);
            var pickup = bag.ServerDrop(slot);
            Assert.IsNotNull(pickup);
            yield return new WaitForSeconds(0.8f);
            pickup.ServerTryInteract(LocalClientId);
            int again = Enumerable.Range(0, 4).First(i => bag.Catalog.Get(bag.GetItem(i)) is { Kind: ItemKind.Shotgun });
            Assert.AreEqual(1, bag.RoundsIn(again), "Soltarla y cogerla no la recarga");
        }

        [UnityTest]
        public IEnumerator BadDirectionsAndHidingDoNotFire()
        {
            yield return WaitGrounded();
            GiveGun();
            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireShotgun(slot, new Vector3(float.NaN, 0f, 1f)));
            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireShotgun(slot + 1, Vector3.forward), "Solo la que lleva en la mano");
            var me = player.GetComponent<PlayerVitals>();
            Assert.IsTrue(me.ServerDart(DartSettings.Or(null)));
            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireShotgun(slot, Vector3.forward), "Dormido no dispara");
            Assert.AreEqual(2, bag.RoundsIn(slot));
        }
    }
}
