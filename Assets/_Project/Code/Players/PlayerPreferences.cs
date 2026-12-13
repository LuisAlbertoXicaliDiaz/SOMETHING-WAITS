using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Ajustes locales de cada persona: sensibilidad del ratón y volumen. Se guardan en su equipo.</summary>
    public static class PlayerPreferences
    {
        private const string LookKey = "sw.look", VolumeKey = "sw.volume", FovKey = "sw.fov";
        public const float DefaultFov = 70f;
        private static float? look, fov;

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

        /// <summary>Campo de visión vertical, en grados.</summary>
        public static float FieldOfView
        {
            get => fov ??= Mathf.Clamp(PlayerPrefs.GetFloat(FovKey, DefaultFov), 55f, 95f);
            set
            {
                if (Mathf.Approximately(value, FieldOfView)) return;
                fov = Mathf.Clamp(value, 55f, 95f);
                PlayerPrefs.SetFloat(FovKey, fov.Value);
            }
        }

        public static float Volume
        {
            get => AudioMix.Master;
            set
            {
                if (Mathf.Approximately(value, Volume)) return;
                AudioMix.Master = value;
                PlayerPrefs.SetFloat(VolumeKey, AudioMix.Master);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            look = fov = null;
            AudioMix.Master = PlayerPrefs.GetFloat(VolumeKey, 1f);
        }
    }
}
