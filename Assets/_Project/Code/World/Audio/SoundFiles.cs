using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sonidos grabados del juego, por nombre. Se crean con Tools/audio/make_creature_sounds.py;
    /// de dónde salen está en Docs/AUDIO_SOURCES.md.
    /// </summary>
    public static class SoundFiles
    {
        private static readonly Dictionary<string, AudioClip> Loaded = new();

        /// <summary>Ya está en la caché (lo mira <see cref="LoadWarmup"/>, que los trae antes de que se pidan).</summary>
        internal static bool Has(string name) => Loaded.TryGetValue(name, out var clip) && clip != null;
        internal static void Keep(string name, AudioClip clip) => Loaded[name] = clip;

        public static AudioClip Get(string name)
        {
            if (ProceduralSounds.ComputingOnly) return null; // hilo de síntesis: ni Resources ni la caché
            if (Loaded.TryGetValue(name, out var clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) Debug.LogError($"[SoundFiles] Falta el sonido '{name}'.");
            return Loaded[name] = clip;
        }

        private static readonly HashSet<string> Missing = new();

        /// <summary>Como <see cref="Get"/>, pero que falte no es un error: devuelve null.</summary>
        public static AudioClip Find(string name)
        {
            if (ProceduralSounds.ComputingOnly || Missing.Contains(name)) return null;
            if (Loaded.TryGetValue(name, out var clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) { Missing.Add(name); return null; }
            return Loaded[name] = clip;
        }
    }
}
