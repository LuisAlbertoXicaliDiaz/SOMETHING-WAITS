using UnityEngine;

namespace SomethingWaits.Voice
{
    /// <summary>Cómo habla la persona de este equipo. El volumen de las voces está en AudioMix, con los demás.</summary>
    public static class VoicePreferences
    {
        private const string OpenKey = "sw.voiceOpen", MicrophoneKey = "sw.voiceMic", FilterKey = "sw.voiceFilter";
        private static bool? open;
        private static string microphone;
        private static int? filter;

        /// <summary>Falso: hay que mantener la tecla.</summary>
        public static bool OpenMicrophone
        {
            get => open ??= PlayerPrefs.GetInt(OpenKey, 0) != 0;
            set { if (value == OpenMicrophone) return; open = value; PlayerPrefs.SetInt(OpenKey, value ? 1 : 0); }
        }

        /// <summary>Nombre del micrófono; vacío, el de Windows.</summary>
        public static string Microphone
        {
            get => microphone ??= PlayerPrefs.GetString(MicrophoneKey, string.Empty);
            set { value ??= string.Empty; if (value == Microphone) return; microphone = value; PlayerPrefs.SetString(MicrophoneKey, value); }
        }

        public const int DefaultFilter = 1;

        /// <summary>Gente y ruidos que se cuelan por los micrófonos: 0, se oyen; 1, se quitan; 2, solo pasa quien habla fuerte y pegado.</summary>
        public static int Filter
        {
            get => filter ??= Mathf.Clamp(PlayerPrefs.GetInt(FilterKey, DefaultFilter), 0, 2);
            set { value = Mathf.Clamp(value, 0, 2); if (value == Filter) return; filter = value; PlayerPrefs.SetInt(FilterKey, value); }
        }

        /// <summary>Lo mismo en decibelios, para <see cref="Net.VoiceGate"/>.</summary>
        public static float FilterDepth => Filter switch { 0 => float.PositiveInfinity, 1 => 9f, _ => 5f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { open = null; microphone = null; filter = null; }
    }
}
