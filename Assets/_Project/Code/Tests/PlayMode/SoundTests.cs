using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Climber;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Observer;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Creatures.Hound;
using SomethingWaits.Creatures.Resident;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Los gritos existen, son distintos y suenan fuerte. Si dan miedo, lo dice una persona.</summary>
    public class SoundTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static float Loudness(AudioClip clip, float seconds)
        {
            var data = new float[Mathf.Min(clip.samples, (int)(seconds * clip.frequency)) * clip.channels];
            Assert.IsTrue(clip.GetData(data, 0), clip.name);
            double sum = 0;
            foreach (float v in data) sum += v * v;
            return 20f * Mathf.Log10(Mathf.Sqrt((float)(sum / data.Length)) + 1e-6f);
        }

        /// <summary>Las lámparas lejanas en pausa ocuparon las 32 voces y dejaron mudo todo menos el grito.</summary>
        [UnityTest]
        public IEnumerator TheGameIsNotMute()
        {
            yield return WaitGrounded();
            yield return new WaitForSeconds(2f);
            var flat = Object.FindObjectsByType<AudioSource>().Where(a => a.isPlaying && a.loop && a.spatialBlend < 0.01f && a.volume > 0.05f).ToArray();
            Assert.IsNotEmpty(flat, "Hay música o ambiente en marcha");
            foreach (var a in flat) Assert.IsFalse(a.isVirtual, $"{a.name} ({a.clip.name}) está en marcha pero no se oye: no quedan voces");
        }

        [UnityTest]
        public IEnumerator ScreamsAreLoudFromTheFirstMoment()
        {
            yield return null;
            var screams = new[] { TrackerSounds.Scare, GuestSounds.Scream, ObserverSounds.Scream, ClimberSounds.Scream, ResidentSounds.Scream, GoatSounds.Scream, HoundSounds.Scream };
            CollectionAssert.AllItemsAreUnique(screams);
            foreach (var s in screams)
            {
                Assert.Greater(s.length, 1.75f, s.name + " dura lo que la cara");
                Assert.Greater(Loudness(s, 0.25f), -8f, s.name + " entra de golpe");
                Assert.Greater(Loudness(s, 1f), -5.5f, s.name);
            }
            foreach (var s in screams.Concat(new[] { TrackerSounds.Roar, GuestSounds.Roar, ObserverSounds.Roar, ClimberSounds.Roar, ResidentSounds.Roar, GoatSounds.Roar, HoundSounds.Roar }))
            {
                var data = new float[s.samples * s.channels];
                s.GetData(data, 0);
                Assert.Less(data.Max(Mathf.Abs), 0.95f, s.name + " no recorta");
            }
            // Aviso, rugido y captura son sonidos distintos, y la captura es la más fuerte.
            CollectionAssert.AllItemsAreUnique(new[] { TrackerSounds.Screech, TrackerSounds.Growl, TrackerSounds.Hiss, TrackerSounds.Roar, TrackerSounds.Scare });
            Assert.Greater(Loudness(TrackerSounds.Scare, 1f), Loudness(TrackerSounds.Screech, 1f) + 4f);
            Assert.Greater(Loudness(GuestSounds.Scream, 1f), Loudness(GuestSounds.Shriek, 1f) + 4f);
            Assert.Greater(Loudness(ObserverSounds.Scream, 1f), Loudness(ObserverSounds.Flee, 1f) + 4f);
        }

        [UnityTest]
        public IEnumerator EverythingElseStepsAsideDuringTheCapture()
        {
            yield return WaitGrounded();
            var spawner = Object.FindAnyObjectByType<SomethingWaits.Creatures.Core.CreatureSpawner>();
            float normal = AudioListener.volume;
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            var agent = spawner.ServerSpawn(new Vector3(0f, 0f, -20f), 11);
            yield return Frames(3);
            agent.GetComponent<SomethingWaits.Creatures.Core.CreatureJumpscare>().Play(player.GetComponent<SomethingWaits.Players.PlayerCameraRig>().PlayerCamera);
            yield return Frames(2);
            Assert.Less(AudioListener.volume, normal * 0.1f, "Solo se oye la captura: no se suma nada que sature");
            Assert.AreEqual(normal, SomethingWaits.Players.PlayerPreferences.Volume * AudioMix.Effects, 0.001f, "El ajuste de la persona no cambia");
            yield return new WaitForSeconds(SomethingWaits.Creatures.Core.CreatureJumpscare.Seconds + 1.5f);
            Assert.AreEqual(normal, AudioListener.volume, 0.001f, "Vuelve");
        }

        [Test]
        public void EveryRecordedSoundIsThere()
        {
            foreach (string n in new[] { "ambiente_fondo", "ambiente_tension", "golpe_caza", "golpe_mirada", "huesped_llamada", "huesped_alarido", "rastreador_aviso", "rastreador_rugido", "observador_huida", "observador_abre", "trepador_huida", "residente_aviso", "cabrio_aviso", "cabrio_balido" })
                Assert.IsNotNull(SoundFiles.Get(n), n);
            for (int i = 1; i <= 8; i++) Assert.IsNotNull(SoundFiles.Get("lejos_" + i));
            foreach (var clip in HoundSounds.PrewarmSteps()) Assert.IsNotNull(clip, "Dogdi");
        }
    }
}
