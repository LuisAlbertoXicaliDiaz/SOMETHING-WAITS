using System.Collections;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    public class ItemOutlineTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator EveryPickupHasAnOutline()
        {
            yield return WaitGrounded();
            int outlined = 0;
            foreach (var item in Object.FindObjectsByType<NetworkPickup>())
            {
                bool has = false;
                foreach (var r in item.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name != "Contorno") continue;
                    has = true;
                    Assert.AreEqual("SOMETHING WAITS/Item Outline", r.sharedMaterial.shader.name);
                    Assert.Greater(r.GetComponent<MeshFilter>().sharedMesh.vertexCount, 8);
                }
                Assert.IsTrue(has, item.name + " sin contorno");
                outlined++;
            }
            Assert.Greater(outlined, 6, "Los de la misión y también baterías, linternas y demás");
        }

        [UnityTest]
        public IEnumerator OutlineOnlyLightsUpClose()
        {
            yield return WaitGrounded();
            NetworkPickup item = null;
            MeshRenderer outline = null;
            foreach (var p in Object.FindObjectsByType<NetworkPickup>())
            {
                foreach (var r in p.GetComponentsInChildren<MeshRenderer>())
                    if (r.name == "Contorno") { item = p; outline = r; break; }
                if (item != null) break;
            }
            Assert.IsNotNull(item);
            Assert.IsNotNull(item.GetComponentInChildren<LODGroup>(), "De lejos el modelo no se dibuja");

            foreach (var (away, lit) in new[] { (20f, false), (2f, true), (20f, false) })
            {
                item.ServerSetPlace(ActiveCameraCache.Get().transform.position + Vector3.forward * away);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.AreEqual(lit, outline.enabled, $"A {away} m");
                if (lit) StringAssert.EndsWith("_Contorno", outline.GetComponent<MeshFilter>().sharedMesh.name);
            }
        }
    }
}
