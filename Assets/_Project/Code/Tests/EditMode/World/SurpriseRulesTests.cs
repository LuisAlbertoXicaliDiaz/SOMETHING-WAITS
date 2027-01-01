using System;
using System.IO;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    public class SurpriseRulesTests
    {
        [Test]
        public void NeverTheSameTwiceInARow()
        {
            var two = new[] { SurpriseKind.Truck, SurpriseKind.Distress };
            for (int seed = 0; seed < 200; seed++)
                Assert.AreEqual(SurpriseKind.Distress, SurpriseRules.Pick(two, SurpriseKind.Truck, seed));
        }

        [Test]
        public void WithOnlyOneBuiltItRepeats() =>
            Assert.AreEqual(SurpriseKind.Truck, SurpriseRules.Pick(new[] { SurpriseKind.Truck }, SurpriseKind.Truck, 7));

        [Test]
        public void WithNoneBuiltThereIsNoSurprise() =>
            Assert.AreEqual(SurpriseKind.None, SurpriseRules.Pick(Array.Empty<SurpriseKind>(), SurpriseKind.None, 7));

        [Test]
        public void TheFirstMatchCanBringEither()
        {
            var two = new[] { SurpriseKind.Truck, SurpriseKind.Distress };
            bool sawTruck = false, sawDistress = false;
            for (int seed = 0; seed < 200; seed++)
            {
                var picked = SurpriseRules.Pick(two, SurpriseKind.None, seed);
                if (picked == SurpriseKind.Truck) sawTruck = true;
                else if (picked == SurpriseKind.Distress) sawDistress = true;
                else Assert.Fail($"Valor inesperado: {picked}");
            }
            Assert.IsTrue(sawTruck, "Debe poder tocar la camioneta");
            Assert.IsTrue(sawDistress, "Debe poder tocar pedir auxilio");
        }

        [Test]
        public void PiecesGoToDifferentZonesAndFarFromWhereTheyAreUsed()
        {
            var spots = new[]
            {
                ("Estacion", new Vector3(0f, 0f, 0f)),
                ("Garita", new Vector3(10f, 0f, 0f)), // < 20 m
                ("Cerca2", new Vector3(19.5f, 0f, 0f)), // < 20 m
                ("Comedor", new Vector3(25f, 0f, 0f)),
                ("Comedor", new Vector3(28f, 0f, 0f)),
                ("Cabana1", new Vector3(30f, 0f, 10f)),
                ("Cabana2", new Vector3(30f, 0f, -10f)),
                ("GarajeOeste", new Vector3(-25f, 0f, 5f)),
                ("Torre", new Vector3(0f, 0f, 30f)),
                ("Embarcadero", new Vector3(-22f, 0f, -20f)),
            };
            var origin = Vector3.zero;
            for (int seed = 0; seed < 300; seed++)
            {
                var chosen = PiecePlan.Choose(spots, 3, origin, 20f, seed);
                Assert.AreEqual(3, chosen.Length, $"Semilla {seed}");
                Assert.AreNotEqual(chosen[0], chosen[1]);
                Assert.AreNotEqual(chosen[0], chosen[2]);
                Assert.AreNotEqual(chosen[1], chosen[2]);
                Assert.AreNotEqual(spots[chosen[0]].Item1, spots[chosen[1]].Item1);
                Assert.AreNotEqual(spots[chosen[0]].Item1, spots[chosen[2]].Item1);
                Assert.AreNotEqual(spots[chosen[1]].Item1, spots[chosen[2]].Item1);
                foreach (int idx in chosen)
                    Assert.GreaterOrEqual(Vector3.Distance(spots[idx].Item2, origin), 20f, $"Semilla {seed}, sitio {idx}");
            }
        }

        [Test]
        public void TooFewSpotsGivesNothing()
        {
            var spots = new[]
            {
                ("ZonaA", new Vector3(25f, 0f, 0f)),
                ("ZonaA", new Vector3(30f, 0f, 0f)),
                ("ZonaB", new Vector3(0f, 0f, 25f)),
                ("MuyCerca", new Vector3(5f, 0f, 0f)),
            };
            Assert.IsEmpty(PiecePlan.Choose(spots, 3, Vector3.zero, 20f, 12));
        }

        [Test]
        public void HistoryRemembersEachMapAndSurvivesABrokenFile()
        {
            string temp = Path.Combine(Path.GetTempPath(), $"sw_surprise_test_{Guid.NewGuid():N}.json");
            try
            {
                Assert.AreEqual(SurpriseKind.None, SurpriseHistoryStore.Last(MatchMap.Bosque, temp));
                Assert.AreEqual(SurpriseKind.None, SurpriseHistoryStore.Last(MatchMap.Laboratorio, temp));

                SurpriseHistoryStore.Record(MatchMap.Bosque, SurpriseKind.Truck, temp);
                Assert.AreEqual(SurpriseKind.Truck, SurpriseHistoryStore.Last(MatchMap.Bosque, temp));
                Assert.AreEqual(SurpriseKind.None, SurpriseHistoryStore.Last(MatchMap.Laboratorio, temp));

                SurpriseHistoryStore.Record(MatchMap.Laboratorio, SurpriseKind.Pressure, temp);
                Assert.AreEqual(SurpriseKind.Truck, SurpriseHistoryStore.Last(MatchMap.Bosque, temp));
                Assert.AreEqual(SurpriseKind.Pressure, SurpriseHistoryStore.Last(MatchMap.Laboratorio, temp));

                File.WriteAllText(temp, "{ esto no es json válido [[[");
                Assert.AreEqual(SurpriseKind.None, SurpriseHistoryStore.Last(MatchMap.Bosque, temp));
                Assert.AreEqual(SurpriseKind.None, SurpriseHistoryStore.Last(MatchMap.Laboratorio, temp));
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        [Test]
        public void NoTextSaysWhereAPieceIs()
        {
            string[] forbidden = { "garaje", "cabaña", "lago", "comedor", "antena", "estación", "torre" };
            foreach (SurpriseKind kind in Enum.GetValues(typeof(SurpriseKind)))
            {
                string title = SurpriseRules.TitleOf(kind).ToLowerInvariant();
                string radio = SurpriseRules.RadioOf(kind).ToLowerInvariant();
                foreach (string word in forbidden)
                {
                    StringAssert.DoesNotContain(word, title, $"TitleOf({kind})");
                    StringAssert.DoesNotContain(word, radio, $"RadioOf({kind})");
                }
            }
        }

        [Test]
        public void ObjectivesSayWhatIsMissingButNeverWhere()
        {
            string[] forbidden = { "criogenia", "contención", "sótano", "quirófano", "muelle", "comedor", "cabaña", "garaje", "almacén", "taller", "dormitorios" };
            var texts = new System.Collections.Generic.List<string>();
            foreach (SurpriseKind kind in Enum.GetValues(typeof(SurpriseKind)))
            {
                Assert.LessOrEqual(SurpriseRules.PiecesOf(kind).Length, 3);
                foreach (var piece in SurpriseRules.PiecesOf(kind))
                {
                    Assert.IsNotEmpty(SurpriseRules.NameOf(piece));
                    Assert.IsNotEmpty(SurpriseRules.TheNameOf(piece));
                }
            }
            for (int wheels = 0; wheels <= 2; wheels++)
                for (int loose = 0; loose <= 2; loose++) texts.Add(PressureModel.Describe(wheels, loose, loose == 0));
            for (int keys = 0; keys <= 2; keys++)
                foreach (CapsuleState state in Enum.GetValues(typeof(CapsuleState))) { texts.Add(TransferModel.Describe(keys, state, false)); texts.Add(TransferModel.Describe(keys, state, true)); }
            var parts = SurpriseRules.PiecesOf(SurpriseKind.Distress);
            texts.Add(DistressModel.Describe(parts, parts, false, false, false, 0f));
            texts.Add(DistressModel.Describe(Array.Empty<MissionPieceId>(), parts, false, false, false, 0f));
            texts.Add(DistressModel.Describe(Array.Empty<MissionPieceId>(), Array.Empty<MissionPieceId>(), true, true, true, 0.5f));
            foreach (string text in texts)
            {
                StringAssert.EndsWith(".", text);
                foreach (string word in forbidden) StringAssert.DoesNotContain(word, text.ToLowerInvariant());
            }
        }

        [Test]
        public void RecordedSoundsAreInTheGame()
        {
            foreach (string[] names in new[] { SurpriseSounds.Valve, SurpriseSounds.Burst, SurpriseSounds.Static, SurpriseSounds.Morse, SurpriseSounds.Trip, SurpriseSounds.Sparks, SurpriseSounds.Lever, SurpriseSounds.Heart })
                Assert.AreEqual(names[0], SurpriseSounds.Get(names)?.name);
        }

        [Test]
        public void EveryPieceHasItsOwnBit()
        {
            int seen = 0;
            foreach (SurpriseKind kind in Enum.GetValues(typeof(SurpriseKind)))
                foreach (var piece in SurpriseRules.PiecesOf(kind))
                {
                    Assert.AreEqual(0, seen & SurpriseRules.Bit(piece), $"{piece}");
                    seen |= SurpriseRules.Bit(piece);
                }
        }

        [Test]
        public void PiecesStayAwayFromEveryPlaceWhereTheyAreUsed()
        {
            var spots = new[] { ("A", new Vector3(0f, 0f, 0f)), ("B", new Vector3(100f, 0f, 0f)), ("C", new Vector3(50f, 0f, 0f)), ("D", new Vector3(50f, 0f, 30f)) };
            for (int seed = 0; seed < 50; seed++)
                CollectionAssert.AreEquivalent(new[] { 2, 3 }, PiecePlan.Choose(spots, 2, new[] { new Vector3(5f, 0f, 0f), new Vector3(95f, 0f, 0f) }, 20f, seed));
        }
    }
}
