using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Usuario, 2027-01-01: las válvulas de vapor sirven para algo más que tapar la vista. El chorro aturde a la criatura que toca, una vez por apertura.</summary>
    public class SteamScaldTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator TheJetStunsTheCreatureThatTouchesIt()
        {
            CreatureSpawner.Enabled = false;
            yield return WaitGrounded();
            var valve = Object.FindObjectsByType<NetworkSteamValve>().First(v => NavMesh.SamplePosition(v.transform.position + v.transform.forward, out _, 2f, NavMesh.AllAreas));
            NavMesh.SamplePosition(valve.transform.position + valve.transform.forward, out var spot, 2f, NavMesh.AllAreas);
            yield return TeleportLocal(spot.position + Vector3.up * 0.05f);
            CreatureSpawner.ForcedId = "rastreador";
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(spot.position, 5);
            yield return Frames(3);
            agent.GetComponent<NavMeshAgent>().Warp(spot.position);
            Assert.AreNotEqual(CreatureState.Recover, agent.State);
            Assert.AreEqual(InteractionResult.Ok, valve.ServerTryInteract(LocalClientId));
            for (float end = Time.time + 1.5f; Time.time < end && agent.State != CreatureState.Recover;) yield return null;
            Assert.AreEqual(CreatureState.Recover, agent.State, "El vapor aturde a la criatura que está en la nube");
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            CreatureSpawner.ForcedId = null;
            yield return null;
        }
    }
}
