using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>Sonidos originales de El Huésped: una nana tarareada con la boca cerrada y poco más. Muy bajos. No imitan voces (C-03).</summary>
    public static class GuestSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip lullaby, noticed, gone;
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

        /// <summary>Al irse: aire que se recoge.</summary>
        public static AudioClip Gone => gone ??= ProceduralSounds.Soft("guest_gone", 1.1f, 0.35f, 900f, ProceduralSounds.Filtered(0.10f, t => t * t * Mathf.Clamp01((1.1f - t) * 12f)), 0.02f);
    }
}
