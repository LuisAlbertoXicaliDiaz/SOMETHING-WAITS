using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Huésped: aparición local e inofensiva. Las capturas necesitan -Graphics.</summary>
    public class GuestTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private GuestApparition apparition;

        [UnitySetUp]
        public IEnumerator FindGuest()
        {
            yield return WaitGrounded();
            apparition = Object.FindAnyObjectByType<GuestApparition>();
            Assert.IsNotNull(apparition);
        }

        private GuestPost Stand() => apparition.Posts.Where(p => p.Side == 0).OrderBy(p => (p.transform.position - new Vector3(0f, 0f, 1.2f)).magnitude).First();

        [UnityTest]
        public IEnumerator VanishesWhenYouGetCloseAndNeverHurts()
        {
            var post = Stand();
            yield return TeleportLocal(post.transform.position + new Vector3(0f, 0.05f, -9f));
            apparition.Appear(post);
            yield return Frames(5);
            Assert.IsTrue(apparition.IsShowing);
            yield return TeleportLocal(post.transform.position + new Vector3(0f, 0.05f, -3f));
            float limit = Time.time + 3f;
            while (apparition.IsShowing && Time.time < limit) yield return null;
            Assert.IsFalse(apparition.IsShowing, "Al acercarse no hay nadie");
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned);
        }

        [UnityTest]
        public IEnumerator MovesCloserOnlyWhileNobodyLooks()
        {
            var post = Stand();
            yield return TeleportLocal(post.transform.position + new Vector3(0f, 0.05f, -11f));
            apparition.Appear(post);
            var body = apparition.Guest.transform;
            Vector3 first = body.position;
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                Assert.AreEqual(first, body.position, "Mirándolo no se mueve");
            }
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            float limit = Time.time + 2.5f;
            while (body.position == first && apparition.IsShowing && Time.time < limit) yield return null;
            Assert.IsTrue(apparition.IsShowing);
            Assert.Less(Vector3.Distance(body.position, player.transform.position), Vector3.Distance(first, player.transform.position) - 1f, "De espaldas a él, se acerca");
        }

        [UnityTest]
        public IEnumerator CapturePoses()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            var target = new RenderTexture(1800, 1800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = target;
            foreach (var (at, intensity, color) in new[] { (new Vector3(1.4f, 2.3f, -27.0f), 4f, new Color(1f, 0.95f, 0.86f)), (new Vector3(-2.2f, 1.4f, -28.0f), 1.6f, new Color(0.6f, 0.8f, 1f)) })
            {
                var l = new GameObject("Foco").AddComponent<Light>();
                l.transform.position = at;
                l.range = 8f;
                l.intensity = intensity;
                l.color = color;
                l.shadows = LightShadows.Soft;
            }
            apparition.enabled = false;
            var guest = apparition.Guest;
            guest.gameObject.SetActive(true);
            guest.transform.SetPositionAndRotation(new Vector3(0f, 0f, -29.4f), Quaternion.identity);
            cam.fieldOfView = 40f;
            void Shoot(string name)
            {
                cam.Render();
                RenderTexture.active = target;
                var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                Directory.CreateDirectory("BuildLogs/Captures");
                File.WriteAllBytes($"BuildLogs/Captures/huesped_{name}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
            }
            IEnumerator Take(string name, Vector3 eye, Vector3 look, float yaw, int side, float tilt, float smile, float fov)
            {
                guest.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                guest.Side = side;
                guest.PeekTarget = side == 0 ? 0f : 1f;
                guest.TiltTarget = tilt;
                guest.SmileTarget = smile;
                cam.transform.position = eye;
                cam.transform.LookAt(look);
                cam.fieldOfView = fov;
                guest.LookAt = eye;
                yield return null;
                guest.Snap();
                yield return Frames(2);
                Shoot(name);
            }
            Vector3 c = guest.transform.position;
            yield return Take("1_frente", c + new Vector3(0f, 1.5f, 3.6f), c + Vector3.up * 1.05f, 0f, 0, 0f, 0f, 40f);
            yield return Take("2_perfil", c + new Vector3(0f, 1.5f, 3.6f), c + Vector3.up * 1.05f, 80f, 0, 0f, 0f, 40f);
            yield return Take("3_espalda", c + new Vector3(0f, 1.5f, 3.6f), c + Vector3.up * 1.05f, 180f, 0, 0f, 0f, 40f);
            yield return Take("4_cara", c + new Vector3(0f, 1.75f, 1.35f), c + new Vector3(0f, 1.80f, 0.15f), 0f, 0, 0f, 0f, 26f);
            yield return Take("5_cara_ladeada", c + new Vector3(0f, 1.75f, 1.35f), c + new Vector3(-0.05f, 1.80f, 0.15f), 0f, 0, 1f, 1f, 28f);
            yield return Take("6_asomado", c + new Vector3(0f, 1.5f, 3.4f), c + new Vector3(0.1f, 1.2f, 0f), 0f, 1, 0f, 0f, 40f);

            // En su sitio de verdad, asomado a una puerta abierta y con la linterna del jugador.
            apparition.enabled = true;
            guest.gameObject.SetActive(false);
            cam.gameObject.SetActive(false);
            cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<PlayerFlashlight>().ServerUse();
            int shots = 0;
            foreach (var post in apparition.Posts.Where(p => p.Side != 0))
            {
                if (shots >= 4) break;
                var door = Object.FindObjectsByType<World.NetworkDoor>().OrderBy(d => (d.DoorwayCenter - post.transform.position).sqrMagnitude).First();
                door.ServerSetLocked(false);
                door.ServerSetOpen(true);
                Vector3 front = door.DoorwayCenter + post.transform.forward * 4.3f;
                front.y = post.transform.position.y + 0.05f;
                if (Physics.Linecast(front + Vector3.up * 1.6f, door.DoorwayCenter + post.transform.forward * 0.5f + Vector3.up * 0.4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.CheckCapsule(front + Vector3.up * 0.4f, front + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                yield return TeleportLocal(front);
                player.transform.rotation = Quaternion.LookRotation(-post.transform.forward);
                yield return new WaitForSeconds(1.5f);
                Debug.Log($"[Huésped] {post.name} {post.transform.position} puerta {door.name} {door.DoorwayCenter}");
                apparition.Appear(post);
                yield return Frames(6);
                Shoot($"7_puerta_{shots++}");
            }
            var stand = Stand();
            yield return TeleportLocal(stand.transform.position + new Vector3(0f, 0.05f, -6f));
            apparition.Appear(stand);
            yield return new WaitForSeconds(1.2f);
            Shoot("8_pasillo");
            cam.targetTexture = null;
            Assert.Greater(shots, 0);
        }
    }
}
