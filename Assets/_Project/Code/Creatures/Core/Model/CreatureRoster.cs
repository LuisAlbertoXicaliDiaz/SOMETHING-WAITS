using System;
using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Criaturas que pueden tocar en una partida y con qué frecuencia. Añadir una es añadir una fila:
    /// su prefab trae sus propios datos, decisiones, sonidos y susto.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Criaturas de la partida", fileName = "CreatureRoster")]
    public sealed class CreatureRoster : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("Nombre interno. Nunca se muestra a los jugadores (D-07).")]
            public string Id;
            public NetworkObject Prefab;
            [Tooltip("Probabilidad relativa. 0 = no aparece.")]
            [Min(0f)] public float Weight;
        }

        public Entry[] Entries = Array.Empty<Entry>();

        /// <summary>La de esta semilla, o null si no hay ninguna disponible.</summary>
        public Entry? Pick(int seed)
        {
            var weights = new float[Entries.Length];
            for (int i = 0; i < weights.Length; i++) weights[i] = Entries[i].Prefab != null ? Entries[i].Weight : 0f;
            int chosen = Pick(weights, seed);
            return chosen < 0 ? null : Entries[chosen];
        }

        public Entry? Find(string id)
        {
            foreach (var e in Entries) if (e.Prefab != null && string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase)) return e;
            return null;
        }

        /// <summary>Índice elegido según los pesos; -1 si todos son cero. Misma semilla, misma elección.</summary>
        public static int Pick(IReadOnlyList<float> weights, int seed)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++) total += Mathf.Max(0f, weights[i]);
            if (total <= 0f) return -1;
            float at = (float)new System.Random(seed).NextDouble() * total;
            int last = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f) continue;
                last = i;
                at -= weights[i];
                if (at < 0f) return i;
            }
            return last;
        }

        /// <summary>
        /// Elige <paramref name="count"/> criaturas con semilla respetando pesos del asset, D-14 y memoria de partidas.
        /// </summary>
        public string[] PickWithHistory(int count, int seed, CreatureMatchHistory history, CreatureHistoryRules rules, Func<string, bool> lives = null)
        {
            var candidates = new List<CreatureCandidate>(Entries.Length);
            for (int i = 0; i < Entries.Length; i++)
            {
                var e = Entries[i];
                if (e.Prefab != null && e.Weight > 0f && !string.IsNullOrWhiteSpace(e.Id) && (lives == null || lives(e.Id)))
                    candidates.Add(new CreatureCandidate(e.Id, e.Weight));
            }
            return CreatureSelectionLogic.Select(candidates, count, seed, history, rules, MatchSetup.Forbidden);
        }
    }
}
