using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Swine
{
    /// <summary>
    /// Sonidos del Carnicero: gruñidos, resoplidos y chillidos de cerdos de verdad (grabaciones CC0 montadas con <c>Tools/audio/cerdo_audio.py</c>).
    /// Son de animal: no imitan a una persona ni piden ayuda.
    /// </summary>
    public static class SwineSounds
    {
        private static readonly Dictionary<string, int> last = new();

        /// <summary>Uno al azar, sin repetir el anterior.</summary>
        private static AudioClip One(string name, int count)
        {
            int pick = Random.Range(1, count + 1);
            if (last.TryGetValue(name, out int before) && pick == before) pick = pick % count + 1;
            last[name] = pick;
            return SoundFiles.Get($"cerdo_{name}_{pick}");
        }

        public static AudioClip Grunt => One("grunido", 10);
        public static AudioClip Snort => One("resoplido", 5);
        public static AudioClip Squeal => One("chillido", 6);
        public static AudioClip Far => One("lejos", 5);
        public static AudioClip Step => One("paso", 3);
        public static AudioClip Chain => One("cadena", 3);
        /// <summary>Al levantarse: un chillido de matadero que no se acaba.</summary>
        public static AudioClip Rise => SoundFiles.Get("cerdo_aviso");
        /// <summary>Hocico pegado al suelo (bucle).</summary>
        public static AudioClip Sniffing => SoundFiles.Get("cerdo_olfateo");
        /// <summary>Respira detrás de la careta mientras persigue (bucle).</summary>
        public static AudioClip Panting => SoundFiles.Get("cerdo_resuello");
        public static AudioClip Rooting => SoundFiles.Get("cerdo_hozar");
        public static AudioClip Blow => SoundFiles.Get("cerdo_golpe");
        public static AudioClip Roar => SoundFiles.Get("cerdo_captura_golpe");
        public static AudioClip Scream => SoundFiles.Get("cerdo_captura_grito");

        public static IEnumerable<object> PrewarmSteps()
        {
            foreach (var (name, count) in new[] { ("grunido", 10), ("resoplido", 5), ("chillido", 6), ("lejos", 5), ("paso", 3), ("cadena", 3) })
                for (int i = 1; i <= count; i++) yield return SoundFiles.Get($"cerdo_{name}_{i}");
            yield return Rise;
            yield return Sniffing;
            yield return Panting;
            yield return Rooting;
            yield return Blow;
            yield return Roar;
            yield return Scream;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWarmup() => CreatureSoundWarmup.Register("Swine", PrewarmSteps);
    }
}
