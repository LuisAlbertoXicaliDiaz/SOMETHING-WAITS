using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Escopeta de dos cañones (usuario, 2026-12-30): aturde a la criatura sin matarla y tira al suelo a los compañeros, sin quitarles vida.
    /// Los 10 s de la criatura los pidió él el 2026-12-31, «para que puedas huir»; lo demás son valores de prototipo sin confirmar.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Escopeta", fileName = "ShotgunSettings")]
    public sealed class ShotgunSettings : ScriptableObject
    {
        [Header("A quién le da")]
        [Min(1f)] public float Range = 6f;
        [Tooltip("Medio ángulo del cono de perdigones (grados).")]
        [Range(0f, 20f)] public float Spread = 6.5f;
        [Min(0f)] public float CreatureSeconds = 10f;

        [Header("Compañeros")]
        [Tooltip("Segundos desde que recibe el golpe hasta que está otra vez de pie.")]
        [Min(2.3f)] public float PlayerDownSeconds = 3f;
        [Tooltip("Después, este tiempo sin que se le pueda volver a tirar.")]
        [Min(0f)] public float PlayerSafeSeconds = 10f;
        [Tooltip("Velocidad con la que sale despedido (m/s).")]
        [Range(0f, 6f)] public float PlayerPush = 4f;

        [Header("El arma")]
        [Range(1, 2)] public int LoadedWhenFound = 2;
        [Min(0.1f)] public float SecondsBetweenShots = 0.45f;
        [Min(0.5f)] public float ReloadSeconds = 2.4f;
        [Tooltip("Cuántas veces más allá de la escala de ruidos (0–100) llega el disparo: que lo oiga todo el mapa (usuario, 2026-12-31).")]
        [Range(1f, 4f)] public float NoiseScale = 3f;

        private static ShotgunSettings defaults;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefaults() => defaults = null;

        public static ShotgunSettings Or(ShotgunSettings s) => s != null ? s : defaults != null ? defaults : defaults = CreateInstance<ShotgunSettings>();

        /// <summary>Hacia dónde va cada perdigón: uno al centro y dos anillos de seis. El mismo dibujo en todos los equipos.</summary>
        public const int Pellets = 13;

        public static Vector3 Pellet(int i, Vector3 forward, float spread)
        {
            if (i <= 0) return forward;
            float ring = i <= 6 ? 0.5f : 1f, turn = (i - 1) * 60f + (i <= 6 ? 0f : 30f);
            var look = Quaternion.LookRotation(forward, Mathf.Abs(forward.y) > 0.99f ? Vector3.forward : Vector3.up);
            return look * (Quaternion.Euler(0f, 0f, turn) * (Quaternion.Euler(spread * ring, 0f, 0f) * Vector3.forward));
        }
    }

    /// <summary>Alguien a quien un escopetazo tira al suelo. Solo lo llama el host.</summary>
    public interface IKnockable
    {
        bool ServerKnock(Vector3 from, ShotgunSettings settings);
    }

    /// <summary>Suelta lo que lleva en la mano al caer.</summary>
    public interface IDropsHeld
    {
        void ServerDropHeld();
    }

    /// <summary>Los tiempos de recargar (segundos de una recarga de 2,4 s). Los comparten el arma, la mano de la vista propia y el cuerpo.</summary>
    public static class ShotgunReload
    {
        public const float Length = 2.4f;
        public const float Opens = 0.28f, Open = 0.52f, Ejects = 0.50f, HandComes = 0.62f, AtChamber = 1.22f, Seated = 1.46f, HandGone = 1.86f, Closes = 1.88f, Closed = 2.02f;

        public static float Ease(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, (t - a) / (b - a));
        /// <summary>0 cerrada, 1 abierta del todo.</summary>
        public static float Opened(float t) => t < 0f ? 0f : Ease(t, Opens, Open) * (1f - Ease(t, Closes, Closed));
        /// <summary>0 la mano en su sitio, 1 en la recámara.</summary>
        public static float Reach(float t) => t < 0f ? 0f : Ease(t, HandComes, AtChamber) * (1f - Ease(t, Seated, HandGone));
    }
}
