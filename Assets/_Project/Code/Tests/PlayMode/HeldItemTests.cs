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
        private const int Battery = 2, Key = 3, Fuse = 4, CellKey = 23;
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

        /// <summary>
        /// La tarjeta o llave que lleva un compañero va en su mano libre, la suya y no siempre la roja: antes iba atravesada en el pecho
        /// (usuario, 2026-12-31). Lo que él ve en su propia mano no cambia.
        /// </summary>
        [UnityTest]
        public IEnumerator AMateCarriesTheKeyInTheFreeHand()
        {
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(1.5f, 0.05f, 2f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var other = go.GetComponent<PlayerInventory>();
            var seen = go.GetComponent<HeldItemVisuals>();
            foreach (int key in new[] { Key, 11, CellKey })
            {
                other.ServerTryAdd(key);
                yield return new WaitForSeconds(Swap * 2f);
                Assert.AreEqual(key, seen.ShownId);
                Assert.AreEqual(1, seen.ActiveModels);
                Assert.IsTrue(go.GetComponent<HandRig>().ShowsTorch, "La linterna sigue en la otra");
                Assert.IsEmpty(go.GetComponentsInChildren<MeshRenderer>().Where(r => r.GetComponentsInParent<Transform>().Any(t => t.name == "Chest" || t.name == "Hips") && r.name.StartsWith("Model_")), "Nada colgado del cuerpo");
                other.ServerTryConsume(key);
                yield return new WaitForSeconds(Swap * 2f);
                Assert.Zero(seen.ShownId);
            }
            other.ServerTryAdd(Key);
            other.ServerSelect(1); // la batería: manda lo que ha elegido
            yield return new WaitForSeconds(Swap * 2f);
            Assert.AreEqual(Battery, seen.ShownId);
            bag.Select(0);
            yield return new WaitForSeconds(Swap);
            Assert.Zero(hand.ShownId, "En la mano propia, solo lo elegido");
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

        /// <summary>Los ocho, con una tarjeta o una llave encima y la linterna elegida; y la llave de la celda en la mano propia.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator CaptureKeys()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            var target = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var wide = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            bag.ServerTryConsume(Key);
            bag.ServerTryAdd(CellKey);
            int slot = System.Array.IndexOf(Contents(bag), CellKey);
            own.targetTexture = wide;
            foreach (PlayerLook look in System.Enum.GetValues(typeof(PlayerLook)))
            {
                player.GetComponent<PlayerAppearance>().ServerSetLook(look);
                bag.Select(slot);
                yield return new WaitForSeconds(0.7f);
                Save(own, wide, $"llave_propia_{look}");
            }
            bag.ServerTryConsume(CellKey);
            foreach (PlayerLook look in System.Enum.GetValues(typeof(PlayerLook)))
            {
                player.GetComponent<PlayerAppearance>().ServerSetLook(look);
                bag.ServerTryAdd(12);
                bag.Select(System.Array.IndexOf(Contents(bag), 12));
                yield return new WaitForSeconds(0.7f);
                Save(own, wide, $"tarjeta_de_{look}");
                bag.ServerTryConsume(12);
            }
            torch.ServerUse(); // y con la linterna encendida en la otra mano: en el mismo sitio
            foreach (int item in new[] { Key, 7, 8, 11, 12, 13, 17 })
            {
                bag.ServerTryAdd(item);
                bag.Select(System.Array.IndexOf(Contents(bag), item));
                yield return new WaitForSeconds(0.8f);
                Save(own, wide, $"tarjeta_propia_{item:00}");
                bag.ServerTryConsume(item);
            }
            torch.ServerUse();
            bag.Select(0);
            own.targetTexture = null;

            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + new Vector3(0f, 0f, 3f), Quaternion.Euler(0f, 180f, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var other = go.GetComponent<PlayerInventory>();
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.fieldOfView = 26f;
            cam.targetTexture = target;
            foreach (int item in new[] { 8, 11 })
            {
                other.ServerTryAdd(item);
                foreach (PlayerLook look in System.Enum.GetValues(typeof(PlayerLook)))
                {
                    go.GetComponent<PlayerAppearance>().ServerSetLook(look);
                    yield return new WaitForSeconds(0.8f);
                    cam.transform.position = go.transform.position + new Vector3(0.35f, 1.5f, -2.1f);
                    cam.transform.LookAt(go.transform.position + Vector3.up * 1.15f);
                    Save(cam, target, $"ajena_{item}_{look}");
                    cam.transform.position = go.transform.TransformPoint(new Vector3(-2.1f, 1.45f, 0.45f));
                    cam.transform.LookAt(go.transform.position + Vector3.up * 1.15f);
                    Save(cam, target, $"ajena_lado_{item}_{look}");
                }
                other.ServerTryConsume(item);
            }
            // Un compañero al lado, con mi linterna: ni blanco ni a oscuras. Y su haz, desde un costado.
            sun.enabled = false;
            own.targetTexture = wide;
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            if (!torch.IsOn) torch.ServerUse();
            foreach (var (side, away) in new[] { (0.6f, 1.2f), (0.6f, 2.5f), (0f, 1.5f) })
            {
                go.transform.SetPositionAndRotation(player.transform.position + new Vector3(side, 0f, away), Quaternion.Euler(0f, 215f, 0f));
                yield return new WaitForSeconds(1f);
                Save(own, wide, $"luz_{side * 10:0}_{away * 10:0}");
            }
            torch.ServerUse();
            go.GetComponent<PlayerFlashlight>().ServerUse();
            go.transform.SetPositionAndRotation(player.transform.position + new Vector3(-2f, 0f, 4f), Quaternion.Euler(0f, 80f, 0f));
            yield return new WaitForSeconds(1f);
            Save(own, wide, "luz_haz");
            own.targetTexture = null;
            cam.targetTexture = null;
            target.Release();
            wide.Release();
        }

        /// <summary>
        /// Apuntando o alumbrando mientras corre, ningún brazo se deforma (usuario, 2026-12-31): ni el codo se pliega del todo, ni la muñeca
        /// se retuerce o se quiebra, ni el brazo se va de un sitio a otro entre dos fotogramas.
        /// </summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator ArmsStayWholeWhenAimingOnTheRun()
        {
            bool images = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(60f, 40f, 60f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            var other = go.GetComponent<PlayerInventory>();
            other.ServerTryConsume(Battery);
            other.ServerTryAdd(9);
            int gun = System.Array.IndexOf(Contents(other), 9);
            var visuals = go.GetComponent<HeldItemVisuals>();
            var light = go.GetComponent<PlayerFlashlight>();
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(35f, 200f, 0f);
            var target = images ? new RenderTexture(700, 700, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : null;
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.targetTexture = target; cam.fieldOfView = 26f; cam.enabled = false;
            var report = new System.Text.StringBuilder();
            var bad = new System.Collections.Generic.List<string>();
            Vector3 at = go.transform.position;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (PlayerLook look in System.Enum.GetValues(typeof(PlayerLook)))
                {
                    go.GetComponent<PlayerAppearance>().ServerSetLook(look);
                    foreach (var (name, aims, lit, speed) in new[] { ("apunta", true, false, 0f), ("apunta_anda", true, false, 3.2f), ("apunta_corre", true, false, 5.2f), ("apunta_luz_corre", true, true, 5.2f), ("arma_corre", false, false, 5.2f), ("luz_corre", false, true, 5.2f) })
                    {
                        light.ServerSetEquipped(lit);
                        if (lit && !light.IsOn) light.ServerUse();
                        if (name == "luz_corre") other.ServerTryConsume(9);
                        else { if (!System.Array.Exists(Contents(other), i => i == 9)) other.ServerTryAdd(9); other.ServerSelect(gun); }
                        visuals.AimForTests = aims;
                        var skin = go.GetComponentsInChildren<CharacterSkeleton>().First(l => l.gameObject.activeInHierarchy);
                        float[] fold = { 180f, 180f }, twist = new float[2], bend = new float[2], jump = new float[2];
                        var last = new Vector3[2];
                        for (int f = 0; f < 110; f++)
                        {
                            at += Vector3.forward * (speed / 60f);
                            go.transform.SetPositionAndRotation(at, Quaternion.identity);
                            yield return null; // en batch no hay final de fotograma: se mira la postura del anterior
                            if (f < 60) continue;
                            for (int s = 0; s < 2; s++)
                            {
                                int u = s == 0 ? (int)CharacterBone.LeftUpperArm : (int)CharacterBone.RightUpperArm;
                                Vector3 a = skin.Real[u].position, b = skin.Real[u + 1].position, c = skin.Real[u + 2].position;
                                fold[s] = Mathf.Min(fold[s], Vector3.Angle(a - b, c - b));
                                twist[s] = Mathf.Max(twist[s], Mathf.Abs(skin.WristTwist[s]));
                                bend[s] = Mathf.Max(bend[s], Vector3.Angle(c - b, skin.Real[u + 2].rotation * skin.FingerDirection[s]));
                                Vector3 elbow = go.transform.InverseTransformPoint(b);
                                if (f > 60) jump[s] = Mathf.Max(jump[s], (elbow - last[s]).magnitude * 100f);
                                last[s] = elbow;
                            }
                            if (images && f is 70 or 80 or 90)
                                foreach (var (side, from) in new[] { ("f", new Vector3(-0.9f, 1.5f, 2.2f)), ("l", new Vector3(2.3f, 1.4f, 0.5f)) })
                                {
                                    cam.transform.position = at + from;
                                    cam.transform.LookAt(at + new Vector3(0f, 1.2f, 0.15f));
                                    if (f == 70 || look == PlayerLook.Medico) Save(cam, target, $"brazo_{look}_{name}_{side}{f}");
                                }
                        }
                        report.AppendLine($"{look,-14}{name,-18} codo {fold[0]:0}/{fold[1]:0}  giro {twist[0]:0}/{twist[1]:0}  muñeca {bend[0]:0}/{bend[1]:0}  salto {jump[0]:0.0}/{jump[1]:0.0} cm");
                        if (fold.Min() < 40f || bend.Max() > 85f || twist[0] > 110f || jump.Max() > 9f) bad.Add($"{look} {name}");
                    }
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            Debug.Log("[Brazos]\n" + report);
            if (target != null) { cam.targetTexture = null; target.Release(); }
            Assert.IsEmpty(bad, report.ToString());
        }

        /// <summary>
        /// Cambiando la batería ningún brazo se deforma (usuario, 2026-12-31): parado, en marcha, agachado, mirando arriba o abajo y con una tarjeta encima,
        /// la mano va del bolsillo a la linterna sin que el codo se pliegue, la muñeca se quiebre ni nada salte.
        /// </summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator ArmsStayWholeWhileChangingTheBattery()
        {
            bool images = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var left = typeof(PlayerFlashlight).GetField("rechargeRemaining", hidden);
            var crouch = typeof(PlayerMotor).GetField("crouching", hidden);
            var pitch = typeof(PlayerMotor).GetField("aimPitch", hidden);
            void Inside<T>(object variable, T value) => typeof(NetworkVariable<T>).GetField("m_InternalValue", hidden).SetValue(variable, value);
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(35f, 200f, 0f);
            var target = images ? new RenderTexture(420, 520, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : null;
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.targetTexture = target; cam.fieldOfView = 26f; cam.enabled = false;
            int looks = System.Enum.GetValues(typeof(PlayerLook)).Length;
            var all = new GameObject[looks];
            for (int i = 0; i < looks; i++)
            {
                all[i] = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(60f + i * 6f, 40f, 60f), Quaternion.identity);
                all[i].GetComponent<NetworkObject>().SpawnWithOwnership((ulong)(90 + i), destroyWithScene: true);
                all[i].GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
                all[i].GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)i);
                all[i].GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
                all[i].GetComponent<PlayerInventory>().ServerTryConsume(Battery);
            }
            int card = player.GetComponent<PlayerInventory>().Catalog is var list ? Enumerable.Range(1, list.Count).First(n => list.Get(n) is { Kind: ItemKind.Key }) : 0;
            var report = new System.Text.StringBuilder();
            var bad = new System.Collections.Generic.List<string>();
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (var (name, speed, low, look, carries) in new[] { ("parado", 0f, false, 0f, false), ("andando", 3.2f, false, 0f, false), ("corriendo", 5.2f, false, 0f, false), ("agachado", 0f, true, 0f, false), ("arriba", 0f, false, -50f, false), ("abajo", 0f, false, 60f, false), ("tarjeta", 0f, false, 0f, true) })
                {
                    foreach (var g in all)
                    {
                        var motor = g.GetComponent<PlayerMotor>();
                        Inside(crouch.GetValue(motor), low);
                        typeof(PlayerMotor).GetMethod("OnCrouchChanged", hidden).Invoke(motor, new object[] { !low, low });
                        Inside(pitch.GetValue(motor), (short)(look * 100f));
                        if (carries) g.GetComponent<PlayerInventory>().ServerTryAdd(card);
                    }
                    var fold = new float[looks, 2]; var bend = new float[looks, 2]; var twist = new float[looks, 2]; var jump = new float[looks, 2]; var when = new float[looks, 2]; var bendAt = new float[looks, 2];
                    var last = new Vector3[looks, 2]; var step = new Vector3[looks, 2];
                    var idling = new bool[looks];
                    var apart = new float[looks]; var cellStep = new float[looks]; var cellAway = new float[looks]; var cellLast = new Vector3?[looks]; var awayAt = new float[looks];
                    for (int f = -70; f < 215; f++)
                    {
                        if (f == 0) idling = all.Select(g => g.GetComponent<CharacterAnimator>().Doing != IdleGesture.None).ToArray();
                        if (f == 0) foreach (var g in all) ((NetworkVariable<float>)left.GetValue(g.GetComponent<PlayerFlashlight>())).Value = 3f;
                        foreach (var g in all)
                        {
                            g.transform.SetPositionAndRotation(g.transform.position + Vector3.forward * (speed / 60f), Quaternion.identity);
                            Inside(pitch.GetValue(g.GetComponent<PlayerMotor>()), (short)(look * 100f)); // al replicar algo, la red devuelve lo que no es suyo
                            Inside(crouch.GetValue(g.GetComponent<PlayerMotor>()), low);
                        }
                        yield return null;
                        for (int i = 0; i < looks; i++)
                        {
                            var skin = all[i].GetComponentsInChildren<CharacterSkeleton>().First(l => l.gameObject.activeInHierarchy);
                            if (f >= 0) apart[i] = Mathf.Max(apart[i], Vector3.Distance(skin.Real[(int)CharacterBone.RightHand].position, all[i].GetComponent<HandRig>().BodyTorch));
                            // La pila nueva no salta ni se separa de los dedos hasta que entra en el tubo.
                            var pile = all[i].GetComponent<HandRig>().Battery;
                            if (pile.Carrying)
                            {
                                // respecto a la linterna del cuerpo: la cámara, de la que cuelga, ya puede haber girado para el fotograma siguiente
                                Pose holds = all[i].GetComponent<HandRig>().Body;
                                Vector3 center = holds.position + holds.rotation * pile.transform.InverseTransformPoint(pile.Cell.TransformPoint(Vector3.up * (TorchBattery.Length * 0.5f))), near = all[i].transform.InverseTransformPoint(center);
                                if (cellLast[i] is { } before) cellStep[i] = Mathf.Max(cellStep[i], Vector3.Distance(near, before));
                                cellLast[i] = near;
                                if (pile.Clock < TorchBattery.Enters && skin.Fingers.Where(x => !x.Right).Min(x => Vector3.Distance(x.Bone.position, center)) > cellAway[i]) awayAt[i] = pile.Clock;
                                if (pile.Clock < TorchBattery.Enters) cellAway[i] = Mathf.Max(cellAway[i], skin.Fingers.Where(x => !x.Right).Min(x => Vector3.Distance(x.Bone.position, center)));
                            }
                            for (int s = 0; s < 2; s++)
                            {
                                if (f == -70) fold[i, s] = 180f;
                                int u = s == 0 ? (int)CharacterBone.LeftUpperArm : (int)CharacterBone.RightUpperArm;
                                Vector3 a = skin.Real[u].position, b = skin.Real[u + 1].position, c = skin.Real[u + 2].position, hand = all[i].transform.InverseTransformPoint(c), moved = hand - last[i, s];
                                last[i, s] = hand;
                                float change = (moved - step[i, s]).magnitude * 100f;
                                step[i, s] = moved;
                                if (f < 0 || f < 20 && idling[i]) continue; // lo que tardaba en dejar un gesto de espera no es de la batería
                                fold[i, s] = Mathf.Min(fold[i, s], Vector3.Angle(a - b, c - b));
                                float k = Vector3.Angle(c - b, skin.Real[u + 2].rotation * skin.FingerDirection[s]);
                                if (k > bend[i, s]) { bend[i, s] = k; bendAt[i, s] = f / 60f; }
                                twist[i, s] = Mathf.Max(twist[i, s], Mathf.Abs(skin.WristTwist[s]));
                                if (change > jump[i, s]) { jump[i, s] = change; when[i, s] = f / 60f; }
                            }
                        }
                        if (images && f >= 0 && f % 6 == 0 && name is "parado" or "agachado")
                            foreach (int i in new[] { 0, 1 })
                            {
                                Vector3 at = all[i].transform.position;
                                cam.fieldOfView = 14f;
                                cam.transform.position = at + new Vector3(-0.35f, low ? 1.6f : 2.05f, 1.75f);
                                cam.transform.LookAt(at + new Vector3(-0.02f, low ? 0.56f : 1.12f, low ? 0.38f : 0.25f));
                                Save(cam, target, $"cerca_{name}_{(PlayerLook)i}_{f / 6:00}");
                                cam.fieldOfView = 26f;
                            }
                        if (!images || f < 0 || f % 12 != 0) continue;
                        foreach (int i in new[] { 0, 1 })
                        {
                            Vector3 at = all[i].transform.position;
                            cam.transform.position = at + new Vector3(-1.3f, 1.5f, 2.3f);
                            cam.transform.LookAt(at + new Vector3(0f, low ? 0.75f : 1.15f, 0.1f));
                            Save(cam, target, $"pila_{name}_{(PlayerLook)i}_{f / 12:00}");
                        }
                    }
                    for (int i = 0; i < looks; i++)
                    {
                        report.AppendLine($"{name,-10}{(PlayerLook)i,-14} codo {fold[i, 0]:0}/{fold[i, 1]:0}  giro {twist[i, 0]:0}/{twist[i, 1]:0}  muñeca {bend[i, 0]:0} ({bendAt[i, 0]:0.00}s)/{bend[i, 1]:0} ({bendAt[i, 1]:0.00}s)  salto {jump[i, 0]:0.0} ({when[i, 0]:0.00}s)/{jump[i, 1]:0.0} ({when[i, 1]:0.00}s) cm  a la linterna {apart[i] * 100f:0.0} cm  pila: paso {cellStep[i] * 100f:0.0}, a los dedos {cellAway[i] * 100f:0.0} cm ({awayAt[i]:0.00}s)");
                        if (cellLast[i] == null || cellStep[i] > 0.06f || cellAway[i] > 0.05f || apart[i] > 0.13f || Mathf.Min(fold[i, 0], fold[i, 1]) < 40f || Mathf.Max(bend[i, 0], bend[i, 1]) > 120f || twist[i, 0] > 135f || jump[i, 0] > (carries ? 14f : 6f) || jump[i, 1] > 8f) bad.Add($"{name} {(PlayerLook)i}");
                    }
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            Debug.Log("[Pila]\n" + report);
            if (target != null) { cam.targetTexture = null; target.Release(); }
            Assert.IsEmpty(bad, report.ToString());
        }

        /// <summary>La vista propia apuntando y alumbrando, parado, andando y corriendo.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator CaptureOwnArmsOnTheRun()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            var wide = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            bag.ServerTryConsume(Key);
            bag.ServerTryAdd(9);
            motor.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            Vector3 at = new(60f, 40f, 60f);
            own.targetTexture = wide;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (PlayerLook look in new[] { PlayerLook.Medico, PlayerLook.Tecnico, PlayerLook.Vigia })
                {
                    player.GetComponent<PlayerAppearance>().ServerSetLook(look);
                    foreach (var (name, aims, lit, speed) in new[] { ("apunta", true, false, 0f), ("apunta_corre", true, false, 5.2f), ("apunta_luz_corre", true, true, 5.2f), ("arma_corre", false, false, 5.2f), ("luz_corre", false, true, 5.2f) })
                    {
                        torch.ServerSetEquipped(lit);
                        if (lit != torch.IsOn) torch.ServerUse();
                        bag.Select(name == "luz_corre" ? 0 : System.Array.IndexOf(Contents(bag), 9));
                        hand.AimForTests = aims;
                        for (int f = 0; f < 110; f++)
                        {
                            at += player.transform.forward * (speed / 60f);
                            player.transform.position = at;
                            yield return null; // en batch no hay final de fotograma: se mira la postura del anterior
                            if (f is 80 or 92 or 104) Save(own, wide, $"propio_{look}_{name}_{f}");
                        }
                    }
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            hand.AimForTests = false;
            own.targetTexture = null;
            wide.Release();
        }

        /// <summary>
        /// Cambiar la pila en la vista propia (usuario, 2026-12-31: «parece flotar o teletransportarse»): la nueva aparece fuera de la vista, no da saltos y termina dentro de la linterna.
        /// </summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator TheNewBatteryComesInTheHandAndGoesInside()
        {
            bool images = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            var wide = images ? new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : null;
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var pile = player.GetComponent<HandRig>().Battery;
            Assert.IsEmpty(pile.GetComponentsInChildren<Renderer>(true).Concat(bag.Catalog.Get(Battery).Model.GetComponentsInChildren<Renderer>(true)).Where(r => r.sharedMaterial == null).Select(r => r.name), "Sin material se ve magenta");
            own.targetTexture = wide;
            Vector3 lying = default;
            foreach (int slot in new[] { 0, System.Array.IndexOf(Contents(bag), Battery) })
            {
                bag.Select(Mathf.Max(0, slot));
                torch.ServerSetEquipped(true);
                yield return new WaitForSeconds(0.6f);
                torch.ServerSetCharge(0.1f);
                torch.ServerBeginRecharge(1f);
                Time.captureDeltaTime = 1f / 60f;
                Vector3? last = null;
                float most = 0f, appears = -9f;
                bool inside = false;
                try
                {
                    for (int f = 0; f < 216; f++)
                    {
                        yield return null;
                        if (images && f % 6 == 0) Save(own, wide, $"propia_pila_{slot}_{f / 6:00}");
                        if (!pile.Carrying) { inside |= last != null; continue; }
                        Vector3 at = own.transform.InverseTransformPoint(pile.Cell.TransformPoint(Vector3.up * (TorchBattery.Length * 0.5f)));
                        if (last is { } before) most = Mathf.Max(most, Vector3.Distance(before, at));
                        else
                        {
                            Vector3 seen = own.WorldToViewportPoint(pile.Cell.TransformPoint(Vector3.up * TorchBattery.Length));
                            appears = Mathf.Max(appears, seen.y);
                        }
                        last = at;
                        Assert.Zero(hand.GetComponentsInChildren<Renderer>().Count(r => r.enabled && r.transform.parent != null && r.transform.root == player.transform && r.name == "Pila" && !r.transform.IsChildOf(pile.transform)), "Hay dos pilas");
                    }
                }
                finally { Time.captureDeltaTime = 0f; }
                Debug.Log($"[PilaPropia] hueco {slot}: paso mayor {most * 100f:0.0} cm; aparece a {appears:0.00} de alto");
                Assert.Less(appears, 0f, "La pila nueva aparece dentro de la vista");
                Assert.IsTrue(inside, "La pila no llegó a entrar");
                Assert.Less(most, 0.06f, "La pila da un salto");
                Assert.IsFalse(pile.ShowsCell);
                // La gastada ha caído y está tumbada en el suelo, no a medio aire.
                var spent = Object.FindObjectsByType<SpentCell>(FindObjectsInactive.Exclude).Last().transform;
                Assert.Less(Mathf.Abs(spent.up.y), 0.05f, "La pila gastada no se ha tumbado");
                Assert.Less(Mathf.Abs(spent.position.y - player.transform.position.y - 0.013f), 0.04f, "La pila gastada no está en el suelo");
                if (slot == 0) lying = spent.position;
            }
            // Y en el suelo, junto a la que se ha gastado.
            var ground = Object.Instantiate(bag.Catalog.Get(Battery).Model, lying + new Vector3(0.12f, 0f, 0.05f) + Vector3.down * 0.013f, Quaternion.identity);
            if (images)
            {
                own.transform.SetPositionAndRotation(ground.transform.position + new Vector3(0.10f, 0.34f, -0.42f), Quaternion.identity);
                own.transform.LookAt(ground.transform.position + Vector3.up * 0.03f);
                Save(own, wide, "pila_suelo");
            }
            Object.Destroy(ground);
            own.targetTexture = null;
            if (wide != null) wide.Release();
        }

        /// <summary>Todos los objetos del catálogo, en la mano de un compañero.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator CaptureEveryItem()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            var target = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + new Vector3(0f, 0f, 3f), Quaternion.Euler(0f, 180f, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var other = go.GetComponent<PlayerInventory>();
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.targetTexture = target;
            other.ServerTryConsume(Battery);
            foreach (PlayerLook look in new[] { PlayerLook.Medico, PlayerLook.Explorador })
            {
                go.GetComponent<PlayerAppearance>().ServerSetLook(look);
                for (int item = 1; item <= other.Catalog.Count; item++)
                {
                    var what = other.Catalog.Get(item);
                    if (what == null || what.Kind == ItemKind.Flashlight) continue;
                    other.ServerTryAdd(item);
                    other.ServerSelect(System.Array.IndexOf(Contents(other), item));
                    yield return new WaitForSeconds(0.8f);
                    cam.fieldOfView = 24f;
                    cam.transform.position = go.transform.position + new Vector3(0.55f, 1.45f, -1.5f);
                    cam.transform.LookAt(go.transform.position + new Vector3(0.12f, 1.12f, -0.2f));
                    Save(cam, target, $"objeto_{look}_{item:00}");
                    other.ServerTryConsume(item);
                }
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
