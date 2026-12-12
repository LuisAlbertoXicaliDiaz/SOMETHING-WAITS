using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Volumen de la música en este equipo. El volumen general es aparte (PlayerPreferences).</summary>
    public static class AudioMix
    {
        private const string Key = "sw.music";
        private static float? music;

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
    }
}
