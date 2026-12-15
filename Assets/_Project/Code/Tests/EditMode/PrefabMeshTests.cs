using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode
{
    /// <summary>
    /// Regenerar mallas cambia sus identificadores: si el proceso se corta, un prefab puede quedarse sin cuerpo y ser invisible en la partida.
    /// </summary>
    public class PrefabMeshTests
    {
        private static IEnumerable<string> Prefabs() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" })
            .Select(AssetDatabase.GUIDToAssetPath).Distinct();

        [TestCaseSource(nameof(Prefabs))]
        public void EveryBodyHasItsMeshAndMaterials(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            foreach (var skin in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Assert.IsTrue(skin.sharedMesh != null && skin.sharedMesh.vertexCount > 0, $"{path}: {skin.name} sin malla");
                Assert.IsTrue(skin.bones.Length > 0 && skin.bones.All(b => b != null), $"{path}: {skin.name} con huesos perdidos");
                Assert.IsTrue(skin.sharedMaterials.Length > 0 && skin.sharedMaterials.All(m => m != null), $"{path}: {skin.name} sin materiales");
            }
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != "Beam")) // el haz de la linterna hace su malla al jugar
                Assert.IsTrue(filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0, $"{path}: {filter.name} sin malla");
        }

        [Test]
        public void DartSettingsAssetLoadsWithValidScript()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DartSettings>("Assets/_Project/Data/Items/DartSettings.asset");
            Assert.IsNotNull(settings, "DartSettings.asset debe cargar con MonoScript válido");
            Assert.AreEqual(10f, settings.CreatureSeconds, 0.01f);
            Assert.AreEqual(15f, settings.PlayerSeconds, 0.01f);
            Assert.AreEqual(25f, settings.Range, 0.01f);
        }
    }
}
