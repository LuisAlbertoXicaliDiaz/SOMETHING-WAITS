using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Resident;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Residente en el laboratorio real.</summary>
    public class ResidentTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "residente";

        [SetUp] public void OnFoot() => ResidentWallBody.ForceOff = true; // el de la pared tiene sus propias pruebas
        [TearDown] public void Restore() => ResidentWallBody.ForceOff = false;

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
        public IEnumerator RoarsShutsTheDoorsAndHitsWhoeverStays()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var near = NetworkDoor.All.Where(d => d.CreatureCanClose && Vector3.Distance(d.DoorwayCenter, new Vector3(0f, 1f, -5f)) < 7f).ToList();
            foreach (var d in near) d.ServerSetOpen(true);
            yield return new WaitForSeconds(0.5f);
            var agent = Spawn(new Vector3(0f, 0f, -6f), 0f);
            var vitals = player.GetComponent<PlayerVitals>();
            yield return Until(() => agent.State == CreatureState.Alert, 6f, "Os ve en su casa. " + agent.Brain.Reason);
            float roared = Time.time;
            yield return Until(() => agent.State == CreatureState.Chase, 3f, agent.Brain.Reason);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(near.Count == 0 || near.Any(d => !d.IsOpen), "Cierra puertas a su alrededor");
            yield return Until(() => vitals.IsDowned, 10f, "Golpea a quien se queda quieto. " + agent.Brain.Reason);
            Assert.Greater(Time.time - roared, 2f, "Con tiempo de sobra para irse");
            yield return Until(() => agent.State == CreatureState.Retreat, 3f, "Se vuelve a su sitio");
        }

        private IEnumerator StartMissionWithFuse()
        {
            var mission = LabMission.Instance;
            yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));
            Assert.AreEqual(InteractionResult.Ok, mission.EntryConsole.ServerTryInteract(LocalClientId));
            for (int f = 0; f < 4 && !mission.Generator.HasFuse; f++) mission.Generator.ServerInstallFuse();
            yield return Frames(3);
        }

        private static NetworkGenerator[] Chosen() => LabMission.Instance.GeneratorCandidates.Where(g => g.IsCandidateActive).ToArray();

        [UnityTest]
        public IEnumerator OnlyTheWholeMissionPowerCalmsIt()
        {
            yield return WaitGrounded();
            yield return StartMissionWithFuse();
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            var agent = Spawn(new Vector3(0f, 0f, 2f), 0f);
            var brain = (ResidentBrain)agent.Brain;
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(agent.NoticesPower);
            var chosen = Chosen();
            Assert.AreEqual(3, chosen.Length);
            for (int i = 0; i < 2; i++)
            {
                chosen[i].ServerForcePowered();
                yield return new WaitForSeconds(0.4f);
                Assert.IsTrue(chosen[i].IsPowered);
                Assert.IsFalse(agent.NoticesPower, $"Con {i + 1} de 3 generadores aún no hay luz");
            }
            float before = brain.Radius;
            chosen[2].ServerForcePowered();
            yield return Until(() => LabMission.Instance.IsPowered, 2f, "La misión restaura la luz");
            yield return Until(() => agent.NoticesPower, 1f, "El Residente nota la luz de la misión");
            Assert.Less(brain.Radius, before * 0.8f, "Con luz, su zona encoge");
        }

        [UnityTest]
        public IEnumerator ItsBodyShowsFromSpawnToAttack([Values(false, true)] bool powered)
        {
            yield return WaitGrounded();
            yield return StartMissionWithFuse();
            if (powered)
            {
                foreach (var g in Chosen()) g.ServerForcePowered();
                yield return Until(() => LabMission.Instance.IsPowered, 2f, "La misión restaura la luz");
            }
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            var agent = Spawn(new Vector3(0f, 0f, -6f), 0f);
            var seen = new HashSet<CreatureState>();
            void Check()
            {
                seen.Add(agent.State);
                var skin = agent.GetComponentInChildren<SkinnedMeshRenderer>(true);
                string when = $"{agent.State}, {(powered ? "con" : "sin")} luz";
                Assert.IsTrue(skin.sharedMesh != null && skin.sharedMesh.vertexCount > 1000, $"Tiene malla ({when})");
                Assert.IsTrue(skin.enabled && skin.gameObject.activeInHierarchy && !skin.forceRenderingOff, $"Se dibuja ({when})");
                Assert.IsTrue(skin.sharedMaterials.Length > 0 && skin.sharedMaterials.All(m => m != null), $"Tiene materiales ({when})");
                Assert.AreNotEqual(0, player.GetComponent<PlayerCameraRig>().PlayerCamera.cullingMask & (1 << skin.gameObject.layer), $"La cámara ve su capa ({when})");
                Assert.Less(Vector3.Distance(skin.bounds.center, agent.transform.position), 2.5f, $"El cuerpo está donde está la criatura ({when})");
            }
            float end = Time.time + 1f;
            while (Time.time < end) { Check(); yield return null; }
            Assert.AreEqual(powered, agent.NoticesPower);
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var vitals = player.GetComponent<PlayerVitals>();
            end = Time.time + 20f;
            while (!vitals.IsDowned && Time.time < end) { Check(); yield return null; }
            Assert.IsTrue(vitals.IsDowned, agent.Brain.Reason);
            CollectionAssert.IsSubsetOf(new[] { CreatureState.Alert, CreatureState.Chase, CreatureState.Attack }, seen);
        }

        [UnityTest]
        public IEnumerator SteppingBackAvoidsTheBlow()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var agent = Spawn(new Vector3(0f, 0f, -4f), 0f);
            yield return Until(() => agent.State == CreatureState.Attack, 12f, agent.Brain.Reason);
            // Tras la parte del aviso en que aún corrige (0,75 s × 0,85): un salto largo atrás sí lo libra.
            yield return new WaitForSeconds(0.7f);
            yield return TeleportLocal(new Vector3(0f, 0.05f, agent.transform.position.z + 4.2f));
            yield return Until(() => agent.State == CreatureState.Recover, 2f, agent.Brain.Reason);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned);
            Assert.AreEqual(CreatureState.Recover, agent.State, "El puño se le queda clavado");
        }

        /// <summary>Partida del usuario (2026-12-14): lo tenía delante, alumbrándolo, y no hacía nada.</summary>
        [UnityTest]
        public IEnumerator ATorchOnItsBackWakesIt()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var agent = Spawn(new Vector3(0f, 0f, -5f), 180f);
            player.transform.rotation = Quaternion.LookRotation(Vector3.back);
            yield return new WaitForSeconds(0.5f);
            agent.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            if (!player.GetComponent<PlayerFlashlight>().IsOn) player.GetComponent<PlayerFlashlight>().ServerUse();
            yield return Until(() => agent.State is CreatureState.Alert or CreatureState.Chase or CreatureState.Attack, 6f, "Se vuelve hacia la luz y lo ve. " + agent.Brain.Reason);
        }

        [UnityTest]
        public IEnumerator ItsZoneShowsOnTheWalls()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            var agent = Spawn(new Vector3(0f, 0f, 2f), 0f);
            var presence = agent.GetComponent<ResidentPresence>();
            yield return Until(() => agent.Lair.w > 1f && presence.Visible > 2, 3f, "Crecen raíces dentro de su zona");
            // Ninguna asoma por un hueco de puerta ni por una esquina: en todo su borde hay pared.
            int planted = 0;
            foreach (var (body, radius) in presence.Planted)
            {
                planted++;
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    Vector3 edge = body.position + (body.right * Mathf.Cos(a) + body.up * Mathf.Sin(a)) * radius;
                    Assert.IsTrue(Physics.Raycast(edge + body.forward * 0.2f, -body.forward, out var wall, 0.25f, ~0, QueryTriggerInteraction.Ignore), $"La raíz de {body.position} sobresale de la pared");
                    Assert.IsNull(wall.collider.GetComponentInParent<NetworkDoor>());
                }
            }
            Assert.Greater(planted, 4);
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
            agent.GetComponent<ResidentPresence>().enabled = false;
            agent.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            var body = agent.GetComponent<ResidentAnimator>();
            IEnumerator Take(string name, CreatureState state, float yaw, float speed, CreatureAction action = CreatureAction.None, int frames = 0)
            {
                body.Shown = state;
                yield return stage.Walk(agent.transform, yaw, speed, 70);
                if (action != CreatureAction.None)
                {
                    body.OnActed(action);
                    yield return stage.Walk(agent.transform, yaw, 0f, frames);
                }
                stage.Shoot("residente_" + name);
            }
            stage.Camera.fieldOfView = 42f;
            yield return Take("1_quieto", CreatureState.Listen, 15f, 0f);
            yield return Take("2_anda", CreatureState.Roam, 30f, 1.2f);
            yield return Take("3_perfil", CreatureState.Roam, 90f, 1.2f);
            yield return Take("4_espalda", CreatureState.Roam, 195f, 0f);
            yield return Take("5_persigue", CreatureState.Chase, 60f, 4.2f);
            yield return Take("6_brama", CreatureState.Alert, 10f, 0f, CreatureAction.Screech, 40);
            yield return Take("7_levanta", CreatureState.Attack, 35f, 0f, CreatureAction.WindUp, 50);
            body.OnActed(CreatureAction.Strike);
            yield return Take("8_golpea", CreatureState.Recover, 55f, 0f, CreatureAction.Strike, 14);
            var cam = stage.Camera;
            cam.transform.position = new Vector3(0.15f, 1.60f, -27.75f);
            cam.transform.LookAt(new Vector3(0f, 1.52f, -28.9f));
            cam.fieldOfView = 34f;
            yield return Take("9_cara", CreatureState.Roam, 0f, 0f);
            yield return Take("9b_cara", CreatureState.Alert, 0f, 0f, CreatureAction.Screech, 40);
            agent.GetComponent<ResidentPresence>().enabled = true;
            yield return stage.Scare(agent.GetComponent<ResidentJumpscare>(), player, "residente");

            // Las raíces de su zona, en la pared más cercana.
            agent.GetComponent<ResidentPresence>().enabled = false;
            foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                if (f.sharedMesh == null || f.sharedMesh.name != "Growth") continue;
                f.gameObject.SetActive(true);
                f.transform.localScale = Vector3.one;
                cam.transform.position = f.transform.position + f.transform.forward * 1.9f + Vector3.up * 0.2f;
                cam.transform.LookAt(f.transform.position);
                cam.fieldOfView = 70f;
                var lamp = new GameObject("Foco").AddComponent<Light>();
                lamp.transform.position = cam.transform.position + Vector3.up * 0.5f;
                lamp.intensity = 3f;
                yield return Frames(3);
                stage.Shoot("residente_zona");
                break;
            }
            stage.Release();
        }
    }
}
