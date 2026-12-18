using System;
using System.Collections.Generic;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Dónde aparecen los monos de cuerda en una partida. C# puro y determinista con semilla: cada mono en una zona distinta.
    /// </summary>
    public static class DecoyPlan
    {
        /// <summary>Índices de los sitios elegidos (como mucho uno por zona; menos si no hay zonas para todos).</summary>
        public static int[] Choose(IReadOnlyList<string> zoneOfSpot, int count, int seed, IReadOnlyList<string> favored = null)
        {
            if (zoneOfSpot == null || count <= 0) return Array.Empty<int>();
            var byZone = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
            for (int i = 0; i < zoneOfSpot.Count; i++)
            {
                string zone = zoneOfSpot[i] ?? string.Empty;
                if (!byZone.TryGetValue(zone, out var list)) byZone[zone] = list = new List<int>();
                list.Add(i);
            }
            var random = new Random(seed);
            var zones = new List<string>(byZone.Keys);
            var chosen = new List<int>();
            // Las zonas favorecidas van primero: así un ala grande nunca se queda sin señuelo.
            if (favored != null)
                foreach (string f in favored)
                {
                    int z = zones.IndexOf(f ?? string.Empty);
                    if (z < 0 || chosen.Count >= count) continue;
                    var spots = byZone[zones[z]];
                    chosen.Add(spots[random.Next(spots.Count)]);
                    zones.RemoveAt(z);
                }
            while (chosen.Count < count && zones.Count > 0)
            {
                int z = random.Next(zones.Count);
                var spots = byZone[zones[z]];
                chosen.Add(spots[random.Next(spots.Count)]);
                zones.RemoveAt(z);
            }
            return chosen.ToArray();
        }
    }
}
