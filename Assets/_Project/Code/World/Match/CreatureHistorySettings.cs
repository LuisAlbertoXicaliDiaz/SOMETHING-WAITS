using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Reglas puras (sin UnityEngine.Object) de la memoria de criaturas entre partidas.</summary>
    public readonly struct CreatureHistoryRules
    {
        public readonly int PairCooldownMatches;
        public readonly int SingleCooldownMatches;
        public readonly float LastMatchWeightMultiplier;
        public readonly float DroughtBonusPerMatch;
        public readonly float MaxDroughtBonus;
        public readonly int MaxConsecutiveAppearances;
        public readonly int MaxHistoryEntries;

        public CreatureHistoryRules(
            int pairCooldownMatches = 5,
            int singleCooldownMatches = 2,
            float lastMatchWeightMultiplier = 0.25f,
            float droughtBonusPerMatch = 0.20f,
            float maxDroughtBonus = 1.0f,
            int maxConsecutiveAppearances = 2,
            int maxHistoryEntries = 32)
        {
            PairCooldownMatches = Mathf.Max(0, pairCooldownMatches);
            SingleCooldownMatches = Mathf.Max(0, singleCooldownMatches);
            LastMatchWeightMultiplier = Mathf.Clamp(lastMatchWeightMultiplier, 0.01f, 1f);
            DroughtBonusPerMatch = Mathf.Max(0f, droughtBonusPerMatch);
            MaxDroughtBonus = Mathf.Max(0f, maxDroughtBonus);
            MaxConsecutiveAppearances = Mathf.Max(1, maxConsecutiveAppearances);
            MaxHistoryEntries = Mathf.Max(8, maxHistoryEntries);
        }

        public static CreatureHistoryRules Default => new(
            pairCooldownMatches: 5,
            singleCooldownMatches: 2,
            lastMatchWeightMultiplier: 0.25f,
            droughtBonusPerMatch: 0.20f,
            maxDroughtBonus: 1.0f,
            maxConsecutiveAppearances: 2,
            maxHistoryEntries: 32);
    }

    /// <summary>
    /// Ajustes en ScriptableObject para la memoria entre partidas del sorteo de criaturas (solo host, D-07).
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas/Memoria de partidas", fileName = "CreatureHistorySettings")]
    public sealed class CreatureHistorySettings : ScriptableObject
    {
        [Tooltip("Mínimo de partidas de dos criaturas antes de que pueda repetirse exactamente la misma pareja.")]
        [SerializeField, Min(0)] private int pairCooldownMatches = 5;
        [Tooltip("Mínimo de partidas de una criatura antes de que pueda repetirse la misma en solitario / Normal / Fácil.")]
        [SerializeField, Min(0)] private int singleCooldownMatches = 2;
        [Tooltip("Multiplicador de peso para una criatura que salió en la partida inmediatamente anterior.")]
        [SerializeField, Range(0.01f, 1f)] private float lastMatchWeightMultiplier = 0.25f;
        [Tooltip("Bono multiplicativo por cada partida adicional que una criatura lleva sin salir.")]
        [SerializeField, Range(0f, 1f)] private float droughtBonusPerMatch = 0.20f;
        [Tooltip("Tope máximo del bono acumulado por sequía (1,0 = hasta el doble de peso).")]
        [SerializeField, Range(0f, 4f)] private float maxDroughtBonus = 1.0f;
        [Tooltip("Máximo de partidas seguidas en que puede aparecer una misma criatura (2 = nunca tres seguidas).")]
        [SerializeField, Min(1)] private int maxConsecutiveAppearances = 2;
        [Tooltip("Cuántas partidas recientes se conservan en el archivo local del anfitrión.")]
        [SerializeField, Min(8)] private int maxHistoryEntries = 32;

        private static CreatureHistorySettings fallback;

        public CreatureHistoryRules ToRules() => new(
            pairCooldownMatches,
            singleCooldownMatches,
            lastMatchWeightMultiplier,
            droughtBonusPerMatch,
            maxDroughtBonus,
            maxConsecutiveAppearances,
            maxHistoryEntries);

        public static CreatureHistorySettings Or(CreatureHistorySettings asset)
        {
            if (asset != null) return asset;
            if (fallback == null)
            {
                fallback = CreateInstance<CreatureHistorySettings>();
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }
            return fallback;
        }
    }
}
