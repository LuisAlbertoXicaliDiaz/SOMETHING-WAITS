using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Hound;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>Los movimientos de Blender llegan enteros y encajan con el esqueleto del prefab.</summary>
    public class HoundMotionsTests
    {
        private static CreatureMotions motions;
        private static CreatureMotions Motions => motions ??= new(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Art/Creatures/Hound/Movimientos_Hound.bytes").bytes);

        [Test]
        public void EveryMotionIsThere()
        {
            CollectionAssert.AreEquivalent(new[] { "Sentado", "Acecho", "Aviso", "Trote", "Ladrido", "Salto", "Carrera", "Mordisco", "Huida", "Comer", "Aullido", "Susto" }, Motions.All.Select(m => m.Name));
            foreach (var m in Motions.All)
            {
                Assert.Greater(m.Seconds, 0.3f, m.Name);
                Assert.AreEqual(m.Name is "Trote" or "Carrera" or "Huida", m.Metres > 0f, m.Name + ": solo avanzan los de correr");
            }
        }

        [Test]
        public void LoopsCloseAndNothingJumps()
        {
            foreach (var m in Motions.All)
            {
                string[] names = Motions.Bones;
                int bones = names.Length;
                Quaternion[] a = new Quaternion[bones], b = new Quaternion[bones];
                int steps = Mathf.CeilToInt(m.Seconds * 120f);
                for (int i = 0; i < steps; i++)
                {
                    Vector3 p = m.Sample(i * m.Seconds / steps, a), q = m.Sample((i + 1) * m.Seconds / steps, b);
                    Assert.Less(Vector3.Distance(p, q), 0.12f, $"{m.Name} {i}");
                    if (m.Loop || i + 1 < steps) for (int k = 0; k < bones; k++) if (Quaternion.Angle(a[k], b[k]) >= 32f) Assert.Fail($"{m.Name} {i} {names[k]}");
                }
            }
        }

        [Test]
        public void ThePrefabHasEveryBoneTheMotionsMove()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Creatures/Hound.prefab");
            var names = prefab.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray();
            CollectionAssert.IsSubsetOf(Motions.Bones, names);
            Assert.IsNotNull(prefab.GetComponent<HoundPresence>());
            Assert.IsNotNull(prefab.GetComponent<HoundJumpscare>());
            var skin = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.LessOrEqual(skin.sharedMesh.triangles.Length / 3, 45000);
            Assert.IsTrue(skin.sharedMaterial.IsKeywordEnabled("_ALPHATEST_ON"), "El pelo se recorta");
        }
    }
}
