using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Lo que se añadió para dar más miedo (2026-12-15): sustos falsos y el rastro de una captura.</summary>
    public class FrightTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private Transform View => player.GetComponent<PlayerCameraRig>().PlayerCamera.transform;

        [UnityTest]
        public IEnumerator EveryFalseScareFindsAPlaceInTheCorridor()
        {
            yield return WaitGrounded();
            var scares = Object.FindAnyObjectByType<FalseScares>();
            Assert.IsNotNull(scares, "El laboratorio trae los sustos falsos");
            yield return TeleportLocal(new Vector3(0f, 0.05f, -4f)); // pasillo central, mirando hacia el norte
            player.transform.rotation = Quaternion.identity;
            player.GetComponent<PlayerFlashlight>().ServerUse(); // para que se vea en la foto
            yield return Frames(5);
            for (int kind = 0; kind < 3; kind++)
            {
                Assert.IsTrue(scares.TryScare(kind, View), $"Susto {kind} posible en el pasillo");
                Assert.AreEqual(kind, scares.Last);
                if (kind == 2) yield return WatchTheRat(scares, "susto_rata");
                else if (kind == 0)
                {
                    yield return Frames(20);
                    Capture("susto_vapor");
                    yield return new WaitForSeconds(2f);
                }
            }
        }

        [UnityTest]
        public IEnumerator TheRatStaysOnTheFloorAndNeverVanishesInSight()
        {
            yield return WaitGrounded();
            var scares = Object.FindAnyObjectByType<FalseScares>();
            player.GetComponent<PlayerFlashlight>().ServerUse();
            int runs = 0;
            foreach (float yaw in new[] { 0f, 90f, 180f })
            {
                yield return TeleportLocal(new Vector3(0f, 0.05f, yaw == 90f ? 4f : -4f));
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                yield return Frames(5);
                for (int k = 0; k < 2; k++)
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    bool found = scares.TryScare(2, View);
                    TestContext.Out.WriteLine($"Mirando a {yaw}: {found}, {clock.Elapsed.TotalMilliseconds:0.0} ms");
                    Assert.Less(clock.Elapsed.TotalMilliseconds, 60.0, "Buscarle camino no da tirones");
                    if (!found) continue;
                    runs++;
                    yield return WatchTheRat(scares, $"rata_{runs}");
                }
            }
            Assert.GreaterOrEqual(runs, 4, "Encuentra por dónde pasar casi siempre");
        }

        /// <summary>Sigue una pasada entera: pegada al suelo, sin saltos, y oculta al aparecer y al irse.</summary>
        private IEnumerator WatchTheRat(FalseScares scares, string photo)
        {
            var rat = scares.transform.Find("Rata");
            Assert.IsTrue(rat.gameObject.activeSelf, "La rata cruza");
            Assert.IsFalse(OnScreen(rat.position), "No aparece de la nada delante");
            Vector3 last = rat.position;
            float until = Time.time + 25f;
            int seen = 0, shots = 0;
            while (rat.gameObject.activeSelf && Time.time < until)
            {
                yield return null;
                if (!rat.gameObject.activeSelf) break;
                Vector3 p = rat.position;
                Assert.Less(Vector3.Distance(p, last), 0.05f + 5f * Time.deltaTime, "Sin saltos");
                Assert.IsTrue(Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var floor, 1f, ~((1 << 1) | (1 << 2)), QueryTriggerInteraction.Ignore), "Hay suelo debajo");
                Assert.Less(Mathf.Abs(p.y - floor.point.y), 0.06f, $"Pegada al suelo en {p}");
                last = p;
                if (!OnScreen(p)) continue;
                seen++;
                Vector3 onView = View.GetComponent<Camera>().WorldToViewportPoint(p);
                if (shots == 0 && Mathf.Abs(onView.x - 0.5f) < 0.16f && onView.y > 0.31f && onView.z < 7f)
                {
                    shots++;
                    Capture(photo);
                    CaptureClose(rat, photo + "_cerca");
                }
            }
            Assert.IsFalse(rat.gameObject.activeSelf, "Acaba escondiéndose");
            Assert.AreEqual(1, shots, "Cruza por el centro de la vista");
            Assert.Greater(seen, 3, "Se la ha visto pasar");
            Assert.IsFalse(OnScreen(last), $"No se esfuma a la vista: {last}");
        }

        private bool OnScreen(Vector3 p)
        {
            p.y += 0.05f;
            Vector3 v = View.GetComponent<Camera>().WorldToViewportPoint(p);
            return v.z > 0f && v.z < 18f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f
                && !Physics.Linecast(Vector3.MoveTowards(View.position, p, 0.4f), p, ~((1 << 1) | (1 << 2)), QueryTriggerInteraction.Ignore);
        }

        [Test]
        public void RatSoundsAreSavedToListenToThem()
        {
            Directory.CreateDirectory("BuildLogs/Captures");
            for (int i = 0; i < ProceduralSounds.RatSqueaks; i++)
            {
                var clip = ProceduralSounds.RatSqueak(i);
                var data = new float[clip.samples];
                clip.GetData(data, 0);
                float peak = 0f;
                using var w = new BinaryWriter(File.Create($"BuildLogs/Captures/rata_chillido_{i + 1}.wav"));
                w.Write(0x46464952); w.Write(36 + data.Length * 2); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(clip.frequency); w.Write(clip.frequency * 2); w.Write((short)2); w.Write((short)16);
                w.Write(0x61746164); w.Write(data.Length * 2);
                foreach (float x in data) { peak = Mathf.Max(peak, Mathf.Abs(x)); w.Write((short)(Mathf.Clamp(x, -1f, 1f) * 32000f)); }
                Assert.That(peak, Is.InRange(0.5f, 0.75f));
            }
        }

        [UnityTest]
        public IEnumerator ACaptureLeavesBloodAndALitTorch()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -4f));
            yield return Frames(5);
            Assert.IsTrue(player.GetComponent<PlayerVitals>().ServerHit(Vector3.zero));
            yield return Frames(3);
            var trail = GameObject.Find("Rastro_Captura");
            Assert.IsNotNull(trail, "Queda rastro donde cayó");
            Assert.GreaterOrEqual(trail.GetComponentsInChildren<MeshRenderer>().Length, 2, "Sangre y linterna");
            var beam = trail.GetComponentInChildren<Light>();
            Assert.IsTrue(beam != null && beam.enabled && beam.intensity > 0f, "La linterna sigue encendida");
        }

        /// <summary>De cerca y con luz propia, para revisar la figura y la postura.</summary>
        private void CaptureClose(Transform target, string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var go = new GameObject("FotoRata");
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f;
            cam.fieldOfView = 34f;
            go.transform.position = target.position + target.right * 0.75f + target.forward * 0.35f + Vector3.up * 0.3f;
            go.transform.LookAt(target.position + Vector3.up * 0.03f - target.forward * 0.08f);
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 4f;
            lamp.intensity = 2.5f;
            Capture(name, cam);
            Object.DestroyImmediate(go);
        }

        private void Capture(string name) => Capture(name, View.GetComponent<Camera>());

        private void Capture(string name, Camera cam)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousTarget = cam.targetTexture;
            cam.targetTexture = target;
            cam.Render();
            cam.targetTexture = previousTarget;
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            target.Release();
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
        }
    }
}
