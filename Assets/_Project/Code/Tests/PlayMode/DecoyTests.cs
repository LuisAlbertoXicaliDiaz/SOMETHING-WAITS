using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Mono de cuerda con platillos (2026-12-15) en el laboratorio real, con host real.</summary>
    public class DecoyTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private PlayerInventory Inventory => player.GetComponent<PlayerInventory>();

        private int DecoyId()
        {
            var catalog = Inventory.Catalog;
            return Enumerable.Range(1, 20).First(id => catalog.Get(id) != null && catalog.Get(id).Kind == ItemKind.Decoy);
        }

        /// <summary>Lo pone en un hueco y lo lanza recto hacia donde se indica.</summary>
        private IEnumerator Throw(Vector3 from, Vector3 direction, System.Action<NetworkDecoy> got)
        {
            yield return TeleportLocal(from);
            int slot = Inventory.ServerTryAdd(DecoyId());
            Assert.GreaterOrEqual(slot, 0, "Cabe en el inventario");
            int before = NetworkDecoy.Active.Count;
            Assert.AreEqual(ItemUseResult.DecoyThrown, Inventory.ServerThrowDecoy(slot, direction));
            Assert.AreEqual(InventoryModel.Empty, Inventory.GetItem(slot), "Sale del inventario: un solo uso");
            float end = Time.time + 3f;
            while (NetworkDecoy.Active.Count == before && Time.time < end) yield return null;
            Assert.Greater(NetworkDecoy.Active.Count, before, "Sale de la mano tras darle cuerda");
            var decoy = NetworkDecoy.Active[NetworkDecoy.Active.Count - 1];
            end = Time.time + 5f;
            while (!decoy.Landed && Time.time < end) yield return null;
            Assert.IsTrue(decoy.Landed, "Cae al suelo");
            got(decoy);
        }

        [UnityTest]
        public IEnumerator ItLandsUprightWithoutGoingThroughWallsAndPlaysTwentySeconds()
        {
            yield return WaitGrounded();
            var heard = new List<Stimulus>();
            void Listen(Stimulus s) { if (s.Type == StimulusType.Toy) heard.Add(s); }
            StimulusService.Emitted += Listen;
            try
            {
                // Pasillo central mirando al norte, con la pared del fondo lejos; y luego contra una pared cercana.
                Vector3 origin = new Vector3(0f, 0.05f, -12f);
                NetworkDecoy decoy = null;
                yield return Throw(origin, Vector3.forward, d => decoy = d);
                Assert.Greater(decoy.transform.up.y, 0.95f, "De pie");
                Assert.That(decoy.transform.position.z - origin.z, Is.InRange(1.5f, 9f), "Arco corto");
                Assert.IsTrue(Physics.Raycast(decoy.transform.position + Vector3.up * 0.3f, Vector3.down, out var ground, 1f), "Hay suelo debajo");
                Assert.Less(Mathf.Abs(ground.point.y - decoy.transform.position.y), 0.05f, "Apoyado en el suelo");

                // Contra la pared este del pasillo (x = 2): no la atraviesa.
                NetworkDecoy wall = null;
                yield return Throw(new Vector3(0.8f, 0.05f, -10f), Vector3.right, d => wall = d);
                Assert.Less(wall.transform.position.x, 2f, "Rebota en la pared, no la atraviesa");

                float landed = Time.time;
                yield return new WaitForSeconds(1.5f);
                Assert.IsTrue(decoy.IsPlaying);
                Assert.Greater(heard.Count, 0, "Las criaturas lo oyen");
                Assert.IsTrue(heard.All(s => !s.HasSource), "Ruido sin dueño: no delata a ningún jugador");
                Assert.IsTrue(heard.All(s => Vector3.Distance(s.Position, decoy.transform.position) < 0.01f || Vector3.Distance(s.Position, wall.transform.position) < 0.01f), "Suena donde está el mono");

                yield return new WaitForSeconds(decoy.Settings.PlaySeconds - 1.5f + 0.6f);
                Assert.IsFalse(decoy.IsPlaying, "A los 20 s se calla");
                int count = decoy.NoisesEmitted;
                Assert.That(count, Is.InRange(Mathf.FloorToInt(decoy.Settings.PlaySeconds / decoy.Settings.NoiseInterval) - 1, Mathf.CeilToInt(decoy.Settings.PlaySeconds / decoy.Settings.NoiseInterval) + 1));
                yield return new WaitForSeconds(1.5f);
                Assert.AreEqual(count, decoy.NoisesEmitted, "Parado ya no hace ruido");
                Assert.IsTrue(decoy.IsSpawned, "Se queda en el suelo");
            }
            finally
            {
                StimulusService.Emitted -= Listen;
            }
        }

        [UnityTest]
        public IEnumerator ACreatureThatHearsItWalksToIt()
        {
            yield return WaitGrounded();
            NetworkDecoy decoy = null;
            yield return Throw(new Vector3(0f, 0.05f, -12f), Vector3.forward, d => decoy = d);
            // El jugador se va lejos: la criatura solo tiene el ruido del mono.
            yield return TeleportLocal(new Vector3(-15f, 0.05f, -20f));
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, 6f), 11);
            agent.transform.rotation = Quaternion.identity; // de espaldas al mono
            float start = Vector3.Distance(agent.transform.position, decoy.transform.position);
            float end = Time.time + 14f;
            while (Vector3.Distance(agent.transform.position, decoy.transform.position) > 2.5f && Time.time < end) yield return null;
            Assert.LessOrEqual(Vector3.Distance(agent.transform.position, decoy.transform.position), 2.5f, $"Va hacia el mono (empezó a {start:0.0} m)");
            Assert.Zero(agent.Senses.AttentionOn(LocalClientId), "No sabe dónde está el jugador");
            Object.Destroy(agent.gameObject);
        }

        private static void Shot(RenderTexture rt, string name)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        [UnityTest]
        public IEnumerator CaptureTheMonkey()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Sin gráficos");
            yield return WaitGrounded();
            // En la mano, en primera persona, antes de lanzarlo.
            yield return TeleportLocal(new Vector3(0f, 0.05f, -12f));
            int held = Inventory.ServerTryAdd(DecoyId());
            Inventory.Select(held);
            yield return new WaitForSeconds(0.8f);
            var eye = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var hand = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            eye.targetTexture = hand;
            eye.Render();
            Shot(hand, "mono_mano");
            eye.targetTexture = null;
            Object.Destroy(hand);
            Inventory.ServerDrop(held);
            NetworkDecoy decoy = null;
            yield return Throw(new Vector3(0f, 0.05f, -12f), Vector3.forward, d => decoy = d);
            yield return TeleportLocal(new Vector3(-15f, 0.05f, -20f));
            Vector3 at = decoy.transform.position;
            decoy.transform.rotation = Quaternion.identity; // de frente a +Z
            var cam = new GameObject("Foto_Mono").AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.02f;
            var light = new GameObject("Luz_Foto").AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 3f;
            light.intensity = 2.5f;
            var rt = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            try
            {
                foreach (var (name, offset, wait) in new[]
                {
                    ("mono_frente", new Vector3(0f, 0.16f, 0.62f), 0.2f),
                    ("mono_lado", new Vector3(0.6f, 0.18f, 0.12f), 0.2f),
                    ("mono_detras", new Vector3(-0.25f, 0.22f, -0.55f), 0.2f),
                    ("mono_tocando", new Vector3(0.12f, 0.14f, 0.5f), 0.37f),
                    ("mono_cara", new Vector3(0.05f, 0.22f, 0.30f), 0.1f),
                })
                {
                    yield return new WaitForSeconds(wait);
                    cam.transform.position = at + offset;
                    cam.transform.LookAt(at + Vector3.up * (name == "mono_cara" ? 0.2f : 0.12f));
                    light.transform.position = at + offset + Vector3.up * 0.4f;
                    cam.Render();
                    Shot(rt, name);
                }
            }
            finally
            {
                cam.targetTexture = null;
                Object.Destroy(rt);
                Object.Destroy(cam.gameObject);
                Object.Destroy(light.gameObject);
            }
        }
    }

    /// <summary>Con el reparto activo, como en una partida: los monos aparecen por el mapa con la semilla.</summary>
    public class DecoyScatterTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override bool ScatterEnabled => true;

        [UnityTest]
        public IEnumerator MonkeysAreScatteredInDifferentPlaces()
        {
            yield return WaitGrounded();
            var monkeys = Object.FindObjectsByType<NetworkPickup>().Where(p => p.IsSpawned && p.Item != null && p.Item.Kind == ItemKind.Decoy).ToArray();
            Assert.AreEqual(2, DecoyScatter.LastCount, "Dos en Normal");
            Assert.AreEqual(2, monkeys.Length);
            Assert.Greater(Vector3.Distance(monkeys[0].transform.position, monkeys[1].transform.position), 2f, "En sitios distintos");
            var others = Object.FindObjectsByType<NetworkPickup>().Where(p => p.IsSpawned && p.Item != null && p.Item.Kind != ItemKind.Decoy);
            foreach (var m in monkeys)
                foreach (var o in others)
                    Assert.Greater(Vector3.Distance(m.transform.position, o.transform.position), 0.5f, $"El mono no cae encima de {o.Item.DisplayName}");
        }
    }
}
