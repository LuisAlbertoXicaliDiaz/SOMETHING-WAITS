using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>Las criaturas pesadas necesitan niveles de detalle (menú «SOMETHING WAITS/Rendimiento»).</summary>
    public class CreatureMeshLodTests
    {
        private const int Heavy = 20000;

        [Test]
        public void HeavyCreatureMeshesHaveLods()
        {
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Creatures" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.IsNotEmpty(prefabs);
            foreach (string path in prefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var meshes = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.sharedMesh)
                    .Concat(prefab.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh)).Where(m => m != null).Distinct();
                foreach (var mesh in meshes)
                {
                    long triangles = Enumerable.Range(0, mesh.subMeshCount).Sum(s => (long)mesh.GetIndexCount(s) / 3); // nivel 0
                    if (triangles > Heavy) Assert.Greater(mesh.lodCount, 1, $"{path}: {mesh.name} ({triangles} triángulos) sin niveles de detalle");
                }
            }
        }
    }
}
