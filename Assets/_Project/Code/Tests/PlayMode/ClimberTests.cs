using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Climber;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Trepador en el laboratorio real.</summary>
    public class ClimberTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "trepador";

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
        public IEnumerator HangsFromTheCeilingAndDropsOnWhoeverStandsStill()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            var agent = Spawn(new Vector3(0f, 0f, -6f), 0f);
            var body = agent.GetComponent<ClimberBody>();
            yield return Frames(3);
            Assert.AreEqual(1f, body.Hanging, 0.01f);
            Assert.Greater(body.Height, 2.4f, "Pegado al techo");
            Assert.Greater(Vector3.Dot(body.Lift.up, Vector3.down), 0.95f, "Boca abajo");
            var vitals = player.GetComponent<PlayerVitals>();
            yield return Until(() => agent.State == CreatureState.Pounce, 15f, "Se coloca encima. " + agent.Brain.Reason);
            Assert.IsFalse(vitals.IsDowned);
            float warned = Time.time;
            yield return Until(() => vitals.IsDowned, 4f, "Cae encima. " + agent.Brain.Reason);
            Assert.Greater(Time.time - warned, 1.2f, "Con aviso");
            Assert.Less(body.Height, 0.8f, "Ha caído de verdad");
            yield return Until(() => agent.State == CreatureState.Retreat && body.Hanging > 0.95f, 5f, "Y vuelve a trepar");
        }

        [UnityTest]
        public IEnumerator MovingAwayDuringTheWarningSavesYou()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            var agent = Spawn(new Vector3(0f, 0f, -4f), 0f);
            yield return Until(() => agent.State == CreatureState.Pounce, 15f, "Se coloca encima. " + agent.Brain.Reason);
            yield return new WaitForSeconds(0.85f);
            yield return TeleportLocal(new Vector3(0f, 0.05f, 5f));
            yield return Until(() => agent.State == CreatureState.Recover, 2f, agent.Brain.Reason);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned);
            Assert.AreEqual(CreatureState.Recover, agent.State, "Se queda en el suelo, vendido");
            Assert.Less(agent.GetComponent<ClimberBody>().Height, 0.1f);
        }

        [UnityTest]
        public IEnumerator TheTorchOnItsBodyDrivesItAway()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var agent = Spawn(new Vector3(0f, 0f, 8f), 180f);
            var body = agent.GetComponent<ClimberBody>();
            var rig = player.GetComponent<PlayerCameraRig>();
            var pitch = typeof(PlayerMotor).GetField("pitch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            float end = Time.time + 8f;
            while (agent.State != CreatureState.Retreat && Time.time < end)
            {
                Vector3 to = body.Lift.position - rig.PlayerCamera.transform.position;
                player.transform.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(to).eulerAngles.y, 0f);
                pitch.SetValue(motor, -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg); // como si moviera el ratón
                yield return null;
            }
            Assert.AreEqual(CreatureState.Retreat, agent.State, agent.Brain.Reason);
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned);
        }

        [UnityTest]
        public IEnumerator DucksUnderLintelsInsteadOfCrossingThem()
        {
            yield return WaitGrounded();
            var agent = Spawn(new Vector3(0f, 0f, -20f), 0f);
            var body = agent.GetComponent<ClimberBody>();
            var head = agent.GetComponent<ClimberAnimator>();
            float end = Time.time + 25f;
            int inside = 0, frames = 0;
            while (Time.time < end)
            {
                yield return null;
                if (agent.State != CreatureState.Roam || body.Hanging < 0.99f) continue;
                frames++;
                float above = Headroom.Above(agent.transform.position, 5f, agent.transform);
                if (!float.IsInfinity(above) && body.Height > above + 0.12f) inside++;
            }
            Assert.Greater(frames, 100);
            Assert.Less(inside, frames * 0.02f, $"{inside} de {frames} fotogramas dentro del dintel");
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
            agent.GetComponent<ClimberPresence>().enabled = false;
            agent.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            var body = agent.GetComponent<ClimberBody>();
            var animator = agent.GetComponent<ClimberAnimator>();
            var cam = stage.Camera;
            IEnumerator Take(string name, CreatureState state, float yaw, float speed, Vector3 from, Vector3 at, float fov, bool look = true, int frames = 60, CreatureAction action = CreatureAction.None)
            {
                body.Shown = state;
                cam.transform.position = from;
                cam.transform.LookAt(at);
                cam.fieldOfView = fov;
                animator.LookAt = look ? from : null;
                yield return stage.Walk(agent.transform, yaw, speed, 60);
                if (action != CreatureAction.None)
                {
                    body.OnActed(action);
                    animator.OnActed(action);
                    yield return stage.Walk(agent.transform, yaw, 0f, frames);
                }
                stage.Shoot("trepador_" + name);
            }
            Vector3 c = new(0f, 0f, -29.4f), eye = new(0.6f, 1.6f, -26.6f), up = c + Vector3.up * 2.7f;
            yield return Take("1_techo", CreatureState.Roam, 20f, 0f, eye, up, 48f, false);
            yield return Take("2_anda", CreatureState.Roam, 75f, 1.7f, eye, up, 48f, false);
            yield return Take("3_acecha", CreatureState.Stalk, 20f, 0f, eye, up, 48f);
            yield return Take("4_debajo", CreatureState.Stalk, 0f, 0f, c + new Vector3(0f, 1.6f, 0.9f), up + Vector3.forward * 0.3f, 60f);
            yield return Take("5_aviso", CreatureState.Pounce, 20f, 0f, eye, up, 48f);
            yield return Take("6_cae", CreatureState.Pounce, 20f, 0f, eye, c + Vector3.up * 1.4f, 50f, true, 13, CreatureAction.Leap);
            yield return Take("7_suelo", CreatureState.Recover, 20f, 0f, eye, c + Vector3.up * 0.5f, 48f);
            yield return Take("8_grita", CreatureState.Roam, 20f, 0f, eye, up, 36f, true, 32, CreatureAction.Screech);
            agent.GetComponent<ClimberPresence>().enabled = true;
            yield return stage.Scare(agent.GetComponent<ClimberJumpscare>(), player, "trepador");
            stage.Release();
        }
    }
}
