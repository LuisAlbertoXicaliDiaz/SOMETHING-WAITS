using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Suelo del bosque: quien lo pisa suena a hojas y ramitas. Solo sonido; cuánto oyen las criaturas no cambia.</summary>
    public sealed class LeafLitter : MonoBehaviour
    {
        public static bool Covers(Vector3 feet) =>
            MatchMaps.InForest && Physics.Raycast(feet + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, 1, QueryTriggerInteraction.Ignore) && hit.collider.TryGetComponent(out LeafLitter _);
    }
}
