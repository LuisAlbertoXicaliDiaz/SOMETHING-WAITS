using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Ajustes locales de cada persona: sensibilidad del ratón y volumen. Se guardan en su equipo.</summary>
    public static class PlayerPreferences
    {
        private const string LookKey = "sw.look", VolumeKey = "sw.volume";
        private static float? look;

        /// <summary>Multiplica la sensibilidad base (1 = por defecto).</summary>
        public static float LookMultiplier
        {
            get => look ??= Mathf.Clamp(PlayerPrefs.GetFloat(LookKey, 1f), 0.2f, 3f);
            set
            {
                if (Mathf.Approximately(value, LookMultiplier)) return;
                look = Mathf.Clamp(value, 0.2f, 3f);
                PlayerPrefs.SetFloat(LookKey, look.Value);
            }
        }

        public static float Volume
        {
            get => AudioListener.volume;
            set
            {
                if (Mathf.Approximately(value, Volume)) return;
                AudioListener.volume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            look = null;
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        }
    }
}
