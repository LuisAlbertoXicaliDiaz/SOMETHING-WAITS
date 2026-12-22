using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>Sonidos del Residente: peso, metal que cede y un zumbido de instalación vieja que delata su zona.</summary>
    public static class ResidentSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip step, fist, slam, creak, breath, hum, seal;

        public static AudioClip Step => ProceduralSounds.Ensure(ref step, () => ProceduralSounds.Soft("resident_step", 0.42f, 0.8f, 900f, (t, i) =>
            Mathf.Sin(Tau * (62f - 34f * t) * t) * Mathf.Exp(-t * 15f) + ProceduralSounds.Noise(i) * 0.45f * Mathf.Exp(-t * 34f) + ProceduralSounds.Noise(i / 3) * 0.10f * Mathf.Exp(-Mathf.Pow((t - 0.22f) * 12f, 2f)), 0.002f));

        /// <summary>El puño se apoya: piedra contra el suelo.</summary>
        public static AudioClip Fist => ProceduralSounds.Ensure(ref fist, () => ProceduralSounds.Soft("resident_fist", 0.6f, 0.9f, 1300f, (t, i) =>
            Mathf.Sin(Tau * (48f - 18f * t) * t) * Mathf.Exp(-t * 9f) + ProceduralSounds.Noise(i) * 0.6f * Mathf.Exp(-t * 42f) + Grit(i, t) * 0.25f * Mathf.Exp(-t * 8f), 0.002f));

        public static AudioClip Slam => ProceduralSounds.Ensure(ref slam, () => ProceduralSounds.Soft("resident_slam", 1.5f, 0.97f, 2600f, (t, i) =>
            1.2f * Mathf.Sin(Tau * (40f + 45f * Mathf.Exp(-t * 18f)) * t) * Mathf.Exp(-t * 4.5f) + ProceduralSounds.Noise(i) * Mathf.Exp(-t * 20f) + Grit(i, t) * 0.5f * Mathf.Exp(-t * 3.2f) + Mathf.Sin(Tau * 171f * t) * 0.25f * Mathf.Exp(-t * 7f), 0.001f));

        /// <summary>Metal y huesos que ceden al moverse.</summary>
        public static AudioClip Creak => ProceduralSounds.Ensure(ref creak, () => ProceduralSounds.Soft("resident_creak", 1.3f, 0.45f, 2200f, (t, i) =>
        {
            float f = 92f + 40f * Mathf.Sin(t * 4.1f) + 18f * Mathf.Sin(t * 17f), x = f * t, saw = 2f * (x - Mathf.Floor(x)) - 1f;
            return saw * Mathf.Sin(Mathf.PI * t / 1.3f) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Tau * 11f * t)));
        }, 0.02f));

        public static AudioClip Breath => ProceduralSounds.Ensure(ref breath, () => ProceduralSounds.Soft("resident_breath", 4.4f, 0.5f, 700f, (t, i) =>
        {
            float a = Mathf.Max(0f, Mathf.Sin(Tau * t / 4.4f)), b = Mathf.Max(0f, -Mathf.Sin(Tau * t / 4.4f));
            return ProceduralSounds.Noise(i) * (a * 0.7f + b) + Mathf.Sin(Tau * 47f * t) * b * 0.5f * Mathf.Abs(Mathf.Sin(Tau * 13f * t));
        }, 0.12f));

        /// <summary>El zumbido de su zona: tensión eléctrica y algo que respira dentro de la pared. Bucle.</summary>
        public static AudioClip Hum => ProceduralSounds.Ensure(ref hum, () => ProceduralSounds.Soft("resident_hum", 8f, 0.5f, 600f, (t, i) =>
        {
            float swell = 0.6f + 0.4f * Mathf.Sin(Tau * t / 8f), throb = 0.75f + 0.25f * Mathf.Sin(Tau * 0.75f * t);
            return (Mathf.Sin(Tau * 50f * t) * 0.7f + Mathf.Sin(Tau * 100f * t) * 0.45f + Mathf.Sin(Tau * 150.5f * t) * 0.20f + Mathf.Sin(Tau * 37.5f * t) * 0.6f * swell + ProceduralSounds.Noise(i) * 0.10f * swell) * throb;
        }, 0.25f));

        /// <summary>El edificio entero cede cuando cierra las puertas.</summary>
        public static AudioClip Seal => ProceduralSounds.Ensure(ref seal, () => ProceduralSounds.Soft("resident_seal", 1.8f, 0.8f, 1500f, (t, i) =>
        {
            float a = 0f;
            foreach (float s in new[] { 0.02f, 0.14f, 0.23f, 0.41f }) if (t > s) a += Mathf.Exp(-(t - s) * 6f) * (Mathf.Sin(Tau * 73f * (t - s)) + 0.5f * Mathf.Sin(Tau * 197f * (t - s)) + 0.3f * Mathf.Sin(Tau * 411f * (t - s)) * Mathf.Exp(-(t - s) * 10f));
            return a;
        }, 0.003f));

        private static float Grit(int i, float t) => ProceduralSounds.Noise(i) * (ProceduralSounds.Noise(i / 190) > 0.35f ? 1f : 0.06f);

        /// <summary>Brama antes de ir a por alguien.</summary>
        private static AudioClip scrape, crack;
        /// <summary>Algo grande que se arrastra por dentro de la pared. Bucle.</summary>
        public static AudioClip Scrape => ProceduralSounds.Ensure(ref scrape, () => ProceduralSounds.Soft("resident_scrape", 3f, 0.6f, 1100f, (t, i) =>
            (Mathf.PerlinNoise(t * 900f, 3f) - 0.5f + (Mathf.PerlinNoise(t * 5200f, 7f) - 0.5f) * 0.7f) * (0.35f + 0.65f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * t / 1.5f)), 1.6f))
            + Mathf.Sin(2f * Mathf.PI * 47f * t) * 0.10f, 0.05f));
        /// <summary>El hormigón que se raja: crujidos cada vez más seguidos. Dura lo mismo que el aviso.</summary>
        public static AudioClip Crack => ProceduralSounds.Ensure(ref crack, () => ProceduralSounds.Soft("resident_crack", 1.05f, 0.95f, 4200f, (t, i) =>
        {
            float sum = Mathf.Sin(2f * Mathf.PI * 41f * t) * 0.30f * t;
            for (int k = 0; k < 11; k++)
            {
                float at = 0.98f * Mathf.Pow(k / 11f, 0.62f);
                if (t >= at) sum += (Mathf.PerlinNoise(t * 7000f, k * 3.1f) - 0.5f) * 2.4f * Mathf.Exp(-(t - at) * (38f + 6f * k)) * (0.5f + 0.05f * k);
            }
            return sum;
        }, 0.002f));

        public static AudioClip Bellow => SoundFiles.Get("residente_aviso");
        public static AudioClip Roar => SoundFiles.Get("residente_captura_golpe");
        public static AudioClip Scream => SoundFiles.Get("residente_captura_grito");

        /// <summary>Un sonido por paso, para generarlos poco a poco al cargar la partida (<see cref="CreatureSoundWarmup"/>).</summary>
        public static IEnumerable<object> PrewarmSteps()
        {
            yield return Scrape;
            yield return Crack;
            yield return Step;
            yield return Fist;
            yield return Slam;
            yield return Creak;
            yield return Breath;
            yield return Hum;
            yield return Seal;
            yield return Bellow;
            yield return Roar;
            yield return Scream;
        }

        public static void Prewarm()
        {
            foreach (var _ in PrewarmSteps()) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWarmup() => CreatureSoundWarmup.Register("Resident", PrewarmSteps);
    }
}
