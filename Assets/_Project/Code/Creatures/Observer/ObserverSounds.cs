using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Observer
{
    /// <summary>
    /// Sonidos originales del Observador: articulaciones secas, ojos húmedos y una nota que casi no se oye.
    /// Quieto no suena: el silencio repentino es la señal. No imitan voces (C-03).
    /// </summary>
    public static class ObserverSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip creak, stare, step, sizzle, flee, rip, roar, scream, surge, door;

        /// <summary>Se mueve: madera y hueso que ceden. Bucle.</summary>
        public static AudioClip Creak => creak ??= ProceduralSounds.Soft("observer_creak", 3.2f, 0.5f, 1300f, (t, i) =>
        {
            float a = 0f;
            foreach (var (at, length, f) in new[] { (0.05f, 0.7f, 92f), (0.95f, 0.45f, 121f), (1.6f, 0.85f, 78f), (2.6f, 0.5f, 108f) })
            {
                float u = t - at;
                if (u <= 0f || u >= length) continue;
                // Fricción a saltos: un chasquido por ciclo, cada vez más lento.
                float x = u * Mathf.Lerp(f, f * 0.45f, u / length) * 0.5f, k = x - Mathf.Floor(x);
                a += Mathf.Exp(-k * 9f) * (Mathf.Sin(Tau * 410f * u) * 0.5f + ProceduralSounds.Noise(i) * 0.4f) * Mathf.Sin(u / length * Mathf.PI);
            }
            return a;
        }, 0.05f);

        /// <summary>Al descubrirlo mirándote: una nota grave que sube desde nada.</summary>
        public static AudioClip Stare => stare ??= ProceduralSounds.Soft("observer_stare", 3.4f, 0.5f, 460f, (t, i) =>
        {
            float swell = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t / 3.4f) * Mathf.PI), 1.5f);
            return (Mathf.Sin(Tau * 49f * t) + Mathf.Sin(Tau * 51.9f * t) * 0.9f + Mathf.Sin(Tau * 73.4f * t) * 0.4f) * swell;
        }, 0.1f);

        public static AudioClip Step => step ??= ProceduralSounds.Soft("observer_step", 0.18f, 0.45f, 1700f, (t, i) =>
            (Mathf.Sin(Tau * 640f * t) * 0.35f + ProceduralSounds.Noise(i) * 0.35f) * Mathf.Exp(-t * 90f) + Mathf.Sin(Tau * 71f * t) * Mathf.Exp(-t * 32f) * 0.6f, 0.002f);

        /// <summary>La luz le hace daño: crepita. Es lo que os dice que funciona. Bucle.</summary>
        public static AudioClip Sizzle => sizzle ??= ProceduralSounds.Soft("observer_sizzle", 1.6f, 0.45f, 2600f, (t, i) =>
            ProceduralSounds.Noise(i) * (ProceduralSounds.Noise(i / 190) > 0.35f ? 0.8f : 0.14f) + Mathf.Sin(Tau * 58f * t) * 0.15f, 0.08f);

        /// <summary>Huye de la luz.</summary>
        public static AudioClip Flee => flee ??= ProceduralSounds.Soft("observer_flee", 1.4f, 0.8f, 1900f, (t, i) =>
        {
            float u = t / 1.4f, f = 520f - 330f * u + 24f * Mathf.Sin(Tau * 31f * t);
            return (Mathf.Sin(Tau * f * t) * 0.4f + Mathf.Sin(Tau * f * 1.07f * t) * 0.35f + ProceduralSounds.Noise(i) * 0.35f) * Mathf.Clamp01(t * 16f) * Mathf.Pow(1f - u, 1.2f);
        }, 0.01f);

        /// <summary>La cara se abre.</summary>
        public static AudioClip Rip => rip ??= ProceduralSounds.Soft("observer_rip", 0.6f, 0.65f, 1500f, (t, i) =>
            ProceduralSounds.Noise(i) * (ProceduralSounds.Noise(i / 420) > 0f ? 1f : 0.3f) * Mathf.Clamp01(t * 6f) * (1f - t / 0.6f), 0.01f);

        public static AudioClip Roar => roar ??= ProceduralSounds.Soft("observer_roar", 0.7f, 0.85f, 800f, (t, i) =>
            (Mathf.Sin(Tau * (96f - 60f * t) * t) * 1.1f + ProceduralSounds.Noise(i) * 0.5f) * Mathf.Exp(-t * 6f), 0.002f);

        /// <summary>La cara: un zumbido de muchos cuerpos que se cierra sobre ti.</summary>
        public static AudioClip Scream
        {
            get
            {
                if (scream != null) return scream;
                var phase = new float[6];
                return scream = ProceduralSounds.Soft("observer_scream", 1.5f, 0.92f, 2500f, (t, i) =>
                {
                    float u = t / 1.5f, a = 0f;
                    for (int k = 0; k < phase.Length; k++)
                    {
                        float f = Mathf.Lerp(420f, 96f + 23f * k, Mathf.Pow(u, 0.5f)) * (1f + 0.12f * Mathf.Sin(Tau * (37f + 7f * k) * t));
                        phase[k] += f / 44100f;
                        a += (phase[k] - Mathf.Floor(phase[k]) > 0.5f ? 1f : -1f) * 0.15f;
                    }
                    float slam = Mathf.Exp(-t * 7f) * (Mathf.Sin(Tau * 55f * t) * 1.6f + ProceduralSounds.Noise(i) * 0.5f);
                    return (a * (0.6f + 0.4f * Mathf.Sin(Tau * 29f * t)) + ProceduralSounds.Noise(i) * 0.28f) * Mathf.Pow(1f - u, 0.7f) + slam;
                }, 0.002f);
            }
        }

        /// <summary>Se lleva la luz.</summary>
        public static AudioClip Surge => surge ??= ProceduralSounds.Soft("observer_surge", 2.2f, 0.5f, 600f, (t, i) =>
            (Mathf.Sin(Tau * (60f - 12f * t) * t) * 0.8f + Mathf.Sin(Tau * (120f - 24f * t) * t) * 0.3f + ProceduralSounds.Noise(i) * 0.1f) * Mathf.Clamp01(t * 10f) * Mathf.Pow(1f - t / 2.2f, 1.4f), 0.02f);

        /// <summary>Dedos largos tanteando una puerta.</summary>
        public static AudioClip Door => door ??= ProceduralSounds.Soft("observer_door", 0.6f, 0.45f, 1400f, (t, i) =>
        {
            float a = 0f;
            foreach (float s in new[] { 0.02f, 0.11f, 0.19f, 0.31f }) if (t > s) a += Mathf.Exp(-(t - s) * 70f) * (Mathf.Sin(Tau * 290f * (t - s)) * 0.7f + ProceduralSounds.Noise(i) * 0.2f);
            return a;
        }, 0.004f);

        public static void Prewarm() => _ = (Creak, Stare, Step, Sizzle, Flee, Rip, Roar, Scream, Surge, Door);
    }
}
