using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cantidades de variación por partida (ScriptableObject).
    /// Define cuántos atajos encadenados, rejillas atornilladas y luces fundidas se eligen en cada partida.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Misión/Variaciones por partida", fileName = "MatchVariationConfig")]
    public sealed class MatchVariationConfig : ScriptableObject
    {
        [Header("Atajos encadenados (requieren cizalla)")]
        [Min(0)] public int MinChainedShortcuts = 1;
        [Min(0)] public int MaxChainedShortcuts = 2;

        [Header("Rejillas atornilladas (requieren destornillador)")]
        [Min(0)] public int MinBoltedGrates = 1;
        [Min(0)] public int MaxBoltedGrates = 2;

        [Header("Luces fundidas")]
        [Min(0)] public int MinDeadLights = 2;
        [Min(0)] public int MaxDeadLights = 4;

        [Header("Búsqueda determinista")]
        [Tooltip("Número máximo de combinaciones que prueba el resolutor antes de dejar todo como está.")]
        [Min(1)] public int MaxAttempts = 48;

        public MatchVariationRules ToRules() => new(
            MinChainedShortcuts,
            Mathf.Max(MinChainedShortcuts, MaxChainedShortcuts),
            MinBoltedGrates,
            Mathf.Max(MinBoltedGrates, MaxBoltedGrates),
            MinDeadLights,
            Mathf.Max(MinDeadLights, MaxDeadLights),
            MaxAttempts);
    }
}
