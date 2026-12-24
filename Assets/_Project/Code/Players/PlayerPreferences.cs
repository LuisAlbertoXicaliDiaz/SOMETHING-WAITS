using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Ajustes locales de cada persona: sensibilidad del ratón y volumen. Se guardan en su equipo.</summary>
    public static class PlayerPreferences
    {
        private const string LookKey = "sw.look", VolumeKey = "sw.volume", FovKey = "sw.fov";
        private const string StickLookKey = "sw.stickLook", StickDeadzoneKey = "sw.stickDeadzone", StickCurveKey = "sw.stickCurve", InvertYKey = "sw.invertY";
        private const string InvertMouseYKey = "sw.invertMouseY", CrouchToggleKey = "sw.crouchToggle";
        public const float DefaultFov = 70f;
        private static float? lookVertical, aimLook, look, fov, stickLook, stickDeadzone, stickCurve;
        private static bool? sprintToggle, invertY, invertMouseY, crouchToggle;

        public static float StickLookSensitivity { get => stickLook ??= Mathf.Clamp(PlayerPrefs.GetFloat(StickLookKey, 180f), 60f, 360f); set { stickLook = Mathf.Clamp(value, 60f, 360f); PlayerPrefs.SetFloat(StickLookKey, stickLook.Value); } }
        public static float StickDeadzone { get => stickDeadzone ??= Mathf.Clamp(PlayerPrefs.GetFloat(StickDeadzoneKey, 0.18f), 0.05f, 0.4f); set { stickDeadzone = Mathf.Clamp(value, 0.05f, 0.4f); PlayerPrefs.SetFloat(StickDeadzoneKey, stickDeadzone.Value); } }
        public static float StickCurve { get => stickCurve ??= Mathf.Clamp(PlayerPrefs.GetFloat(StickCurveKey, 1.5f), 1f, 2.5f); set { stickCurve = Mathf.Clamp(value, 1f, 2.5f); PlayerPrefs.SetFloat(StickCurveKey, stickCurve.Value); } }
        public static bool InvertY { get => invertY ??= PlayerPrefs.GetInt(InvertYKey, 0) != 0; set { invertY = value; PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0); } }
        public static bool InvertMouseY { get => invertMouseY ??= PlayerPrefs.GetInt(InvertMouseYKey, 0) != 0; set { invertMouseY = value; PlayerPrefs.SetInt(InvertMouseYKey, value ? 1 : 0); } }
        public static bool CrouchToggle { get => crouchToggle ??= PlayerPrefs.GetInt(CrouchToggleKey, 0) != 0; set { crouchToggle = value; PlayerPrefs.SetInt(CrouchToggleKey, value ? 1 : 0); } }

        /// <summary>Correr con una pulsación, también con teclado.</summary>
        public static bool SprintToggle { get => sprintToggle ??= PlayerPrefs.GetInt("sw.sprintToggle", 0) != 0; set { sprintToggle = value; PlayerPrefs.SetInt("sw.sprintToggle", value ? 1 : 0); } }
        /// <summary>Sensibilidad vertical del ratón respecto a la horizontal.</summary>
        public static float LookVertical { get => lookVertical ??= Mathf.Clamp(PlayerPrefs.GetFloat("sw.lookVertical", 1f), 0.4f, 1.6f); set { lookVertical = Mathf.Clamp(value, 0.4f, 1.6f); PlayerPrefs.SetFloat("sw.lookVertical", lookVertical.Value); } }
        /// <summary>Parte de la sensibilidad que queda al apuntar con el arma.</summary>
        public static float AimLook { get => aimLook ??= Mathf.Clamp(PlayerPrefs.GetFloat("sw.aimLook", 1f), 0.2f, 1f); set { aimLook = Mathf.Clamp(value, 0.2f, 1f); PlayerPrefs.SetFloat("sw.aimLook", aimLook.Value); } }

        public static Vector2 ProcessStickLook(Vector2 raw, float deltaTime)
        {
            float magnitude = raw.magnitude;
            if (magnitude <= StickDeadzone || deltaTime <= 0f) return Vector2.zero;
            float scaled = Mathf.Pow(Mathf.Clamp01((magnitude - StickDeadzone) / (1f - StickDeadzone)), StickCurve);
            Vector2 result = raw.normalized * scaled * StickLookSensitivity * deltaTime;
            if (InvertY) result.y = -result.y;
            return result;
        }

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCachedValues()
        {
            lookVertical = aimLook = look = fov = stickLook = stickDeadzone = stickCurve = null;
            sprintToggle = invertY = invertMouseY = crouchToggle = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadVolume()
        {
            AudioMix.Master = PlayerPrefs.GetFloat(VolumeKey, 1f);
        }
    }
}
