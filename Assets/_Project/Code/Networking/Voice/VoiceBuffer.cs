using System;

namespace SomethingWaits.Net
{
    /// <summary>
    /// La voz de una persona entre la red y el altavoz: la escribe un hilo de Epic y la lee el de sonido de Unity.
    /// Espera un poco antes de empezar para tapar los tirones de la red, y si se acumula retraso salta a lo último. Solo memoria, menos de un segundo.
    /// </summary>
    public sealed class VoiceBuffer
    {
        /// <summary>Segundos que se guardan antes de empezar a sonar, y retraso a partir del cual se salta adelante.</summary>
        public const float Cushion = 0.06f, MostDelay = 0.25f;

        private readonly object gate = new object();
        private readonly float[] ring = new float[48000];
        private long head;
        private double tail;
        private int rate;
        private bool flowing;
        private float peak;
        private readonly VoiceGate filter;

        /// <param name="filter">Lo que se cuela por su micrófono se quita al llegar; null, tal cual.</param>
        public VoiceBuffer(VoiceGate filter = null) => this.filter = filter;

        /// <summary>Segundos pendientes de sonar.</summary>
        public float Waiting { get { lock (gate) return rate == 0 ? 0f : (float)((head - tail) / rate); } }

        public void Write(short[] samples, int channels, int sampleRate)
        {
            if (samples == null || channels < 1 || sampleRate < 8000 || sampleRate > 96000) return;
            lock (gate)
            {
                if (sampleRate != rate) { rate = sampleRate; tail = head; flowing = false; } // cambió de aparato a mitad
                int count = samples.Length / channels;
                for (int i = 0; i < count; i++)
                {
                    int sum = 0;
                    for (int c = 0; c < channels; c++) sum += samples[i * channels + c];
                    float value = sum / (channels * 32768f);
                    if (filter != null) value = filter.Next(value, sampleRate);
                    ring[head++ % ring.Length] = value;
                    peak = Math.Max(peak, Math.Abs(value));
                }
                if (head - tail > rate * MostDelay) tail = head - rate * (double)Cushion;
            }
        }

        /// <summary>Llena <paramref name="mono"/> al ritmo de salida; lo que falte, en silencio. Devuelve cuántas muestras eran voz.</summary>
        public int Read(float[] mono, int count, int outputRate)
        {
            Array.Clear(mono, 0, count);
            lock (gate)
            {
                if (rate == 0 || outputRate <= 0) return 0;
                if (!flowing)
                {
                    if (head - tail < rate * Cushion) return 0;
                    flowing = true;
                }
                double step = rate / (double)outputRate;
                for (int i = 0; i < count; i++)
                {
                    long at = (long)tail;
                    if (at + 1 >= head) { flowing = false; return i; }
                    float a = ring[at % ring.Length], b = ring[(at + 1) % ring.Length];
                    mono[i] = a + (b - a) * (float)(tail - at);
                    tail += step;
                }
                return count;
            }
        }

        /// <summary>Lo más fuerte que ha llegado desde la última vez que se preguntó, 0–1.</summary>
        public float TakePeak()
        {
            lock (gate) { float was = peak; peak = 0f; return was; }
        }

        /// <summary>Tira lo pendiente: quien vuelve a oírse no suena con retraso.</summary>
        public void Clear()
        {
            lock (gate) { tail = head; flowing = false; peak = 0f; }
        }
    }
}
