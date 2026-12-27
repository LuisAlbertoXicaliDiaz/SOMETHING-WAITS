using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.DebugTools.Editor;
using SomethingWaits.World;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>Las mallas de sombra tienen que corresponder a la escena tal como está.</summary>
    public class ShadowMeshTests
    {
        private const string Again = "Regenera con «SOMETHING WAITS/Rendimiento/Generar mallas de sombra».";

        [TestCase("Lab_01")]
        [TestCase("Forest_01")]
        public void ShadowMeshesMatchTheScene(string name)
        {
            var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{name}.unity", OpenSceneMode.Single);
            var prefab = Resources.Load<GameObject>("Sombras/" + name);
            Assert.IsNotNull(prefab, $"{name} sin mallas de sombra. {Again}");
            var shadows = prefab.GetComponent<ShadowMeshes>();

            Assert.IsNull(ShadowMeshes.Match(scene, shadows.Originals, new List<MeshRenderer>()), $"{name} ha cambiado. {Again}");
            Assert.AreEqual(ShadowMeshBuilder.Eligible(scene).Count, shadows.Originals.Count, $"{name}: cambió el decorado que se sustituye. {Again}");

            long original = shadows.Originals.Sum(o => (long)o.triangles), copied = 0;
            foreach (var cell in shadows.Cells)
            {
                Assert.IsNotNull(cell.renderer, $"{name}: celda perdida. {Again}");
                var mesh = cell.renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsTrue(mesh != null && cell.renderer.sharedMaterial != null, $"{name}: {cell.renderer.name} sin malla o material. {Again}");
                copied += mesh.GetIndexCount(0) / 3;
            }
            Assert.Less(copied, original * 7 / 10, $"{name}: {copied} triángulos de sombra de {original}");

            var walls = shadows.Originals.Where(o => o.reduced && ShadowMeshBuilder.Structural(o.path.Substring(o.path.LastIndexOf('/') + 1))).Select(o => o.path);
            CollectionAssert.IsEmpty(walls.ToList(), "Ni muros ni suelos se reducen");
        }
    }
}
