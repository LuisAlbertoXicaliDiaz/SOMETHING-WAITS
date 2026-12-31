using System;
using System.Collections.Generic;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Reparto determinista por semilla de los objetos de apoyo (bengala, jeringa, cuña, lanzadardos, escopeta y cartuchos) sobre los sitios libres
    /// que quedan después de los obligatorios, las pilas y los señuelos.
    /// </summary>
    public static class SupportItemPlan
    {
        public readonly struct Assignment
        {
            public readonly int SpotIndex;
            public readonly ItemKind Kind;

            public Assignment(int spotIndex, ItemKind kind)
            {
                SpotIndex = spotIndex;
                Kind = kind;
            }
        }

        /// <summary>
        /// Asigna bengalas, jeringas, cuñas y lanzadardos a índices de <paramref name="zoneOfFreeSpot"/> sin repetir sitio
        /// y repartiendo primero por zonas distintas (favoreciendo las zonas grandes si existen).
        /// </summary>
        public static Assignment[] Choose(
            IReadOnlyList<string> zoneOfFreeSpot,
            int flares,
            int syringes,
            int wedges,
            int seed,
            IReadOnlyList<string> favoredZones = null,
            int dartGuns = 0,
            int shotguns = 0,
            int shells = 0)
        {
            int total = Math.Max(0, flares) + Math.Max(0, syringes) + Math.Max(0, wedges) + Math.Max(0, dartGuns) + Math.Max(0, shotguns) + Math.Max(0, shells);
            if (zoneOfFreeSpot == null || zoneOfFreeSpot.Count == 0 || total == 0)
                return Array.Empty<Assignment>();

            var kinds = new List<ItemKind>(total);
            for (int i = 0; i < flares; i++) kinds.Add(ItemKind.Flare);
            for (int i = 0; i < syringes; i++) kinds.Add(ItemKind.Syringe);
            for (int i = 0; i < wedges; i++) kinds.Add(ItemKind.DoorWedge);
            for (int i = 0; i < dartGuns; i++) kinds.Add(ItemKind.DartGun);
            for (int i = 0; i < shells; i++) kinds.Add(ItemKind.Shells);

            var byZone = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
            for (int i = 0; i < zoneOfFreeSpot.Count; i++)
            {
                string zone = zoneOfFreeSpot[i] ?? string.Empty;
                if (!byZone.TryGetValue(zone, out var list)) byZone[zone] = list = new List<int>();
                list.Add(i);
            }

            var random = new Random(seed);
            var usedSpots = new HashSet<int>();
            var usedZones = new HashSet<string>(StringComparer.Ordinal);
            var availableZones = new List<string>(byZone.Keys);
            var result = new List<Assignment>(Math.Min(total, zoneOfFreeSpot.Count));

            // Mezcla el orden de colocación de forma determinista para que no siempre caiga el mismo objeto en la zona favorecida.
            for (int i = kinds.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (kinds[i], kinds[j]) = (kinds[j], kinds[i]);
            }
            // La escopeta, la primera: si no hay sitio para todo, que no sea lo que falte.
            for (int i = 0; i < shotguns; i++) kinds.Insert(0, ItemKind.Shotgun);

            for (int k = 0; k < kinds.Count && usedSpots.Count < zoneOfFreeSpot.Count; k++)
            {
                int spot = PickSpot(byZone, availableZones, favoredZones, usedZones, usedSpots, random);
                if (spot < 0) break;
                usedSpots.Add(spot);
                string z = zoneOfFreeSpot[spot] ?? string.Empty;
                usedZones.Add(z);
                result.Add(new Assignment(spot, kinds[k]));
            }

            return result.ToArray();
        }

        private static int PickSpot(
            SortedDictionary<string, List<int>> byZone,
            List<string> allZones,
            IReadOnlyList<string> favoredZones,
            HashSet<string> usedZones,
            HashSet<int> usedSpots,
            Random random)
        {
            // 1) Zonas favorecidas aún sin objeto de apoyo.
            if (favoredZones != null)
            {
                for (int i = 0; i < favoredZones.Count; i++)
                {
                    string f = favoredZones[i] ?? string.Empty;
                    if (usedZones.Contains(f) || !byZone.TryGetValue(f, out var fSpots)) continue;
                    int s = PickUnused(fSpots, usedSpots, random);
                    if (s >= 0) return s;
                }
            }

            // 2) Cualquier zona todavía sin objeto de apoyo.
            var freshZones = new List<string>();
            for (int i = 0; i < allZones.Count; i++)
            {
                string z = allZones[i];
                if (!usedZones.Contains(z) && HasUnused(byZone[z], usedSpots))
                    freshZones.Add(z);
            }
            if (freshZones.Count > 0)
            {
                string z = freshZones[random.Next(freshZones.Count)];
                return PickUnused(byZone[z], usedSpots, random);
            }

            // 3) Si hay más objetos que zonas con hueco libre, repite zona pero nunca repite sitio.
            var remainingZones = new List<string>();
            for (int i = 0; i < allZones.Count; i++)
            {
                string z = allZones[i];
                if (HasUnused(byZone[z], usedSpots)) remainingZones.Add(z);
            }
            if (remainingZones.Count == 0) return -1;
            string chosenZone = remainingZones[random.Next(remainingZones.Count)];
            return PickUnused(byZone[chosenZone], usedSpots, random);
        }

        private static bool HasUnused(List<int> spots, HashSet<int> usedSpots)
        {
            for (int i = 0; i < spots.Count; i++) if (!usedSpots.Contains(spots[i])) return true;
            return false;
        }

        private static int PickUnused(List<int> spots, HashSet<int> usedSpots, Random random)
        {
            var candidates = new List<int>();
            for (int i = 0; i < spots.Count; i++) if (!usedSpots.Contains(spots[i])) candidates.Add(spots[i]);
            return candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : -1;
        }
    }
}
