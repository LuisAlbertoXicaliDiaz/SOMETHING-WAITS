using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Climber
{
    /// <summary>
    /// Sonidos del Trepador: uñas en el techo, chasquidos de garganta y polvo que cae. Son la pista para mirar arriba.
    /// No imitan a los jugadores (C-03).
    /// </summary>
    public static class ClimberSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip claw, clicks, rattle, dust, breath, grab, vent;

        /// <summary>Una mano se apoya: uñas y palma.</summary>
        public static AudioClip Claw => ProceduralSounds.Ensure(ref claw, () => ProceduralSounds.Soft("climber_claw", 0.16f, 0.5f, 3800f, (t, i) =>
        {
            float a = Mathf.Sin(Tau * 120f * t) * Mathf.Exp(-t * 60f) * 0.5f;
            foreach (float s in new[] { 0f, 0.011f, 0.019f, 0.034f }) if (t > s) a += (ProceduralSounds.Noise(i) * 0.6f + Mathf.Sin(Tau * 1900f * (t - s)) * 0.4f) * Mathf.Exp(-(t - s) * 260f);
            return a;
        }, 0.001f));

        /// <summary>Chasquidos sueltos mientras acecha.</summary>
        public static AudioClip Clicks => ProceduralSounds.Ensure(ref clicks, () => ProceduralSounds.Soft("climber_clicks", 1.1f, 0.5f, 3000f, (t, i) =>
        {
            float a = 0f;
            foreach (float s in new[] { 0.02f, 0.10f, 0.16f, 0.21f, 0.25f, 0.62f, 0.72f }) if (t > s) a += Mathf.Exp(-(t - s) * 120f) * (Mathf.Sin(Tau * 830f * (t - s)) * 0.6f + Mathf.Sin(Tau * 1370f * (t - s)) * 0.4f);
            return a;
        }, 0.002f));

        /// <summary>El aviso: los chasquidos se aceleran hasta que se suelta.</summary>
        public static AudioClip Rattle => ProceduralSounds.Ensure(ref rattle, () => ProceduralSounds.Soft("climber_rattle", 1.5f, 0.8f, 3400f, (t, i) =>
        {
            float x = 9f * t + 14f * t * t, k = x - Mathf.Floor(x), rate = 9f + 28f * t, u = k / rate;
            return Mathf.Exp(-u * 95f) * (Mathf.Sin(Tau * 760f * u) * 0.6f + Mathf.Sin(Tau * 1490f * u) * 0.35f + ProceduralSounds.Noise(i) * 0.15f) * Mathf.Lerp(0.5f, 1f, t);
        }, 0.004f));

        /// <summary>Polvo y cascotes.</summary>
        public static AudioClip Dust => ProceduralSounds.Ensure(ref dust, () => ProceduralSounds.Soft("climber_dust", 1.4f, 0.45f, 4200f, (t, i) =>
            ProceduralSounds.Noise(i) * (ProceduralSounds.Noise(i / 240) > 0.3f ? 0.9f : 0.10f) * Mathf.Exp(-t * 2.4f), 0.01f));

        /// <summary>Respira colgado encima. Bucle.</summary>
        public static AudioClip Breath => ProceduralSounds.Ensure(ref breath, () => ProceduralSounds.Soft("climber_breath", 3.4f, 0.4f, 1500f, (t, i) =>
        {
            float slow = Mathf.Max(0f, Mathf.Sin(Tau * t / 3.4f * 2f)), wheeze = Mathf.Abs(Mathf.Sin(Tau * 23f * t));
            return ProceduralSounds.Noise(i) * slow * (0.4f + 0.6f * wheeze);
        }, 0.1f));

        /// <summary>Se agarra al techo o cae al suelo.</summary>
        public static AudioClip Grab => ProceduralSounds.Ensure(ref grab, () => ProceduralSounds.Soft("climber_grab", 0.5f, 0.8f, 1200f, (t, i) =>
            (Mathf.Sin(Tau * (95f - 60f * t) * t) + ProceduralSounds.Noise(i) * 0.6f) * Mathf.Exp(-t * 13f), 0.002f));

        public static AudioClip Vent => ProceduralSounds.Ensure(ref vent, () => ProceduralSounds.Soft("climber_vent", 1.3f, 0.8f, 1800f, (t, i) =>
        {
            float a = 0f;
            foreach (float s in new[] { 0.02f, 0.30f, 0.52f, 0.70f, 0.95f }) if (t > s) a += Mathf.Exp(-(t - s) * 16f) * (Mathf.Sin(Tau * 214f * (t - s)) * 0.6f + Mathf.Sin(Tau * 487f * (t - s)) * 0.3f + ProceduralSounds.Noise(i) * 0.2f);
            return a;
        }, 0.004f));

        /// <summary>La luz lo echa.</summary>
        public static AudioClip Flee => SoundFiles.Get("trepador_huida");
        public static AudioClip Roar => SoundFiles.Get("trepador_captura_golpe");
        public static AudioClip Scream => SoundFiles.Get("trepador_captura_grito");

        /// <summary>Un sonido por paso, para generarlos poco a poco al cargar la partida (<see cref="CreatureSoundWarmup"/>).</summary>
        public static IEnumerable<object> PrewarmSteps()
        {
            yield return Claw;
            yield return Clicks;
            yield return Rattle;
            yield return Dust;
            yield return Breath;
            yield return Grab;
            yield return Vent;
            yield return Flee;
            yield return Roar;
            yield return Scream;
        }

        public static void Prewarm()
        {
            foreach (var _ in PrewarmSteps()) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWarmup() => CreatureSoundWarmup.Register("Climber", PrewarmSteps);
    }
}
