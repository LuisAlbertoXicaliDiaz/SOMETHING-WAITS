using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>Sonidos originales de El Huésped: una nana tarareada con la boca cerrada y poco más. Muy bajos. No imitan voces (C-03).</summary>
    public static class GuestSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip lullaby, noticed, gone, murmur, wheeze, calling, grab, step, cloth, nails, roar, scream;
        // Melodía propia, en menor, con una nota que siempre cae donde no debe.
        private static readonly float[] Notes = { 220f, 261.6f, 246.9f, 220f, 174.6f, 207.7f, 220f, 0f };

        public static AudioClip Lullaby => lullaby ??= ProceduralSounds.Soft("guest_lullaby", 9.6f, 0.45f, 620f, (t, i) =>
        {
            int n = Mathf.Min((int)(t / 1.2f), Notes.Length - 1);
            float u = t / 1.2f - n, f = Notes[n] * (1f + 0.010f * Mathf.Sin(Tau * 4.3f * t) - 0.012f * u);
            if (Notes[n] <= 0f) return 0f;
            float body = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)) * (0.8f + 0.2f * Mathf.Sin(Tau * 5.1f * t));
            return (Mathf.Sin(Tau * f * t) * 0.6f + Mathf.Sin(Tau * f * 2f * t) * 0.14f + ProceduralSounds.Noise(i) * 0.05f) * body;
        }, 0.2f);

        /// <summary>Al cruzar la mirada: un hueco grave que se abre. Sin golpe.</summary>
        public static AudioClip Noticed => noticed ??= ProceduralSounds.Soft("guest_noticed", 3.2f, 0.5f, 520f, (t, i) =>
        {
            float swell = Mathf.Clamp01(t / 0.9f) * Mathf.Exp(-Mathf.Max(0f, t - 0.9f) * 1.3f);
            return (Mathf.Sin(Tau * 55f * t) + Mathf.Sin(Tau * 58.3f * t) * 0.8f + Mathf.Sin(Tau * 233f * t) * 0.10f + Mathf.Sin(Tau * 247f * t) * 0.10f) * swell;
        }, 0.1f);

        /// <summary>Mientras registra: la misma nana, rota y casi sin voz. Bucle.</summary>
        public static AudioClip Murmur => murmur ??= ProceduralSounds.Soft("guest_murmur", 4.8f, 0.30f, 480f, (t, i) =>
        {
            int n = Mathf.Min((int)(t / 0.8f), 5);
            float u = t / 0.8f - n, f = Notes[(n * 3) % 7] * 0.5f * (1f - 0.04f * u);
            return n % 3 == 2 ? 0f : (Mathf.Sin(Tau * f * t) * 0.6f + ProceduralSounds.Noise(i) * 0.12f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.3f));
        }, 0.1f);

        /// <summary>Persiguiendo: aire que entra y sale entre los dientes. Bucle.</summary>
        public static AudioClip Wheeze => wheeze ??= ProceduralSounds.Soft("guest_wheeze", 1.5f, 0.5f, 1500f, ProceduralSounds.Filtered(0.22f,
            t => Swell(t, 0.62f) * 1.2f + Swell(t - 0.75f, 0.70f) * 0.9f,
            t => (Mathf.Sin(Tau * (312f + 30f * Mathf.Sin(t * 6f)) * t) * 0.12f + Mathf.Sin(Tau * 331f * t) * 0.10f) * Swell(t, 0.62f)), 0.02f);

        /// <summary>Te ha elegido: la nana en un solo acorde que sube y se desafina. No grita todavía.</summary>
        public static AudioClip Calling => calling ??= ProceduralSounds.Soft("guest_calling", 2.0f, 0.75f, 1100f, (t, i) =>
        {
            float u = t / 2f, bend = 1f + 0.16f * u * u, body = Mathf.Clamp01(t * 3f) * Mathf.Pow(1f - u, 0.6f), a = 0f;
            foreach (float f in new[] { 110f, 130.8f, 155.6f, 233f }) a += Mathf.Sin(Tau * f * bend * t + 2f * Mathf.Sin(Tau * 5.5f * t)) * 0.25f;
            return (a + ProceduralSounds.Noise(i) * 0.10f * u) * body;
        }, 0.05f);

        /// <summary>Levanta los brazos: tela y aire de golpe.</summary>
        public static AudioClip Grab => grab ??= ProceduralSounds.Soft("guest_grab", 0.7f, 0.6f, 1300f, ProceduralSounds.Filtered(0.25f, t => Swell(t, 0.7f) * (0.6f + t)), 0.01f);

        /// <summary>Pie descalzo y mojado.</summary>
        public static AudioClip Step => step ??= ProceduralSounds.Soft("guest_step", 0.24f, 0.45f, 700f, ProceduralSounds.Filtered(0.14f,
            t => Mathf.Exp(-t * 34f) + 0.45f * Mathf.Exp(-Mathf.Abs(t - 0.085f) * 60f), t => Mathf.Sin(Tau * 62f * t) * Mathf.Exp(-t * 30f) * 0.5f));

        public static AudioClip Cloth => cloth ??= ProceduralSounds.Soft("guest_cloth", 0.5f, 0.22f, 1800f, ProceduralSounds.Filtered(0.30f, t => Swell(t, 0.5f)), 0.02f);

        /// <summary>Uñas que bajan por una puerta cerrada.</summary>
        public static AudioClip Nails => nails ??= ProceduralSounds.Soft("guest_nails", 0.8f, 0.5f, 2400f, (t, i) =>
            (ProceduralSounds.Noise(i) * 0.35f * (Mathf.Sin(Tau * 47f * t) > 0.1f ? 1f : 0.25f) + Mathf.Sin(Tau * (820f - 260f * t) * t) * 0.10f) * Swell(t, 0.8f), 0.01f);

        /// <summary>Al agarrarte, justo antes del negro.</summary>
        public static AudioClip Roar => roar ??= ProceduralSounds.Soft("guest_roar", 0.8f, 0.85f, 900f, (t, i) =>
            (Mathf.Sin(Tau * (70f - 25f * t) * t) * 1.2f + ProceduralSounds.Noise(i) * 0.6f) * Mathf.Exp(-t * 5f), 0.002f);

        /// <summary>La cara: muchas gargantas a la vez que no encuentran la misma nota.</summary>
        public static AudioClip Scream
        {
            get
            {
                if (scream != null) return scream;
                var phase = new float[7];
                float[] ratio = { 0.5f, 1f, 1.06f, 1.189f, 1.335f, 1.498f, 2.12f };
                return scream = ProceduralSounds.Soft("guest_scream", 1.5f, 0.92f, 2300f, (t, i) =>
                {
                    float u = t / 1.5f, f = Mathf.Lerp(190f, 360f, Mathf.SmoothStep(0f, 1f, u * 7f)) * (1f - 0.30f * u), a = 0f;
                    for (int k = 0; k < phase.Length; k++)
                    {
                        phase[k] += f * ratio[k] * (1f + 0.035f * Mathf.Sin(Tau * (19f + 3f * k) * t)) / 44100f;
                        a += (2f * (phase[k] - Mathf.Floor(phase[k])) - 1f) * 0.15f;
                    }
                    float slam = Mathf.Exp(-t * 8f) * (Mathf.Sin(Tau * 64f * t) * 1.5f + ProceduralSounds.Noise(i) * 0.4f);
                    return (a + ProceduralSounds.Noise(i) * 0.22f * (0.5f + 0.5f * Mathf.Sin(Tau * 33f * t))) * Mathf.Pow(1f - u, 0.7f) + slam;
                }, 0.002f);
            }
        }

        public static void Prewarm() => _ = (Lullaby, Noticed, Gone, Murmur, Wheeze, Calling, Grab, Step, Cloth, Nails, Roar, Scream);

        private static float Swell(float t, float length) => t <= 0f || t >= length ? 0f : Mathf.Pow(Mathf.Sin(t / length * Mathf.PI), 2f);

        /// <summary>Al irse: aire que se recoge.</summary>
        public static AudioClip Gone => gone ??= ProceduralSounds.Soft("guest_gone", 1.1f, 0.35f, 900f, ProceduralSounds.Filtered(0.10f, t => t * t * Mathf.Clamp01((1.1f - t) * 12f)), 0.02f);
    }
}
