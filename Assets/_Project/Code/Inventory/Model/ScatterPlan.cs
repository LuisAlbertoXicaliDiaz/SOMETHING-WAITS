using System;
using System.Collections.Generic;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Reparto al azar de los objetos de la misión. C# puro y determinista con semilla.
    /// Reglas: cada objeto en una zona distinta; la llave nunca detrás de la puerta que abre; el fusible, lejos del generador.
    /// </summary>
    public static class ScatterPlan
    {
        public readonly struct Place
        {
            public readonly string Zone;
            /// <summary>Solo se llega con la llave.</summary>
            public readonly bool Locked;
            /// <summary>Demasiado cerca del generador para el fusible.</summary>
            public readonly bool NearGenerator;
            public Place(string zone, bool locked, bool nearGenerator)
            {
                Zone = zone;
                Locked = locked;
                NearGenerator = nearGenerator;
            }
        }

        /// <summary>Índice de sitio para cada objeto, o -1 si no hay ninguno válido (se queda donde estaba).</summary>
        public static int[] Assign(IReadOnlyList<ItemKind> items, IReadOnlyList<Place> places, int seed)
        {
            var random = new Random(seed);
            var result = new int[items.Count];
            var used = new HashSet<string>();
            var order = new List<int>();
            for (int i = 0; i < items.Count; i++) order.Add(i);
            order.Sort((a, b) => Priority(items[a]) != Priority(items[b]) ? Priority(items[a]).CompareTo(Priority(items[b])) : a.CompareTo(b));
            foreach (int i in order)
            {
                // Primero se sortea la zona y luego el sitio: una sala con muchas mesas no sale más veces.
                var zones = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
                for (int p = 0; p < places.Count; p++)
                {
                    if (used.Contains(places[p].Zone) || !Allowed(items[i], places[p])) continue;
                    if (!zones.TryGetValue(places[p].Zone, out var list)) zones[places[p].Zone] = list = new List<int>();
                    list.Add(p);
                }
                result[i] = -1;
                if (zones.Count == 0) continue;
                var keys = new List<string>(zones.Keys);
                var chosen = zones[keys[random.Next(keys.Count)]];
                result[i] = chosen[random.Next(chosen.Count)];
                used.Add(places[result[i]].Zone);
            }
            return result;
        }

        public static bool Allowed(ItemKind item, Place place) =>
            !(item == ItemKind.Key && place.Locked) && !(item == ItemKind.Objective && place.NearGenerator);

        private static int Priority(ItemKind kind) => kind == ItemKind.Objective ? 0 : kind == ItemKind.Key ? 1 : 2;
    }
}
