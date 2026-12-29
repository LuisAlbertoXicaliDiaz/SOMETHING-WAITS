using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Roles;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Lo que las criaturas aprenden, a la vista, en el laboratorio real.</summary>
    public class LearnedSignsPlayTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "huesped";

        [UnityTest]
        public IEnumerator TheGuestWalksToAKnownHideoutAndLeavesItScratched()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(28f, 0.05f, 20f));
            var spot = HidingSpot.All.First(s => s.name == "Escondite_Taquilla_Laboratorio");
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(spot.ExitPosition + new Vector3(-3f, 0f, -3f), 11);
            yield return Frames(3);
            agent.Brain.Patterns.NoteHidden(spot.ExitPosition);
            agent.Brain.Patterns.NoteHidden(spot.ExitPosition);
            float end = Time.time + 60f;
            while (spot.Scratches == 0 && Time.time < end) yield return null;
            Assert.AreEqual(1, spot.Scratches, $"{agent.Brain.State}: {agent.Brain.Reason}");
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(agent.Brain.IsScratching);
            Vector3 to = spot.transform.position - agent.transform.position;
            to.y = 0f;
            Assert.Less(Vector3.Angle(agent.transform.forward, to), 35f, "De cara al mueble");
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(agent.Brain.IsScratching);
            Assert.IsFalse(spot.IsOccupied);

            // Camino de una emboscada, huellas.
            int left = 0;
            CreatureMarks.PrintLeft += Count;
            var mind = agent.Brain.Patterns;
            Vector3 feet = agent.transform.position;
            for (int i = 0; i < 80 && !mind.IsLyingInWait; i++)
            {
                for (float t = 0f; t < 6f; t += 0.1f) mind.Observe(0.1f, new Percepts { SeesPrey = true, PreyId = 1, PreyPosition = feet });
                mind.Choose(feet + Vector3.right * 7f, 1f, out _);
            }
            Assert.IsTrue(mind.IsLyingInWait);
            end = Time.time + 15f;
            while (left < 3 && Time.time < end) yield return null;
            CreatureMarks.PrintLeft -= Count;
            Assert.GreaterOrEqual(left, 3, $"{agent.Brain.State}: {agent.Brain.Reason}, a {Vector3.Distance(agent.transform.position, mind.AmbushAt):0.0} m");
            Assert.GreaterOrEqual(AmbushPrints.Shown, 3);
            void Count(Vector3 at, float yaw, byte kind) { left++; Assert.AreEqual(1, kind, "The Guest"); }
        }

        [UnityTest]
        public IEnumerator CaptureTheSigns()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.enabled = false;
            cam.targetTexture = target;
            var torch = cam.gameObject.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = 60f;
            torch.range = 14f;
            torch.intensity = 40f;
            foreach (string name in new[] { "Taquilla_Laboratorio", "Contenedor_Almacen", "Catre_Criogenia" })
            {
                var spot = HidingSpot.All.First(s => s.name == "Escondite_" + name);
                for (int n = 1; n <= 2; n++)
                {
                    spot.ServerScratch();
                    yield return Frames(2);
                    Assert.AreEqual(n, spot.Scratches);
                    cam.transform.position = spot.transform.TransformPoint(new Vector3(0.7f, 1.55f, -2.1f));
                    cam.transform.LookAt(spot.transform.TransformPoint(new Vector3(0f, name.StartsWith("Taq") ? 0.95f : name.StartsWith("Con") ? 0.9f : 0.1f, -0.4f)));
                    yield return Frames(2);
                    Save(cam, target, $"aprende_{name}_{n}");
                }
                spot.ServerScratch();
                yield return Frames(2);
                Assert.AreEqual(HidingSpot.MaxScratches, spot.Scratches);
            }
            foreach (byte kind in new byte[] { 0, 1, 5, 6 })
            {
                float x = -1.2f + kind * 0.35f;
                for (int i = 0; i < 6; i++) CreatureMarks.LeavePrint(new Vector3(x, 0.05f, -6f + i * 0.6f), 0f, kind);
            }
            yield return Frames(2);
            Assert.AreEqual(24, AmbushPrints.Shown);
            cam.transform.position = new Vector3(0f, 1.6f, -7.6f);
            cam.transform.LookAt(new Vector3(0f, 0f, -4.6f));
            yield return Frames(2);
            Save(cam, target, "aprende_huellas");
        }

        private static void Save(Camera cam, RenderTexture target, string name)
        {
            cam.Render();
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
