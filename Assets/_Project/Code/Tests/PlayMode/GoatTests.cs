using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Cabrío en el laboratorio real.</summary>
    public class GoatTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "cabrio";

        private static CreatureAgent Spawn(Vector3 at, float yaw)
        {
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(at, 11);
            agent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return agent;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition(), what);
        }

        [UnityTest]
        public IEnumerator BleatsAndGoresWhoeverStays()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var agent = Spawn(new Vector3(0f, 0f, -4.5f), 0f);
            var vitals = player.GetComponent<PlayerVitals>();
            yield return Until(() => agent.State == CreatureState.Alert, 8f, "Levanta la cabeza. " + agent.Brain.Reason);
            float warned = Time.time;
            yield return Until(() => vitals.IsDowned, 8f, "Cornea a quien se queda quieto. " + agent.Brain.Reason);
            Assert.Greater(Time.time - warned, 1.9f, "Avisa con tiempo");
            yield return Until(() => agent.State == CreatureState.Retreat, 3f, "Se marcha");
        }

        [UnityTest]
        public IEnumerator SteppingAsideMakesItMissAndCrash()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var agent = Spawn(new Vector3(0f, 0f, -4.5f), 0f);
            bool crashed = false;
            agent.Acted += a => crashed |= a == CreatureAction.Crash;
            yield return Until(() => agent.State == CreatureState.Pounce, 12f, agent.Brain.Reason);
            Vector3 at = agent.transform.position;
            yield return TeleportLocal(new Vector3(1.5f, 0.05f, 1f));
            yield return Until(() => agent.State == CreatureState.Recover, 4f, agent.Brain.Reason);
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned, "Apartarse basta");
            Assert.Greater(Vector3.Distance(at, agent.transform.position), 3f, "Pasa de largo");
            Assert.Less(Mathf.Abs(agent.transform.position.x), 0.6f, "En línea recta");
            yield return new WaitForSeconds(0.2f);
            Debug.Log($"[Cabrío] {agent.Brain.Reason} en {agent.transform.position}, choca={crashed}");
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(agent.transform.position, out _, 0.5f, UnityEngine.AI.NavMesh.AllAreas), "No atraviesa la pared");
        }

        [UnityTest]
        public IEnumerator CapturePoses()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            var stage = new CreatureStage();
            var agent = Spawn(new Vector3(0f, 0f, -29.4f), 0f);
            yield return Frames(3);
            agent.enabled = false;
            agent.GetComponent<GoatPresence>().enabled = false;
            agent.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            var body = agent.GetComponent<GoatAnimator>();
            IEnumerator Take(string name, CreatureState state, float yaw, float speed, CreatureAction action = CreatureAction.None, int frames = 0)
            {
                body.Shown = state;
                yield return stage.Walk(agent.transform, yaw, speed, 80);
                if (action != CreatureAction.None)
                {
                    body.OnActed(action);
                    yield return stage.Walk(agent.transform, yaw, 0f, frames);
                }
                stage.Shoot("cabrio_" + name);
            }
            stage.Camera.fieldOfView = 44f;
            yield return Take("1_quieto", CreatureState.Roam, 20f, 0f);
            yield return Take("2_anda", CreatureState.Roam, 90f, 1.5f);
            yield return Take("3_come", CreatureState.Feed, 60f, 0f);
            yield return Take("4_espalda", CreatureState.Roam, 200f, 0f);
            yield return Take("5_persigue", CreatureState.Chase, 55f, 3.7f);
            yield return Take("6_bala", CreatureState.Alert, 25f, 0f, CreatureAction.Screech, 40);
            yield return Take("7_rasca", CreatureState.Attack, 70f, 0f);
            yield return Take("8_embiste", CreatureState.Pounce, 65f, 8.5f);
            yield return Take("8b_cornea", CreatureState.Recover, 55f, 0f, CreatureAction.Strike, 14);
            yield return Take("8c_aturdido", CreatureState.Recover, 35f, 0f, CreatureAction.Crash, 50);
            var cam = stage.Camera;
            cam.transform.position = new Vector3(0.35f, 1.80f, -27.6f);
            cam.transform.LookAt(new Vector3(0f, 1.72f, -28.9f));
            cam.fieldOfView = 38f;
            body.Shown = CreatureState.Roam;
            yield return stage.Walk(agent.transform, 0f, 0f, 160); // que se le pase el aturdimiento
            yield return Take("9_cara", CreatureState.Roam, 0f, 0f);
            yield return Take("9b_cara", CreatureState.Alert, 0f, 0f, CreatureAction.Screech, 40);
            agent.GetComponent<GoatPresence>().enabled = true;
            yield return stage.Scare(agent.GetComponent<GoatJumpscare>(), player, "cabrio");
            stage.Release();
        }
    }
}
