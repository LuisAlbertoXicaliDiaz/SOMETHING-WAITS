using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Ajustes de la cuña para puertas (un solo uso si la rompe la criatura; recuperable por jugadores en 1 s).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Objetos/Cuña para puertas", fileName = "DoorWedgeSettings")]
    public sealed class DoorWedgeSettings : ScriptableObject
    {
        [Tooltip("Segundos extra que tarda una criatura en forzar la puerta con cuña.")]
        [Min(0.5f)] public float ExtraForceSeconds = 5f;
        [Tooltip("Segundos que tarda cualquier jugador en quitar y recuperar la cuña por cualquiera de los dos lados.")]
        [Min(0.1f)] public float RemoveSeconds = 1f;
        [Tooltip("Distancia máxima para colocar la cuña en la puerta (m).")]
        [Min(0.5f)] public float PlaceRange = 2.8f;

        private static DoorWedgeSettings defaults;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefaults() => defaults = null;

        public static DoorWedgeSettings Or(DoorWedgeSettings s) => s != null ? s : defaults != null ? defaults : defaults = CreateInstance<DoorWedgeSettings>();
    }

    /// <summary>Reglas puras de colocación y tiempo extra de la cuña para puertas.</summary>
    public static class DoorWedgeRules
    {
        public static bool CanPlace(bool isHingedDoor, bool isOpen, bool isLocked, bool hasPower, bool isRemoteControlled, bool alreadyWedged) =>
            isHingedDoor && !isOpen && !isLocked && hasPower && !isRemoteControlled && !alreadyWedged;

        public static float ForceDuration(float baseSeconds, bool wedged, float extraSeconds) =>
            Mathf.Max(0f, baseSeconds) + (wedged ? Mathf.Max(0f, extraSeconds) : 0f);
    }
}
