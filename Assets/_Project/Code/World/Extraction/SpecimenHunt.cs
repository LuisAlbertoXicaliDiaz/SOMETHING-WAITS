using System;
using System.Collections.Generic;

namespace SomethingWaits.World
{
    /// <summary>
    /// La misión del bosque (usuario, 2026-12-24): juntar seis muestras del 07. Hay una por zona, así que siempre están
    /// repartidas por todo el mapa y se puede decir qué zonas faltan sin decir en qué rincón están. Reglas puras.
    /// </summary>
    public static class SpecimenHunt
    {
        public const int Required = 6;
        /// <summary>Al menos tres tras puertas cerradas: siempre hace falta buscar tarjetas y herramientas para terminar.</summary>
        public const int MinLocked = 3;
        /// <summary>Como mucho cuatro tras una puerta con llave: sin herramientas también se puede avanzar al principio.</summary>
        public const int MaxLocked = 4;

        /// <summary>Con el mismo nombre que en los postes de los senderos y en el plano.</summary>
        public static readonly string[] Areas = { "estación", "comedor", "cabañas", "lago", "garaje", "antena" };

        /// <summary>Un sitio por zona. Vacío si alguna zona no tiene ninguno.</summary>
        public static List<int> Pick(IReadOnlyList<(int Area, bool Locked)> places, int seed)
        {
            var rng = new Random(seed ^ 0x07);
            var order = new int[Areas.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            var hasLocked = new bool[Areas.Length];
            for (int i = 0; i < places.Count; i++)
                if (places[i].Locked && places[i].Area >= 0 && places[i].Area < Areas.Length)
                    hasLocked[places[i].Area] = true;
            int lockedAreasLeft = 0;
            for (int i = 0; i < hasLocked.Length; i++) if (hasLocked[i]) lockedAreasLeft++;

            var chosen = new List<int>();
            int locked = 0;
            foreach (int area in order)
            {
                if (hasLocked[area]) lockedAreasLeft--;
                var all = new List<int>();
                var open = new List<int>();
                var closed = new List<int>();
                for (int i = 0; i < places.Count; i++)
                {
                    if (places[i].Area != area) continue;
                    all.Add(i);
                    if (places[i].Locked) closed.Add(i);
                    else open.Add(i);
                }
                if (all.Count == 0) return new List<int>();
                var pool = locked >= MaxLocked && open.Count > 0 ? open
                    : locked + lockedAreasLeft < MinLocked && closed.Count > 0 ? closed
                    : all;
                int pick = pool[rng.Next(pool.Count)];
                if (places[pick].Locked) locked++;
                chosen.Add(pick);
            }
            return chosen;
        }

        public static int Count(int mask)
        {
            int n = 0;
            for (int i = 0; i < Areas.Length; i++) if ((mask & 1 << i) != 0) n++;
            return n;
        }

        /// <summary>Con la línea de la antena conectada ya no dice la zona, sino el sitio de cada una.</summary>
        public static string DescribeExact(int mask, IEnumerable<string> places)
        {
            string at = string.Join(", ", places), text = $"Reúne las muestras del 07 ({Count(mask)}/{Required})";
            return at.Length == 0 ? text : $"{text} · la antena las oye en: {at}";
        }

        /// <summary>«Reúne las muestras del 07 (2/6) · faltan: lago, antena».</summary>
        public static string Describe(int mask)
        {
            var left = new List<string>();
            for (int i = 0; i < Areas.Length; i++) if ((mask & 1 << i) == 0) left.Add(Areas[i]);
            string text = $"Reúne las muestras del 07 ({Count(mask)}/{Required})";
            return left.Count == 0 ? text : $"{text} · {(left.Count == 1 ? "falta" : "faltan")}: {string.Join(", ", left)}";
        }
    }
}
