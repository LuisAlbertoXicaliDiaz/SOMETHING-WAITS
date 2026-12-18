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
    }
}
