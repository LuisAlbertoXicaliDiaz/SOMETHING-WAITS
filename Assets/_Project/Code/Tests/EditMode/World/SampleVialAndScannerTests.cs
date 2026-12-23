using NUnit.Framework;
using SomethingWaits.World;

namespace SomethingWaits.Tests.EditMode.World
{
    public sealed class SampleVialAndScannerTests
    {
        [TestCase(MatchDifficulty.Facil, 18f, 9f)]
        [TestCase(MatchDifficulty.Normal, 15f, 7f)]
        [TestCase(MatchDifficulty.Dificil, 12f, 6f)]
        [TestCase(MatchDifficulty.Pesadilla, 9f, 5f)]
        public void Settings_DefaultDistancesMatchDifficulty(MatchDifficulty difficulty, float expectedMedium, float expectedNear)
        {
            var settings = SampleVialSettings.Or(null);
            Assert.AreEqual(expectedMedium, settings.MediumDistance(difficulty), 0.001f);
            Assert.AreEqual(expectedNear, settings.NearDistance(difficulty), 0.001f);
            Assert.That(settings.ChangeDelaySeconds, Is.InRange(1f, 2f), "El retardo de cambio debe estar entre 1 y 2 s.");
            Assert.AreEqual(12f, settings.AnalysisSeconds, 0.001f);
        }

        [Test]
        public void Detector_RespectsDelayAndDoesNotFlickerOnBoundary()
        {
            var model = new SampleVialDetectorModel();
            var settings = SampleVialSettings.Or(null);
            float delay = settings.ChangeDelaySeconds;

            // Lejos en Normal (> 15 m): sigue en 0
            Assert.AreEqual(VialReactionLevel.Calm, model.Tick(20f, MatchDifficulty.Normal, 2f, settings));

            // Entra a distancia media (14 m): no cambia antes del retardo
            Assert.AreEqual(VialReactionLevel.Calm, model.Tick(14f, MatchDifficulty.Normal, delay * 0.5f, settings));
            Assert.AreEqual(VialReactionLevel.Stirring, model.Tick(14f, MatchDifficulty.Normal, delay * 0.6f, settings));

            // Oscila justo fuera del umbral (15.8 m < 15 + 1.5 histéresis): mantiene Stirring sin parpadear
            Assert.AreEqual(VialReactionLevel.Stirring, model.Tick(15.8f, MatchDifficulty.Normal, 5f, settings));

            // Se aleja por encima del umbral + margen (17 m > 16.5): vuelve a Calm tras el retardo
            Assert.AreEqual(VialReactionLevel.Stirring, model.Tick(17f, MatchDifficulty.Normal, delay * 0.5f, settings));
            Assert.AreEqual(VialReactionLevel.Calm, model.Tick(17f, MatchDifficulty.Normal, delay * 0.6f, settings));
        }

        [Test]
        public void Detector_TransitionsToNearAndHoldsWithHysteresis()
        {
            var model = new SampleVialDetectorModel();
            var settings = SampleVialSettings.Or(null);
            float delay = settings.ChangeDelaySeconds;

            // Entra cerca en Difícil (<= 6 m)
            Assert.AreEqual(VialReactionLevel.Calm, model.Tick(5.5f, MatchDifficulty.Dificil, delay * 0.4f, settings));
            Assert.AreEqual(VialReactionLevel.Agitated, model.Tick(5.5f, MatchDifficulty.Dificil, delay * 0.7f, settings));

            // Sube a 7.0 m (dentro del margen 6 + 1.5 = 7.5): sigue Agitated
            Assert.AreEqual(VialReactionLevel.Agitated, model.Tick(7.0f, MatchDifficulty.Dificil, 4f, settings));

            // Sale a 8.5 m (> 7.5 pero <= 12): baja a Stirring tras retardo
            Assert.AreEqual(VialReactionLevel.Agitated, model.Tick(8.5f, MatchDifficulty.Dificil, delay * 0.4f, settings));
            Assert.AreEqual(VialReactionLevel.Stirring, model.Tick(8.5f, MatchDifficulty.Dificil, delay * 0.7f, settings));
        }

        [Test]
        public void Detector_ResetReturnsToCalmImmediately()
        {
            var model = new SampleVialDetectorModel();
            var settings = SampleVialSettings.Or(null);
            model.Tick(3f, MatchDifficulty.Normal, 2f, settings);
            Assert.AreEqual(VialReactionLevel.Agitated, model.Level);
            model.Reset();
            Assert.AreEqual(VialReactionLevel.Calm, model.Level);
            Assert.AreEqual(0f, model.PendingElapsed);
        }

        [TestCase(100.0, 0)]
        [TestCase(102.4, 0)]
        [TestCase(102.6, 1)]
        [TestCase(110.1, 4)]
        [TestCase(130.0, 4)]
        public void TheScannerShrieksEveryFewSeconds(double now, int expected)
        {
            Assert.AreEqual(expected, ScannerAnalysisModel.NoisePulses(now, 100.0, 112.0, 2.5f));
            Assert.AreEqual(0, ScannerAnalysisModel.NoisePulses(now, 0.0, 0.0, 2.5f), "Sin análisis no hay ruido");
        }

        [Test]
        public void ScannerAnalysisModel_ComputesProgressAndCompletionFor12Seconds()
        {
            double start = 100.0;
            double end = start + 12.0;

            Assert.AreEqual(0f, ScannerAnalysisModel.ComputeProgress(100.0, start, end), 0.001f);
            Assert.AreEqual(0.5f, ScannerAnalysisModel.ComputeProgress(106.0, start, end), 0.001f);
            Assert.AreEqual(1f, ScannerAnalysisModel.ComputeProgress(112.0, start, end), 0.001f);
            Assert.AreEqual(1f, ScannerAnalysisModel.ComputeProgress(120.0, start, end), 0.001f);

            Assert.IsFalse(ScannerAnalysisModel.IsComplete(111.9, end));
            Assert.IsTrue(ScannerAnalysisModel.IsComplete(112.0, end));
            Assert.AreEqual(3.5f, ScannerAnalysisModel.RemainingSeconds(108.5, end), 0.001f);
            Assert.AreEqual(0f, ScannerAnalysisModel.RemainingSeconds(115.0, end), 0.001f);
        }

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        [TestCase(4, 5)]
        [TestCase(6, 7)]
        public void ScannerResult_MatchesCountIsPlayersPlusOneAndExactText(int players, int expectedMatches)
        {
            int matches = ScannerAnalysisModel.ComputeBuildingMatches(players);
            Assert.AreEqual(expectedMatches, matches);
            string expected =
                "MUESTRA 07 · ANÁLISIS COMPLETO\n" +
                "Tejido: humano.\n" +
                "Estado: vivo.\n" +
                $"Coincidencias en el edificio: {expectedMatches}\n" +
                "Salida autorizada.";
            Assert.AreEqual(expected, ScannerAnalysisModel.FormatResultFull(matches));
        }
    }
}
