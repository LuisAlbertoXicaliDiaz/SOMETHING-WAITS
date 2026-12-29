using System.Collections.Concurrent;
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
        private static AudioClip click, thunk, metalPanelHit, generatorStart, generatorHum;

        /// <summary>
        /// Usa la comparación sobrecargada de Unity (<c>slot != null</c>) en lugar de <c>??=</c> de C#.
        /// Con Domain Reload desactivado, un <see cref="AudioClip"/> destruido al salir de PlayMode sigue siendo
        /// no nulo en CLR pero nulo para Unity; este helper lo regenera siempre que haga falta.
        /// </summary>
        public static AudioClip Ensure(ref AudioClip slot, System.Func<AudioClip> build) =>
            computing ? build() : slot != null ? slot : (slot = build()); // en el hilo de síntesis ni se mira el hueco

        // ---------------- Cálculo en segundo plano (LoadWarmup) ----------------
        [System.ThreadStatic] private static bool computing;
        /// <summary>Calculado en el hilo de síntesis y aún sin su clip, por nombre.</summary>
        private static readonly ConcurrentDictionary<string, float[]> Ready = new();
        /// <summary>Nombres que ya tienen clip: no se vuelven a calcular.</summary>
        private static readonly ConcurrentDictionary<string, bool> Made = new();

        /// <summary>
        /// Solo en el hilo que la enciende: <see cref="Make"/>, <see cref="Soft"/> y <see cref="Loud"/> calculan y guardan las muestras
        /// sin tocar Unity, y devuelven null. Los generadores no pueden usar nada que no sea seguro fuera del hilo principal.
        /// </summary>
        public static bool ComputingOnly { get => computing; set => computing = value; }
        /// <summary>El último sonido calculado en este hilo (para el resumen).</summary>
        [System.ThreadStatic] internal static string LastComputed;

        private static bool AlreadyComputed(string name) => computing && (Made.ContainsKey(name) || Ready.ContainsKey(name));
        internal static void DropComputed() => Ready.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetComputed()
        {
            Ready.Clear();
            Made.Clear();
        }

        private static AudioClip Finish(string name, float[] data)
        {
            if (computing)
            {
                Ready[name] = data;
                LastComputed = name;
                return null;
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.hideFlags = HideFlags.HideAndDontSave;
            clip.SetData(data, 0);
            Made[name] = true;
            return clip;
        }

        public static AudioClip Click => Ensure(ref click, () => Make("proto_click", 0.05f, (t, i) => Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 90f)));
        public static AudioClip Thunk => Ensure(ref thunk, () => Make("proto_thunk", 0.18f, (t, i) => (Noise(i) * 0.6f + Mathf.Sin(2f * Mathf.PI * 90f * t)) * Mathf.Exp(-t * 22f)));
        /// <summary>Golpe seco y resonante contra una chapa metálica hueca (señuelo sonoro de almacén).</summary>
        public static AudioClip MetalPanelHit => Ensure(ref metalPanelHit, () => Soft("metal_panel_hit", 0.62f, 0.92f, 3400f, (t, i) =>
            (Noise(i) * 0.95f + Mathf.Sin(Tau * 760f * t) * 0.55f) * Mathf.Exp(-t * 68f)
            + (Mathf.Sin(Tau * 184f * t) * 0.85f + Mathf.Sin(Tau * 312f * t) * 0.52f + Mathf.Sin(Tau * 529f * t) * 0.30f) * Mathf.Exp(-t * 7.5f), 0.001f));
        public static AudioClip GeneratorStart => Ensure(ref generatorStart, () => Make("proto_gen_start", 1.2f,
            (t, i) => Mathf.Sin(2f * Mathf.PI * (30f + 40f * t) * t) * Mathf.Min(1f, t * 3f) * 0.8f + Noise(i) * 0.15f));
        public static AudioClip GeneratorHum => Ensure(ref generatorHum, () => Make("proto_gen_hum", 1f,
            (t, i) => (Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.3f + Noise(i) * 0.05f) * 0.7f));

        // ---------------- Laboratorio ----------------
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip doorSwing, doorSlide, consoleBeep, bell, rumble, ambience, clang, powerDown, cctvStatic, tubeBuzz, spark, lampCut, ratClaws;
        private static AudioClip[] steps;

        /// <summary>Zumbido grave de energía que cae (cinemática de inicio).</summary>
        public static AudioClip PowerDown => Ensure(ref powerDown, () => Soft("power_down", 2.4f, 0.72f, 900f, (t, i) =>
        {
            float k = Mathf.Clamp01(t / 2.4f);
            float freq = Mathf.Lerp(108f, 28f, k * k);
            float hum = Mathf.Sin(Tau * freq * t) * 0.55f + Mathf.Sin(Tau * freq * 2f * t) * 0.25f + Noise(i / 8) * 0.14f;
            float env = Mathf.Min(1f, t * 8f) * Mathf.Exp(-k * 1.9f);
            float pop = t < 0.06f ? Noise(i) * Mathf.Exp(-t * 55f) * 0.5f : 0f;
            return hum * env + pop;
        }, 0.01f));

        /// <summary>Chasquido de estática al cambiar de cámara de vigilancia en la cinemática.</summary>
        public static AudioClip CctvStatic => Ensure(ref cctvStatic, () => Soft("cctv_static", 0.22f, 0.5f, 7000f,
            (t, i) => Noise(i) * Mathf.Exp(-t * 9f) * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 60f * t))));
        /// <summary>Zumbido de un fluorescente averiado, en bucle: 120 Hz con armónicos ásperos. Dura 1 s exacto para que el bucle no salte.</summary>
        public static AudioClip TubeBuzz => Ensure(ref tubeBuzz, () => Make("tube_buzz", 1f, (t, i) =>
        {
            float w = 2f * Mathf.PI * 120f * t;
            float body = Mathf.Sin(w) * 0.5f + Mathf.Sin(2f * w) * 0.22f + Mathf.Sin(3f * w) * 0.14f + Mathf.Sign(Mathf.Sin(w)) * 0.06f;
            float wobble = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 3f * t);
            return (body * wobble + Noise(i) * 0.03f) * 0.55f;
        }));

        /// <summary>Chisporroteo corto de un tubo que hace contacto: chasquidos secos que se apagan.</summary>
        public static AudioClip Spark => Ensure(ref spark, () => Soft("spark", 0.55f, 0.75f, 9000f, (t, i) =>
        {
            float crackle = Mathf.PerlinNoise(t * 260f, 3.7f) > 0.62f ? Noise(i) : Noise(i) * 0.12f;
            return crackle * Mathf.Exp(-t * 7f);
        }));

        /// <summary>Una lámpara que muere: chasquido seco de relé y el zumbido que cae de golpe.</summary>
        public static AudioClip LampCut => Ensure(ref lampCut, () => Soft("lamp_cut", 0.5f, 0.7f, 5000f, (t, i) =>
        {
            float click = t < 0.03f ? Noise(i) * Mathf.Exp(-t * 160f) : 0f;
            float hum = Mathf.Sin(2f * Mathf.PI * 120f * t * (1f - t * 0.8f)) * Mathf.Exp(-t * 9f) * 0.45f;
            return click + hum;
        }));

        public const int RatSqueaks = 3;
        private static readonly AudioClip[] ratSqueaks = new AudioClip[RatSqueaks];

        /// <summary>
        /// Chillidos de rata: varias voces cortas e irregulares que suben y caen, con armónicos, aspereza de garganta y aire.
        /// Un tono puro suena a pitido; lo que lo hace animal es que ninguna voz se repite igual.
        /// </summary>
        public static AudioClip RatSqueak(int variant)
        {
            variant = Mathf.Clamp(variant, 0, RatSqueaks - 1);
            return Ensure(ref ratSqueaks[variant], () => BuildRatSqueak(variant));
        }

        private static AudioClip BuildRatSqueak(int variant)
        {
            var random = new System.Random(911 + variant * 37);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            int count = 4 + variant, main = random.Next(1, count - 1);
            var at = new float[count];
            var lasts = new float[count];
            var low = new float[count];
            var high = new float[count];
            var gain = new float[count];
            var top = new float[count];
            float end = 0.01f;
            for (int k = 0; k < count; k++)
            {
                bool cry = k == main; // una es el chillido de susto: más larga, alta y rasgada
                at[k] = end;
                lasts[k] = cry ? R(0.15f, 0.21f) : R(0.045f, 0.09f);
                low[k] = R(1500f, 2100f);
                high[k] = cry ? R(3300f, 3900f) : R(2400f, 3200f);
                gain[k] = cry ? 1f : R(0.4f, 0.75f);
                top[k] = R(0.25f, 0.5f);
                end += lasts[k] + R(0.025f, 0.11f);
            }
            float phase = 0f, wander = 0f, hiss = 0f;
            int current = 0;
            return Soft("rat_squeak_" + variant, end + 0.03f, 0.7f, 13000f, (t, i) =>
            {
                while (current < count - 1 && t >= at[current + 1]) current++;
                float u = (t - at[current]) / lasts[current];
                float noise = Noise(i);
                wander += (noise - wander) * 0.012f;
                float air = noise - hiss;
                hiss += air * 0.35f;
                if (u < 0f || u > 1f) return 0f;
                float bend = u < top[current] ? Mathf.Sin(u / top[current] * Mathf.PI * 0.5f) : Mathf.Cos((u - top[current]) / (1f - top[current]) * Mathf.PI * 0.42f);
                float f = Mathf.Lerp(low[current], high[current], bend) * (1f + wander * 0.55f + 0.018f * Mathf.Sin(Tau * 38f * t));
                phase += f / Rate;
                phase -= Mathf.Floor(phase);
                float w = Tau * phase;
                float voice = Mathf.Sin(w) + 0.62f * Mathf.Sin(2f * w + 0.4f) + 0.4f * Mathf.Sin(3f * w + 1.1f) + 0.2f * Mathf.Sin(4f * w) + 0.1f * Mathf.Sin(5f * w + 0.7f);
                float rasp = 1f - (current == main ? 0.5f : 0.3f) * (0.5f + 0.5f * Mathf.Sin(Tau * 92f * t + wander * 9f));
                float envelope = Mathf.Clamp01(u * 9f) * Mathf.Pow(1f - u, 0.55f);
                return (voice * rasp * 0.5f + air * 0.1f) * envelope * gain[current];
            });
        }

        /// <summary>Uñas de la rata contra el suelo: dos roces secos muy cortos.</summary>
        public static AudioClip RatClaws => Ensure(ref ratClaws, () => Soft("rat_claws", 0.05f, 0.6f, 7500f, (t, i) =>
            Noise(i) * Mathf.Exp(-t * 260f) + (t > 0.017f ? Noise(i + 911) * Mathf.Exp(-(t - 0.017f) * 320f) * 0.7f : 0f), 0.001f));

        /// <summary>Uñas arrastradas despacio por una chapa o unas tablas: tres pasadas, la última más larga.</summary>
        public static AudioClip ClawScrape => Ensure(ref clawScrape, () => Soft("claw_scrape", 2.1f, 0.85f, 5200f, (t, i) =>
        {
            float sum = 0f;
            for (int k = 0; k < 3; k++)
            {
                float from = k * 0.62f, length = k == 2 ? 0.8f : 0.46f, u = (t - from) / length;
                if (u <= 0f || u >= 1f) continue;
                float bite = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f)), 0.8f), pitch = 620f + k * 90f + 260f * u;
                float grind = Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 47f * t + 5f * Mathf.Sin(2f * Mathf.PI * 6.3f * t))); // salta y se engancha
                float squeal = Mathf.Sin(2f * Mathf.PI * pitch * t) * 0.16f + Mathf.Sin(2f * Mathf.PI * pitch * 2.76f * t) * 0.09f;
                sum += bite * (Noise(i + k * 7919) * (0.35f + 0.65f * grind) + squeal * (0.4f + 0.6f * grind));
            }
            return sum;
        }));
        private static AudioClip clawScrape;

        public static AudioClip DoorSwing => Ensure(ref doorSwing, () => Make("door_swing", 0.75f, (t, i) =>
            Mathf.Sin(Tau * (210f + 60f * Mathf.Sin(t * 9f)) * t) * 0.10f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.6f))
            + (t > 0.55f ? (Noise(i) * 0.5f + Mathf.Sin(Tau * 75f * t)) * Mathf.Exp(-(t - 0.55f) * 26f) * 0.8f : 0f)
            + Noise(i) * Mathf.Exp(-t * 60f) * 0.5f));

        public static AudioClip DoorSlide => Ensure(ref doorSlide, () => Make("door_slide", 1.1f, Filtered(0.12f, t =>
            Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * 1.6f + (t > 0.95f ? Mathf.Exp(-(t - 0.95f) * 40f) * 3f : 0f))));

        public static AudioClip ConsoleBeep => Ensure(ref consoleBeep, () => Make("console", 0.5f, (t, i) =>
            Mathf.Sin(Tau * (t < 0.14f ? 660f : t < 0.2f ? 0f : 990f) * t) * 0.35f * Mathf.Exp(-Mathf.Repeat(t, 0.2f) * 6f)));

        public static AudioClip ElevatorBell => Ensure(ref bell, () => Make("elevator_bell", 1.8f, (t, i) =>
            (Mathf.Sin(Tau * 880f * t) + 0.5f * Mathf.Sin(Tau * 1764f * t) + 0.25f * Mathf.Sin(Tau * 2640f * t)) * 0.3f * Mathf.Exp(-t * 2.6f)));

        public static AudioClip ElevatorRumble => Ensure(ref rumble, () => Make("elevator_rumble", 6f, (t, i) =>
            (Mathf.Sin(Tau * 42f * t) * 0.5f + Mathf.Sin(Tau * 63.5f * t) * 0.25f + Noise(i / 24) * 0.15f) * Mathf.Sin(Mathf.PI * t / 6f)));

        /// <summary>Bucle de 8 s: ciclos enteros para que no se note el corte.</summary>
        public static AudioClip Ambience => Ensure(ref ambience, () => Make("ambience", 8f, (t, i) =>
            Mathf.Sin(Tau * 41f * t) * (0.32f + 0.1f * Mathf.Sin(Tau * t / 8f))
            + Mathf.Sin(Tau * 61.5f * t) * 0.16f
            + Mathf.Sin(Tau * 123.25f * t) * 0.04f * (1f + Mathf.Sin(Tau * t / 4f))));

        public static AudioClip DistantClang => Ensure(ref clang, () => Make("distant_clang", 3f, (t, i) =>
            (Mathf.Sin(Tau * 173f * t) + Mathf.Sin(Tau * 241f * t) * 0.7f + Mathf.Sin(Tau * 397f * t) * 0.3f)
            * 0.2f * Mathf.Exp(-t * 1.7f) * Mathf.Min(1f, t * 60f)));

        private static AudioClip heartbeat, drip, hatch, bandage, gasp;
        /// <summary>Tela que se tensa y manos que aprietan. Bucle.</summary>
        public static AudioClip Bandage => Ensure(ref bandage, () => Soft("bandage", 1.6f, 0.4f, 1600f, Filtered(0.25f, t =>
            Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t / 0.8f * Mathf.PI * 2f)), 2f) * 0.9f + Mathf.Exp(-Mathf.Abs(Mathf.Repeat(t, 0.8f) - 0.55f) * 30f) * 0.6f), 0.02f));
        /// <summary>Aire que entra de golpe al recuperarse.</summary>
        public static AudioClip Gasp => Ensure(ref gasp, () => Soft("gasp", 0.9f, 0.5f, 1400f, Filtered(0.20f, t =>
            t < 0.45f ? Mathf.Pow(t / 0.45f, 0.6f) : Mathf.Exp(-(t - 0.45f) * 7f) * 0.5f), 0.02f));
        /// <summary>Chapa de taquilla o tapa de contenedor.</summary>
        public static AudioClip Hatch => Ensure(ref hatch, () => Soft("hatch", 0.6f, 0.5f, 1500f, (t, i) =>
            (Mathf.Sin(Tau * 310f * t) * 0.25f + Mathf.Sin(Tau * 487f * t) * 0.16f + Noise(i) * 0.35f) * Mathf.Exp(-t * 18f)
            + (t > 0.28f ? (Mathf.Sin(Tau * 142f * t) * 0.6f + Noise(i) * 0.3f) * Mathf.Exp(-(t - 0.28f) * 24f) : 0f)));
        public static AudioClip Drip => Ensure(ref drip, () => Make("drip", 0.22f, (t, i) =>
            Mathf.Sin(Tau * (620f + 2600f * t) * t) * Mathf.Exp(-t * 32f) * 0.5f + (t < 0.006f ? Noise(i) * 0.3f : 0f)));
        public static AudioClip Heartbeat => Ensure(ref heartbeat, () => Make("heartbeat", 0.42f, (t, i) =>
            Mathf.Sin(Tau * (54f - 30f * t) * t) * (Mathf.Exp(-t * 26f) + (t > 0.16f ? 0.7f * Mathf.Exp(-(t - 0.16f) * 24f) : 0f))));

        private static AudioClip glassCrunch, canRattle, glassThud;
        /// <summary>Cristal que cruje bajo la suela: muchos chasquidos cortos.</summary>
        public static AudioClip GlassCrunch => Ensure(ref glassCrunch, () => Soft("glass_crunch", 0.34f, 0.7f, 7000f, (t, i) =>
        {
            float sum = 0f;
            for (int k = 0; k < 9; k++)
            {
                float at = t - (k * 0.024f + (Noise(k * 31 + 5) + 1f) * 0.011f);
                if (at > 0f) sum += (Noise(i) * 0.7f + Mathf.Sin(Tau * (2300f + 420f * (k * 5 % 7)) * at) * 0.5f) * Mathf.Exp(-at * 120f) * (1f - k * 0.07f);
            }
            return sum;
        }, 0.001f));
        /// <summary>Lata vacía que rueda y golpea dos veces.</summary>
        public static AudioClip CanRattle => Ensure(ref canRattle, () => Soft("can_rattle", 0.55f, 0.6f, 4200f, (t, i) =>
        {
            float sum = 0f;
            foreach (float start in CanHits)
            {
                float at = t - start;
                if (at > 0f) sum += (Mathf.Sin(Tau * 1130f * at) + Mathf.Sin(Tau * 1870f * at) * 0.6f + Noise(i) * 0.5f) * Mathf.Exp(-at * 30f) * (1f - start * 1.4f);
            }
            return sum;
        }, 0.001f));
        private static readonly float[] CanHits = { 0f, 0.13f, 0.21f, 0.36f };
        /// <summary>Puñetazo sordo contra el cristal grueso de una cápsula llena de líquido.</summary>
        public static AudioClip GlassThud => Ensure(ref glassThud, () => Soft("glass_thud", 1.3f, 0.95f, 2600f, (t, i) =>
            (Noise(i) * 0.9f + Mathf.Sin(Tau * 68f * t) * 1.2f) * Mathf.Exp(-t * 24f)
            + (Mathf.Sin(Tau * 410f * t) * 0.5f + Mathf.Sin(Tau * 655f * t) * 0.3f) * Mathf.Exp(-t * 6f)
            + (t > 0.3f ? (Noise(i) * 0.5f + Mathf.Sin(Tau * 60f * t)) * Mathf.Exp(-(t - 0.3f) * 26f) * 0.7f : 0f), 0.001f));

        private static AudioClip paper, ductStep, splash, siren, steam;
        private static AudioClip flareIgnite, flareBurn, syringeUse, wedgePlace, wedgeBreak;
        private static AudioClip vialClink;
        /// <summary>Tintineo de cristal: algo vivo golpeando por dentro del vial de muestra (no es estímulo para criaturas).</summary>
        public static AudioClip VialClink => Ensure(ref vialClink, () => Soft("vial_clink", 0.28f, 0.56f, 9500f, (t, i) =>
        {
            float hit1 = (Mathf.Sin(Tau * 2680f * t) * 0.55f + Mathf.Sin(Tau * 4190f * t) * 0.32f + Mathf.Sin(Tau * 6120f * t) * 0.16f + Noise(i) * 0.08f) * Mathf.Exp(-t * 36f);
            float t2 = t - 0.105f;
            float hit2 = t2 > 0f ? (Mathf.Sin(Tau * 2840f * t2) * 0.45f + Mathf.Sin(Tau * 4420f * t2) * 0.25f + Noise(i + 131) * 0.06f) * Mathf.Exp(-t2 * 42f) : 0f;
            return hit1 + hit2;
        }, 0.001f));
        private static AudioClip whistle;
        /// <summary>Chiflido con los dedos, de dos golpes: el de avisar («aguas»).</summary>
        public static AudioClip Whistle => Ensure(ref whistle, BuildWhistle);

        private static AudioClip BuildWhistle()
        {
            float phase = 0f;
            return Soft("chiflido", 0.98f, 0.62f, 9000f, (t, i) =>
            {
                bool second = t > 0.40f;
                float at = second ? t - 0.40f : t, lasts = second ? 0.52f : 0.30f, u = at / lasts;
                if (u >= 1f) return 0f;
                float f = second ? Mathf.Lerp(1750f, 3050f, Mathf.Clamp01(u * 3.2f)) - 1250f * Mathf.Clamp01((u - 0.42f) / 0.58f) : Mathf.Lerp(1500f, 2700f, Mathf.SmoothStep(0f, 1f, u));
                phase += f * (1f + 0.006f * Mathf.Sin(Tau * 27f * t)) / Rate;
                phase -= Mathf.Floor(phase);
                float body = Mathf.Sin(Tau * phase) + 0.16f * Mathf.Sin(Tau * 2f * phase);
                return (body * 0.62f + Noise(i) * 0.07f) * Mathf.Clamp01(u * 16f) * Mathf.Pow(1f - u, 0.45f);
            }, 0.004f);
        }
        /// <summary>Raspado inicial y chispazo al encender una bengala de emergencia.</summary>
        public static AudioClip FlareIgnite => Ensure(ref flareIgnite, () => Soft("flare_ignite", 0.45f, 0.72f, 7500f, (t, i) =>
        {
            float strike = t < 0.14f ? Noise(i) * Mathf.Sin(Mathf.PI * (t / 0.14f)) * 0.65f : 0f;
            float flare = t >= 0.08f ? (Noise(i) * (Mathf.PerlinNoise(t * 210f, 1.9f) > 0.45f ? 1f : 0.35f)) * Mathf.Min(1f, (t - 0.08f) * 18f) * Mathf.Exp(-(t - 0.08f) * 3.8f) : 0f;
            return strike + flare;
        }, 0.005f));
        /// <summary>Chisporroteo constante de la bengala ardiendo (bucle de 1,5 s).</summary>
        public static AudioClip FlareBurn => Ensure(ref flareBurn, () => Soft("flare_burn", 1.5f, 0.48f, 6800f, (t, i) =>
        {
            float hiss = Noise(i) * (0.45f + 0.15f * Mathf.Sin(Tau * (t / 1.5f) * 3f));
            float pop = Mathf.PerlinNoise(t * 165f, 4.1f) > 0.74f ? Noise(i * 3 + 7) * 0.85f : 0f;
            return hiss + pop;
        }, 0.015f));
        /// <summary>Clic seco y breve soplo presurizado de la jeringa de adrenalina.</summary>
        public static AudioClip SyringeUse => Ensure(ref syringeUse, () => Soft("syringe_use", 0.34f, 0.58f, 5200f, (t, i) =>
        {
            float click = t < 0.04f ? (Noise(i) * 0.5f + Mathf.Sin(Tau * 1650f * t) * 0.6f) * Mathf.Exp(-t * 95f) : 0f;
            float hiss = t >= 0.04f ? Noise(i) * Mathf.Exp(-(t - 0.04f) * 11f) * 0.42f : 0f;
            return click + hiss;
        }, 0.003f));
        /// <summary>Roce corto y golpe sordo al encajar una cuña bajo una puerta.</summary>
        public static AudioClip WedgePlace => Ensure(ref wedgePlace, () => Soft("wedge_place", 0.24f, 0.52f, 2200f, (t, i) =>
        {
            float slide = t < 0.09f ? Noise(i) * Mathf.Sin(Mathf.PI * t / 0.09f) * 0.32f : 0f;
            float thud = t >= 0.07f ? (Mathf.Sin(Tau * 135f * (t - 0.07f)) * 0.85f + Noise(i) * 0.35f) * Mathf.Exp(-(t - 0.07f) * 26f) : 0f;
            return slide + thud;
        }, 0.003f));
        /// <summary>Chasquido al romperse la cuña cuando la criatura fuerza la puerta.</summary>
        public static AudioClip WedgeBreak => Ensure(ref wedgeBreak, () => Soft("wedge_break", 0.30f, 0.78f, 4600f, (t, i) =>
            (Noise(i) * 0.95f + Mathf.Sin(Tau * 420f * t) * 0.55f + Mathf.Sin(Tau * 190f * t) * 0.65f) * Mathf.Exp(-t * 24f), 0.002f));
        /// <summary>Fuga de vapor: soplido que arranca de golpe y se apaga.</summary>
        public static AudioClip Steam => Ensure(ref steam, () => Soft("steam", 2.6f, 0.4f, 6500f, Filtered(0.6f, t => Mathf.Min(1f, t * 14f) * Mathf.Exp(-t * 0.5f) * Mathf.Clamp01((2.6f - t) * 2.2f)), 0.02f));
        /// <summary>Hoja que se roza con los dedos.</summary>
        public static AudioClip Paper => Ensure(ref paper, () => Soft("paper", 0.32f, 0.35f, 5200f, Filtered(0.55f, t =>
            Mathf.Exp(-Mathf.Pow((t - 0.07f) * 26f, 2f)) + Mathf.Exp(-Mathf.Pow((t - 0.20f) * 22f, 2f)) * 0.7f), 0.01f));
        /// <summary>Rodilla o mano sobre la chapa de un conducto: golpe hueco con eco corto.</summary>
        public static AudioClip DuctStep => Ensure(ref ductStep, () => Soft("duct_step", 0.7f, 0.6f, 1900f, (t, i) =>
            Noise(i) * Mathf.Exp(-t * 70f) * 0.5f
            + (Mathf.Sin(Tau * 118f * t) * 0.8f + Mathf.Sin(Tau * 203f * t) * 0.4f + Mathf.Sin(Tau * 347f * t) * 0.2f) * Mathf.Exp(-t * 13f)
            + (t > 0.11f ? Mathf.Sin(Tau * 121f * (t - 0.11f)) * Mathf.Exp(-(t - 0.11f) * 11f) * 0.28f : 0f), 0.002f));
        /// <summary>Pisada en agua poco profunda.</summary>
        public static AudioClip Splash => Ensure(ref splash, () => Soft("splash", 0.42f, 0.5f, 3400f, Filtered(0.35f,
            t => Mathf.Min(1f, t * 60f) * Mathf.Exp(-t * 15f) * 1.2f,
            t => Mathf.Sin(Tau * (340f + 900f * t) * t) * Mathf.Exp(-Mathf.Pow((t - 0.12f) * 22f, 2f)) * 0.30f), 0.004f));
        /// <summary>Sirena grave del ascensor. Bucle de 2,4 s con ciclos enteros.</summary>
        public static AudioClip Siren => Ensure(ref siren, () => Make("siren", 2.4f, (t, i) =>
        {
            float phase = Tau * 400f * t - 90f * 2.4f * Mathf.Cos(Tau * t / 2.4f);
            return (Mathf.Sin(phase) + Mathf.Sin(phase * 2f) * 0.35f + Mathf.Sin(phase * 3f) * 0.14f) * 0.42f;
        }));

        /// <summary>Crea los sonidos del laboratorio al cargar, no en mitad de la partida (evita tirones).</summary>
        public static void Prewarm()
        {
            _ = (Click, Thunk, MetalPanelHit, GeneratorStart, GeneratorHum, DoorSwing, DoorSlide, ConsoleBeep);
            _ = (ElevatorBell, ElevatorRumble, Ambience, DistantClang, Heartbeat, Drip, Hatch, Footstep(0));
            _ = (GlassCrunch, CanRattle, GlassThud);
            _ = (Paper, DuctStep, Splash, Siren, Steam, FlareIgnite, FlareBurn, SyringeUse, WedgePlace, WedgeBreak);
            _ = VialClink;
        }

        /// <summary>Un sonido por paso, para generarlos poco a poco al cargar la partida (<see cref="LoadWarmup"/>).</summary>
        public static System.Collections.Generic.IEnumerable<object> PrewarmSteps()
        {
            yield return Click;
            yield return Thunk;
            yield return MetalPanelHit;
            yield return GeneratorStart;
            yield return GeneratorHum;
            yield return PowerDown;
            yield return CctvStatic;
            yield return TubeBuzz;
            yield return Spark;
            yield return LampCut;
            for (int i = 0; i < RatSqueaks; i++) yield return RatSqueak(i);
            yield return RatClaws;
            yield return ClawScrape;
            yield return DoorSwing;
            yield return DoorSlide;
            yield return ConsoleBeep;
            yield return ElevatorBell;
            yield return ElevatorRumble;
            yield return Ambience;
            yield return DistantClang;
            yield return Bandage;
            yield return Gasp;
            yield return Hatch;
            yield return Drip;
            yield return Heartbeat;
            yield return GlassCrunch;
            yield return CanRattle;
            yield return GlassThud;
            yield return VialClink;
            yield return Whistle;
            yield return FlareIgnite;
            yield return FlareBurn;
            yield return SyringeUse;
            yield return WedgePlace;
            yield return WedgeBreak;
            yield return Steam;
            yield return Paper;
            yield return DuctStep;
            yield return Splash;
            yield return Siren;
            for (int i = 0; i < 6; i++) yield return Footstep(i);
        }

        /// <summary>Paso de suela blanda: un apoyo sordo y un roce leve, sin golpe ni agudos.</summary>
        public static AudioClip Footstep(int index)
        {
            const int stepCount = 6;
            int idx = ((index % stepCount) + stepCount) % stepCount;
            if (computing) return BuildFootstep(idx);
            if (steps == null || steps.Length != stepCount) steps = new AudioClip[stepCount];
            return Ensure(ref steps[idx], () => BuildFootstep(idx));
        }

        private static AudioClip BuildFootstep(int idx)
        {
            float pitch = 66f + idx * 4f, roll = 0.075f + idx * 0.006f;
            return Soft("step_" + idx, 0.26f, 0.5f, 620f + idx * 45f, Filtered(0.10f,
                t => Mathf.Min(1f, t * 90f) * Mathf.Exp(-t * 26f) * 1.1f + Mathf.Exp(-Mathf.Pow((t - roll) * 34f, 2f)) * 0.55f,
                t => Mathf.Sin(Tau * pitch * t) * Mathf.Min(1f, t * 110f) * Mathf.Exp(-t * 32f) * 0.32f), 0.004f);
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
            if (AlreadyComputed(name)) return null;
            if (!computing && Ready.TryRemove(name, out var done)) return Finish(name, done);
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate, i), -1f, 1f);
            return Finish(name, data);
        }

        /// <summary>
        /// Como <see cref="Make"/>, pero sin asperezas: quita los agudos, ajusta el pico y suaviza el principio y el final.
        /// <paramref name="cutoff"/> en Hz.
        /// </summary>
        public static AudioClip Soft(string name, float seconds, float peak, float cutoff, System.Func<float, int, float> sample, float fade = 0.006f)
        {
            if (AlreadyComputed(name)) return null;
            if (!computing && Ready.TryRemove(name, out var done)) return Finish(name, done);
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
            return Finish(name, data);
        }

        /// <summary>
        /// Como <see cref="Make"/>, pero a todo volumen: normaliza y satura con suavidad. Más <paramref name="drive"/> = más denso y áspero.
        /// </summary>
        public static AudioClip Loud(string name, float seconds, float drive, System.Func<float, int, float> sample)
        {
            if (AlreadyComputed(name)) return null;
            if (!computing && Ready.TryRemove(name, out var done)) return Finish(name, done);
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
            return Finish(name, data);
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
