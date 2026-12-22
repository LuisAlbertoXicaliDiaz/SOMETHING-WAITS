using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Fotos de lo añadido en el encargo 010, para mirarlo sin abrir una partida.</summary>
    public class Ideas010CaptureTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator EveryDeviceIsPhotographed()
        {
            yield return WaitGrounded();
            foreach (var v in Object.FindObjectsByType<NetworkSteamValve>().OrderBy(o => o.name))
            {
                Transform t = v.transform;
                yield return Near(t.position + t.forward * 1.2f, 1.35f);
                Shot(v.name + "_1", t.position + t.forward * 1.5f + t.right * 0.5f + Vector3.up * 0.15f, t.position, 25f);
                typeof(NetworkSteamValve).GetMethod("ServerInteract", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(v, new object[] { LocalClientId });
                yield return new WaitForSeconds(2.5f);
                Assert.IsTrue(v.IsCloudActive, v.name);
                Shot(v.name + "_2", v.CloudCenter + t.right * 3.2f + Vector3.up * 0.3f, v.CloudCenter, 25f);
            }
            foreach (var s in Object.FindObjectsByType<NetworkMotionSensor>().OrderBy(o => o.name))
            {
                Transform t = s.transform;
                yield return Near(t.position + t.forward * 1.2f, 2.25f);
                Shot(s.name, t.position + t.forward * 1.5f - t.right * 0.5f - Vector3.up * 0.6f, t.position, 12f);
            }
            var variations = NetworkMatchVariations.Instance;
            Assert.IsTrue(variations.ServerApplyForSeed(77));
            yield return new WaitForSeconds(0.3f);
            foreach (var slot in variations.DoorSlots.Where(d => d.Door.IsLocked))
            {
                var r = slot.Door.GetComponentsInChildren<Renderer>().Where(x => x.enabled).Select(x => x.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Vector3 n = r.size.x < r.size.z ? Vector3.right : Vector3.forward;
                yield return Near(new Vector3(r.center.x, r.min.y, r.center.z) + n * 1.9f, 0f);
                Shot(slot.Id, new Vector3(r.center.x, r.min.y + 1.6f, r.center.z) + n * 1.9f, new Vector3(r.center.x, r.min.y + 1.2f, r.center.z), 20f);
            }
        }

        /// <summary>El juego oculta las alas lejanas: hay que estar allí para verlas.</summary>
        private IEnumerator Near(Vector3 point, float height)
        {
            yield return TeleportLocal(point - Vector3.up * (height - 0.05f));
            yield return new WaitForSeconds(0.4f);
            foreach (var r in player.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = true;
        }

        private static void Shot(string name, Vector3 from, Vector3 at, float light)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var go = new GameObject("Foto");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            var torch = new GameObject("Linterna").AddComponent<Light>();
            torch.transform.SetPositionAndRotation(from + go.transform.right * 0.3f - go.transform.up * 0.25f, go.transform.rotation);
            torch.type = LightType.Spot;
            torch.spotAngle = 62f;
            torch.innerSpotAngle = 20f;
            torch.range = 16f;
            torch.intensity = light;
            torch.shadows = LightShadows.Soft;
            var target = new RenderTexture(960, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            cam.Render();
            cam.Render();
            RenderTexture.active = target;
            var tex = new Texture2D(960, 600, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/anti_{name}.png", tex.EncodeToPNG());
            RenderTexture.active = null;
            Object.Destroy(go);
            Object.Destroy(torch.gameObject);
        }
    }
}
