using System;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    public class StimulusSettingsTests
    {
        // Handoff 003 §1.5 (escala 0–100). Criterio de aceptación 8.
        [TestCase(StimulusType.Walk, 10f)]
        [TestCase(StimulusType.Crouch, 3f)]
        [TestCase(StimulusType.Run, 25f)]
        [TestCase(StimulusType.DoorSlow, 8f)]
        [TestCase(StimulusType.DoorFast, 20f)]
        [TestCase(StimulusType.PickupItem, 5f)]
        [TestCase(StimulusType.StructureHit, 35f)]
        [TestCase(StimulusType.Machinery, 45f)]
        public void DefaultIntensitiesMatchHandoff(StimulusType type, float expected)
        {
            var s = ScriptableObject.CreateInstance<StimulusSettings>();
            try { Assert.AreEqual(expected, s.IntensityOf(type)); }
            finally { UnityEngine.Object.DestroyImmediate(s); }
        }

        [TestCase(StimulusType.Walk, 10f)]
        [TestCase(StimulusType.Run, 25f)]
        [TestCase(StimulusType.Machinery, 45f)]
        public void PrototypeAssetUsesHandoffIntensities(StimulusType type, float expected)
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<StimulusSettings>("Assets/_Project/Data/World/StimulusSettings_Prototype.asset");
            Assert.IsNotNull(asset);
            Assert.AreEqual(expected, asset.IntensityOf(type));
        }

        [Test]
        public void IntensitiesAreConfigurableAndClamped()
        {
            var s = ScriptableObject.CreateInstance<StimulusSettings>();
            try
            {
                s.SetIntensity(StimulusType.Run, 40f);
                Assert.AreEqual(40f, s.IntensityOf(StimulusType.Run));
                s.SetIntensity(StimulusType.Run, 500f);
                Assert.AreEqual(100f, s.IntensityOf(StimulusType.Run), "Escala 0–100");
            }
            finally { UnityEngine.Object.DestroyImmediate(s); }
        }

        [Test]
        public void VoicePingsAndQuickPhrasesAreNotStimuli()
        {
            // C-04, C-06 y handoff 003: esos canales no producen estímulos para las criaturas.
            var names = Enum.GetNames(typeof(StimulusType)).Select(n => n.ToLowerInvariant()).ToArray();
            foreach (var forbidden in new[] { "voice", "voz", "ping", "phrase", "frase", "chat" })
                Assert.IsFalse(names.Any(n => n.Contains(forbidden)), $"No debe existir un estímulo de tipo '{forbidden}'");
        }
    }

    public class StimulusLogTests
    {
        [Test]
        public void RecordsTypeIntensityPositionSourceAndOrder()
        {
            var log = new StimulusLog(8);
            log.Add(StimulusType.Walk, 10f, new Vector3(1, 0, 2), 3, 1.0);
            var s = log.Add(StimulusType.Machinery, 45f, Vector3.one, Stimulus.NoSource, 2.0);

            Assert.AreEqual(2, log.Count);
            Assert.AreEqual(2, s.Sequence);
            Assert.IsTrue(log.TryGetLatest(out var latest));
            Assert.AreEqual(StimulusType.Machinery, latest.Type);
            Assert.IsFalse(latest.HasSource, "La maquinaria puede no tener jugador responsable");
            Assert.AreEqual(3ul, log[0].SourceClientId);
            Assert.AreEqual(new Vector3(1, 0, 2), log[0].Position);
        }

        [Test]
        public void KeepsLatestWhenFull()
        {
            var log = new StimulusLog(3);
            for (int i = 0; i < 5; i++) log.Add(StimulusType.Walk, i, Vector3.zero, 0, i);
            Assert.AreEqual(3, log.Count);
            Assert.AreEqual(5, log.TotalRecorded);
            Assert.AreEqual(2f, log[0].Intensity, "Se descartan los más antiguos");
            CollectionAssert.AreEqual(new[] { 4f, 3f }, log.Latest(2).Select(x => x.Intensity).ToArray());
        }

        [Test]
        public void QueriesByRadiusAndTime()
        {
            var log = new StimulusLog(16);
            log.Add(StimulusType.Walk, 10f, new Vector3(0, 0, 0), 0, 1.0);
            log.Add(StimulusType.Run, 25f, new Vector3(5, 0, 0), 0, 2.0);
            log.Add(StimulusType.DoorFast, 20f, new Vector3(20, 0, 0), 0, 3.0);

            Assert.AreEqual(2, log.Query(Vector3.zero, 6f, 0.0).Count);
            Assert.AreEqual(1, log.Query(Vector3.zero, 6f, 1.5).Count, "Filtra por tiempo");
            Assert.AreEqual(1, log.CountOf(StimulusType.Run));
        }
    }

    public class StimulusAttenuationTests
    {
        [Test]
        public void LinearDistanceFallsToZeroAtRange()
        {
            var rule = new LinearDistanceAttenuation(0.6f);
            var run = new Stimulus(1, StimulusType.Run, 25f, Vector3.zero, 0, 0);
            Assert.AreEqual(15f, rule.RangeOf(25f), 1e-4f);
            Assert.AreEqual(25f, rule.Perceived(run, Vector3.zero), 1e-4f);
            Assert.AreEqual(12.5f, rule.Perceived(run, new Vector3(7.5f, 0, 0)), 1e-4f);
            Assert.AreEqual(0f, rule.Perceived(run, new Vector3(16f, 0, 0)));
        }

        [Test]
        public void RuleIsReplaceable()
        {
            IStimulusAttenuation rule = new NoAttenuation();
            var hit = new Stimulus(1, StimulusType.StructureHit, 35f, Vector3.zero, 0, 0);
            Assert.AreEqual(35f, rule.Perceived(hit, new Vector3(1000f, 0, 0)));
        }
    }

    public class FootstepClassifierTests
    {
        // Velocidades del handoff: caminar 3.2, correr 5.2, agachado 1.8.
        [TestCase(0.2f, false, null)]
        [TestCase(3.2f, false, StimulusType.Walk)]
        [TestCase(5.2f, false, StimulusType.Run)]
        [TestCase(1.8f, true, StimulusType.Crouch)]
        [TestCase(3.2f, true, StimulusType.Walk)]   // agachado pero demasiado rápido: no es sigilo
        [TestCase(5.2f, true, StimulusType.Run)]
        public void ClassifiesFromObservedSpeed(float speed, bool crouching, StimulusType? expected)
        {
            Assert.AreEqual(expected, FootstepClassifier.Classify(speed, crouching, 0.5f, 1.8f, 3.2f, 5.2f));
        }
    }
}
