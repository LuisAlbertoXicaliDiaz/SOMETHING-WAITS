using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El objeto del hueco elegido se ve en la mano, en el propietario y en los demás, sin tocar el inventario.</summary>
    public class HeldItemTests : HostSceneFixture
    {
        private const int Battery = 2, Key = 3, Fuse = 4;
        private PlayerInventory bag;
        private HeldItemVisuals hand;
        private HandRig rig;
        private PlayerFlashlight torch;

        [UnitySetUp]
        public IEnumerator SetUpHands()
        {
            yield return WaitGrounded();
            bag = player.GetComponent<PlayerInventory>();
            hand = player.GetComponent<HeldItemVisuals>();
            rig = player.GetComponent<HandRig>();
            torch = player.GetComponent<PlayerFlashlight>();
            bag.ServerTryAdd(Key);
            bag.ServerTryAdd(Fuse);
            yield return Frames(2);
        }

        [Test]
        public void RaisingAnArmDoesNotDragTheSideOfTheBody()
        {
            var skin = player.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body");
            var weights = skin.sharedMesh.boneWeights;
            var points = skin.sharedMesh.vertices;
            int side = 0;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                if (p.y < 1.02f || p.y > 1.24f || Mathf.Abs(p.x) < 0.12f || Mathf.Abs(p.x) > 0.21f) continue;
                side++;
                var w = weights[i];
                float arm = Arm(w.boneIndex0, w.weight0) + Arm(w.boneIndex1, w.weight1) + Arm(w.boneIndex2, w.weight2) + Arm(w.boneIndex3, w.weight3);
                Assert.Less(arm, 0.12f, $"El costado en {p} sigue al brazo");
            }
            Assert.Greater(side, 100, "Hay costado que comprobar");

            static float Arm(int bone, float weight) => bone >= (int)CharacterBone.LeftUpperArm && bone <= (int)CharacterBone.RightHand ? weight : 0f;
        }

        private static int[] Contents(PlayerInventory b) => Enumerable.Range(0, b.SlotCount()).Select(b.GetItem).ToArray();

        [UnityTest]
        public IEnumerator ChangingSlotShowsThatItemAndNothingElse()
        {
            Assert.IsTrue(rig.ShowsTorch, "Empieza con la linterna");
            Assert.Zero(hand.ShownId);
            var before = Contents(bag);
            int pickups = Object.FindObjectsByType<NetworkPickup>().Length;
            foreach (int slot in new[] { 1, 2, 3, 0, 3, 1, 2, 0 })
            {
                bag.Select(slot);
                yield return Frames(2);
                int item = before[slot];
                Assert.AreEqual(slot, bag.ReplicatedSlot, "El host lo ha validado y lo replica");
                Assert.AreEqual(slot == 0 ? 0 : item, hand.ShownId);
                Assert.AreEqual(slot == 0 ? 0 : 1, hand.ActiveModels, "Nunca dos objetos a la vez");
                Assert.AreEqual(slot == 0, rig.ShowsTorch, "La linterna apagada se guarda al elegir otra cosa");
                CollectionAssert.AreEqual(before, Contents(bag), "Cambiar de hueco no cambia lo que lleva");
            }
            Assert.AreEqual(pickups, Object.FindObjectsByType<NetworkPickup>().Length);
            // Varias ruedas en el mismo fotograma: gana la última.
            bag.Select(1);
            bag.Select(2);
            bag.Select(3);
            yield return Frames(2);
            Assert.AreEqual(Fuse, hand.ShownId);
            Assert.AreEqual(3, bag.ReplicatedSlot);
        }

        [UnityTest]
        public IEnumerator ALitTorchStaysInTheOtherHand()
        {
            bag.Select(1);
            yield return Frames(2);
            Assert.IsFalse(rig.ShowsTorch);
            torch.RequestToggle();
            yield return Frames(3);
            Assert.IsTrue(torch.IsOn);
            Assert.IsTrue(rig.ShowsTorch, "La luz sale de algo");
            Assert.AreEqual(Battery, hand.ShownId);
        }

        [UnityTest]
        public IEnumerator DroppingOrFallingEmptiesTheHand()
        {
            bag.Select(3);
            yield return Frames(2);
            bag.RequestDrop(3);
            yield return Frames(3);
            Assert.Zero(hand.ShownId);
            Assert.Zero(hand.ActiveModels);
            bag.Select(2);
            yield return Frames(2);
            Assert.AreEqual(Key, hand.ShownId);
            player.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
            yield return Frames(3);
            Assert.Zero(hand.ShownId, "Derribado no enseña nada");
            Assert.AreEqual(1, bag.CountOfKind(ItemKind.Key), "pero lo conserva");
        }

        [UnityTest]
        public IEnumerator OthersSeeOnlyWhatTheHostValidated()
        {
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(1.5f, 0.05f, 2f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var other = go.GetComponent<PlayerInventory>();
            var seen = go.GetComponent<HeldItemVisuals>();
            other.ServerTryAdd(Fuse);
            yield return Frames(3);
            other.Select(2);
            yield return Frames(2);
            Assert.Zero(other.SelectedSlot, "Nadie elige por otro");
            Assert.IsFalse(other.ServerSelect(4), "Ese hueco no existe");
            Assert.IsFalse(other.ServerSelect(-1));
            Assert.IsTrue(other.ServerSelect(2));
            yield return Frames(3);
            Assert.AreEqual(Fuse, seen.ShownId);
            Assert.Zero(OnBody(go), "No se repite colgado del cuerpo");
            other.ServerSelect(0);
            yield return Frames(3);
            Assert.Zero(seen.ShownId);
            Assert.NotZero(OnBody(go), "Guardado, vuelve al cinturón");
        }

        /// <summary>Fusibles que se ven colgados del cuerpo, sin contar el de la mano.</summary>
        private static int OnBody(GameObject who) => who.GetComponentsInChildren<MeshRenderer>()
            .Count(r => r.name.StartsWith("Model_Fusible") && !r.GetComponentsInParent<Transform>().Any(t => t.name.StartsWith("EnMano_")));

        [UnityTest]
        public IEnumerator CaptureHands()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            own.targetTexture = target;
            string[] names = { "linterna", "bateria", "llave", "fusible" };
            foreach (bool lit in new[] { false, true })
            {
                if (lit) torch.ServerUse();
                for (int i = 0; i < 4; i++)
                {
                    bag.Select(i);
                    yield return new WaitForSeconds(0.4f);
                    Save(own, target, $"mano_propia_{(lit ? "luz" : "oscuro")}_{names[i]}");
                }
            }
            own.targetTexture = null;

            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + new Vector3(0f, 0f, 2.4f), Quaternion.Euler(0f, 160f, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var other = go.GetComponent<PlayerInventory>();
            other.ServerTryAdd(Key);
            other.ServerTryAdd(Fuse);
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.fieldOfView = 34f;
            cam.targetTexture = target;
            cam.transform.position = go.transform.position + new Vector3(0.5f, 1.5f, -2.3f);
            cam.transform.LookAt(go.transform.position + Vector3.up * 1.15f);
            for (int i = 0; i < 4; i++)
            {
                other.ServerSelect(i);
                yield return new WaitForSeconds(0.6f);
                Save(cam, target, $"mano_ajena_{names[i]}");
            }
            cam.targetTexture = null;
            target.Release();
        }

        private static void Save(Camera cam, RenderTexture target, string name)
        {
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
