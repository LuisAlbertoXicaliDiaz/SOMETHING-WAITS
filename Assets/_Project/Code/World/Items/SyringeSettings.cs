using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Ajustes de la jeringa de adrenalina (un solo uso): reanima a un compañero derribado en 1 s.
    /// No sirve para uno mismo ni revive a un muerto (D-09, D-18).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Objetos/Jeringa de adrenalina", fileName = "SyringeSettings")]
    public sealed class SyringeSettings : ScriptableObject
    {
        [Tooltip("Segundos que tarda en levantar al compañero derribado.")]
        [Min(0.1f)] public float ReviveSeconds = 1f;
        [Tooltip("Distancia máxima para aplicarla (m).")]
        [Min(0.5f)] public float Range = 2.4f;
        [Tooltip("Ángulo máximo respecto a la mirada para elegir al compañero (grados).")]
        [Range(5f, 75f)] public float AimMaxAngle = 50f;

        private static SyringeSettings defaults;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefaults() => defaults = null;

        public static SyringeSettings Or(SyringeSettings s) => s != null ? s : defaults != null ? defaults : defaults = CreateInstance<SyringeSettings>();
    }

    /// <summary>Reglas puras de validación para la jeringa de adrenalina (EditMode y host).</summary>
    public static class SyringeRules
    {
        public static bool CanStart(
            bool hasSyringe,
            bool userIncapacitated,
            bool userHidden,
            bool isSamePlayer,
            bool targetIsDowned,
            bool targetIsDead,
            bool targetAlreadyBeingRevived,
            float distance,
            float maxRange,
            bool hasLineOfSight)
        {
            if (!hasSyringe || userIncapacitated || userHidden) return false;
            if (isSamePlayer || !targetIsDowned || targetIsDead || targetAlreadyBeingRevived) return false;
            if (distance > maxRange || !hasLineOfSight) return false;
            return true;
        }
    }
}
