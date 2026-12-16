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
                if (kind == 2)
                {
                    var rat = scares.transform.Find("Rata");
                    Assert.IsTrue(rat.gameObject.activeSelf, "La rata cruza");
                    yield return Frames(10);
                    Capture("susto_rata");
                    yield return new WaitForSeconds(2.5f);
                    Assert.IsFalse(rat.gameObject.activeSelf, "Y desaparece al otro lado");
                }
                else if (kind == 0)
                {
                    yield return Frames(20);
                    Capture("susto_vapor");
                    yield return new WaitForSeconds(2f);
                }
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

        private void Capture(string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var cam = View.GetComponent<Camera>();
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
