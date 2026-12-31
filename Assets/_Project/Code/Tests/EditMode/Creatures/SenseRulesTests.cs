using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    public class SenseRulesTests
    {
        private TrackerDefinition d;

        [SetUp] public void SetUp() => d = ScriptableObject.CreateInstance<TrackerDefinition>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(d);

        private float See(float distance, float angle = 0f, float visibility = 1f) => SenseRules.AttentionPerSecond(distance, angle, visibility, d);

        [Test]
        public void SeesBetterUpClose()
        {
            Assert.Greater(See(3f), See(10f));
            Assert.Zero(See(d.ViewDistance + 0.1f));
        }

        [Test]
        public void DoesNotSeeBehindUnlessTouching()
        {
            Assert.Zero(See(4f, 170f));
            Assert.Greater(See(1f, 170f), 0f);
            Assert.Greater(See(4f, 10f), See(4f, 80f));
        }

        [Test]
        public void FlashlightIsSeenFromFartherAndCrouchingFromCloser()
        {
            float far = d.ViewDistance * 1.2f, near = d.ViewDistance * 0.8f;
            Assert.Zero(See(far));
            Assert.Greater(See(far, 0f, 1.5f), 0f);
            Assert.Greater(See(near), 0f);
            Assert.Zero(See(near, 0f, 0.6f));
        }

        [Test]
        public void WallsMuffleNoise()
        {
            var rule = new LinearDistanceAttenuation(0.6f);
            var noise = new Stimulus(1, StimulusType.Run, 25f, new Vector3(0, 0, 5), 0, 0);
            float open = SenseRules.Loudness(noise, Vector3.zero, 0, rule, d);
            Assert.Greater(open, SenseRules.Loudness(noise, Vector3.zero, 1, rule, d));
            Assert.Greater(SenseRules.Loudness(noise, Vector3.zero, 1, rule, d), SenseRules.Loudness(noise, Vector3.zero, 3, rule, d));
        }

        /// <summary>Lo que apaga un ruido cualquiera no apaga un escopetazo: retumba.</summary>
        [Test]
        public void AGunshotGoesThroughTheWholeBuilding()
        {
            var rule = new LinearDistanceAttenuation(0.6f);
            Stimulus At(StimulusType type) => new Stimulus(1, type, 90f, new Vector3(0, 0, 20f), 0, 0);
            Assert.Less(SenseRules.Loudness(At(StimulusType.Machinery), Vector3.zero, 9, rule, d), d.HearingThreshold);
            Assert.Greater(SenseRules.Loudness(At(StimulusType.Gunshot), Vector3.zero, 9, rule, d), d.HearingThreshold);
            Assert.Less(SenseRules.Loudness(At(StimulusType.Gunshot), Vector3.zero, 2, rule, d), SenseRules.Loudness(At(StimulusType.Gunshot), Vector3.zero, 0, rule, d));
        }

        /// <summary>El Observador es el de peor oído, pero el chirrido del escáner lo atrae desde el pasillo de su planta y no desde el quirófano.</summary>
        [TestCase(19.5f, 4, true)]
        [TestCase(28.1f, 3, false)]
        public void TheScannerReachesTheObserverOnlyOnItsSide(float distance, int walls, bool hears)
        {
            var observer = UnityEditor.AssetDatabase.LoadAssetAtPath<CreatureDefinition>("Assets/_Project/Data/Creatures/Observer.asset");
            var stimuli = UnityEditor.AssetDatabase.LoadAssetAtPath<StimulusSettings>("Assets/_Project/Data/World/StimulusSettings_Prototype.asset");
            var scanner = UnityEditor.AssetDatabase.LoadAssetAtPath<SampleVialSettings>("Assets/_Project/Data/Items/SampleVialSettings.asset");
            var shriek = new Stimulus(1, StimulusType.Machinery, stimuli.IntensityOf(StimulusType.Machinery) * scanner.ScanPulseNoiseScale, new Vector3(0, 0, distance), 0, 0);
            float loudness = SenseRules.Loudness(shriek, Vector3.zero, walls, new LinearDistanceAttenuation(stimuli.RangePerIntensityPoint), observer);
            Assert.AreEqual(hears, loudness >= observer.HearingThreshold, $"Le llega con {loudness:0.0}");
        }
    }
}
