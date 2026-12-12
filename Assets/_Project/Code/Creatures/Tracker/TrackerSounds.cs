using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Sonidos originales del Rastreador, generados por código. Son ruidos animales (aliento, chasquidos, chillido);
    /// no imitan voces (C-03).
    /// </summary>
    public static class TrackerSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip sniff, breath, growl, screech, hiss, hit, bang, step, claws;

        /// <summary>Olfateo: ráfagas cortas de aire. Bucle.</summary>
        public static AudioClip Sniff => sniff ??= ProceduralSounds.Make("tracker_sniff", 2.4f, ProceduralSounds.Filtered(0.34f, t =>
        {
            float a = 0f;
            foreach (float s in new[] { 0.05f, 0.27f, 0.47f, 0.66f, 1.45f, 1.70f }) a += Burst(t - s, 0.15f);
            return a * 1.5f + Burst(t - 0.95f, 0.45f) * 0.5f;
        }));

        /// <summary>Respiración ronca. Bucle.</summary>
        public static AudioClip Breath => breath ??= ProceduralSounds.Make("tracker_breath", 3.2f, ProceduralSounds.Filtered(0.10f,
            t => (Burst(t - 0.1f, 1.1f) * 1.5f + Burst(t - 1.6f, 1.4f) * 2.1f),
            t => Saw(t * 46f) * Burst(t - 1.6f, 1.4f) * 0.10f * (0.6f + 0.4f * Mathf.Sin(Tau * 21f * t))));

        public static AudioClip Growl => growl ??= ProceduralSounds.Make("tracker_growl", 1.5f, ProceduralSounds.Filtered(0.09f,
            t => Burst(t, 1.5f) * 1.3f,
            t => (Saw(t * (58f - 10f * t)) * 0.30f + Saw(t * 87f) * 0.14f) * Burst(t, 1.5f) * (0.55f + 0.45f * Mathf.Sin(Tau * 27f * t))));

        /// <summary>Aviso antes de lanzarse: chillido áspero que sube y cae.</summary>
        public static AudioClip Screech
        {
            get
            {
                if (screech != null) return screech;
                float a = 0f, b = 0f, air = 0f;
                const float dt = 1f / 44100f;
                return screech = ProceduralSounds.Make("tracker_screech", 1.45f, (t, i) =>
                {
                    float u = t / 1.45f, bendUp = Mathf.SmoothStep(0f, 1f, u * 6f);
                    float f = Mathf.Lerp(420f, 1180f, bendUp) * (1f - 0.45f * Mathf.SmoothStep(0f, 1f, (u - 0.45f) / 0.55f));
                    f *= 1f + 0.10f * Mathf.Sin(Tau * 38f * t) + 0.05f * Mathf.Sin(Tau * 61f * t);
                    a += f * dt;
                    b += f * 1.483f * dt;
                    air += (ProceduralSounds.Noise(i) - air) * 0.45f;
                    float envelope = Mathf.Min(1f, t * 22f) * Mathf.Pow(1f - u, 0.7f);
                    float rough = 0.62f + 0.38f * Mathf.Sin(Tau * 74f * t);
                    return (Mathf.Sin(Tau * a) * 0.34f + Saw(a * 0.5f) * 0.18f + Mathf.Sin(Tau * b) * 0.20f + air * 0.55f) * envelope * rough;
                });
            }
        }

        public static AudioClip Hiss => hiss ??= ProceduralSounds.Make("tracker_hiss", 0.55f, ProceduralSounds.Filtered(0.62f, t => Burst(t, 0.55f) * 0.95f));

        public static AudioClip Hit => hit ??= ProceduralSounds.Make("tracker_hit", 0.4f, ProceduralSounds.Filtered(0.30f,
            t => Mathf.Exp(-t * 24f) * 2.4f, t => Mathf.Sin(Tau * (92f - 90f * t) * t) * Mathf.Exp(-t * 13f) * 0.9f));

        /// <summary>Golpe contra una puerta cerrada.</summary>
        public static AudioClip Bang => bang ??= ProceduralSounds.Make("tracker_bang", 0.9f, ProceduralSounds.Filtered(0.22f,
            t => Mathf.Exp(-t * 30f) * 3f,
            t => (Mathf.Sin(Tau * 68f * t) * 0.8f + Mathf.Sin(Tau * 151f * t) * 0.3f + Mathf.Sin(Tau * 233f * t) * 0.18f) * Mathf.Exp(-t * 7f)));

        public static AudioClip Step => step ??= ProceduralSounds.Make("tracker_step", 0.16f, ProceduralSounds.Filtered(0.14f,
            t => Mathf.Exp(-t * 40f) * 1.8f, t => Mathf.Sin(Tau * 52f * t) * Mathf.Exp(-t * 34f) * 0.5f));

        public static AudioClip Claws => claws ??= ProceduralSounds.Make("tracker_claws", 0.09f, (t, i) =>
        {
            float a = 0f;
            foreach (float s in new[] { 0f, 0.017f, 0.029f, 0.051f })
                if (t >= s) a += Mathf.Exp(-(t - s) * 320f) * (ProceduralSounds.Noise(i) * 0.5f + Mathf.Sin(Tau * (2300f + s * 9000f) * t) * 0.4f);
            return a * 0.6f;
        });

        public static void Prewarm() => _ = (Sniff, Breath, Growl, Screech, Hiss, Hit, Bang, Step, Claws);

        private static float Burst(float t, float length) => t <= 0f || t >= length ? 0f : Mathf.Sin(t / length * Mathf.PI) * Mathf.Sin(t / length * Mathf.PI);
        private static float Saw(float x) => 2f * (x - Mathf.Floor(x)) - 1f;
    }
}
