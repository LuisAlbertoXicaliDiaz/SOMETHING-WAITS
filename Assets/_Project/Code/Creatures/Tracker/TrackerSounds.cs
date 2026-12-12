using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Sonidos originales del Rastreador, generados por código: aliento, chasquidos de garganta y estertor.
    /// Graves y suaves; asustan por lo cerca que suenan, no por lo fuerte. No imitan voces (C-03).
    /// </summary>
    public static class TrackerSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip sniff, breath, rattle, growl, screech, hiss, hit, bang, step, claws, scare, duct, surge;

        /// <summary>Olfateo: aire corto y húmedo, muy bajo. Bucle.</summary>
        public static AudioClip Sniff => sniff ??= ProceduralSounds.Soft("tracker_sniff", 3.0f, 0.5f, 1100f, ProceduralSounds.Filtered(0.16f, t =>
        {
            float a = 0f;
            foreach (float s in new[] { 0.10f, 0.36f, 0.60f, 1.70f }) a += Burst(t - s, 0.22f);
            return a + Burst(t - 2.1f, 0.75f) * 0.6f;
        }));

        /// <summary>Respiración lenta y mojada. Bucle.</summary>
        public static AudioClip Breath => breath ??= ProceduralSounds.Soft("tracker_breath", 4.4f, 0.6f, 780f, ProceduralSounds.Filtered(0.07f,
            t => Burst(t - 0.2f, 1.5f) * 1.1f + Burst(t - 2.1f, 2.0f) * 1.7f,
            t => Croak(t, 11f) * Burst(t - 2.1f, 2.0f) * 0.10f));

        /// <summary>Estertor: chasquidos lentos de garganta que se apagan. Es lo que delata que está cerca.</summary>
        public static AudioClip Rattle => rattle ??= ProceduralSounds.Soft("tracker_rattle", 2.6f, 0.6f, 950f, ProceduralSounds.Filtered(0.05f,
            t => Burst(t, 2.6f) * 0.7f,
            t => Croak(t, Mathf.Lerp(15f, 7f, t / 2.6f)) * Mathf.Min(1f, t * 3f) * (1f - t / 2.6f)));

        /// <summary>Ronquido muy grave.</summary>
        public static AudioClip Growl => growl ??= ProceduralSounds.Soft("tracker_growl", 2.0f, 0.7f, 420f, ProceduralSounds.Filtered(0.05f,
            t => Burst(t, 2.0f) * 0.9f,
            t => (Mathf.Sin(Tau * (48f - 5f * t) * t) * 0.6f + Saw(t * 43f) * 0.18f) * Burst(t, 2.0f) * (0.65f + 0.35f * Mathf.Sin(Tau * 17f * t))));

        /// <summary>Aviso antes de lanzarse: coge aire, el estertor se acelera y cae en un gemido grave. Sin chillido.</summary>
        public static AudioClip Screech => screech ??= ProceduralSounds.Soft("tracker_warning", 1.7f, 0.85f, 900f, ProceduralSounds.Filtered(0.12f,
            t => Burst(t, 0.75f) * 1.2f + Burst(t - 0.55f, 1.15f) * 0.9f,
            t =>
            {
                float u = Mathf.Clamp01((t - 0.45f) / 1.25f), body = Burst(t - 0.45f, 1.25f);
                float f = 128f - 46f * u;
                return Croak(t, 10f + 22f * t) * 0.30f * Mathf.Clamp01(t * 3f) * (1f - u)
                    + (Saw(t * f) * 0.30f + Saw(t * f * 1.06f) * 0.22f + Mathf.Sin(Tau * f * 0.5f * t) * 0.5f) * body * (0.75f + 0.25f * Mathf.Sin(Tau * 23f * t));
            }));

        public static AudioClip Hiss => hiss ??= ProceduralSounds.Soft("tracker_hiss", 0.6f, 0.5f, 1500f, ProceduralSounds.Filtered(0.25f, t => Burst(t, 0.6f)));

        public static AudioClip Hit => hit ??= ProceduralSounds.Soft("tracker_hit", 0.5f, 0.85f, 600f, ProceduralSounds.Filtered(0.20f,
            t => Mathf.Exp(-t * 24f) * 1.4f, t => Mathf.Sin(Tau * (78f - 60f * t) * t) * Mathf.Exp(-t * 10f)));

        /// <summary>Golpe contra una puerta cerrada: sordo, de cuerpo.</summary>
        public static AudioClip Bang => bang ??= ProceduralSounds.Soft("tracker_bang", 0.9f, 0.8f, 520f, ProceduralSounds.Filtered(0.15f,
            t => Mathf.Exp(-t * 30f) * 1.6f,
            t => (Mathf.Sin(Tau * 58f * t) * 0.8f + Mathf.Sin(Tau * 131f * t) * 0.2f) * Mathf.Exp(-t * 7f)));

        public static AudioClip Step => step ??= ProceduralSounds.Soft("tracker_step", 0.22f, 0.5f, 360f, ProceduralSounds.Filtered(0.10f,
            t => Mathf.Exp(-t * 32f), t => Mathf.Sin(Tau * 47f * t) * Mathf.Exp(-t * 26f) * 0.5f));

        public static AudioClip Claws => claws ??= ProceduralSounds.Soft("tracker_claws", 0.10f, 0.35f, 2200f, (t, i) =>
        {
            float a = 0f;
            foreach (float s in new[] { 0f, 0.021f, 0.037f, 0.060f })
                if (t >= s) a += Mathf.Exp(-(t - s) * 260f) * (ProceduralSounds.Noise(i) * 0.5f + Mathf.Sin(Tau * (1100f + s * 5000f) * t) * 0.3f);
            return a;
        }, 0.001f);

        /// <summary>Se arrastra por dentro de los conductos.</summary>
        public static AudioClip Duct => duct ??= ProceduralSounds.Soft("tracker_duct", 2.4f, 0.65f, 700f, ProceduralSounds.Filtered(0.10f,
            t => Burst(Mathf.Repeat(t, 0.8f), 0.8f) * 1.2f,
            t => Mathf.Sin(Tau * (104f + 9f * Mathf.Sin(t * 5f)) * t) * 0.22f * Burst(Mathf.Repeat(t + 0.2f, 0.8f), 0.5f)), 0.05f);

        /// <summary>Las luces ceden: zumbido eléctrico que se hunde.</summary>
        public static AudioClip Surge => surge ??= ProceduralSounds.Soft("tracker_surge", 1.6f, 0.55f, 800f, (t, i) =>
            (Saw(t * (100f - 26f * t)) * 0.4f + ProceduralSounds.Noise(i) * 0.25f * (Mathf.Sin(Tau * 31f * t) > 0.4f ? 1f : 0.1f)) * Mathf.Min(1f, t * 8f) * Mathf.Pow(1f - t / 1.6f, 1.5f), 0.03f);

        /// <summary>El susto: un golpe grave y un rugido ronco encima. Asusta por lo repentino, no por agudo.</summary>
        public static AudioClip Scare
        {
            get
            {
                if (scare != null) return scare;
                const float dt = 1f / 44100f;
                var phase = new float[5];
                float[] ratio = { 1f, 1.059f, 1.414f, 1.53f, 2.02f };
                return scare = ProceduralSounds.Soft("tracker_scare", 1.6f, 0.92f, 1900f, (t, i) =>
                {
                    float u = t / 1.6f;
                    float f = Mathf.Lerp(150f, 285f, Mathf.SmoothStep(0f, 1f, u * 9f)) * (1f - 0.42f * Mathf.SmoothStep(0f, 1f, (u - 0.35f) * 1.6f));
                    f *= 1f + 0.06f * Mathf.Sin(Tau * 27f * t);
                    float throat = 0f;
                    for (int k = 0; k < phase.Length; k++)
                    {
                        phase[k] += f * ratio[k] * dt;
                        throat += Saw(phase[k]) * 0.20f;
                    }
                    float rough = 0.65f + 0.35f * Mathf.Sin(Tau * 41f * t);
                    float slam = Mathf.Exp(-t * 7f) * (Mathf.Sin(Tau * (88f - 40f * Mathf.Min(t, 0.5f)) * t) * 1.5f + ProceduralSounds.Noise(i) * 0.5f);
                    return (throat * rough + ProceduralSounds.Noise(i) * 0.35f) * Mathf.Pow(1f - u, 0.8f) + slam;
                }, 0.002f);
            }
        }

        public static void Prewarm() => _ = (Sniff, Breath, Rattle, Growl, Screech, Hiss, Hit, Bang, Step, Claws, Scare, Duct, Surge);

        private static float Burst(float t, float length) => t <= 0f || t >= length ? 0f : Mathf.Sin(t / length * Mathf.PI) * Mathf.Sin(t / length * Mathf.PI);
        /// <summary>Chasquido de garganta que se repite con cierta irregularidad, con la resonancia de un pecho grande.</summary>
        private static float Croak(float t, float perSecond)
        {
            float x = t * perSecond + 0.35f * Mathf.Sin(t * 7.3f), u = (x - Mathf.Floor(x)) / perSecond;
            return Mathf.Exp(-u * 46f) * (Mathf.Sin(Tau * 172f * u) + 0.6f * Mathf.Sin(Tau * 311f * u) + 0.3f * Mathf.Sin(Tau * 540f * u));
        }

        private static float Saw(float x) => 2f * (x - Mathf.Floor(x)) - 1f;
    }
}
