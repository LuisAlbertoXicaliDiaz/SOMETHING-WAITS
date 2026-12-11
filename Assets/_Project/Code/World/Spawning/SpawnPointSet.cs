using SomethingWaits.Net;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Conjunto ordenado de puntos de aparición de un mapa. La plaza N usa el hijo N.
    /// Si hay menos puntos que plazas, se reutilizan con un pequeño desplazamiento.
    /// </summary>
    public sealed class SpawnPointSet : SpawnPointProvider
    {
        [SerializeField] private Transform[] points;

        public int Count => points != null ? points.Length : 0;

        public override bool TryGetSpawnPose(int slot, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.identity;
            if (points == null || points.Length == 0 || slot < 0) return false;

            var point = points[slot % points.Length];
            if (point == null) return false;

            int lap = slot / points.Length;
            position = point.position + point.right * (0.8f * lap);
            rotation = point.rotation;
            return true;
        }

        public void SetPoints(Transform[] newPoints) => points = newPoints;

        private void OnDrawGizmos()
        {
            if (points == null) return;
            Gizmos.color = Color.cyan;
            foreach (var p in points)
            {
                if (p == null) continue;
                Gizmos.DrawWireSphere(p.position + Vector3.up * 0.9f, 0.35f);
                Gizmos.DrawLine(p.position + Vector3.up * 1.6f, p.position + Vector3.up * 1.6f + p.forward * 0.6f);
            }
        }
    }
}
