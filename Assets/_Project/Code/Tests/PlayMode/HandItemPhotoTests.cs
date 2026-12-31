using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Fotos (BuildLogs/Captures/mano) de todo lo que se lleva en la mano, de la escopeta en uso y de la caída. Solo con gráficos.</summary>
    public class HandItemPhotoTests : HostSceneFixture
    {
        private const string Folder = "BuildLogs/Captures/mano/";
        private RenderTexture target;
        private PlayerInventory bag;
        private Camera own, outside;

        [UnitySetUp]
        public IEnumerator SetUpPhotos()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            Directory.CreateDirectory(Folder);
            yield return WaitGrounded();
            bag = player.GetComponent<PlayerInventory>();
            target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            outside = new GameObject("Externa").AddComponent<Camera>();
            outside.fieldOfView = 36f;
            outside.enabled = false;
            outside.targetTexture = target;
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.9f;
            sun.transform.rotation = Quaternion.Euler(38f, 25f, 0f);
        }

        [TearDown]
        public void DropTarget()
        {
            if (own != null) own.targetTexture = null;
            if (target != null) target.Release();
        }

        private void Shoot(Camera cam, string name)
        {
            var was = cam.targetTexture;
            cam.targetTexture = target;
            AfterPose.Do(() =>
            {
                cam.Render();
                RenderTexture.active = target;
                var shot = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Folder + name + ".png", shot.EncodeToPNG());
                Object.Destroy(shot);
            });
        }

        private int Hold(PlayerInventory who, int id)
        {
            for (int i = 1; i < who.SlotCount(); i++) if (who.GetItem(i) != InventoryModel.Empty) who.ServerTryConsume(who.GetItem(i));
            int slot = who.ServerTryAdd(id);
            if (who == bag) who.Select(slot); else who.ServerSelect(slot);
            return slot;
        }

        private static int Id(PlayerInventory b, ItemKind kind) => Enumerable.Range(1, b.Catalog.Count).First(i => b.Catalog.Get(i).Kind == kind);

        [UnityTest, Timeout(240000)]
        public IEnumerator EverythingInTheHand()
        {
            player.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            yield return new WaitForSeconds(0.6f);
            Shoot(own, "propia_00_linterna");
            yield return Frames(2);
            for (int all = 2 * bag.Catalog.Count, n = 2; n <= all; n++)
            {
                // Dos vueltas: con la linterna en la otra mano y sin ella.
                int id = (n - 1) % bag.Catalog.Count + 1;
                if (id == 1) player.GetComponent<PlayerFlashlight>().ServerSetEquipped(false);
                if (id == 1) continue;
                if (bag.Catalog.Get(id).Kind is ItemKind.Battery or ItemKind.Decoy or ItemKind.Credential or ItemKind.VideoTape || bag.Catalog.Get(id).Kind == ItemKind.Key) continue;
                Hold(bag, id);
                yield return new WaitForSeconds(0.65f);
                Shoot(own, n > bag.Catalog.Count ? $"propia_sin_{id:00}" : $"propia_{id:00}");
                yield return Frames(2);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheShotgunInUse()
        {
            int gun = Id(bag, ItemKind.Shotgun), slot = Hold(bag, gun);
            var hand = player.GetComponent<HeldItemVisuals>();
            bag.ServerTryAdd(Id(bag, ItemKind.Shells));
            yield return new WaitForSeconds(0.7f);
            hand.AimForTests = true;
            yield return new WaitForSeconds(0.6f);
            Shoot(own, "uso_1_apuntar");
            yield return Frames(2);
            hand.AimForTests = false;
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, own.transform.forward));
                yield return null;
                Shoot(own, $"uso_2_disparo_{i}");
                yield return new WaitForSeconds(0.12f);
                Shoot(own, $"uso_3_humo_{i}");
                yield return new WaitForSeconds(0.5f);
            }
            for (int round = 0; round < 2; round++)
            {
                if (round == 1)
                {
                    player.GetComponent<PlayerFlashlight>().ServerUse();
                    bag.ServerTryAdd(Id(bag, ItemKind.Shells));
                    bag.ServerSetRounds(slot, 0);
                    yield return new WaitForSeconds(0.5f);
                }
                Assert.AreEqual(ItemUseResult.ShotgunReloaded, bag.ServerReloadShotgun());
                foreach (float at in new[] { 0.35f, 0.55f, 0.95f, 1.20f, 1.36f, 1.52f, 1.75f, 2.00f })
                {
                    while (hand.ReloadClock >= 0f && hand.ReloadClock < at) yield return null;
                    Shoot(own, $"recarga_{round}_{at * 100:000}");
                    yield return null;
                }
                yield return new WaitForSeconds(0.7f);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AMateWithItAndFalling()
        {
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + new Vector3(0f, 0f, 3f), Quaternion.Euler(0f, 180f, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            yield return Frames(20);
            var its = go.GetComponent<PlayerInventory>();
            int slot = Hold(its, Id(its, ItemKind.Shotgun));
            IEnumerator Both(string name)
            {
                foreach (var (view, from) in new[] { ("frente", new Vector3(0.7f, 1.45f, 2.7f)), ("lado", new Vector3(-2.7f, 1.35f, 0.5f)) })
                {
                    outside.transform.position = go.transform.TransformPoint(from);
                    outside.transform.LookAt(go.transform.position + Vector3.up * 0.95f);
                    Shoot(outside, $"{name}_{view}");
                    yield return Frames(2);
                }
            }
            foreach (PlayerLook look in new[] { PlayerLook.Tecnico, PlayerLook.Medico, PlayerLook.Vigia })
            {
                go.GetComponent<PlayerAppearance>().ServerSetLook(look);
                yield return new WaitForSeconds(0.9f);
                yield return Both("ajena_" + look);
            }
            its.ServerSetRounds(slot, 0);
            its.ServerTryAdd(Id(its, ItemKind.Shells));
            its.ServerReloadShotgun();
            foreach (float at in new[] { 0.6f, 1.3f })
            {
                while (go.GetComponent<HeldItemVisuals>().ReloadClock < at) yield return null;
                yield return Both($"ajena_recarga_{at * 100:000}");
            }
            yield return new WaitForSeconds(1.4f);
            go.GetComponent<PlayerFlashlight>().ServerUse();
            yield return new WaitForSeconds(0.8f);
            yield return Both("ajena_con_linterna");
            var hit = go.GetComponent<PlayerVitals>();
            hit.ServerKnock(player.transform.position, ShotgunSettings.Or(null));
            foreach (float at in new[] { 0.15f, 0.35f, 0.9f, 1.9f, 2.4f, 2.8f })
            {
                float elapsed = 0f;
                while (hit.TryGetKnock(out elapsed, out _, out _) && elapsed < at) yield return null;
                outside.transform.position = go.transform.TransformPoint(new Vector3(-2.9f, 1.2f, 0.6f));
                outside.transform.LookAt(go.transform.position + Vector3.up * 0.6f);
                Shoot(outside, $"caida_{at * 100:000}");
                yield return null;
            }
            // Y lo que ve el que cae.
            var me = player.GetComponent<PlayerVitals>();
            me.ServerKnock(go.transform.position, ShotgunSettings.Or(null));
            foreach (float at in new[] { 0.2f, 0.6f, 1.5f, 2.3f, 2.8f })
            {
                while (me.TryGetKnock(out float elapsed, out _, out _) && elapsed < at) yield return null;
                Shoot(own, $"caida_propia_{at * 100:000}");
                yield return null;
            }
        }
    }
}
