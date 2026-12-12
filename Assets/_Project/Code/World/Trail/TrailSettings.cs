using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Rastros de olor. Valores de PROTOTIPO (Claude Code, provisional).</summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Ajustes de rastro", fileName = "TrailSettings")]
    public sealed class TrailSettings : ScriptableObject
    {
        [Tooltip("Metros entre marcas al caminar.")]
        [Min(0.3f)] public float Spacing = 1.2f;
        [Tooltip("Segundos hasta que una marca se desvanece.")]
        [Min(1f)] public float LifetimeSeconds = 40f;
        [Tooltip("Segundos sin dejar rastro tras pisar agua o producto químico.")]
        [Min(0f)] public float WashedSeconds = 10f;
        [Min(16)] public int Capacity = 600;
    }
}
