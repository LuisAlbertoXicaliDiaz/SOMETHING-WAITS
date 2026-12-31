using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Volúmenes en este equipo. Sin mezclador de audio: el oyente lleva general × efectos, y la música, el ambiente y el grito
    /// de la captura lo ignoran y se aplican el suyo (<see cref="MusicGain"/>, <see cref="AmbienceGain"/>, <see cref="ScareGain"/>).
    /// </summary>
    public static class AudioMix
    {
        private const string Key = "sw.music", AmbienceKey = "sw.ambience", EffectsKey = "sw.effects", ScaresKey = "sw.scares", BackgroundKey = "sw.background", VoiceKey = "sw.voice";
        public const float DefaultMusic = 0.8f;
        private static float? music, ambience, effects, scares, voice;
        private static bool? background;
        private static float master = 1f, duck = 1f, focus = 1f;

        public static float Music
        {
            get => music ??= Mathf.Clamp01(PlayerPrefs.GetFloat(Key, DefaultMusic));
            set
            {
                if (Mathf.Approximately(value, Music)) return;
                music = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(Key, music.Value);
            }
        }

        /// <summary>Zumbido, aire y ruidos lejanos: no avisan de nada.</summary>
        public static float Ambience { get => ambience ??= Saved(AmbienceKey); set => Save(ref ambience, AmbienceKey, value, Ambience); }

        /// <summary>Pasos, puertas, máquinas y criaturas: todo lo que pasa por el oyente.</summary>
        public static float Effects { get => effects ??= Saved(EffectsKey); set { Save(ref effects, EffectsKey, value, Effects); Apply(); } }

        /// <summary>Golpe y grito de la captura.</summary>
        public static float Scares { get => scares ??= Saved(ScaresKey); set => Save(ref scares, ScaresKey, value, Scares); }

        /// <summary>Las voces del equipo. Puede pasar de 1: hay micrófonos muy flojos.</summary>
        public static float Voice
        {
            get => voice ??= Mathf.Clamp(PlayerPrefs.GetFloat(VoiceKey, 1f), 0f, MostVoice);
            set
            {
                if (Mathf.Approximately(value, Voice)) return;
                voice = Mathf.Clamp(value, 0f, MostVoice);
                PlayerPrefs.SetFloat(VoiceKey, voice.Value);
            }
        }
        public const float MostVoice = 2f;

        /// <summary>Falso: el juego calla mientras su ventana no está delante.</summary>
        public static bool PlayInBackground
        {
            get => background ??= PlayerPrefs.GetInt(BackgroundKey, 1) != 0;
            set
            {
                if (PlayInBackground == value) return;
                background = value;
                PlayerPrefs.SetInt(BackgroundKey, value ? 1 : 0);
                OnFocus(Application.isFocused);
            }
        }

        public static float MusicGain => Music * master * duck * focus;
        public static float AmbienceGain => Ambience * master * duck * focus;
        /// <summary>Sin <see cref="Duck"/>: el grito es lo único que no se aparta.</summary>
        public static float ScareGain => Scares * master * focus;

        /// <summary>Independiente de los efectos: bajar los pasos no baja a los compañeros. Sin <see cref="Voice"/>, que se aplica antes del tope del altavoz.</summary>
        public static float VoiceGain => master * duck * focus;

        private static float Saved(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));

        private static void Save(ref float? field, string key, float value, float now)
        {
            if (Mathf.Approximately(value, now)) return;
            field = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(key, field.Value);
        }

        private static void OnFocus(bool focused)
        {
            focus = focused || PlayInBackground ? 1f : 0f;
            Apply();
        }

        /// <summary>Volumen general elegido por la persona.</summary>
        public static float Master
        {
            get => master;
            set
            {
                master = Mathf.Clamp01(value);
                Apply();
            }
        }

        /// <summary>
        /// 1 = normal; 0 = callado todo menos lo que ignora al oyente (el grito de la captura).
        /// Así el grito destaca por contraste y la suma no satura la salida.
        /// </summary>
        public static float Duck
        {
            get => duck;
            set
            {
                duck = Mathf.Clamp01(value);
                Apply();
            }
        }

        private static void Apply() => AudioListener.volume = master * Effects * duck * focus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            duck = focus = 1f;
            music = ambience = effects = scares = voice = null;
            background = null;
            Application.focusChanged -= OnFocus;
            Application.focusChanged += OnFocus;
            Apply();
        }
    }
}
