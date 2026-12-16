using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Sonidos del Rastreador: aliento, chasquidos de garganta y estertor, generados por código; rugidos y gritos, grabados.
    /// Mientras busca es bajo y grave; cuando ataca, no. No imitan a los jugadores (C-03).
    /// </summary>
    public static class TrackerSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip sniff, breath, rattle, hiss, hit, bang, step, claws, duct, surge;

        /// <summary>Olfateo: aire corto y húmedo, muy bajo. Bucle.</summary>
        public static AudioClip Sniff => ProceduralSounds.Ensure(ref sniff, () => ProceduralSounds.Soft("tracker_sniff", 3.0f, 0.5f, 1100f, ProceduralSounds.Filtered(0.16f, t =>
        {
            float a = 0f;
            foreach (float s in new[] { 0.10f, 0.36f, 0.60f, 1.70f }) a += Burst(t - s, 0.22f);
            return a + Burst(t - 2.1f, 0.75f) * 0.6f;
        })));

        /// <summary>Respiración lenta y mojada. Bucle.</summary>
        public static AudioClip Breath => ProceduralSounds.Ensure(ref breath, () => ProceduralSounds.Soft("tracker_breath", 4.4f, 0.6f, 780f, ProceduralSounds.Filtered(0.07f,
            t => Burst(t - 0.2f, 1.5f) * 1.1f + Burst(t - 2.1f, 2.0f) * 1.7f,
            t => Croak(t, 11f) * Burst(t - 2.1f, 2.0f) * 0.10f)));

        /// <summary>Estertor: chasquidos lentos de garganta que se apagan. Es lo que delata que está cerca.</summary>
        public static AudioClip Rattle => ProceduralSounds.Ensure(ref rattle, () => ProceduralSounds.Soft("tracker_rattle", 2.6f, 0.6f, 950f, ProceduralSounds.Filtered(0.05f,
            t => Burst(t, 2.6f) * 0.7f,
            t => Croak(t, Mathf.Lerp(15f, 7f, t / 2.6f)) * Mathf.Min(1f, t * 3f) * (1f - t / 2.6f))));

        /// <summary>Rugido de garganta, persiguiendo.</summary>
        public static AudioClip Growl => SoundFiles.Get("rastreador_rugido");

        /// <summary>Aviso antes de lanzarse: un rugido largo. Se oye desde lejos.</summary>
        public static AudioClip Screech => SoundFiles.Get("rastreador_aviso");

        public static AudioClip Hiss => ProceduralSounds.Ensure(ref hiss, () => ProceduralSounds.Soft("tracker_hiss", 0.6f, 0.5f, 1500f, ProceduralSounds.Filtered(0.25f, t => Burst(t, 0.6f))));

        public static AudioClip Hit => ProceduralSounds.Ensure(ref hit, () => ProceduralSounds.Soft("tracker_hit", 0.5f, 0.85f, 600f, ProceduralSounds.Filtered(0.20f,
            t => Mathf.Exp(-t * 24f) * 1.4f, t => Mathf.Sin(Tau * (78f - 60f * t) * t) * Mathf.Exp(-t * 10f))));

        /// <summary>Golpe contra una puerta cerrada: sordo, de cuerpo.</summary>
        public static AudioClip Bang => ProceduralSounds.Ensure(ref bang, () => ProceduralSounds.Soft("tracker_bang", 0.9f, 0.8f, 520f, ProceduralSounds.Filtered(0.15f,
            t => Mathf.Exp(-t * 30f) * 1.6f,
            t => (Mathf.Sin(Tau * 58f * t) * 0.8f + Mathf.Sin(Tau * 131f * t) * 0.2f) * Mathf.Exp(-t * 7f))));

        public static AudioClip Step => ProceduralSounds.Ensure(ref step, () => ProceduralSounds.Soft("tracker_step", 0.22f, 0.5f, 360f, ProceduralSounds.Filtered(0.10f,
            t => Mathf.Exp(-t * 32f), t => Mathf.Sin(Tau * 47f * t) * Mathf.Exp(-t * 26f) * 0.5f)));

        public static AudioClip Claws => ProceduralSounds.Ensure(ref claws, () => ProceduralSounds.Soft("tracker_claws", 0.10f, 0.35f, 2200f, (t, i) =>
        {
            float a = 0f;
            foreach (float s in new[] { 0f, 0.021f, 0.037f, 0.060f })
                if (t >= s) a += Mathf.Exp(-(t - s) * 260f) * (ProceduralSounds.Noise(i) * 0.5f + Mathf.Sin(Tau * (1100f + s * 5000f) * t) * 0.3f);
            return a;
        }, 0.001f));

        /// <summary>Se arrastra por dentro de los conductos.</summary>
        public static AudioClip Duct => ProceduralSounds.Ensure(ref duct, () => ProceduralSounds.Soft("tracker_duct", 2.4f, 0.65f, 700f, ProceduralSounds.Filtered(0.10f,
            t => Burst(Mathf.Repeat(t, 0.8f), 0.8f) * 1.2f,
            t => Mathf.Sin(Tau * (104f + 9f * Mathf.Sin(t * 5f)) * t) * 0.22f * Burst(Mathf.Repeat(t + 0.2f, 0.8f), 0.5f)), 0.05f));

        /// <summary>Las luces ceden: zumbido eléctrico que se hunde.</summary>
        public static AudioClip Surge => ProceduralSounds.Ensure(ref surge, () => ProceduralSounds.Soft("tracker_surge", 1.6f, 0.55f, 800f, (t, i) =>
            (Saw(t * (100f - 26f * t)) * 0.4f + ProceduralSounds.Noise(i) * 0.25f * (Mathf.Sin(Tau * 31f * t) > 0.4f ? 1f : 0.1f)) * Mathf.Min(1f, t * 8f) * Mathf.Pow(1f - t / 1.6f, 1.5f), 0.03f));

        /// <summary>Al alcanzarte, justo antes del negro.</summary>
        public static AudioClip Roar => SoundFiles.Get("rastreador_captura_golpe");

        /// <summary>La cara: rugido y grito a la vez, con un golpe grave debajo.</summary>
        public static AudioClip Scare => SoundFiles.Get("rastreador_captura_grito");

        /// <summary>Un sonido por paso, para generarlos poco a poco al cargar la partida (<see cref="CreatureSoundWarmup"/>).</summary>
        public static IEnumerable<object> PrewarmSteps()
        {
            yield return Sniff;
            yield return Breath;
            yield return Rattle;
            yield return Growl;
            yield return Screech;
            yield return Hiss;
            yield return Hit;
            yield return Bang;
            yield return Step;
            yield return Claws;
            yield return Roar;
            yield return Scare;
            yield return Duct;
            yield return Surge;
        }

        public static void Prewarm()
        {
            foreach (var _ in PrewarmSteps()) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWarmup() => CreatureSoundWarmup.Register("Tracker", PrewarmSteps);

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
