using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Reparto puro de las piezas de la misión sorpresa: zonas distintas y lejos del punto donde se usan.
    /// Devuelve un índice por pieza, o un arreglo vacío si no hay suficientes zonas válidas.
    /// </summary>
    public static class PiecePlan
    {
        public static int[] Choose(IReadOnlyList<(string Zone, Vector3 Position)> spots, int pieces, Vector3 away, float minDistance, int seed)
        {
            if (spots == null || pieces <= 0) return Array.Empty<int>();

            var byZone = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var zones = new List<string>();
            float minDist = Mathf.Max(0f, minDistance);

            for (int i = 0; i < spots.Count; i++)
            {
                if (Vector3.Distance(spots[i].Position, away) < minDist) continue;
                string zone = spots[i].Zone ?? string.Empty;
                if (!byZone.TryGetValue(zone, out var list))
                {
                    list = new List<int>();
                    byZone[zone] = list;
                    zones.Add(zone);
                }
                list.Add(i);
            }

            if (zones.Count < pieces) return Array.Empty<int>();

            var rng = new System.Random(seed ^ 0x3C6E);
            for (int i = zones.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (zones[i], zones[j]) = (zones[j], zones[i]);
            }

            var result = new int[pieces];
            for (int i = 0; i < pieces; i++)
            {
                var candidates = byZone[zones[i]];
                result[i] = candidates[rng.Next(candidates.Count)];
            }
            return result;
        }
    }
}
