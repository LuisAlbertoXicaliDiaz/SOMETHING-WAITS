using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sonidos provisionales generados por código para el prototipo (no hay assets de audio todavía).
    /// Se sustituirán por audio real; no forman parte del diseño sonoro definitivo.
    /// </summary>
    public static class ProceduralSounds
    {
        private const int Rate = 44100;
        private static AudioClip click, thunk, generatorStart, generatorHum;

        public static AudioClip Click => click ??= Make("proto_click", 0.05f, (t, i) => Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 90f));
        public static AudioClip Thunk => thunk ??= Make("proto_thunk", 0.18f, (t, i) => (Noise(i) * 0.6f + Mathf.Sin(2f * Mathf.PI * 90f * t)) * Mathf.Exp(-t * 22f));
        public static AudioClip GeneratorStart => generatorStart ??= Make("proto_gen_start", 1.2f,
            (t, i) => Mathf.Sin(2f * Mathf.PI * (30f + 40f * t) * t) * Mathf.Min(1f, t * 3f) * 0.8f + Noise(i) * 0.15f);
        public static AudioClip GeneratorHum => generatorHum ??= Make("proto_gen_hum", 1f,
            (t, i) => (Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.3f + Noise(i) * 0.05f) * 0.7f);

        private static AudioClip Make(string name, float seconds, System.Func<float, int, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate, i), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Ruido determinista (hash entero) para no depender de UnityEngine.Random.
        private static float Noise(int i)
        {
            unchecked
            {
                uint x = (uint)i * 747796405u + 2891336453u;
                x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
                x = (x >> 22) ^ x;
                return x / (float)uint.MaxValue * 2f - 1f;
            }
        }
    }
}
