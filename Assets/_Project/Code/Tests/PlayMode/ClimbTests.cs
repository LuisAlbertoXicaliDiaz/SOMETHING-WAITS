using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Prueba técnica de escalada (ADR-0008) con host real.</summary>
    public class ClimbTests : HostSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Prueba_Escalada.unity";

        [UnityTest]
        public IEnumerator ClimbsFromTheFloorToTheDuctAndBack()
        {
            yield return WaitGrounded();
            var agent = Object.FindAnyObjectByType<ClimbAgent>();
            var g = agent.Network.Graph;
            Assert.IsEmpty(g.Validate());
            foreach (int goal in new[] { 13, 10, 0 })
            {
                while (agent.Segment.From != agent.Segment.To && Progress(agent) < 1f) yield return null;
                yield return null;
                Assert.IsTrue(agent.ServerGoTo(goal));
                int sent = agent.SegmentsSent;
                float length = 0f, end = Time.time + 25f, worst = 0f;
                Vector3 last = agent.transform.position;
                while ((agent.Segment.To != goal || Progress(agent) < 1f) && Time.time < end)
                {
                    yield return null;
                    float moved = Vector3.Distance(last, agent.transform.position);
                    worst = Mathf.Max(worst, moved - 3f * Time.deltaTime);
                    length += moved;
                    last = agent.transform.position;
                }
                Assert.Less(Vector3.Distance(agent.transform.position, g[goal].Position), 0.05f, $"Debe llegar al nodo {goal}");
                Assert.Less(Vector3.Angle(agent.transform.up, g[goal].Normal), 12f, "Con los pies en la superficie");
                Assert.Less(worst, 0.12f, "Sin saltos entre tramos");
                Debug.Log($"[ESCALADA] nodo {goal}: {length:0.0} m con {agent.SegmentsSent - sent} tramos enviados");
                Assert.LessOrEqual(agent.SegmentsSent - sent, 10);
            }
        }

        private static float Progress(ClimbAgent a)
        {
            ClimbAgent.Evaluate(a.Network.Graph, a.Segment, a.NetworkManager.ServerTime.Time, out float p);
            return p;
        }

        [UnityTest]
        public IEnumerator CaptureClimbing()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var agent = Object.FindAnyObjectByType<ClimbAgent>();
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cam = new GameObject("Externa").AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.targetTexture = target;
            cam.transform.position = new Vector3(1.6f, 1.5f, -3.5f);
            while (Progress(agent) < 1f) yield return null;
            agent.ServerGoTo(0);
            yield return null;
            while (agent.Segment.To != 0 || Progress(agent) < 1f) yield return null;
            agent.ServerGoTo(13);
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForSeconds(0.75f);
                cam.transform.LookAt(agent.transform.position);
                cam.Render();
                RenderTexture.active = target;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null;
                Directory.CreateDirectory("BuildLogs/Captures");
                File.WriteAllBytes($"BuildLogs/Captures/escalada_{i:00}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }
    }
}
