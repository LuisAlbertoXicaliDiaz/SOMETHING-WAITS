using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Observer;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Observador en el laboratorio real: solo se mueve si nadie lo mira.</summary>
    public class ObserverTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "observador";

        private CreatureAgent Spawn(Vector3 at, float yaw)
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

        private void Face(float yaw) => player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        [UnityTest]
        public IEnumerator StandsStillWhileWatchedAndWalksWhenNot()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 4f));
            Face(180f);
            var agent = Spawn(new Vector3(0f, 0f, -9f), 0f);
            yield return Until(() => agent.State == CreatureState.Frozen, 2f, "La mira: se queda quieto. " + agent.Brain.Reason);
            Vector3 where = agent.transform.position;
            var turn = agent.transform.rotation;
            yield return new WaitForSeconds(2f);
            Assert.Less(Vector3.Distance(where, agent.transform.position), 0.02f, "Ni un centímetro");
            Assert.Less(Quaternion.Angle(turn, agent.transform.rotation), 0.1f);

            // De espaldas: se acerca andando, sin saltos.
            Face(0f);
            float before = Vector3.Distance(agent.transform.position, player.transform.position), end = Time.time + 2.5f;
            Vector3 last = agent.transform.position;
            while (Time.time < end)
            {
                yield return null;
                Assert.Less(Vector3.Distance(last, agent.transform.position), 6f * Time.deltaTime + 0.05f, "Anda, no aparece");
                last = agent.transform.position;
            }
            Assert.Less(Vector3.Distance(agent.transform.position, player.transform.position), before - 2f, agent.Brain.Reason);

            // Al volverse, se clava en el acto.
            Face(180f);
            yield return Frames(2);
            where = agent.transform.position;
            Assert.AreEqual(CreatureState.Frozen, agent.State);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector3.Distance(where, agent.transform.position), 0.12f);
        }

        [UnityTest]
        public IEnumerator TheTorchDrivesItAway()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 0f));
            Face(180f);
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var agent = Spawn(new Vector3(0f, 0f, -6f), 0f);
            var d = (ObserverDefinition)agent.Definition;
            yield return Until(() => agent.State == CreatureState.Frozen, 2f, "Lo alumbran");
            yield return Until(() => agent.State == CreatureState.Retreat, d.BurnSeconds + 2f, "No aguanta la luz");
            // Tiene que abrir la puerta de al lado (medio segundo) antes de poder correr.
            yield return Until(() => Vector3.Distance(agent.transform.position, player.transform.position) > 9f, 3f, "Se va");
            Assert.AreEqual(CreatureState.Retreat, agent.State);
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned);
        }

        [UnityTest]
        public IEnumerator IfYouNeverLookItGetsYou()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            Face(0f);
            var agent = Spawn(new Vector3(0f, 0f, -8f), 0f);
            float start = Time.time;
            // Un golpe del jugador: sin él, la ronda (sorteada) puede llevárselo hacia el otro lado antes de fijarse.
            SomethingWaits.World.StimulusService.TryEmit(SomethingWaits.World.StimulusType.StructureHit, player.transform.position, LocalClientId);
            yield return Until(() => player.GetComponent<PlayerVitals>().IsDowned, 14f, "Llega por detrás");
            Assert.Greater(Time.time - start, 3f);
            Assert.AreEqual(CreatureState.Retreat, agent.State);
        }

        /// <summary>Usuario, 2026-12-23: sin linterna, mirarlo ya no te salva.</summary>
        [UnityTest]
        public IEnumerator StaringAtItInTheDarkDoesNotSaveYou()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            Face(180f);
            var agent = Spawn(new Vector3(0f, 0f, -7f), 0f);
            yield return Until(() => agent.State == CreatureState.Frozen, 2f, "Primero se queda quieto. " + agent.Brain.Reason);
            float start = Time.time;
            yield return Until(() => player.GetComponent<PlayerVitals>().IsDowned, 14f, "Viene aunque lo mires");
            Assert.Greater(Time.time - start, ((ObserverDefinition)agent.Definition).PatienceSeconds + 1.5f, "Con tiempo para reaccionar");
        }

        [UnityTest]
        public IEnumerator WallsDoNotCountAsWatching()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(4f, 0.05f, -8f)); // almacén, tabique por medio
            Face(270f);
            var agent = Spawn(new Vector3(0f, 0f, -8f), 180f);
            yield return Frames(3);
            Assert.IsFalse(agent.IsObservedNow);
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
            agent.GetComponent<ObserverPresence>().enabled = false;
            agent.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            var body = agent.GetComponent<ObserverAnimator>();
            IEnumerator Take(string name, CreatureState state, float near, int pose, float yaw, float speed)
            {
                body.Show(state, near, pose);
                yield return stage.Walk(agent.transform, yaw, speed, 50);
                stage.Shoot("observador_" + name);
            }
            yield return Take("1_lejos", CreatureState.Roam, 0f, 0, 12f, 0f);
            yield return Take("2_perfil", CreatureState.Roam, 0f, 0, 85f, 0f);
            yield return Take("3_espalda", CreatureState.Roam, 0f, 0, 200f, 0f);
            yield return Take("4_senala", CreatureState.Roam, 0.2f, 1, 25f, 0f);
            yield return Take("5_tapa", CreatureState.Roam, 0.2f, 2, 10f, 0f);
            yield return Take("6_cerca", CreatureState.Stalk, 1f, 3, 15f, 0f);
            yield return Take("7_ataque", CreatureState.Attack, 1f, 0, 20f, 0f);
            yield return Take("8_avanza", CreatureState.Stalk, 0.4f, 0, 60f, 2.4f);
            var cam = stage.Camera;
            cam.transform.position = new Vector3(0.15f, 1.86f, -28.35f);
            cam.transform.LookAt(new Vector3(0f, 1.98f, -29.25f));
            cam.fieldOfView = 28f;
            yield return Take("9_cara", CreatureState.Roam, 0f, 2, 0f, 0f);
            body.Show(CreatureState.Roam, 0f, 0);
            yield return Take("9b_cara", CreatureState.Roam, 0f, 0, 0f, 0f);
            yield return Take("9c_abierta", CreatureState.Attack, 0f, 0, 0f, 0f);
            agent.GetComponent<ObserverPresence>().enabled = true;
            yield return stage.Scare(agent.GetComponent<ObserverJumpscare>(), player, "observador");
            stage.Release();
        }
    }
}
