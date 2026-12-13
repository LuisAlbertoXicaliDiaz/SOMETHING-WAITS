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

        public static AudioClip Get(string name)
        {
            if (Loaded.TryGetValue(name, out var clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) Debug.LogError($"[SoundFiles] Falta el sonido '{name}'.");
            return Loaded[name] = clip;
        }
    }
}
