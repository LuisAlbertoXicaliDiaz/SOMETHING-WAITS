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
        public IEnumerator OnlyMissionItemsHaveAnOutline()
        {
            yield return WaitGrounded();
            int outlined = 0;
            foreach (var item in Object.FindObjectsByType<NetworkPickup>())
            {
                bool mission = (item.InitialRole & MissionItemRole.MandatoryRoles) != 0, has = false;
                foreach (var r in item.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name != "Contorno") continue;
                    has = true;
                    Assert.AreEqual("SOMETHING WAITS/Item Outline", r.sharedMaterial.shader.name);
                    Assert.Greater(r.GetComponent<MeshFilter>().sharedMesh.vertexCount, 8);
                }
                Assert.AreEqual(mission, has, item.name);
                if (has) outlined++;
            }
            Assert.AreEqual(6, outlined, "Tarjeta roja, tarjeta negra, credencial, desarmador, palanca y fusible");
        }
    }
}
