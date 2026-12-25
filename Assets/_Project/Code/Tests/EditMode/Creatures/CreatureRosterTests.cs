using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.Creatures
{
    /// <summary>Reparto de criaturas por partida y memoria anti-repetición del anfitrión (Parte 4).</summary>
    public class CreatureRosterTests
    {
        private static CreatureCandidate[] SixEqualCreatures() => MatchSetup.Creatures.Take(MatchSetup.CountIn(MatchMap.Laboratorio))
            .Select(c => new CreatureCandidate(c.Id, 1f))
            .ToArray();

        private static string CanonicalPair(string a, string b) =>
            string.Compare(a, b, StringComparison.OrdinalIgnoreCase) <= 0 ? $"{a}+{b}" : $"{b}+{a}";

        [Test]
        public void TheSameSeedAlwaysGivesTheSameCreature()
        {
            float[] weights = { 1f, 1f, 1f };
            for (int seed = 1; seed < 50; seed++) Assert.AreEqual(CreatureRoster.Pick(weights, seed), CreatureRoster.Pick(weights, seed));
        }

        [Test]
        public void EveryCreatureComesUpAndWeightsAreRespected()
        {
            float[] weights = { 3f, 1f, 0f };
            var counts = new int[3];
            foreach (int seed in Enumerable.Range(1, 4000)) counts[CreatureRoster.Pick(weights, seed)]++;
            Assert.Zero(counts[2], "Peso cero: nunca");
            Assert.That(counts[0] / 4000f, Is.InRange(0.70f, 0.80f));
            Assert.Greater(counts[1], 800);
        }

        [Test]
        public void NothingAvailableGivesNone()
        {
            Assert.AreEqual(-1, CreatureRoster.Pick(new float[0], 5));
            Assert.AreEqual(-1, CreatureRoster.Pick(new[] { 0f, 0f }, 5));
        }

        [Test]
        public void TenThousandConsecutivePairs_AreBalancedAndNeverViolateHistoryOrD14()
        {
            MatchSetup.Reset();
            var candidates = SixEqualCreatures();
            var rules = CreatureHistoryRules.Default;
            var history = new CreatureMatchHistory();
            var pairCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var recentPairs = new Queue<string>();
            var streak = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string prevPair = null;

            const int totalMatches = 10000;
            for (int m = 0; m < totalMatches; m++)
            {
                var pick = CreatureSelectionLogic.Select(candidates, 2, seed: 1000 + m * 7919, history, rules, MatchSetup.Forbidden);
                Assert.AreEqual(2, pick.Length, $"Partida {m}: debe elegir 2 criaturas");
                Assert.AreNotEqual(pick[0], pick[1], $"Partida {m}: no puede duplicar la misma criatura");
                Assert.IsFalse(MatchSetup.Forbidden(pick[0], pick[1]), $"Partida {m}: incumple D-14 ({pick[0]}, {pick[1]})");

                string pairKey = CanonicalPair(pick[0], pick[1]);
                Assert.AreNotEqual(prevPair, pairKey, $"Partida {m}: misma pareja dos partidas seguidas ({pairKey})");
                Assert.IsFalse(recentPairs.Contains(pairKey), $"Partida {m}: pareja {pairKey} repetida antes de 5 partidas de dos criaturas");

                foreach (var c in candidates)
                {
                    bool present = string.Equals(pick[0], c.Id, StringComparison.OrdinalIgnoreCase)
                                || string.Equals(pick[1], c.Id, StringComparison.OrdinalIgnoreCase);
                    streak[c.Id] = present ? (streak.TryGetValue(c.Id, out int s) ? s + 1 : 1) : 0;
                    Assert.LessOrEqual(streak[c.Id], 2, $"Partida {m}: {c.Id} repetida 3 veces seguidas");
                }

                pairCounts[pairKey] = pairCounts.TryGetValue(pairKey, out int n) ? n + 1 : 1;
                prevPair = pairKey;
                recentPairs.Enqueue(pairKey);
                if (recentPairs.Count > rules.PairCooldownMatches) recentPairs.Dequeue();

                history.Record(pick, rules.MaxHistoryEntries);
            }

            Assert.AreEqual(14, pairCounts.Count, "Deben salir exactamente las 14 parejas permitidas por D-14");
            foreach (var kv in pairCounts)
            {
                float pct = kv.Value * 100f / totalMatches;
                Assert.That(pct, Is.InRange(5.2f, 9.2f), $"Pareja {kv.Key} desequilibrada: {pct:0.00}% ({kv.Value}/{totalMatches})");
            }
        }

        [Test]
        public void SingleCreatureMode_RespectsHistoryNoBackToBackAndNoThreeInARow()
        {
            MatchSetup.Reset();
            var candidates = SixEqualCreatures();
            var rules = CreatureHistoryRules.Default;
            var history = new CreatureMatchHistory();
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string prev = null;

            for (int m = 0; m < 1000; m++)
            {
                var pick = CreatureSelectionLogic.Select(candidates, 1, seed: 500 + m * 31, history, rules, MatchSetup.Forbidden);
                Assert.AreEqual(1, pick.Length);
                Assert.AreNotEqual(prev, pick[0], $"Partida {m}: misma criatura sola dos veces seguidas");
                counts[pick[0]] = counts.TryGetValue(pick[0], out int c) ? c + 1 : 1;
                prev = pick[0];
                history.Record(pick, rules.MaxHistoryEntries);
            }

            Assert.AreEqual(6, counts.Count, "Deben salir las 6 criaturas en solitario");
            foreach (var kv in counts)
                Assert.That(kv.Value / 1000f, Is.InRange(0.12f, 0.22f), $"Criatura {kv.Key} desequilibrada: {kv.Value}/1000");
        }

        [Test]
        public void TightRoster_RelaxesMemoryFirstAndNeverViolatesD14()
        {
            MatchSetup.Reset();
            // Solo 3 criaturas donde dos están prohibidas entre sí (residente + trepador): solo hay 2 parejas válidas.
            var tight = new[]
            {
                new CreatureCandidate("residente", 1f),
                new CreatureCandidate("trepador", 1f),
                new CreatureCandidate("huesped", 1f),
            };
            var history = new CreatureMatchHistory();
            var rules = CreatureHistoryRules.Default;

            for (int m = 0; m < 20; m++)
            {
                var pick = CreatureSelectionLogic.Select(tight, 2, seed: 17 + m, history, rules, MatchSetup.Forbidden);
                Assert.AreEqual(2, pick.Length);
                Assert.IsFalse(MatchSetup.Forbidden(pick[0], pick[1]), "D-14 nunca se puede relajar");
                history.Record(pick, rules.MaxHistoryEntries);
            }
        }

        [Test]
        public void HistoryStore_SavesLoadsAndHandlesEmptyOrCorruptFilesSafely()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), $"sw_history_test_{Guid.NewGuid():N}.json");
            try
            {
                var history = new CreatureMatchHistory();
                history.Record(new[] { "huesped", "cabrio" });
                history.Record(new[] { "observador", "rastreador" });
                Assert.IsTrue(CreatureHistoryStore.Save(history, tempPath));

                var loaded = CreatureHistoryStore.Load(tempPath);
                Assert.AreEqual(2, loaded.Count);
                Assert.IsTrue(loaded.PairAppearedInLastTwoCreatureMatches("cabrio", "huesped", 5));
                Assert.IsTrue(loaded.MatchesExactLast("rastreador", "observador"));

                // Archivo dañado: no lanza excepción y devuelve historial vacío.
                File.WriteAllText(tempPath, "{esto no es json válido [[[");
                var corrupt = CreatureHistoryStore.Load(tempPath);
                Assert.IsNotNull(corrupt);
                Assert.AreEqual(0, corrupt.Count);

                // Archivo vacío: devuelve historial vacío.
                File.WriteAllText(tempPath, "");
                var empty = CreatureHistoryStore.Load(tempPath);
                Assert.AreEqual(0, empty.Count);

                // Archivo inexistente: devuelve historial vacío.
                File.Delete(tempPath);
                var missing = CreatureHistoryStore.Load(tempPath);
                Assert.AreEqual(0, missing.Count);
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }
    }
}
