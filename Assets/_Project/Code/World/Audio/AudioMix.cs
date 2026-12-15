using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Volúmenes en este equipo: general, música y cuánto se aparta todo lo demás durante una captura.</summary>
    public static class AudioMix
    {
        private const string Key = "sw.music";
        private static float? music;
        private static float master = 1f, duck = 1f;

        public static float Music
        {
            get => music ??= Mathf.Clamp01(PlayerPrefs.GetFloat(Key, 0.8f));
            set
            {
                if (Mathf.Approximately(value, Music)) return;
                music = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(Key, music.Value);
            }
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

        private static void Apply() => AudioListener.volume = master * duck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            duck = 1f;
            Apply();
        }
    }
}
