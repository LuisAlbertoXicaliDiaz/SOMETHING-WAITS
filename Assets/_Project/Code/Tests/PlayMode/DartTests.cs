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
        [TearDown] public void WallBack() => SomethingWaits.Creatures.Resident.ResidentWallBody.ForceOff = false;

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
            var pose = agent.GetComponent<CreatureBodyPose>();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(agent.TryGetStun(out _, out float left, out _) && left > 8f, "Se ve aturdida en todos los equipos");
            Assert.AreEqual(1f, pose.StunAmount, 0.01f, "Se ha venido abajo");
            Assert.IsTrue(pose.DartShown, "Con el dardo clavado");
            Vector3 at = agent.transform.position;
            StimulusService.TryEmit(StimulusType.StructureHit, player.transform.position, LocalClientId);
            yield return new WaitForSeconds(8.3f);
            Assert.IsTrue(agent.IsDarted, "A los 9 s sigue dormida");
            Assert.Less(Vector3.Distance(at, agent.transform.position), 0.3f, "Y no se ha movido");
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned, "Ni ha atacado");
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(agent.IsDarted, "A los 10 s despierta");
            Assert.IsFalse(pose.DartShown, "Y el dardo se le ha caído");
        }

        /// <summary>Usuario, 2026-12-15: cada una se viene abajo a su manera, con el dardo clavado. Fotos en BuildLogs/Captures si hay gráficos.</summary>
        [UnityTest]
        public IEnumerator EveryCreatureCollapsesWithTheDartStuck()
        {
            // El de la pared solo recibe dardos con el cuerpo fuera (WallResidentTests).
            SomethingWaits.Creatures.Resident.ResidentWallBody.ForceOff = true;
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -2f));
            var settings = ScriptableObject.CreateInstance<DartSettings>();
            settings.CreatureSeconds = 3f;
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            Camera cam = null;
            RenderTexture rt = null;
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                cam = new GameObject("Foto").AddComponent<Camera>();
                cam.fieldOfView = 50f;
                rt = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam.targetTexture = rt;
                cam.enabled = false;
            }
            foreach (var (id, name) in MatchSetup.Creatures)
            {
                var agent = spawner.ServerSpawn(new Vector3(0f, 0f, 5f), 3, id);
                agent.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                yield return Frames(10);
                var pose = agent.GetComponent<CreatureBodyPose>();
                float before = pose.LastHeight;
                Assert.IsTrue(agent.ServerDart(settings), name);
                yield return new WaitForSeconds(1.4f);
                Assert.AreEqual(1f, pose.StunAmount, 0.01f, $"{name}: aturdida");
                Assert.IsTrue(pose.DartShown, $"{name}: con el dardo clavado");
                if (id == "trepador") Assert.Less(pose.LastHeight, 1.0f, $"{name}: cae del techo al suelo");
                // El Carnicero dobla sus propias patas: se compara con lo que medía antes del dardo.
                else if (id == MatchSetup.ForestOnly) Assert.Less(pose.LastHeight, before - 0.15f, $"{name}: cae sobre la tripa");
                else Assert.Greater(pose.LastLowered, 0.04f, $"{name}: se viene abajo respecto a su animación");
                if (cam != null)
                {
                    Vector3 c = agent.transform.position;
                    cam.transform.SetPositionAndRotation(c + new Vector3(1.6f, 1.5f, -2.4f), Quaternion.LookRotation(c + Vector3.up * 0.6f - (c + new Vector3(1.6f, 1.5f, -2.4f))));
                    var light = new GameObject("Luz").AddComponent<Light>();
                    light.type = LightType.Point;
                    light.range = 8f;
                    light.intensity = 6f;
                    light.transform.position = c + new Vector3(0.8f, 2f, -1.5f);
                    // La foto, con la postura ya puesta: después de la animación (en lote no hay WaitForEndOfFrame).
                    var late = cam.gameObject.AddComponent<RenderAfterPoses>();
                    string file = $"BuildLogs/Captures/aturdido_{id}.png";
                    late.Shot = () =>
                    {
                        cam.Render();
                        RenderTexture.active = rt;
                        var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                        shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                        RenderTexture.active = null;
                        System.IO.Directory.CreateDirectory("BuildLogs/Captures");
                        System.IO.File.WriteAllBytes(file, shot.EncodeToPNG());
                        Object.Destroy(shot);
                    };
                    yield return null;
                    yield return null;
                    Assert.IsNull(late.Shot, "Foto hecha");
                    Object.Destroy(late);
                    Object.Destroy(light.gameObject);
                }
                yield return new WaitForSeconds(2.2f);
                Assert.IsFalse(pose.DartShown, $"{name}: al rehacerse ya no lleva el dardo");
                agent.GetComponent<NetworkObject>().Despawn();
                yield return null;
            }
            if (cam != null) { Object.Destroy(cam.gameObject); rt.Release(); }
            Object.Destroy(settings);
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

        [UnityTest]
        public IEnumerator DartedPlayerCannotShootInteractOrCheatMove()
        {
            yield return WaitGrounded();
            var door = NetworkDoor.All.First(d => d.CreatureCanPass && !d.IsLocked);
            yield return TeleportLocal(door.DoorwayCenter - door.transform.forward * 1.1f);
            int slot = GiveGun(out var bag);
            int gun = bag.GetItem(slot);
            var me = player.GetComponent<PlayerVitals>();
            var guard = player.GetComponent<ServerMovementGuard>();
            Assert.IsTrue(me.ServerDart(DartSettings.Or(null)));
            yield return null;

            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireDart(slot, Vector3.forward), "Aturdido no puede disparar");
            Assert.AreEqual(gun, bag.GetItem(slot), "No gasta el arma si no puede disparar");
            Assert.AreEqual(InteractionResult.NotAllowed, door.ServerTryInteract(LocalClientId), "Aturdido no puede interactuar");

            int before = guard.Violations;
            player.transform.position += Vector3.forward * 2.5f;
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(guard.Violations, before, "El host debe corregir movimiento ilegal estando aturdido");
        }

        [UnityTest]
        public IEnumerator FireDartRejectsNaNAndHiding()
        {
            yield return WaitGrounded();
            int slot = GiveGun(out var bag);
            int gun = bag.GetItem(slot);

            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireDart(slot, new Vector3(float.NaN, 0f, 1f)));
            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireDart(slot, new Vector3(float.PositiveInfinity, 0f, 1f)));
            Assert.AreEqual(gun, bag.GetItem(slot), "Dirección inválida no gasta el arma");

            var spot = Object.FindAnyObjectByType<HidingSpot>();
            yield return TeleportLocal(spot.transform.position + spot.transform.forward * 1.1f);
            Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId));
            Assert.AreEqual(ItemUseResult.Nothing, bag.ServerFireDart(slot, Vector3.forward), "Escondido no puede disparar");
            Assert.AreEqual(gun, bag.GetItem(slot), "Escondido no gasta el arma");
        }
    }

    /// <summary>Hace la foto en LateUpdate, después de la animación de las criaturas y de sus posturas (orden 110).</summary>
    [DefaultExecutionOrder(500)]
    internal sealed class RenderAfterPoses : MonoBehaviour
    {
        public System.Action Shot;

        private void LateUpdate()
        {
            Shot?.Invoke();
            Shot = null;
        }
    }
}
