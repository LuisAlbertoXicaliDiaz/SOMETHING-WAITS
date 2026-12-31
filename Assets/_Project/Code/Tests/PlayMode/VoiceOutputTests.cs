using System.Collections;
using NUnit.Framework;
using SomethingWaits.Net;
using SomethingWaits.Voice;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Lo que sale de verdad por los altavoces, no solo el volumen pedido: distancia, parar y volver a empezar.</summary>
    public sealed class VoiceOutputTests
    {
        private double phase, owed;

        [UnityTest, Timeout(60000)]
        public IEnumerator TheRealOutputFollowsTheVolumeAndComesBackAfterASilence()
        {
            // Lo que dejó sonando la prueba anterior (la música del menú) también saldría en la medida.
            foreach (var other in Object.FindObjectsByType<AudioSource>()) other.enabled = false;
            foreach (var other in Object.FindObjectsByType<AudioListener>()) other.enabled = false;
            var ear = new GameObject("oido").AddComponent<AudioListener>();
            var speaker = VoiceSpeaker.Create(ear.transform);
            var buffer = new VoiceBuffer();
            float level = 0f;
            IEnumerator Listen(float gain, bool talk, bool flat, bool play = true)
            {
                var data = new float[1024];
                float sum = 0f; int n = 0; owed = 0;
                for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
                {
                    if (talk) Tone(buffer);
                    if (play) speaker.Play(buffer, gain, 0f, flat); else speaker.Stop();
                    yield return null;
                    if (t < 0.4f) continue;
                    AudioListener.GetOutputData(data, 0);
                    foreach (float v in data) sum += v * v;
                    n += data.Length;
                }
                level = Mathf.Sqrt(sum / Mathf.Max(1, n));
                Debug.Log($"[Salida] volumen={gain} habla={talk} plano={flat} suena={speaker.IsPlaying} salida={level:F5} oyente={AudioListener.volume} reproduccion={AudioSettings.outputSampleRate}/{AudioSettings.driverCapabilities} espera={buffer.Waiting:F3}");
            }
            speaker.transform.position = Vector3.forward * 2f;
            yield return Listen(1f, true, false);
            float near = level;
            yield return Listen(0.1f, true, false);
            float far = level;
            yield return Listen(1f, true, true);
            yield return Listen(1f, false, false);
            yield return Listen(0f, false, false, play: false);
            yield return Listen(1f, true, false);
            float again = level;
            yield return Listen(0f, true, false, play: false);
            yield return Listen(1f, true, false);
            Object.Destroy(ear.gameObject);
            if (near < 1e-5f) Assert.Ignore("Este equipo no da salida de sonido en las pruebas.");
            Assert.AreEqual(0.1f, far / near, 0.03f);
            Assert.AreEqual(near, again, near * 0.2f, "Tras un silencio vuelve igual");
        }

        /// <summary>Flojito, 440 Hz, al ritmo del reloj.</summary>
        private void Tone(VoiceBuffer to)
        {
            owed += Time.unscaledDeltaTime * 48000;
            var chunk = new short[480];
            for (; owed >= 480; owed -= 480)
            {
                for (int i = 0; i < 480; i++) { chunk[i] = (short)(1000 * System.Math.Sin(phase)); phase += 2 * System.Math.PI * 440 / 48000; }
                to.Write(chunk, 1, 48000);
            }
        }
    }
}
