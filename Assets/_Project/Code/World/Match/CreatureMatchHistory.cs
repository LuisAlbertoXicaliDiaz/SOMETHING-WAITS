using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Candidato puro para el sorteo de criaturas (independiente de prefabs y UnityEngine.Object).</summary>
    public readonly struct CreatureCandidate
    {
        public readonly string Id;
        public readonly float Weight;

        public CreatureCandidate(string id, float weight)
        {
            Id = id ?? string.Empty;
            Weight = Mathf.Max(0f, weight);
        }
    }

    /// <summary>
    /// Historial puro de partidas aleatorias en el equipo del anfitrión (nunca se envía a clientes ni se muestra, D-07).
    /// </summary>
    public sealed class CreatureMatchHistory
    {
        [Serializable]
        private sealed class SerializedData
        {
            public int version = 1;
            public List<SerializedMatch> matches = new();
        }

        [Serializable]
        private sealed class SerializedMatch
        {
            public string[] ids = Array.Empty<string>();
        }

        private readonly List<string[]> matches = new();

        public int Count => matches.Count;
        public IReadOnlyList<string> GetMatch(int index) => matches[index];

        public void Clear() => matches.Clear();

        /// <summary>Registra una partida aleatoria recién sorteada (solo 1 o 2 criaturas válidas).</summary>
        public void Record(IReadOnlyList<string> chosenIds, int maxEntries = 32)
        {
            if (chosenIds == null || chosenIds.Count == 0) return;
            var cleaned = new List<string>(chosenIds.Count);
            for (int i = 0; i < chosenIds.Count; i++)
            {
                string id = Normalize(chosenIds[i]);
                if (!string.IsNullOrEmpty(id) && !cleaned.Contains(id)) cleaned.Add(id);
            }
            if (cleaned.Count == 0) return;
            matches.Add(cleaned.ToArray());
            int cap = Mathf.Max(1, maxEntries);
            while (matches.Count > cap) matches.RemoveAt(0);
        }

        /// <summary>Partidas transcurridas desde la última aparición de <paramref name="id"/> (1 = última partida, int.MaxValue = nunca).</summary>
        public int MatchesSinceSeen(string id)
        {
            string norm = Normalize(id);
            for (int i = matches.Count - 1; i >= 0; i--)
                if (Contains(matches[i], norm)) return matches.Count - i;
            return int.MaxValue;
        }

        /// <summary>Cuántas partidas consecutivas más recientes incluyen a <paramref name="id"/>.</summary>
        public int ConsecutiveRecentAppearances(string id)
        {
            string norm = Normalize(id);
            int streak = 0;
            for (int i = matches.Count - 1; i >= 0; i--)
            {
                if (!Contains(matches[i], norm)) break;
                streak++;
            }
            return streak;
        }

        /// <summary>Cierto si exactamente la misma pareja {a, b} salió en alguna de las últimas <paramref name="pairWindow"/> partidas de 2 criaturas.</summary>
        public bool PairAppearedInLastTwoCreatureMatches(string a, string b, int pairWindow)
        {
            if (pairWindow <= 0) return false;
            string na = Normalize(a), nb = Normalize(b);
            int seenPairMatches = 0;
            for (int i = matches.Count - 1; i >= 0 && seenPairMatches < pairWindow; i--)
            {
                var m = matches[i];
                if (m.Length != 2) continue;
                seenPairMatches++;
                if ((m[0] == na && m[1] == nb) || (m[0] == nb && m[1] == na)) return true;
            }
            return false;
        }

        /// <summary>Cierto si <paramref name="id"/> salió en alguna de las últimas <paramref name="singleWindow"/> partidas de 1 criatura.</summary>
        public bool SingleAppearedInLastOneCreatureMatches(string id, int singleWindow)
        {
            if (singleWindow <= 0) return false;
            string norm = Normalize(id);
            int seenSingleMatches = 0;
            for (int i = matches.Count - 1; i >= 0 && seenSingleMatches < singleWindow; i--)
            {
                var m = matches[i];
                if (m.Length != 1) continue;
                seenSingleMatches++;
                if (m[0] == norm) return true;
            }
            return false;
        }

        /// <summary>Cierto si la partida inmediatamente anterior tuvo exactamente el mismo conjunto de criaturas.</summary>
        public bool MatchesExactLast(string a, string b = null)
        {
            if (matches.Count == 0) return false;
            var last = matches[matches.Count - 1];
            string na = Normalize(a);
            if (string.IsNullOrEmpty(b))
                return last.Length == 1 && last[0] == na;
            string nb = Normalize(b);
            return last.Length == 2 && ((last[0] == na && last[1] == nb) || (last[0] == nb && last[1] == na));
        }

        public string ToJson()
        {
            var data = new SerializedData();
            for (int i = 0; i < matches.Count; i++)
                data.matches.Add(new SerializedMatch { ids = matches[i] });
            return JsonUtility.ToJson(data, prettyPrint: false);
        }

        /// <summary>Lee JSON; si es nulo, vacío o está dañado, devuelve un historial vacío sin lanzar excepción.</summary>
        public static CreatureMatchHistory FromJson(string json, int maxEntries = 32)
        {
            var history = new CreatureMatchHistory();
            if (string.IsNullOrWhiteSpace(json)) return history;
            try
            {
                var data = JsonUtility.FromJson<SerializedData>(json);
                if (data?.matches == null) return history;
                for (int i = 0; i < data.matches.Count; i++)
                {
                    var m = data.matches[i];
                    if (m?.ids != null && m.ids.Length > 0)
                        history.Record(m.ids, maxEntries);
                }
            }
            catch
            {
                history.Clear();
            }
            return history;
        }

        private static string Normalize(string id) => string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim().ToLowerInvariant();

        private static bool Contains(string[] arr, string norm)
        {
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] == norm) return true;
            return false;
        }
    }

    /// <summary>
    /// Lógica pura y determinista (con semilla) para elegir 1 o 2 criaturas respetando pesos del asset, D-14 y
    /// la memoria de partidas anteriores. Si faltan opciones, relaja primero la memoria y nunca D-14.
    /// </summary>
    public static class CreatureSelectionLogic
    {
        public static string[] Select(
            IReadOnlyList<CreatureCandidate> candidates,
            int count,
            int seed,
            CreatureMatchHistory history,
            CreatureHistoryRules rules,
            Func<string, string, bool> isForbiddenPair = null)
        {
            if (candidates == null || candidates.Count == 0 || count <= 0) return Array.Empty<string>();
            isForbiddenPair ??= MatchSetup.Forbidden;

            // Filtra entradas con id válido y peso > 0, sin duplicados.
            var pool = new List<CreatureCandidate>(candidates.Count);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (string.IsNullOrWhiteSpace(c.Id) || c.Weight <= 0f) continue;
                if (seen.Add(c.Id.Trim())) pool.Add(new CreatureCandidate(c.Id.Trim(), c.Weight));
            }
            if (pool.Count == 0) return Array.Empty<string>();

            var rng = new System.Random(MixSeed(seed));
            if (count == 1) return SelectSingle(pool, rng, history, rules);
            if (count == 2) return SelectPair(pool, rng, history, rules, isForbiddenPair);

            // Caso general (>2): selección secuencial respetando D-14 y pesos efectivos.
            var picked = new List<string>(count);
            for (int n = 0; n < count; n++)
            {
                var options = new List<(string id, float weight)>();
                for (int i = 0; i < pool.Count; i++)
                {
                    string id = pool[i].Id;
                    bool clash = false;
                    for (int k = 0; k < picked.Count; k++)
                    {
                        if (string.Equals(picked[k], id, StringComparison.OrdinalIgnoreCase) || isForbiddenPair(picked[k], id))
                        {
                            clash = true;
                            break;
                        }
                    }
                    if (!clash) options.Add((id, EffectiveWeight(pool[i], history, rules)));
                }
                int idx = WeightedPick(options, rng);
                if (idx < 0) break;
                picked.Add(options[idx].id);
            }
            return picked.ToArray();
        }

        private static string[] SelectSingle(
            List<CreatureCandidate> pool,
            System.Random rng,
            CreatureMatchHistory history,
            CreatureHistoryRules rules)
        {
            // Niveles de relajación de memoria:
            // 0 = sin repetir en las últimas SingleCooldownMatches de 1 criatura, sin igualar la última, y sin 3 seguidas.
            // 1 = sin igualar la última y sin 3 seguidas.
            // 2 = sin igualar la última.
            // 3 = sin restricciones de memoria.
            for (int relax = 0; relax <= 3; relax++)
            {
                var options = new List<(string id, float weight)>(pool.Count);
                for (int i = 0; i < pool.Count; i++)
                {
                    var c = pool[i];
                    if (history != null)
                    {
                        if (relax <= 2 && history.MatchesExactLast(c.Id)) continue;
                        if (relax <= 1 && history.ConsecutiveRecentAppearances(c.Id) >= rules.MaxConsecutiveAppearances) continue;
                        if (relax == 0 && history.SingleAppearedInLastOneCreatureMatches(c.Id, rules.SingleCooldownMatches)) continue;
                    }
                    options.Add((c.Id, EffectiveWeight(c, history, rules)));
                }
                if (options.Count > 0)
                {
                    int idx = WeightedPick(options, rng);
                    return idx >= 0 ? new[] { options[idx].id } : Array.Empty<string>();
                }
            }
            return Array.Empty<string>();
        }

        private static string[] SelectPair(
            List<CreatureCandidate> pool,
            System.Random rng,
            CreatureMatchHistory history,
            CreatureHistoryRules rules,
            Func<string, string, bool> isForbiddenPair)
        {
            // Primero genera todas las parejas válidas respetando D-14 (D-14 nunca se relaja).
            var allValidPairs = new List<(CreatureCandidate a, CreatureCandidate b)>();
            for (int i = 0; i < pool.Count; i++)
                for (int j = i + 1; j < pool.Count; j++)
                    if (!isForbiddenPair(pool[i].Id, pool[j].Id))
                        allValidPairs.Add((pool[i], pool[j]));

            if (allValidPairs.Count == 0)
                return SelectSingle(pool, rng, history, rules);

            // Niveles de relajación de memoria (nunca relaja D-14):
            // 0 = pareja fuera de las últimas PairCooldownMatches (5) partidas de 2, ninguna criatura con >=2 apariciones seguidas, y no igual a la última.
            // 1 = no igual a la última y ninguna criatura con >=2 apariciones seguidas.
            // 2 = no igual a la última.
            // 3 = solo D-14.
            for (int relax = 0; relax <= 3; relax++)
            {
                var options = new List<(string a, string b, float weight)>(allValidPairs.Count);
                for (int i = 0; i < allValidPairs.Count; i++)
                {
                    var (a, b) = allValidPairs[i];
                    if (history != null)
                    {
                        if (relax <= 2 && history.MatchesExactLast(a.Id, b.Id)) continue;
                        if (relax <= 1 && (history.ConsecutiveRecentAppearances(a.Id) >= rules.MaxConsecutiveAppearances
                            || history.ConsecutiveRecentAppearances(b.Id) >= rules.MaxConsecutiveAppearances)) continue;
                        if (relax == 0 && history.PairAppearedInLastTwoCreatureMatches(a.Id, b.Id, rules.PairCooldownMatches)) continue;
                    }
                    float w = EffectiveWeight(a, history, rules) * EffectiveWeight(b, history, rules);
                    if (w > 0f) options.Add((a.Id, b.Id, w));
                }

                if (options.Count > 0)
                {
                    int idx = WeightedPickPairs(options, rng);
                    if (idx < 0) continue;
                    // Ordena aleatoriamente cuál sale primero y cuál segunda.
                    bool flip = (rng.Next() & 1) == 1;
                    return flip
                        ? new[] { options[idx].b, options[idx].a }
                        : new[] { options[idx].a, options[idx].b };
                }
            }

            return Array.Empty<string>();
        }

        public static float EffectiveWeight(CreatureCandidate candidate, CreatureMatchHistory history, CreatureHistoryRules rules)
        {
            float baseW = Mathf.Max(0f, candidate.Weight);
            if (baseW <= 0f || history == null || history.Count == 0) return baseW;

            int since = history.MatchesSinceSeen(candidate.Id);
            if (since == 1)
                return baseW * rules.LastMatchWeightMultiplier;

            int absentBeyondOne = since == int.MaxValue ? history.Count : Mathf.Max(0, since - 1);
            float bonus = Mathf.Min(rules.MaxDroughtBonus, absentBeyondOne * rules.DroughtBonusPerMatch);
            return baseW * (1f + bonus);
        }

        private static int MixSeed(int seed)
        {
            unchecked
            {
                uint x = (uint)seed + 0x9E3779B9u;
                x = (x ^ (x >> 16)) * 0x85EBCA6Bu;
                x = (x ^ (x >> 13)) * 0xC2B2AE35u;
                x ^= x >> 16;
                return (int)(x & 0x7FFFFFFFu);
            }
        }

        private static int WeightedPick(List<(string id, float weight)> options, System.Random rng)
        {
            double total = 0d;
            for (int i = 0; i < options.Count; i++) total += Mathf.Max(0f, options[i].weight);
            if (total <= 0d) return -1;
            double at = rng.NextDouble() * total;
            int last = -1;
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].weight <= 0f) continue;
                last = i;
                at -= options[i].weight;
                if (at < 0d) return i;
            }
            return last;
        }

        private static int WeightedPickPairs(List<(string a, string b, float weight)> options, System.Random rng)
        {
            double total = 0d;
            for (int i = 0; i < options.Count; i++) total += Mathf.Max(0f, options[i].weight);
            if (total <= 0d) return -1;
            double at = rng.NextDouble() * total;
            int last = -1;
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].weight <= 0f) continue;
                last = i;
                at -= options[i].weight;
                if (at < 0d) return i;
            }
            return last;
        }
    }
}
