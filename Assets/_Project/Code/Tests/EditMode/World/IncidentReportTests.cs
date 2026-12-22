using NUnit.Framework;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.EditMode.World
{
    public class IncidentReportTests
    {
        [Test]
        public void TracksDurationLoudTeamNoisesDownsAndRevivesAndResets()
        {
            var tracker = new IncidentReportTracker(new IncidentReportRules(
                loudNoiseThreshold: 20f,
                loudNoiseGroupWindowSeconds: 4f,
                closeEncounterRadius: 3f,
                closeEncounterExitRadius: 4.2f,
                closeEncounterCooldownSeconds: 4f));

            tracker.TickDuration(65.4f);
            tracker.RecordDown();
            tracker.RecordDown();
            tracker.RecordRevive();
            tracker.RecordSampleAnalyzed("Jugador 2");

            // Ruidos fuertes del equipo (no pasos): cuentan
            Assert.IsTrue(tracker.RecordStimulus(new Stimulus(1, StimulusType.BrokenGlass, 42f, Vector3.zero, sourceClientId: 1, time: 1d)));
            Assert.IsTrue(tracker.RecordStimulus(new Stimulus(2, StimulusType.DoorFast, 20f, Vector3.zero, sourceClientId: 2, time: 2d)));
            // Pasos (incluyendo Run >= 20): excluidos
            Assert.IsFalse(tracker.RecordStimulus(new Stimulus(3, StimulusType.Walk, 10f, Vector3.zero, sourceClientId: 1, time: 3d)));
            Assert.IsFalse(tracker.RecordStimulus(new Stimulus(4, StimulusType.Crouch, 3f, Vector3.zero, sourceClientId: 1, time: 3.5d)));
            Assert.IsFalse(tracker.RecordStimulus(new Stimulus(5, StimulusType.Run, 25f, Vector3.zero, sourceClientId: 1, time: 4d)));
            // Ruido fuerte sin jugador responsable: no cuenta
            Assert.IsFalse(tracker.RecordStimulus(new Stimulus(6, StimulusType.Machinery, 45f, Vector3.zero, sourceClientId: Stimulus.NoSource, time: 5d)));

            var snap = tracker.BuildSnapshot();
            Assert.AreEqual(65.4f, snap.DurationSeconds, 1e-3f);
            Assert.AreEqual(2, snap.LoudNoises);
            Assert.AreEqual(2, snap.Downs);
            Assert.AreEqual(1, snap.Revives);
            Assert.AreEqual("Jugador 2", snap.SampleAnalyzedBy);

            tracker.Reset();
            var empty = tracker.BuildSnapshot();
            Assert.AreEqual(0f, empty.DurationSeconds);
            Assert.AreEqual(0, empty.LoudNoises);
            Assert.AreEqual(0, empty.Downs);
            Assert.AreEqual(0, empty.Revives);
            Assert.AreEqual(0, empty.UnseenCloseEncounters);
            Assert.AreEqual(string.Empty, empty.SampleAnalyzedBy);
        }

        [Test]
        public void LoudNoiseExcludesFootstepsAndGroupsRepeatedBurstWithinWindow()
        {
            var tracker = new IncidentReportTracker(new IncidentReportRules(
                loudNoiseThreshold: 20f,
                loudNoiseGroupWindowSeconds: 4f,
                closeEncounterRadius: 3f,
                closeEncounterExitRadius: 4.2f,
                closeEncounterCooldownSeconds: 4f));

            // Incluso si Run supera el umbral, nunca se cuenta
            Assert.IsFalse(tracker.RecordStimulus(new Stimulus(1, StimulusType.Run, 35f, Vector3.zero, sourceClientId: 1, time: 1d)));
            Assert.AreEqual(0, tracker.LoudNoises);

            // Ráfaga de vapor / maquinaria del mismo jugador cada 2,5 s (< 4 s): cuenta como 1 solo ruido
            Assert.IsTrue(tracker.RecordStimulus(new Stimulus(2, StimulusType.Machinery, 38f, Vector3.zero, sourceClientId: 1, time: 10d)));
            Assert.IsFalse(tracker.RecordStimulus(new Stimulus(3, StimulusType.Machinery, 25f, Vector3.zero, sourceClientId: 1, time: 12.5d)));
            Assert.IsFalse(tracker.RecordStimulus(new Stimulus(4, StimulusType.Machinery, 25f, Vector3.zero, sourceClientId: 1, time: 15.0d)));
            Assert.AreEqual(1, tracker.LoudNoises);

            // Otro tipo del mismo jugador o el mismo tipo de otro jugador sí cuentan aparte
            Assert.IsTrue(tracker.RecordStimulus(new Stimulus(5, StimulusType.BrokenGlass, 42f, Vector3.zero, sourceClientId: 1, time: 15.5d)));
            Assert.IsTrue(tracker.RecordStimulus(new Stimulus(6, StimulusType.Machinery, 38f, Vector3.zero, sourceClientId: 2, time: 15.6d)));
            Assert.AreEqual(3, tracker.LoudNoises);

            // Tras pasar 4 s sin repetirse (15.0 + 4.0 = 19.0), el mismo tipo y jugador vuelve a contar
            Assert.IsTrue(tracker.RecordStimulus(new Stimulus(7, StimulusType.Machinery, 38f, Vector3.zero, sourceClientId: 1, time: 19.1d)));
            Assert.AreEqual(4, tracker.LoudNoises);
        }

        [Test]
        public void CloseEncounterCountsOncePerEpisodeNotPerFrameAndIgnoresSeenVisit()
        {
            var tracker = new IncidentReportTracker(new IncidentReportRules(20f, 4f, 3f, 4.2f, 4f));

            // Visita 1: la criatura ve al jugador al principio -> aunque deje de verlo en esa misma visita, NO cuenta
            Assert.IsFalse(tracker.EvaluateCloseEncounter(creatureId: 1ul, preyId: 10ul, distanceMeters: 2.1f, creatureSeesAnyone: true, preyActive: true, now: 1d));
            Assert.IsFalse(tracker.EvaluateCloseEncounter(creatureId: 1ul, preyId: 10ul, distanceMeters: 2.0f, creatureSeesAnyone: false, preyActive: true, now: 1.5d),
                "Si la criatura vio a alguien en esta visita, no puede contar como sin ser visto");
            Assert.AreEqual(0, tracker.UnseenCloseEncounters);

            // Se aleja por encima de ExitRadius para cerrar la visita 1
            Assert.IsFalse(tracker.EvaluateCloseEncounter(1ul, 10ul, 5.0f, creatureSeesAnyone: false, preyActive: true, now: 2d));

            // Visita 2: sin ver a nadie a < 3 m -> cuenta UNA vez aunque se evalúe 60 fotogramas seguidos
            Assert.IsTrue(tracker.EvaluateCloseEncounter(1ul, 10ul, 2.4f, creatureSeesAnyone: false, preyActive: true, now: 3d));
            for (int f = 0; f < 60; f++)
            {
                Assert.IsFalse(tracker.EvaluateCloseEncounter(1ul, 10ul, 2.0f + (f % 3) * 0.2f, creatureSeesAnyone: false, preyActive: true, now: 3d + f * 0.02));
            }
            Assert.AreEqual(1, tracker.UnseenCloseEncounters);

            // Oscilar en la zona de histéresis (3.5 m < 4.2 m) NO reinicia el episodio
            Assert.IsFalse(tracker.EvaluateCloseEncounter(1ul, 10ul, 3.5f, false, true, now: 5d));
            Assert.IsFalse(tracker.EvaluateCloseEncounter(1ul, 10ul, 2.5f, false, true, now: 5.5d));
            Assert.AreEqual(1, tracker.UnseenCloseEncounters);

            // Al alejarse más allá de ExitRadius (4.2 m) entra en enfriamiento (4 s)
            Assert.IsFalse(tracker.EvaluateCloseEncounter(1ul, 10ul, 5.0f, false, true, now: 6d));
            Assert.IsFalse(tracker.EvaluateCloseEncounter(1ul, 10ul, 2.2f, false, true, now: 8d), "Durante el enfriamiento no debe recontar");
            Assert.AreEqual(1, tracker.UnseenCloseEncounters);

            // Tras pasar el enfriamiento (6 + 4 = 10 s), un nuevo paso cercano sí cuenta
            Assert.IsFalse(tracker.EvaluateCloseEncounter(1ul, 10ul, 5.0f, false, true, now: 9d));
            Assert.IsTrue(tracker.EvaluateCloseEncounter(1ul, 10ul, 2.3f, false, true, now: 11d));
            Assert.AreEqual(2, tracker.UnseenCloseEncounters);

            // Un jugador derribado (preyActive = false / !CanBeHunted) nunca suma un encuentro falso
            Assert.IsFalse(tracker.EvaluateCloseEncounter(2ul, 10ul, 1.2f, creatureSeesAnyone: false, preyActive: false, now: 11.1d));
            Assert.AreEqual(2, tracker.UnseenCloseEncounters);

            // Otra criatura con jugador activo (o escondido con CanBeHunted = true) cuenta de forma independiente
            Assert.IsTrue(tracker.EvaluateCloseEncounter(2ul, 10ul, 1.9f, creatureSeesAnyone: false, preyActive: true, now: 11.2d));
            Assert.AreEqual(3, tracker.UnseenCloseEncounters);
        }

        [Test]
        public void HudFormatterProducesReadableRows()
        {
            var data = new IncidentReportData
            {
                DurationSeconds = 185f,
                LoudNoises = 7,
                Downs = 2,
                Revives = 1,
                UnseenCloseEncounters = 4,
                SampleAnalyzedBy = "Jugador 1",
            };

            var rows = IncidentReportHud.FormatRows(in data);
            Assert.AreEqual(5, rows.Length);
            Assert.AreEqual("03:05", rows[0].Value);
            Assert.AreEqual("7", rows[1].Value);
            Assert.AreEqual("2 / 1", rows[2].Value);
            Assert.AreEqual("4", rows[3].Value);
            Assert.AreEqual("Jugador 1", rows[4].Value);

            var unanalyzed = new IncidentReportData();
            Assert.AreEqual("Sin analizar", IncidentReportHud.FormatRows(in unanalyzed)[4].Value);
        }

        [Test]
        public void HudCardDoesNotOverlapEndingButtonOrHintIn720pAnd1080p()
        {
            foreach (var (w, h) in new[] { (1280f, 720f), (1920f, 1080f) })
            {
                float scale = Mathf.Clamp(h / 1080f, 0.70f, 2f);
                foreach (TextSizeOption size in new[] { TextSizeOption.Normal, TextSizeOption.Grande, TextSizeOption.MuyGrande })
                {
                    float ts = AccessibilityPreferences.TextSizeMultiplierOf(size);
                    float buttonBottom = h * 0.30f + (154f + 54f * ts) * scale;
                    float hintTop = h - 38f * scale;
                    Rect card = IncidentReportHud.ComputeCardRect(w, h, scale, ts);

                    Assert.Greater(card.yMin, buttonBottom, $"En {w}x{h} ({size}) el informe no puede tapar el botón Volver al menú");
                    Assert.Less(card.yMax, hintTop, $"En {w}x{h} ({size}) el informe no puede tapar la indicación inferior");
                    Assert.GreaterOrEqual(card.xMin, 0f);
                    Assert.LessOrEqual(card.xMax, w);
                }
            }
        }
    }
}
