using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lanzadardos de un solo dardo. Valores de prototipo pedidos por el usuario el 2026-12-14
    /// (criatura 10 s, jugador 15 s); el alcance es provisional.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Lanzadardos", fileName = "DartSettings")]
    public sealed class DartSettings : ScriptableObject
    {
        [Min(0f)] public float CreatureSeconds = 10f;
        [Min(0f)] public float PlayerSeconds = 15f;
        [Min(1f)] public float Range = 25f;

        private static DartSettings defaults;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefaults() => defaults = null;

        public static DartSettings Or(DartSettings s) => s != null ? s : defaults != null ? defaults : defaults = CreateInstance<DartSettings>();
    }
}
