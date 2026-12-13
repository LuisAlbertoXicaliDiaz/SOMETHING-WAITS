using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Altura libre sobre un punto del suelo. El edificio es igual en todos los equipos: cada uno la mide y no hace falta enviarla.</summary>
    public static class Headroom
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[12];

        /// <summary>Metros hasta el techo (o el dintel), o infinito si no hay ninguno a menos de <paramref name="reach"/>.</summary>
        public static float Above(Vector3 ground, float reach, Transform ignore)
        {
            const float start = 1.95f; // por encima de muebles y cabezas; un dintel está a 2.2 m
            float best = float.PositiveInfinity;
            int n = Physics.RaycastNonAlloc(ground + Vector3.up * start, Vector3.up, Hits, reach - start, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var hit = Hits[i];
                if (hit.normal.y > -0.5f || hit.distance + start >= best || hit.collider is CharacterController || hit.transform.IsChildOf(ignore)) continue;
                if (hit.collider.GetComponentInParent<NetworkDoor>() != null) continue;
                best = hit.distance + start;
            }
            return best;
        }

        /// <summary>La más baja en un círculo: un cuerpo no es un punto.</summary>
        public static float Around(Vector3 ground, float radius, float reach, Transform ignore)
        {
            float best = Above(ground, reach, ignore);
            for (int i = 0; i < 8; i++) best = Mathf.Min(best, Above(ground + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * radius, reach, ignore));
            return best;
        }
    }
}
