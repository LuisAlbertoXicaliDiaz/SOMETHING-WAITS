using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>Sonidos de El Huésped: una nana tarareada, muy baja, hasta que te encuentra; entonces ríe y grita. No imitan a los jugadores (C-03).</summary>
    public static class GuestSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip noticed, gone, wheeze, grab, step, cloth, nails;
        /// <summary>
        /// La nana que tararea a boca cerrada (Tools/audio/make_guest_hum.py): melodía propia, en menor, que acaba en una nota que no es. Bucle.
        /// </summary>
        public static AudioClip Lullaby => SoundFiles.Get("huesped_nana");

        /// <summary>Al cruzar la mirada: un hueco grave que se abre. Sin golpe.</summary>
        public static AudioClip Noticed => ProceduralSounds.Ensure(ref noticed, () => ProceduralSounds.Soft("guest_noticed", 3.2f, 0.5f, 520f, (t, i) =>
        {
            float swell = Mathf.Clamp01(t / 0.9f) * Mathf.Exp(-Mathf.Max(0f, t - 0.9f) * 1.3f);
            return (Mathf.Sin(Tau * 55f * t) + Mathf.Sin(Tau * 58.3f * t) * 0.8f + Mathf.Sin(Tau * 233f * t) * 0.10f + Mathf.Sin(Tau * 247f * t) * 0.10f) * swell;
        }, 0.1f));

        /// <summary>Mientras registra: la misma nana a trozos, que se corta para escuchar. Bucle.</summary>
        public static AudioClip Murmur => SoundFiles.Get("huesped_murmullo");

        /// <summary>Persiguiendo: aire que entra y sale entre los dientes. Bucle.</summary>
        public static AudioClip Wheeze => ProceduralSounds.Ensure(ref wheeze, () => ProceduralSounds.Soft("guest_wheeze", 1.5f, 0.5f, 1500f, ProceduralSounds.Filtered(0.22f,
            t => Swell(t, 0.62f) * 1.2f + Swell(t - 0.75f, 0.70f) * 0.9f,
            t => (Mathf.Sin(Tau * (312f + 30f * Mathf.Sin(t * 6f)) * t) * 0.12f + Mathf.Sin(Tau * 331f * t) * 0.10f) * Swell(t, 0.62f)), 0.02f));

        /// <summary>Te ha elegido: una risa que no acaba.</summary>
        public static AudioClip Calling => SoundFiles.Get("huesped_llamada");

        /// <summary>Persiguiendo, de vez en cuando.</summary>
        public static AudioClip Shriek => SoundFiles.Get("huesped_alarido");

        /// <summary>Levanta los brazos: tela y aire de golpe.</summary>
        public static AudioClip Grab => ProceduralSounds.Ensure(ref grab, () => ProceduralSounds.Soft("guest_grab", 0.7f, 0.6f, 1300f, ProceduralSounds.Filtered(0.25f, t => Swell(t, 0.7f) * (0.6f + t)), 0.01f));

        /// <summary>Pie descalzo y mojado.</summary>
        public static AudioClip Step => ProceduralSounds.Ensure(ref step, () => ProceduralSounds.Soft("guest_step", 0.24f, 0.45f, 700f, ProceduralSounds.Filtered(0.14f,
            t => Mathf.Exp(-t * 34f) + 0.45f * Mathf.Exp(-Mathf.Abs(t - 0.085f) * 60f), t => Mathf.Sin(Tau * 62f * t) * Mathf.Exp(-t * 30f) * 0.5f)));

        public static AudioClip Cloth => ProceduralSounds.Ensure(ref cloth, () => ProceduralSounds.Soft("guest_cloth", 0.5f, 0.22f, 1800f, ProceduralSounds.Filtered(0.30f, t => Swell(t, 0.5f)), 0.02f));

        /// <summary>Uñas que bajan por una puerta cerrada.</summary>
        public static AudioClip Nails => ProceduralSounds.Ensure(ref nails, () => ProceduralSounds.Soft("guest_nails", 0.8f, 0.5f, 2400f, (t, i) =>
            (ProceduralSounds.Noise(i) * 0.35f * (Mathf.Sin(Tau * 47f * t) > 0.1f ? 1f : 0.25f) + Mathf.Sin(Tau * (820f - 260f * t) * t) * 0.10f) * Swell(t, 0.8f), 0.01f));

        /// <summary>Al agarrarte, justo antes del negro.</summary>
        public static AudioClip Roar => SoundFiles.Get("huesped_captura_golpe");

        /// <summary>La cara: un grito de muchas gargantas.</summary>
        public static AudioClip Scream => SoundFiles.Get("huesped_captura_grito");

        /// <summary>Un sonido por paso, para generarlos poco a poco al cargar la partida (<see cref="CreatureSoundWarmup"/>).</summary>
        public static IEnumerable<object> PrewarmSteps()
        {
            yield return Lullaby;
            yield return Noticed;
            yield return Gone;
            yield return Murmur;
            yield return Wheeze;
            yield return Calling;
            yield return Shriek;
            yield return Grab;
            yield return Step;
            yield return Cloth;
            yield return Nails;
            yield return Roar;
            yield return Scream;
        }

        public static void Prewarm()
        {
            foreach (var _ in PrewarmSteps()) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWarmup() => CreatureSoundWarmup.Register("Guest", PrewarmSteps);

        private static float Swell(float t, float length) => t <= 0f || t >= length ? 0f : Mathf.Pow(Mathf.Sin(t / length * Mathf.PI), 2f);

        /// <summary>Al irse: aire que se recoge.</summary>
        public static AudioClip Gone => ProceduralSounds.Ensure(ref gone, () => ProceduralSounds.Soft("guest_gone", 1.1f, 0.35f, 900f, ProceduralSounds.Filtered(0.10f, t => t * t * Mathf.Clamp01((1.1f - t) * 12f)), 0.02f));
    }
}
