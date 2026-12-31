using SomethingWaits.Net;
using UnityEngine;

namespace SomethingWaits.Voice
{
    /// <summary>
    /// El altavoz de una persona. Unity reparte entre los oídos un sonido constante según dónde esté, y aquí se multiplica por la voz:
    /// así se sitúa sin el retraso de un clip en directo. El volumen y el filtro los pone <see cref="VoiceChat"/>.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VoiceSpeaker : MonoBehaviour
    {
        private const float Open = 20000f;
        /// <summary>
        /// Una voz nunca pasa de <see cref="Ceiling"/>: el resto es para el juego. Al 200 % llegaba al doble del máximo, saturaba la salida y tapaba
        /// la cinemática y el ascensor (usuario, 2026-12-30). Con la mitad se quedaba corta («muy baja aunque esté al máximo», 2026-12-31): ahora, tres cuartos.
        /// El tope va antes de la distancia: si no, de lejos seguía sonando a tope.
        /// </summary>
        internal const float Ceiling = 0.75f, Knee = 0.42f, Boost = 1.8f;
        private static AudioClip steady;

        private AudioSource source;
        private volatile VoiceBuffer buffer;
        private volatile float gain, push = 1f, cutoff = Open;
        private int outputRate = 48000;
        private float[] mono;
        private float heldGain, low;

        public bool IsPlaying => source != null && source.isPlaying;
        public AudioSource Source => source;
        public float Gain => gain;
        public bool IsMuffled => cutoff < 1500f;

        public static VoiceSpeaker Create(Transform parent)
        {
            var go = new GameObject("Voz de un compañero");
            go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<VoiceSpeaker>();
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.priority = 0; // hay 32 voces y las lámparas ocupan muchas: la de un compañero no se pierde
            source.dopplerLevel = 0f;
            source.spread = 30f;
            source.rolloffMode = AudioRolloffMode.Linear; // la distancia la calcula VoiceRules
            source.minDistance = 5000f;
            source.maxDistance = 5001f;
            source.ignoreListenerVolume = true; // el oyente lleva el volumen de los efectos
            if (steady == null)
            {
                steady = AudioClip.Create("Voz", 4800, 1, 48000, false);
                var ones = new float[4800];
                System.Array.Fill(ones, 1f);
                steady.SetData(ones, 0);
            }
            source.clip = steady;
        }

        /// <param name="loudness">El ajuste de cada uno: sube a quien suena flojo sin pasar del tope.</param>
        /// <param name="flat">Sin sitio en el mapa: igual por los dos oídos.</param>
        public void Play(VoiceBuffer from, float volume, float wallCutoff, bool flat, float loudness = 1f)
        {
            if (buffer != from) { buffer = from; heldGain = 0f; }
            gain = volume;
            push = loudness;
            cutoff = wallCutoff > 0f ? wallCutoff : Open;
            source.spatialBlend = flat ? 0f : 1f;
            if (source.isPlaying) return;
            outputRate = AudioSettings.outputSampleRate;
            source.Play();
        }

        /// <summary>Parar, nunca pausar: una fuente en pausa sigue ocupando una voz.</summary>
        public void Stop()
        {
            gain = 0f;
            if (source.isPlaying) source.Stop();
        }

        private static float Soft(float x)
        {
            float size = Mathf.Abs(x);
            return size <= Knee ? x : Mathf.Sign(x) * (Knee + (Ceiling - Knee) * (1f - Mathf.Exp(-(size - Knee) / (Ceiling - Knee))));
        }

        private void OnAudioFilterRead(float[] data, int channels) => Mix(data, channels, outputRate);

        /// <summary>Hilo de sonido. Interno para pruebas.</summary>
        internal void Mix(float[] data, int channels, int rate)
        {
            int count = data.Length / channels;
            if (mono == null || mono.Length < count) mono = new float[count];
            var from = buffer;
            if (from == null) System.Array.Clear(mono, 0, count);
            else from.Read(mono, count, rate);
            float target = gain, drive = Boost * push, step = (target - heldGain) / count, pass = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / rate);
            bool muffled = cutoff < Open;
            for (int i = 0; i < count; i++)
            {
                heldGain += step; // sin chasquidos al cambiar de volumen
                low += (mono[i] - low) * pass;
                float value = Soft((muffled ? low : mono[i]) * drive) * heldGain;
                for (int c = 0; c < channels; c++) data[i * channels + c] *= value;
            }
            heldGain = target;
        }
    }
}
