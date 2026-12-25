using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Swine;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Carnicero, en un pasillo real: quieto y a oscuras te olfatea y se va; si te mueves, se levanta y te caza.</summary>
    public class SwineTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "carnicero";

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

        private void DarkenPlayer()
        {
            var torch = player.GetComponent<PlayerFlashlight>();
            if (torch != null && torch.IsOn) torch.ServerUse();
        }

        [UnityTest]
        public IEnumerator PassesByWhoeverStandsStillInTheDark()
        {
            yield return WaitGrounded();
            DarkenPlayer();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var agent = Spawn(new Vector3(0f, 0f, -4.5f), 0f);
            var vitals = player.GetComponent<PlayerVitals>();
            for (float t = 0f; t < 22f; t += Time.deltaTime)
            {
                Assert.AreNotEqual(CreatureState.Chase, agent.State, agent.Brain.Reason);
                yield return null;
            }
            Assert.IsFalse(vitals.IsDowned);
        }

        [UnityTest]
        public IEnumerator StandsUpAndHuntsWhoeverMoves()
        {
            yield return WaitGrounded();
            DarkenPlayer();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var agent = Spawn(new Vector3(0f, 0f, -4.5f), 0f);
            var body = agent.GetComponent<SwineAnimator>();
            var vitals = player.GetComponent<PlayerVitals>();
            Assert.Less(body.Upright, 0.1f, "Empieza a cuatro patas");
            var walker = player.GetComponent<CharacterController>();
            float end = Time.time + 8f;
            while (agent.State != CreatureState.Alert && Time.time < end)
            {
                walker.Move(new Vector3(Mathf.Sin(Time.time * 3f) * 2f * Time.deltaTime, 0f, 0f));
                yield return null;
            }
            Assert.AreEqual(CreatureState.Alert, agent.State, agent.Brain.Reason);
            float warned = Time.time;
            yield return Until(() => vitals.IsDowned, 10f, "Alcanza a quien se queda. " + agent.Brain.Reason);
            Assert.Greater(Time.time - warned, 2f, "Avisa con tiempo");
            Assert.Greater(body.Upright, 0.8f, "De pie");
            yield return Until(() => agent.State == CreatureState.Retreat, 5f, "Se marcha: deja margen para levantar");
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
            agent.GetComponent<SwinePresence>().enabled = false;
            agent.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            var body = agent.GetComponent<SwineAnimator>();
            IEnumerator Take(string name, CreatureState state, float yaw, float speed, CreatureAction action = CreatureAction.None, int frames = 0, int settle = 110)
            {
                body.Shown = state;
                yield return stage.Walk(agent.transform, yaw, speed, settle);
                if (action != CreatureAction.None)
                {
                    body.OnActed(action);
                    yield return stage.Walk(agent.transform, yaw, 0f, frames);
                }
                stage.Shoot("cerdo_" + name);
                var bones = agent.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s => s.bones).Where(b => b != null).ToArray();
                Debug.Log($"[Carnicero] {name}: alto {bones.Max(b => b.position.y):0.00} m, de pie {body.Upright:0.00}");
            }
            stage.Camera.fieldOfView = 46f;
            yield return Take("1_olfatea", CreatureState.Roam, 25f, 0f);
            yield return Take("2_anda", CreatureState.Roam, 90f, 1.3f, settle: 95);
            yield return Take("3_hoza", CreatureState.Feed, 60f, 0f);
            yield return Take("4_espalda", CreatureState.Roam, 205f, 0f);
            yield return Take("5_se_levanta", CreatureState.Alert, 30f, 0f, settle: 34);
            yield return Take("6_chilla", CreatureState.Alert, 20f, 0f, CreatureAction.Screech, 55);
            yield return Take("7_de_pie", CreatureState.Alert, 15f, 0f);
            yield return Take("8_persigue", CreatureState.Chase, 55f, 4.1f);
            yield return Take("8b_persigue_lado", CreatureState.Chase, 90f, 4.1f, settle: 97);
            yield return Take("9_levanta_pezuna", CreatureState.Attack, 35f, 0f, CreatureAction.WindUp, 32);
            yield return Take("9b_golpea", CreatureState.Recover, 45f, 0f, CreatureAction.Strike, 9);
            var cam = stage.Camera;
            body.Shown = CreatureState.Alert;
            yield return stage.Walk(agent.transform, 0f, 0f, 120);
            Vector3 head = body.Bone(SwineBone.Head).position;
            cam.transform.position = head + new Vector3(0.15f, -0.05f, 1.35f);
            cam.transform.LookAt(head + Vector3.up * 0.02f);
            cam.fieldOfView = 34f;
            stage.Shoot("cerdo_cara");
            agent.GetComponent<SwinePresence>().enabled = true;
            yield return stage.Scare(agent.GetComponent<SwineJumpscare>(), player, "cerdo");
            stage.Release();
        }
    }
}
