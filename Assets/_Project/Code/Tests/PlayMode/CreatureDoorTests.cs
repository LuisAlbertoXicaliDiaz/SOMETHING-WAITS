using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Partida del usuario (2026-12-14): el Observador se quedó atascado en la puerta del Almacén.</summary>
    public class CreatureDoorTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "observador";

        private static NetworkDoor Door(string name)
        {
            foreach (var d in NetworkDoor.All) if (d.name == name) return d;
            Assert.Fail("No existe " + name);
            return null;
        }

        private static readonly string[] Doors = { "Puerta_B-D", "Puerta_A-D", "Puerta_D-I", "Puerta_D-Taller" };

        private CreatureAgent Spawn(Vector3 at, Vector3 look)
        {
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(at, 11);
            agent.transform.rotation = Quaternion.LookRotation(look);
            return agent;
        }

        /// <summary>Cruza cada puerta del Almacén desde los dos lados y desde varios ángulos, cerrada o abierta.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CrossesEveryStoreroomDoor([ValueSource(nameof(Doors))] string name)
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -31f));
            var door = Door(name);
            var failures = new List<string>();
            foreach (bool open in new[] { false, true })
            foreach (int side in new[] { -1, 1 })
            foreach (float lateral in new[] { -1.2f, 0f, 1.2f })
            {
                door.ServerSetOpen(open);
                yield return new WaitForSeconds(1.1f);
                Vector3 centre = door.DoorwayCenter;
                centre.y = door.transform.position.y;
                Vector3 n = door.transform.forward * side;
                if (!NavMesh.SamplePosition(centre - n * 1.8f + door.transform.right * lateral, out var from, 1f, NavMesh.AllAreas)) continue;
                if (!NavMesh.SamplePosition(centre + n * 2.6f, out var to, 1.2f, NavMesh.AllAreas)) continue;
                var agent = Spawn(from.position, n);
                float end = Time.time + 9f, noise = 0f;
                bool crossed = false;
                while (Time.time < end && !crossed)
                {
                    if (Time.time >= noise)
                    {
                        noise = Time.time + 0.5f;
                        StimulusService.TryEmit(StimulusType.StructureHit, to.position, LocalClientId);
                    }
                    yield return null;
                    crossed = Vector3.Dot(agent.transform.position - centre, n) > 0.8f;
                }
                if (!crossed) failures.Add($"abierta={open} lado={side} desde={lateral}: se queda en {agent.transform.position} (puerta {centre}), {agent.State}/{agent.Brain.Reason}, v={agent.Brain.Speed}, meta={agent.Brain.Goal}, forzando={agent.IsForcingDoor}, malla={agent.GetComponent<NavMeshAgent>().isOnNavMesh} camino={agent.GetComponent<NavMeshAgent>().pathStatus}");
                agent.NetworkObject.Despawn();
                yield return null;
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        /// <summary>Alguien le abre o le cierra la puerta encima, o lo mira justo cuando está en el umbral.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator IsNotTrappedByTheLeafOrByALook([ValueSource(nameof(Doors))] string name)
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -31f));
            var door = Door(name);
            var failures = new List<string>();
            foreach (int side in new[] { -1, 1 })
            foreach (float along in new[] { 0.35f, 0.7f, 1.1f })
            foreach (float lateral in new[] { -0.6f, -0.3f, 0f, 0.5f })
            {
                door.ServerSetOpen(false);
                yield return new WaitForSeconds(1.1f);
                Vector3 centre = door.DoorwayCenter;
                centre.y = door.transform.position.y;
                Vector3 n = door.transform.forward * side;
                if (!NavMesh.SamplePosition(centre - n * along + door.transform.right * lateral, out var from, 0.4f, NavMesh.AllAreas)) continue;
                if (!NavMesh.SamplePosition(centre + n * 2.6f, out var to, 1.2f, NavMesh.AllAreas)) continue;
                var agent = Spawn(from.position, n);
                yield return null;
                door.ServerSetOpen(true);
                yield return new WaitForSeconds(1f);
                float end = Time.time + 8f, noise = 0f;
                bool crossed = false;
                while (Time.time < end && !crossed)
                {
                    if (Time.time >= noise)
                    {
                        noise = Time.time + 0.5f;
                        StimulusService.TryEmit(StimulusType.StructureHit, to.position, LocalClientId);
                    }
                    yield return null;
                    crossed = Vector3.Dot(agent.transform.position - centre, n) > 0.8f;
                }
                if (!crossed) failures.Add($"lado={side} a={along} lat={lateral}: se queda en {agent.transform.position} (puerta {centre}), {agent.State}/{agent.Brain.Reason}, v={agent.Brain.Speed}, malla={agent.GetComponent<NavMeshAgent>().isOnNavMesh} camino={agent.GetComponent<NavMeshAgent>().pathStatus}");
                agent.NetworkObject.Despawn();
                yield return null;
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        /// <summary>Su presa se mete tras una puerta con tarjeta: no se queda pegado a ella.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator DoesNotWaitGluedToALockedDoor()
        {
            yield return WaitGrounded();
            var door = Door("Puerta_D-E_Llave");
            Vector3 centre = door.DoorwayCenter;
            centre.y = 0f;
            yield return TeleportLocal(centre + new Vector3(0f, 0.05f, -2f));
            player.transform.rotation = Quaternion.LookRotation(Vector3.back);
            Assert.IsTrue(NavMesh.SamplePosition(centre + new Vector3(2f, 0f, -6f), out var from, 2f, NavMesh.AllAreas));
            var agent = Spawn(from.position, centre - from.position);
            player.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            float end = Time.time + 8f;
            while (agent.State != CreatureState.Stalk && Time.time < end) yield return null;
            Debug.Log("[Puerta] " + agent.State + " " + agent.Brain.Reason);
            yield return TeleportLocal(centre + new Vector3(0f, 0.05f, 2f));
            player.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            float glued = 0f, worst = 0f;
            end = Time.time + 40f;
            float noise = 0f;
            while (Time.time < end)
            {
                if (Time.time >= noise)
                {
                    noise = Time.time + 1f;
                    StimulusService.TryEmit(StimulusType.Run, player.transform.position, LocalClientId);
                }
                bool near = Vector3.Distance(agent.transform.position, centre) < 1.6f;
                glued = near ? glued + Time.deltaTime : 0f;
                worst = Mathf.Max(worst, glued);
                yield return null;
            }
            Debug.Log($"[Puerta] máximo pegado {worst:0.0} s; acaba en {agent.transform.position} {agent.State} {agent.Brain.Reason}");
            Assert.Less(worst, 8f, agent.State + " " + agent.Brain.Reason);
        }
    }
}
