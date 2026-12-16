using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Observer
{
    /// <summary>
    /// Sonidos del Observador: articulaciones secas, ojos húmedos y un alarido metálico cuando le duele o te alcanza.
    /// Quieto no suena: el silencio repentino es la señal. No imitan a los jugadores (C-03).
    /// </summary>
    public static class ObserverSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip creak, step, sizzle, surge, door;

        /// <summary>Se mueve: madera y hueso que ceden. Bucle.</summary>
        public static AudioClip Creak => ProceduralSounds.Ensure(ref creak, () => ProceduralSounds.Soft("observer_creak", 3.2f, 0.5f, 1300f, (t, i) =>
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
        }, 0.05f));

        /// <summary>Al descubrirlo mirándote.</summary>
        public static AudioClip Stare => SoundFiles.Get("golpe_mirada");

        public static AudioClip Step => ProceduralSounds.Ensure(ref step, () => ProceduralSounds.Soft("observer_step", 0.18f, 0.45f, 1700f, (t, i) =>
            (Mathf.Sin(Tau * 640f * t) * 0.35f + ProceduralSounds.Noise(i) * 0.35f) * Mathf.Exp(-t * 90f) + Mathf.Sin(Tau * 71f * t) * Mathf.Exp(-t * 32f) * 0.6f, 0.002f));

        /// <summary>La luz le hace daño: crepita. Es lo que os dice que funciona. Bucle.</summary>
        public static AudioClip Sizzle => ProceduralSounds.Ensure(ref sizzle, () => ProceduralSounds.Soft("observer_sizzle", 1.6f, 0.45f, 2600f, (t, i) =>
            ProceduralSounds.Noise(i) * (ProceduralSounds.Noise(i / 190) > 0.35f ? 0.8f : 0.14f) + Mathf.Sin(Tau * 58f * t) * 0.15f, 0.08f));

        /// <summary>Huye de la luz.</summary>
        public static AudioClip Flee => SoundFiles.Get("observador_huida");

        /// <summary>La cara se abre.</summary>
        public static AudioClip Rip => SoundFiles.Get("observador_abre");

        public static AudioClip Roar => SoundFiles.Get("observador_captura_golpe");

        /// <summary>La cara: metal y garganta cerrándose sobre ti.</summary>
        public static AudioClip Scream => SoundFiles.Get("observador_captura_grito");

        /// <summary>Se lleva la luz.</summary>
        public static AudioClip Surge => ProceduralSounds.Ensure(ref surge, () => ProceduralSounds.Soft("observer_surge", 2.2f, 0.5f, 600f, (t, i) =>
            (Mathf.Sin(Tau * (60f - 12f * t) * t) * 0.8f + Mathf.Sin(Tau * (120f - 24f * t) * t) * 0.3f + ProceduralSounds.Noise(i) * 0.1f) * Mathf.Clamp01(t * 10f) * Mathf.Pow(1f - t / 2.2f, 1.4f), 0.02f));

        /// <summary>Dedos largos tanteando una puerta.</summary>
        public static AudioClip Door => ProceduralSounds.Ensure(ref door, () => ProceduralSounds.Soft("observer_door", 0.6f, 0.45f, 1400f, (t, i) =>
        {
            float a = 0f;
            foreach (float s in new[] { 0.02f, 0.11f, 0.19f, 0.31f }) if (t > s) a += Mathf.Exp(-(t - s) * 70f) * (Mathf.Sin(Tau * 290f * (t - s)) * 0.7f + ProceduralSounds.Noise(i) * 0.2f);
            return a;
        }, 0.004f));

        /// <summary>Un sonido por paso, para generarlos poco a poco al cargar la partida (<see cref="CreatureSoundWarmup"/>).</summary>
        public static IEnumerable<object> PrewarmSteps()
        {
            yield return Creak;
            yield return Stare;
            yield return Step;
            yield return Sizzle;
            yield return Flee;
            yield return Rip;
            yield return Roar;
            yield return Scream;
            yield return Surge;
            yield return Door;
        }

        public static void Prewarm()
        {
            foreach (var _ in PrewarmSteps()) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWarmup() => CreatureSoundWarmup.Register("Observer", PrewarmSteps);
    }
}
