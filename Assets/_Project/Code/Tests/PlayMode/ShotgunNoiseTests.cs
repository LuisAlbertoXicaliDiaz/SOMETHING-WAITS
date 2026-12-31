using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El escopetazo atrae a las criaturas desde cualquier punto del mapa (usuario, 2026-12-31).</summary>
    public abstract class ShotgunNoiseTests : HostSceneFixture
    {
        /// <summary>De una punta a la otra del suelo que pisan, con las paredes que haga falta, les llega a todas.</summary>
        [UnityTest]
        public IEnumerator EveryCreatureHearsItFromAnywhere()
        {
            yield return WaitGrounded();
            var floor = NavMesh.CalculateTriangulation().vertices;
            Vector3 min = floor.Aggregate(Vector3.Min), max = floor.Aggregate(Vector3.Max);
            float across = Vector3.Distance(min, max);
            float power = StimulusService.Instance.IntensityOf(StimulusType.Gunshot) * ShotgunSettings.Or(null).NoiseScale;
            var shot = new Stimulus(1, StimulusType.Gunshot, power, Vector3.zero, 0, 0);
            var deaf = new System.Collections.Generic.List<string>();
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:CreatureDefinition", new[] { "Assets/_Project/Data/Creatures" }))
            {
                var d = UnityEditor.AssetDatabase.LoadAssetAtPath<CreatureDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                float heard = SenseRules.Loudness(shot, Vector3.right * across, 99, StimulusService.Instance.Attenuation, d);
                Debug.Log($"[ruido] {gameObjectName} {across:0} m de punta a punta ({max - min}) · {d.name}: {heard:0.0} de {d.HearingThreshold:0.0}");
                if (heard < d.HearingThreshold) deaf.Add($"{d.name} {heard:0.0}/{d.HearingThreshold:0.0}");
            }
            CollectionAssert.IsEmpty(deaf, $"No lo oyen a {across:0} m");
        }

        private string gameObjectName => GetType().Name;

        /// <summary>Lejos y sin verlo: tras el disparo, el Rastreador viene hacia él.</summary>
        [UnityTest]
        public IEnumerator TheTrackerComesFromFarAway()
        {
            yield return WaitGrounded();
            Vector3 me = player.transform.position;
            Vector3 far = NavMesh.CalculateTriangulation().vertices.Where(v => Mathf.Abs(v.y - me.y) < 1.5f).OrderByDescending(v => Vector3.Distance(v, me)).First();
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(far, 3, "rastreador");
            yield return new WaitForSeconds(1f);
            Assert.AreNotEqual(CreatureState.Investigate, agent.Brain.State);
            var bag = player.GetComponent<PlayerInventory>();
            int slot = bag.ServerTryAdd(Enumerable.Range(1, bag.Catalog.Count).First(i => bag.Catalog.Get(i).Kind == ItemKind.Shotgun));
            bag.Select(slot);
            float before = Vector3.Distance(agent.transform.position, me);
            Assert.Greater(before, 40f);
            Assert.AreEqual(ItemUseResult.ShotgunFired, bag.ServerFireShotgun(slot, Vector3.up));
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"[ruido] {gameObjectName}: a {before:0} m, {agent.Brain.State}, va a {Vector3.Distance(agent.Brain.Goal, me):0.0} m del disparo");
            Assert.AreEqual(CreatureState.Investigate, agent.Brain.State);
            Assert.Less(Vector3.Distance(agent.Brain.Goal, me), 6f, "Va a donde sonó");
        }
    }

    public sealed class ShotgunNoiseLabTests : ShotgunNoiseTests { protected override string SceneToLoad => LabCaptureTests.LabScene; }

    public sealed class ShotgunNoiseForestTests : ShotgunNoiseTests { protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity"; }
}
