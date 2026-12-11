using System;
using NUnit.Framework;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    public class InteractionRulesTests
    {
        private static InteractionCheck Valid() => new InteractionCheck
        {
            Distance = 1f, MaxDistance = 3.25f, SecondsSinceLast = 10f, CooldownSeconds = 0.35f, Locked = false, Powered = true,
        };

        [Test]
        public void AcceptsValidRequest() => Assert.AreEqual(InteractionResult.Ok, InteractionRules.Evaluate(Valid()));

        [Test]
        public void RejectsTooFar()
        {
            var c = Valid();
            c.Distance = 3.3f;
            Assert.AreEqual(InteractionResult.TooFar, InteractionRules.Evaluate(c));
            c.Distance = float.NaN;
            Assert.AreEqual(InteractionResult.TooFar, InteractionRules.Evaluate(c));
        }

        [Test]
        public void IgnoresDuringCooldown()
        {
            var c = Valid();
            c.SecondsSinceLast = 0.1f;
            Assert.AreEqual(InteractionResult.Busy, InteractionRules.Evaluate(c));
        }

        [Test]
        public void RejectsLockedBeforeUnpowered()
        {
            var c = Valid();
            c.Locked = true;
            c.Powered = false;
            Assert.AreEqual(InteractionResult.Locked, InteractionRules.Evaluate(c));
            c.Locked = false;
            Assert.AreEqual(InteractionResult.NoPower, InteractionRules.Evaluate(c));
        }

        [Test]
        public void DistanceIsCheckedFirst()
        {
            var c = Valid();
            c.Distance = 50f;
            c.Locked = true;
            Assert.AreEqual(InteractionResult.TooFar, InteractionRules.Evaluate(c), "No revelamos si está cerrada desde lejos");
        }

        [Test]
        public void EveryRejectionExceptBusyHasText()
        {
            foreach (InteractionResult r in Enum.GetValues(typeof(InteractionResult)))
            {
                string text = InteractionText.Describe(r);
                if (r == InteractionResult.Ok || r == InteractionResult.Busy) Assert.IsNull(text, r.ToString());
                else Assert.IsFalse(string.IsNullOrEmpty(text), r.ToString());
            }
        }
    }

    public class PrototypeSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Proto_NetworkTest.unity";

        [Test]
        public void InSceneNetworkObjectsHaveUniqueIds()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var seen = new System.Collections.Generic.HashSet<uint>();
                int count = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var no in root.GetComponentsInChildren<NetworkObject>(true))
                    {
                        count++;
                        Assert.AreNotEqual(0u, no.PrefabIdHash, $"{no.name} no tiene identificador de red");
                        Assert.IsTrue(seen.Add(no.PrefabIdHash), $"{no.name} repite identificador de red");
                    }
                }
                Assert.GreaterOrEqual(count, 5, "Tres puertas, interruptor y generador");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
