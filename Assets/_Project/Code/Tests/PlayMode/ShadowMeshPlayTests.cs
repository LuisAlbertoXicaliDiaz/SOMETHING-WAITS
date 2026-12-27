using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Al cargar el laboratorio las copias dan la sombra, y apagarlo devuelve los originales.</summary>
    public class ShadowMeshPlayTests
    {
        [TearDown]
        public void Restore() => ShadowMeshes.Enabled = true;

        [UnityTest]
        public IEnumerator LabUsesShadowMeshesAndCanGoBack()
        {
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Project/Scenes/Lab_01.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
#else
            Assert.Ignore("Requiere el Editor.");
#endif
            yield return null;
            var shadows = Object.FindAnyObjectByType<ShadowMeshes>();
            Assert.IsNotNull(shadows, "Lab_01 sin mallas de sombra (o desfasadas)");
            Assert.AreEqual(shadows.Originals.Count, shadows.Replaced.Count);
            Assert.Greater(shadows.Cells.Count, 0);
            Assert.IsTrue(shadows.Replaced.All(r => r.shadowCastingMode == ShadowCastingMode.Off));
            Assert.IsTrue(shadows.Cells.All(c => c.renderer.gameObject.activeInHierarchy && c.renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly));

            ShadowMeshes.Enabled = false;
            Assert.IsTrue(shadows.Replaced.All(r => r.shadowCastingMode != ShadowCastingMode.Off));
            Assert.IsTrue(shadows.Cells.All(c => !c.renderer.gameObject.activeInHierarchy));

            ShadowMeshes.Enabled = true;
            Assert.IsTrue(shadows.Replaced.All(r => r.shadowCastingMode == ShadowCastingMode.Off));
        }
    }
}
