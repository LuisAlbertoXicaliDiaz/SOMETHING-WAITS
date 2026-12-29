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

        /// <summary>
        /// Ninguna pieza de los seis cuerpos tiene triángulos que crucen de un lado a otro: así se veía la «aleta» de color
        /// de un modelo anterior (un brazalete unido al otro), que se estiraba al mover los brazos.
        /// </summary>
        [Test]
        public void NoPieceOfAnyBodyStretchesAcrossIt()
        {
            int checkedMeshes = 0;
            foreach (var skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = skin.sharedMesh;
                if (mesh == null || !(mesh.name.StartsWith("Body_LOD") || mesh.name.StartsWith("Accent"))) continue;
                checkedMeshes++;
                var v = mesh.vertices;
                var t = mesh.triangles;
                var w = mesh.boneWeights;
                bool Stiff(int a) => w[a].weight0 > 0.98f;
                for (int i = 0; i < t.Length; i += 3)
                {
                    // Una cara plana del pecho, toda del mismo hueso, no puede estirarse: en la malla lejana las hay anchas.
                    if (Stiff(t[i]) && Stiff(t[i + 1]) && Stiff(t[i + 2]) && w[t[i]].boneIndex0 == w[t[i + 1]].boneIndex0 && w[t[i]].boneIndex0 == w[t[i + 2]].boneIndex0) continue;
                    float min = Mathf.Min(v[t[i]].x, Mathf.Min(v[t[i + 1]].x, v[t[i + 2]].x)), max = Mathf.Max(v[t[i]].x, Mathf.Max(v[t[i + 1]].x, v[t[i + 2]].x));
                    Assert.IsFalse(min < -0.16f && max > 0.16f, $"{skin.transform.parent.parent.name}/{mesh.name} tiene un triángulo de lado a lado");
                }
            }
            Assert.AreEqual(PlayerAppearance.Count * 4, checkedMeshes, "Seis cuerpos: tres niveles de detalle y la banda de color");
        }

        [Test]
        public void RaisingAnArmDoesNotDragTheSideOfTheBody()
        {
            foreach (var skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name == "Body_LOD0"))
            {
                string who = skin.transform.parent.parent.name;
                var arm = skin.bones.Select(b => b.name.Contains("Arm") || b.name.Contains("Hand")).ToArray();
                var weights = skin.sharedMesh.boneWeights;
                var points = skin.sharedMesh.vertices;
                int side = 0;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 p = points[i];
                    float up = -p.z; // el FBX llega con la altura en -Z
                    if (up < 1.02f || up > 1.20f || Mathf.Abs(p.x) < 0.10f || Mathf.Abs(p.x) > 0.20f) continue;
                    side++;
                    var w = weights[i];
                    float pull = (arm[w.boneIndex0] ? w.weight0 : 0f) + (arm[w.boneIndex1] ? w.weight1 : 0f) + (arm[w.boneIndex2] ? w.weight2 : 0f) + (arm[w.boneIndex3] ? w.weight3 : 0f);
                    Assert.Less(pull, 0.12f, $"{who}: el costado en {p} sigue al brazo");
                }
                Assert.Greater(side, 50, $"{who}: hay costado que comprobar");
            }
        }

        /// <summary>Tiempo de guardar lo que había y sacar lo nuevo (o de soltarlo), con margen.</summary>
        private const float Swap = 0.6f;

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
                yield return new WaitForSeconds(Swap);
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
            yield return new WaitForSeconds(Swap);
            Assert.AreEqual(Fuse, hand.ShownId);
            Assert.AreEqual(3, bag.ReplicatedSlot);
        }

        /// <summary>
        /// Cambiar de objeto: primero baja y se guarda lo que había, luego sale lo nuevo; nunca dos a la vez.
        /// Soltar: la mano se adelanta, lo deja y vuelve vacía.
        /// </summary>
        [UnityTest]
        public IEnumerator SwitchingStowsFirstAndDroppingReachesOut()
        {
            bag.Select(2);
            yield return new WaitForSeconds(Swap);
            Assert.AreEqual(Key, hand.ShownId);
            Vector3 Wrist() => rig.Pivot.InverseTransformPoint(hand.ItemGrip.position);
            Vector3 rest = Wrist();

            bag.Select(3);
            var seen = new System.Collections.Generic.List<int>();
            float lowest = rest.y;
            for (float t = 0f; t < Swap; t += Time.deltaTime)
            {
                yield return null;
                if (seen.Count == 0 || seen[^1] != hand.ShownId) seen.Add(hand.ShownId);
                if (hand.ShownId == Key) lowest = Mathf.Min(lowest, Wrist().y);
                Assert.LessOrEqual(hand.ActiveModels, 1, "Nunca dos objetos a la vez");
            }
            CollectionAssert.AreEqual(new[] { Key, Fuse }, seen, "Primero la llave, luego el fusible");
            Assert.Less(lowest, rest.y - 0.06f, "La llave baja al guardarla");

            rest = Wrist();
            bag.RequestDrop(3);
            float farthest = rest.z;
            bool hidden = false;
            for (float t = 0f; t < Swap; t += Time.deltaTime)
            {
                yield return null;
                if (hand.ShownId == Fuse) farthest = Mathf.Max(farthest, Wrist().z);
                if (hand.ShownId == Fuse && hand.ActiveModels == 0) hidden = true;
            }
            Assert.Greater(farthest, rest.z + 0.06f, "La mano se adelanta para soltarlo");
            Assert.IsTrue(hidden, "Lo deja antes de retirar la mano");
            Assert.Zero(hand.ShownId);
        }

        [UnityTest]
        public IEnumerator ALitTorchStaysInTheOtherHand()
        {
            bag.Select(1);
            yield return new WaitForSeconds(Swap);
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
            yield return new WaitForSeconds(Swap);
            bag.RequestDrop(3);
            yield return new WaitForSeconds(Swap);
            Assert.Zero(hand.ShownId);
            Assert.Zero(hand.ActiveModels);
            bag.Select(2);
            yield return new WaitForSeconds(Swap);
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
            yield return new WaitForSeconds(Swap);
            Assert.AreEqual(Fuse, seen.ShownId);
            Assert.Zero(OnBody(go), "No se repite colgado del cuerpo");
            other.ServerSelect(0);
            yield return new WaitForSeconds(Swap);
            Assert.Zero(seen.ShownId);
            Assert.NotZero(OnBody(go), "Guardado, vuelve al cinturón");
        }

        /// <summary>Fusibles que se ven colgados del cuerpo, sin contar el de la mano.</summary>
        private static int OnBody(GameObject who) => who.GetComponentsInChildren<MeshRenderer>()
            .Count(r => r.name.StartsWith("Model_Fusible") && !r.GetComponentsInParent<Transform>().Any(t => t.name.StartsWith("EnMano_")));

        /// <summary>La mano libre rodea el botiquín, las bolsas y las fundas: quieto, andando y agachado, ningún dedo entra en ellos.</summary>
        [UnityTest]
        public IEnumerator TheFreeHandGoesAroundTheGear()
        {
            var input = player.GetComponent<PlayerInputReader>();
            bag.Select(0); // la izquierda, vacía
            var bad = new System.Collections.Generic.List<string>();
            foreach (PlayerLook look in System.Enum.GetValues(typeof(PlayerLook)))
            {
                player.GetComponent<PlayerAppearance>().ServerSetLook(look);
                yield return new WaitForSeconds(0.3f);
                var s = player.GetComponentsInChildren<CharacterSkeleton>().First(x => x.name == "Look_" + look);
                if (look != PlayerLook.Medico) Assert.IsNotEmpty(s.Gears, look + " lleva equipo"); // la médica lo lleva delante y detrás, fuera del paso de la mano
                foreach (var (name, crouch, move) in new[] { ("quieto", false, 0f), ("andando", false, 1f), ("agachado", true, 0f), ("agachado y andando", true, 1f) })
                {
                    float worst = 0f, end = Time.time + 1.6f, from = Time.time + 0.5f, back = Time.time + 0.9f;
                    bool first = true;
                    while (Time.time < end)
                    {
                        input.Simulated = new PlayerInputFrame { CrouchHeld = crouch, CrouchPressed = crouch && first, Move = new Vector2(0f, Time.time < back ? move : -move) };
                        first = false;
                        yield return null;
                        if (Time.time < from) continue;
                        foreach (var f in s.Fingers.Where(f => !f.Right))
                            foreach (var g in s.Gears)
                            {
                                Vector3 d = Quaternion.Inverse(g.Bone.rotation * g.Turn) * (f.Bone.position - g.Bone.TransformPoint(g.Center));
                                worst = Mathf.Max(worst, Mathf.Min(g.Half.x - Mathf.Abs(d.x), Mathf.Min(g.Half.y - Mathf.Abs(d.y), g.Half.z - Mathf.Abs(d.z))));
                            }
                    }
                    input.Simulated = new PlayerInputFrame { CrouchPressed = crouch };
                    yield return null;
                    input.Simulated = default(PlayerInputFrame);
                    if (worst > 0.004f) bad.Add($"{look} {name} {worst * 1000f:0} mm");
                }
            }
            Assert.IsEmpty(bad, "La mano atraviesa el equipo: " + string.Join(", ", bad));
        }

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
