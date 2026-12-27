using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>
    /// Sonidos del Cabrío: pezuñas que se oyen venir, masticar, rascar y un balido. El balido es sintético y de cabra:
    /// no imita a una persona ni pide ayuda (C-03).
    /// </summary>
    public static class GoatSounds
    {
        private const float Tau = 2f * Mathf.PI;
        private static AudioClip hoof, hoofHeavy, scrape, chew, snort, crash, demonicGrowl;

        public static AudioClip Hoof => ProceduralSounds.Ensure(ref hoof, () => ProceduralSounds.Soft("goat_hoof", 0.22f, 0.85f, 3600f, (t, i) =>
        {
            // Dos dedos: dos golpes casi juntos.
            float u = Mathf.Max(0f, t - 0.016f), b = t > 0.016f ? 0.7f : 0f;
            return (Mathf.Sin(Tau * 610f * t) * 0.7f + Mathf.Sin(Tau * 1130f * t) * 0.4f + ProceduralSounds.Noise(i) * 0.5f) * Mathf.Exp(-t * 75f) + b * (Mathf.Sin(Tau * 720f * u) + 0.4f * Mathf.Sin(Tau * 1390f * u)) * Mathf.Exp(-u * 70f) + 0.5f * Mathf.Sin(Tau * 95f * t) * Mathf.Exp(-t * 30f);
        }, 0.001f));

        /// <summary>Pezuña pesada de galope/carga: más grave y resonante para oírse a distancia en el laboratorio.</summary>
        public static AudioClip HoofHeavy => ProceduralSounds.Ensure(ref hoofHeavy, () => ProceduralSounds.Soft("goat_hoof_heavy", 0.26f, 0.95f, 3200f, (t, i) =>
        {
            float u = Mathf.Max(0f, t - 0.018f), b = t > 0.018f ? 0.85f : 0f;
            float click = (Mathf.Sin(Tau * 540f * t) * 0.75f + Mathf.Sin(Tau * 1020f * t) * 0.45f + ProceduralSounds.Noise(i) * 0.65f) * Mathf.Exp(-t * 60f);
            float second = b * (Mathf.Sin(Tau * 660f * u) + 0.45f * Mathf.Sin(Tau * 1240f * u)) * Mathf.Exp(-u * 55f);
            float thud = 0.95f * Mathf.Sin(Tau * (72f + 35f * Mathf.Exp(-t * 25f)) * t) * Mathf.Exp(-t * 18f);
            return click + second + thud;
        }, 0.001f));

        /// <summary>Gruñido demoníaco grave y no humano audible desde lejos (nunca imita voz humana, C-03).</summary>
        public static AudioClip DemonicGrowl => ProceduralSounds.Ensure(ref demonicGrowl, () => ProceduralSounds.Soft("goat_demonic_growl", 1.85f, 0.92f, 1600f, (t, i) =>
        {
            float env = Mathf.SmoothStep(0f, 1f, t / 0.22f) * Mathf.SmoothStep(1f, 0f, (t - 1.25f) / 0.60f);
            float freq = 58f + 18f * Mathf.Sin(Tau * 0.85f * t) + 7f * Mathf.Sin(Tau * 14f * t);
            float sub = Mathf.Sin(Tau * freq * t) + 0.55f * Mathf.Sin(Tau * (freq * 1.5f) * t) + 0.35f * Mathf.Sin(Tau * (freq * 2.02f) * t);
            float rasp = ProceduralSounds.Noise(i) * (0.45f + 0.45f * Mathf.Abs(Mathf.Sin(Tau * 19f * t)));
            return env * (0.68f * sub + 0.42f * rasp);
        }, 0.02f));

        /// <summary>Rasca el suelo: el aviso de que va a embestir.</summary>
        public static AudioClip Scrape => ProceduralSounds.Ensure(ref scrape, () => ProceduralSounds.Soft("goat_scrape", 0.38f, 0.85f, 4200f, (t, i) =>
            ProceduralSounds.Noise(i) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.36f)) * (0.55f + 0.45f * Mathf.Sin(Tau * 64f * t)) + Mathf.Sin(Tau * (900f - 1100f * t) * t) * 0.22f * Mathf.Exp(-t * 9f), 0.006f));

        public static AudioClip Chew => ProceduralSounds.Ensure(ref chew, () => ProceduralSounds.Soft("goat_chew", 2.6f, 0.6f, 1900f, (t, i) =>
        {
            float a = 0f;
            for (int k = 0; k < 5; k++)
            {
                float u = t - 0.08f - k * 0.49f - 0.05f * ProceduralSounds.Noise(k * 977 + 5);
                if (u < 0f || u > 0.3f) continue;
                float crack = ProceduralSounds.Noise(i / 240 + k * 31) > 0.55f ? 1f : 0.12f;
                a += ProceduralSounds.Noise(i) * crack * Mathf.Exp(-u * 13f) + 0.5f * Mathf.Sin(Tau * (170f - 190f * u) * u) * Mathf.Exp(-u * 20f);
            }
            return a;
        }, 0.02f));

        public static AudioClip Snort => ProceduralSounds.Ensure(ref snort, () => ProceduralSounds.Soft("goat_snort", 0.7f, 0.7f, 1700f, (t, i) =>
            ProceduralSounds.Noise(i) * Mathf.Exp(-Mathf.Pow((t - 0.12f) * 7f, 2f)) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Tau * 21f * t))), 0.01f));

        /// <summary>Los cuernos contra la pared.</summary>
        public static AudioClip Crash => ProceduralSounds.Ensure(ref crash, () => ProceduralSounds.Soft("goat_crash", 1.3f, 0.97f, 3200f, (t, i) =>
            1.1f * Mathf.Sin(Tau * (46f + 60f * Mathf.Exp(-t * 22f)) * t) * Mathf.Exp(-t * 6f) + ProceduralSounds.Noise(i) * Mathf.Exp(-t * 26f) + 0.5f * Mathf.Sin(Tau * 430f * t) * Mathf.Exp(-t * 24f)
            + ProceduralSounds.Noise(i) * (ProceduralSounds.Noise(i / 170) > 0.5f ? 0.45f : 0.03f) * Mathf.Exp(-t * 4f), 0.001f));

        public static AudioClip Bleat => SoundFiles.Get("cabrio_balido");
        /// <summary>Bala antes de ir a por alguien.</summary>
        public static AudioClip Warning
        {
            get
            {
                var recorded = Resources.Load<AudioClip>("Audio/cabrio_aviso_grabado");
                return recorded != null ? recorded : SoundFiles.Get("cabrio_aviso");
            }
        }
        public static AudioClip Roar => SoundFiles.Get("cabrio_captura_golpe");
        public static AudioClip Scream => SoundFiles.Get("cabrio_captura_grito");

        private static AudioClip[] bleats, snorts, rams;
        private static AudioClip doorRam;
        private static bool doorLooked;

        /// <summary>Grabaciones CC0 de cabra (BigSoundBank) agravadas y con eco: <c>Tools/audio/cabrio_audio.py</c>.</summary>
        public static AudioClip RecordedBleat => Any(ref bleats, "cabrio_balido_", Bleat);
        /// <summary>Resoplido antes de embestir (grabación de caballo CC0 agravada) o el sintético si falta.</summary>
        public static AudioClip RecordedSnort => Any(ref snorts, "cabrio_resoplido_", Snort);
        /// <summary>Golpe de la embestida contra alguien o contra la pared.</summary>
        public static AudioClip Ram => Any(ref rams, "cabrio_embestida_", Crash);
        /// <summary>Golpe contra una puerta.</summary>
        public static AudioClip DoorRam
        {
            get
            {
                if (!doorLooked) { doorRam = Resources.Load<AudioClip>("Audio/cabrio_golpe_puerta"); doorLooked = true; }
                return doorRam != null ? doorRam : Ram;
            }
        }

        /// <summary>Una al azar de las grabaciones prefijo1, prefijo2… que existan; si no hay ninguna, la de repuesto.</summary>
        private static AudioClip Any(ref AudioClip[] cache, string prefix, AudioClip fallback)
        {
            if (cache == null)
            {
                var found = new System.Collections.Generic.List<AudioClip>();
                for (int i = 1; i <= 16; i++)
                {
                    var clip = Resources.Load<AudioClip>("Audio/" + prefix + i);
                    if (clip == null) break;
                    found.Add(clip);
                }
                cache = found.ToArray();
            }
            return cache.Length > 0 ? cache[Random.Range(0, cache.Length)] : fallback;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRecorded()
        {
            bleats = snorts = rams = null;
            doorRam = null;
            doorLooked = false;
        }

        /// <summary>Un sonido por paso, para generarlos poco a poco al cargar la partida (<see cref="CreatureSoundWarmup"/>).</summary>
        public static IEnumerable<object> PrewarmSteps()
        {
            yield return Hoof;
            yield return HoofHeavy;
            yield return Scrape;
            yield return Chew;
            yield return Snort;
            yield return Crash;
            yield return DemonicGrowl;
            if (ProceduralSounds.ComputingOnly) yield break; // lo que sigue son grabaciones: solo en el hilo principal
            yield return Bleat;
            yield return Warning;
            yield return Roar;
            yield return Scream;
            yield return RecordedBleat;
            yield return RecordedSnort;
            yield return Ram;
            yield return DoorRam;
        }

        public static void Prewarm()
        {
            foreach (var _ in PrewarmSteps()) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWarmup() => CreatureSoundWarmup.Register("Goat", PrewarmSteps);
    }
}
