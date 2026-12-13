using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Observer;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Los gritos existen, son distintos y suenan fuerte. Si dan miedo, lo dice una persona.</summary>
    public class SoundTests
    {
        private static float Loudness(AudioClip clip, float seconds)
        {
            var data = new float[Mathf.Min(clip.samples, (int)(seconds * clip.frequency)) * clip.channels];
            Assert.IsTrue(clip.GetData(data, 0), clip.name);
            double sum = 0;
            foreach (float v in data) sum += v * v;
            return 20f * Mathf.Log10(Mathf.Sqrt((float)(sum / data.Length)) + 1e-6f);
        }

        [UnityTest]
        public IEnumerator ScreamsAreLoudFromTheFirstMoment()
        {
            yield return null;
            var screams = new[] { TrackerSounds.Scare, GuestSounds.Scream, ObserverSounds.Scream };
            CollectionAssert.AllItemsAreUnique(screams);
            foreach (var s in screams)
            {
                Assert.Greater(s.length, 1.75f, s.name + " dura lo que la cara");
                Assert.Greater(Loudness(s, 0.25f), -12f, s.name + " entra de golpe");
                Assert.Greater(Loudness(s, 1f), -8.5f, s.name);
            }
        }

        [Test]
        public void EveryRecordedSoundIsThere()
        {
            foreach (string n in new[] { "ambiente_fondo", "ambiente_tension", "golpe_caza", "golpe_mirada", "huesped_llamada", "huesped_alarido", "rastreador_aviso", "rastreador_rugido", "observador_huida", "observador_abre" })
                Assert.IsNotNull(SoundFiles.Get(n), n);
            for (int i = 1; i <= 8; i++) Assert.IsNotNull(SoundFiles.Get("lejos_" + i));
        }
    }
}
