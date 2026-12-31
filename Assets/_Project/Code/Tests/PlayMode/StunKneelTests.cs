using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Climber;
using SomethingWaits.Creatures.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Las ocho criaturas cayendo de rodillas, aturdidas y levantándose, una fila cada una: BuildLogs/Captures/aturdidas.png.</summary>
    public class StunKneelTests : HostSceneFixture
    {
        private const int Cell = 300;
        private static readonly string[] Kinds = { "Guest", "Observer", "Resident", "Goat", "Tracker", "Climber", "Swine", "Hound" };
        private static readonly float[] Shots = { 0.10f, 0.34f, 0.62f, 1.10f, 2.2f, 8.85f, 9.3f, 9.9f };

        /// <summary>Mira al final del fotograma, con la postura ya puesta: es lo que se ve. (Al reanudarse la prueba, los huesos están como los dejó el animador.)</summary>
        [DefaultExecutionOrder(200)]
        private sealed class Witness : MonoBehaviour
        {
            public System.Action Look;
            private void LateUpdate() => Look?.Invoke();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator EachOneKneelsInItsOwnWayAndGetsUp()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -9f));
            bool draws = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            Vector3 center = new(0f, 0f, 3f);
            RenderTexture target = null;
            Texture2D sheet = null;
            Camera cam = null;
            if (draws)
            {
                target = new RenderTexture(Cell, Cell, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                sheet = new Texture2D(Cell * Shots.Length, Cell * Kinds.Length, TextureFormat.RGB24, false);
                cam = new GameObject("Foto").AddComponent<Camera>();
                cam.enabled = false;
                cam.targetTexture = target;
                cam.fieldOfView = 40f;
                foreach (var (at, power) in new[] { (new Vector3(1.8f, 2.6f, 2.2f), 14f), (new Vector3(-2.2f, 1.8f, 1.2f), 6f) })
                {
                    var light = new GameObject("Luz").AddComponent<Light>();
                    light.range = 9f;
                    light.intensity = power;
                    light.transform.position = center + at;
                }
            }
            var wrong = new System.Collections.Generic.List<string>(); // se guarda la hoja antes de protestar
            var prefabs = session.Network.NetworkConfig.Prefabs.NetworkPrefabsLists.SelectMany(l => l.PrefabList).Select(p => p.Prefab).ToArray();
            for (int k = 0; k < Kinds.Length; k++)
            {
                string kind = Kinds[k];
                var go = Object.Instantiate(prefabs.First(p => p != null && p.name == kind), center, Quaternion.identity);
                foreach (var b in go.GetComponents<Behaviour>())
                    if (b is CreatureAgent or UnityEngine.AI.NavMeshAgent || b.GetType().Name.EndsWith("Presence") || b.GetType().Name == "ResidentWallBody") b.enabled = false;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.gameObject.SetActive(true); r.enabled = true; }
                if (go.TryGetComponent(out ClimberBody body)) body.Shown = CreatureState.Recover; // ya en el suelo
                var pose = go.GetComponent<CreatureBodyPose>();
                Assert.IsNotNull(pose, kind);
                Time.captureDeltaTime = 1f / 30f;
                for (int i = 0; i < 25; i++) yield return null;
                float tall = pose.LastHeight, kneeling = float.MaxValue;
                var joints = go.GetComponentsInChildren<Transform>().Where(t => t.name is "LeftShin" or "RightShin" or "LeftForearm" or "RightForearm" or "Hips" or "Chest" or "Head").ToArray();
                var last = joints.Select(j => j.position).ToArray();
                int shot = 0;
                float t = 0f;
                var witness = go.AddComponent<Witness>();
                witness.Look = Look;
                for (; t < 10f; t += 1f / 30f)
                {
                    if (t > 2.4f && t < 8.2f) t = 8.2f;
                    pose.ShownStun = t;
                    yield return null;
                }
                witness.Look = null;

                void Look()
                {
                    for (int j = 0; j < joints.Length; j++)
                    {
                        float step = Vector3.Distance(joints[j].position, last[j]);
                        if ((t < 2.4f || t > 8.24f) && step > 0.30f) wrong.Add($"{kind}: {joints[j].name} salta {step:0.00} m a los {t:0.00} s");
                        last[j] = joints[j].position;
                        if (t > 1.6f && t < 2.4f && joints[j].name is not ("Hips" or "Chest" or "Head")) kneeling = Mathf.Min(kneeling, joints[j].position.y - center.y);
                    }
                    if (Mathf.Abs(t - 2f) < 0.017f && pose.LastHeight > tall - 0.08f) wrong.Add($"{kind}: {pose.LastHeight:0.00} m de rodillas y {tall:0.00} de pie");
                    if (!draws || shot >= Shots.Length || t < Shots[shot]) return;
                    float size = Mathf.Max(1.2f, tall);
                    Vector3 look = center + Vector3.up * size * 0.42f;
                    cam.transform.position = look + new Vector3(0.85f, 0.25f, 1f).normalized * size * 2.5f;
                    cam.transform.LookAt(look);
                    cam.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, Cell, Cell), shot * Cell, (Kinds.Length - 1 - k) * Cell);
                    RenderTexture.active = null;
                    shot++;
                }
                if (kneeling is < -0.03f or > 0.24f) wrong.Add($"{kind}: la rodilla o el codo más bajo queda a {kneeling:0.00} m");
                Time.captureDeltaTime = 0f;
                Object.Destroy(go);
                yield return null;
            }
            if (draws) Save();
            Assert.IsEmpty(wrong, string.Join("\n", wrong));

            void Save()
            {
                Directory.CreateDirectory("BuildLogs/Captures");
                File.WriteAllBytes("BuildLogs/Captures/aturdidas.png", sheet.EncodeToPNG());
                Object.Destroy(sheet);
                Object.Destroy(cam.gameObject);
                target.Release();
            }
        }

        [TearDown]
        public void NormalTime() => Time.captureDeltaTime = 0f;
    }
}
