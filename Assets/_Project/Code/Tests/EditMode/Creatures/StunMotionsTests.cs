using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>Los tres movimientos del dardo de cada criatura (aturdir.py) llegan enteros, encajan con su esqueleto y se enlazan sin saltos.</summary>
    public class StunMotionsTests
    {
        [Test]
        public void TheyFitTheSkeletonAndChain([Values("Guest", "Observer", "Resident", "Goat", "Tracker", "Climber", "Swine", "Hound")] string kind)
        {
            var file = Resources.Load<TextAsset>("Aturdidas/" + kind);
            Assert.IsNotNull(file);
            var motions = new CreatureMotions(file.bytes);
            CollectionAssert.AreEquivalent(new[] { "Cae", "Rendida", "Levanta" }, motions.All.Select(m => m.Name));
            Assert.AreEqual("Hips", motions.Bones[0]);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Creatures/{kind}.prefab");
            Assert.AreEqual(kind + "Definition", prefab.GetComponent<CreatureAgent>().Definition.GetType().Name, "El archivo se busca por su definición");
            var bones = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s => s.bones).Where(b => b != null).Select(b => b.name).ToHashSet();
            foreach (var b in motions.Bones) Assert.IsTrue(bones.Contains(b), b);

            int n = motions.Bones.Length;
            Quaternion[] a = new Quaternion[n], c = new Quaternion[n];
            void Close(Vector3 p, Vector3 q, float metres, float degrees, string what)
            {
                Assert.Less(Vector3.Distance(p, q), metres, what);
                for (int k = 0; k < n; k++) if (Quaternion.Angle(a[k], c[k]) > degrees) Assert.Fail($"{what}: {motions.Bones[k]} gira {Quaternion.Angle(a[k], c[k]):0}°");
            }
            var (falls, kneels, rises) = (motions["Cae"], motions["Rendida"], motions["Levanta"]);
            Assert.IsTrue(kneels.Loop);
            Assert.Less(falls.Seconds + rises.Seconds, 4.01f, "Caben en el cepo, que son 4 s");
            Close(falls.Sample(falls.Seconds, a), kneels.Sample(0f, c), 0.06f, 14f, "De caer a rendirse");
            Close(kneels.Sample(0f, a), rises.Sample(0f, c), 0.06f, 14f, "De rendirse a levantarse");
            foreach (var m in motions.All)
            {
                int steps = Mathf.CeilToInt(m.Seconds * 60f);
                for (int i = 0; i < steps; i++) Close(m.Sample(i * m.Seconds / steps, a), m.Sample((i + 1) * m.Seconds / steps, c), 0.08f, 32f, $"{m.Name} {i}");
            }
        }
    }
}
