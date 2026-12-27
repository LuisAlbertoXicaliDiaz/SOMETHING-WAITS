using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// Voz de Dogdi: perros, lobos, un tigre y un león de verdad (grabaciones CC0 montadas con <c>Tools/audio/hound_audio.py</c>).
    /// Son de animal: no imitan a una persona.
    /// </summary>
    public static class HoundSounds
    {
        private static readonly (string name, int count)[] Sets =
        {
            ("ataque", 4), ("ladrido", 6), ("grunido", 5), ("rugido", 6), ("aullido", 4), ("lejos", 4), ("quejido", 3), ("mordisco", 3), ("dentellada", 3), ("unas", 5), ("paso", 5),
        };
        private static readonly Dictionary<string, int> last = new();

        /// <summary>Uno al azar, sin repetir el anterior.</summary>
        private static AudioClip One(string name)
        {
            int count = System.Array.Find(Sets, s => s.name == name).count, pick = Random.Range(1, count + 1);
            if (last.TryGetValue(name, out int before) && pick == before) pick = pick % count + 1;
            last[name] = pick;
            return SoundFiles.Get($"perro_{name}_{pick}");
        }

        /// <summary>Dos ladridos y, a los 0,66 s, el rugido con el que salta. Va a la medida del gesto.</summary>
        public static AudioClip Attack => One("ataque");
        public static AudioClip Bark => One("ladrido");
        public static AudioClip Growl => One("grunido");
        public static AudioClip Rage => One("rugido");
        public static AudioClip Howl => One("aullido");
        public static AudioClip Far(int pick) => SoundFiles.Get($"perro_lejos_{pick % 4 + 1}");
        /// <summary>La luz le hace daño: un quejido que acaba en gruñido.</summary>
        public static AudioClip Whine => One("quejido");
        /// <summary>Cierra los dientes a los 0,42 s, como el gesto.</summary>
        public static AudioClip Bite => One("mordisco");
        /// <summary>Lo mismo, pero ya encima: cierra enseguida.</summary>
        public static AudioClip Snap => One("dentellada");
        public static AudioClip Claws => One("unas");
        public static AudioClip Step => One("paso");
        /// <summary>Jadeo mientras corre (bucle).</summary>
        public static AudioClip Panting => SoundFiles.Get("perro_jadeo");
        public static AudioClip Roar => SoundFiles.Get("perro_captura_golpe");
        public static AudioClip Scream => SoundFiles.Get("perro_captura_grito");

        public static IEnumerable<object> PrewarmSteps()
        {
            foreach (var (name, count) in Sets)
                for (int i = 1; i <= count; i++) yield return SoundFiles.Get($"perro_{name}_{i}");
            yield return Panting;
            yield return Roar;
            yield return Scream;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterWarmup() => CreatureSoundWarmup.Register("Hound", PrewarmSteps);
    }
}
