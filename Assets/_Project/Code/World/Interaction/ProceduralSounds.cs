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

        // ---------------- Laboratorio ----------------
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip doorSwing, doorSlide, consoleBeep, bell, rumble, ambience, clang;
        private static AudioClip[] steps;

        public static AudioClip DoorSwing => doorSwing ??= Make("door_swing", 0.75f, (t, i) =>
            Mathf.Sin(Tau * (210f + 60f * Mathf.Sin(t * 9f)) * t) * 0.10f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.6f))
            + (t > 0.55f ? (Noise(i) * 0.5f + Mathf.Sin(Tau * 75f * t)) * Mathf.Exp(-(t - 0.55f) * 26f) * 0.8f : 0f)
            + Noise(i) * Mathf.Exp(-t * 60f) * 0.5f);

        public static AudioClip DoorSlide => doorSlide ??= Make("door_slide", 1.1f, Filtered(0.12f, t =>
            Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * 1.6f + (t > 0.95f ? Mathf.Exp(-(t - 0.95f) * 40f) * 3f : 0f)));

        public static AudioClip ConsoleBeep => consoleBeep ??= Make("console", 0.5f, (t, i) =>
            Mathf.Sin(Tau * (t < 0.14f ? 660f : t < 0.2f ? 0f : 990f) * t) * 0.35f * Mathf.Exp(-Mathf.Repeat(t, 0.2f) * 6f));

        public static AudioClip ElevatorBell => bell ??= Make("elevator_bell", 1.8f, (t, i) =>
            (Mathf.Sin(Tau * 880f * t) + 0.5f * Mathf.Sin(Tau * 1764f * t) + 0.25f * Mathf.Sin(Tau * 2640f * t)) * 0.3f * Mathf.Exp(-t * 2.6f));

        public static AudioClip ElevatorRumble => rumble ??= Make("elevator_rumble", 6f, (t, i) =>
            (Mathf.Sin(Tau * 42f * t) * 0.5f + Mathf.Sin(Tau * 63.5f * t) * 0.25f + Noise(i / 24) * 0.15f) * Mathf.Sin(Mathf.PI * t / 6f));

        /// <summary>Bucle de 8 s: ciclos enteros para que no se note el corte.</summary>
        public static AudioClip Ambience => ambience ??= Make("ambience", 8f, (t, i) =>
            Mathf.Sin(Tau * 41f * t) * (0.32f + 0.1f * Mathf.Sin(Tau * t / 8f))
            + Mathf.Sin(Tau * 61.5f * t) * 0.16f
            + Mathf.Sin(Tau * 123.25f * t) * 0.04f * (1f + Mathf.Sin(Tau * t / 4f)));

        public static AudioClip DistantClang => clang ??= Make("distant_clang", 3f, (t, i) =>
            (Mathf.Sin(Tau * 173f * t) + Mathf.Sin(Tau * 241f * t) * 0.7f + Mathf.Sin(Tau * 397f * t) * 0.3f)
            * 0.2f * Mathf.Exp(-t * 1.7f) * Mathf.Min(1f, t * 60f));

        private static AudioClip heartbeat, drip, hatch, bandage, gasp;
        /// <summary>Tela que se tensa y manos que aprietan. Bucle.</summary>
        public static AudioClip Bandage => bandage ??= Soft("bandage", 1.6f, 0.4f, 1600f, Filtered(0.25f, t =>
            Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t / 0.8f * Mathf.PI * 2f)), 2f) * 0.9f + Mathf.Exp(-Mathf.Abs(Mathf.Repeat(t, 0.8f) - 0.55f) * 30f) * 0.6f), 0.02f);
        /// <summary>Aire que entra de golpe al recuperarse.</summary>
        public static AudioClip Gasp => gasp ??= Soft("gasp", 0.9f, 0.5f, 1400f, Filtered(0.20f, t =>
            t < 0.45f ? Mathf.Pow(t / 0.45f, 0.6f) : Mathf.Exp(-(t - 0.45f) * 7f) * 0.5f), 0.02f);
        /// <summary>Chapa de taquilla o tapa de contenedor.</summary>
        public static AudioClip Hatch => hatch ??= Soft("hatch", 0.6f, 0.5f, 1500f, (t, i) =>
            (Mathf.Sin(Tau * 310f * t) * 0.25f + Mathf.Sin(Tau * 487f * t) * 0.16f + Noise(i) * 0.35f) * Mathf.Exp(-t * 18f)
            + (t > 0.28f ? (Mathf.Sin(Tau * 142f * t) * 0.6f + Noise(i) * 0.3f) * Mathf.Exp(-(t - 0.28f) * 24f) : 0f));
        public static AudioClip Drip => drip ??= Make("drip", 0.22f, (t, i) =>
            Mathf.Sin(Tau * (620f + 2600f * t) * t) * Mathf.Exp(-t * 32f) * 0.5f + (t < 0.006f ? Noise(i) * 0.3f : 0f));
        public static AudioClip Heartbeat => heartbeat ??= Make("heartbeat", 0.42f, (t, i) =>
            Mathf.Sin(Tau * (54f - 30f * t) * t) * (Mathf.Exp(-t * 26f) + (t > 0.16f ? 0.7f * Mathf.Exp(-(t - 0.16f) * 24f) : 0f)));

        /// <summary>Crea los sonidos del laboratorio al cargar, no en mitad de la partida (evita tirones).</summary>
        public static void Prewarm()
        {
            _ = (Click, Thunk, GeneratorStart, GeneratorHum, DoorSwing, DoorSlide, ConsoleBeep);
            _ = (ElevatorBell, ElevatorRumble, Ambience, DistantClang, Heartbeat, Drip, Hatch, Footstep(0));
        }

        /// <summary>Paso de suela blanda: un apoyo sordo y un roce leve, sin golpe ni agudos.</summary>
        public static AudioClip Footstep(int index)
        {
            if (steps == null)
            {
                steps = new AudioClip[6];
                for (int k = 0; k < steps.Length; k++)
                {
                    float pitch = 66f + k * 4f, roll = 0.075f + k * 0.006f;
                    steps[k] = Soft("step_" + k, 0.26f, 0.5f, 620f + k * 45f, Filtered(0.10f,
                        t => Mathf.Min(1f, t * 90f) * Mathf.Exp(-t * 26f) * 1.1f + Mathf.Exp(-Mathf.Pow((t - roll) * 34f, 2f)) * 0.55f,
                        t => Mathf.Sin(Tau * pitch * t) * Mathf.Min(1f, t * 110f) * Mathf.Exp(-t * 32f) * 0.32f), 0.004f);
                }
            }
            return steps[((index % steps.Length) + steps.Length) % steps.Length];
        }

        /// <summary>Ruido con filtro paso bajo y una envolvente, más un tono opcional.</summary>
        public static System.Func<float, int, float> Filtered(float cutoff, System.Func<float, float> envelope, System.Func<float, float> tone = null)
        {
            float state = 0f;
            return (t, i) =>
            {
                state += (Noise(i) - state) * cutoff;
                return state * envelope(t) + (tone != null ? tone(t) : 0f);
            };
        }

        public static AudioClip Make(string name, float seconds, System.Func<float, int, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate, i), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Como <see cref="Make"/>, pero sin asperezas: quita los agudos, ajusta el pico y suaviza el principio y el final.
        /// <paramref name="cutoff"/> en Hz.
        /// </summary>
        public static AudioClip Soft(string name, float seconds, float peak, float cutoff, System.Func<float, int, float> sample, float fade = 0.006f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float k = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate), a = 0f, b = 0f, top = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                a += (sample(i / (float)Rate, i) - a) * k;
                b += (a - b) * k;
                data[i] = b;
                top = Mathf.Max(top, Mathf.Abs(b));
            }
            int edge = Mathf.Max(1, (int)(fade * Rate));
            for (int i = 0; i < n; i++) data[i] *= peak / top * Mathf.Clamp01(Mathf.Min(i, n - 1 - i) / (float)edge);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Como <see cref="Make"/>, pero a todo volumen: normaliza y satura con suavidad. Más <paramref name="drive"/> = más denso y áspero.
        /// </summary>
        public static AudioClip Loud(string name, float seconds, float drive, System.Func<float, int, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float peak = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                data[i] = sample(i / (float)Rate, i);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            float top = (float)System.Math.Tanh(drive);
            for (int i = 0; i < n; i++) data[i] = 0.98f * (float)System.Math.Tanh(data[i] / peak * drive) / top;
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Ruido determinista (hash entero) para no depender de UnityEngine.Random.
        public static float Noise(int i)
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
