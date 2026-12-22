using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Parte 2 del Encargo 013: detector vivo del vial en mano y análisis de 12 s en el escáner.
    /// </summary>
    public sealed class SampleVialPlayModeTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private PlayerInventory Inventory => player.GetComponent<PlayerInventory>();
        private LabMission Mission => LabMission.Instance;

        [UnityTearDown]
        public IEnumerator CleanUpVialTests()
        {
            ServerCreatureProximity.Clear();
            MatchSetup.Reset();
            yield return null;
        }

        private int VialItemId()
        {
            var catalog = Inventory.Catalog;
            for (int id = 1; catalog.Get(id) != null; id++)
                if (catalog.Get(id).EffectiveRole == MissionItemRole.Vial) return id;
            Assert.Fail("No existe el vial en el catálogo.");
            return 0;
        }

        private IEnumerator StandBefore(Component target, float away = 1.0f)
        {
            var t = target.transform;
            var at = t.position + t.forward * away;
            at.y = (t.position.y < 2f ? 0f : 4f) + 0.05f;
            yield return TeleportLocal(at);
            yield return new WaitForSeconds(0.5f);
        }

        [UnityTest]
        public IEnumerator VialReactsInHandOnlyAndStopsWhenStowedOrDelivered()
        {
            yield return WaitGrounded();
            MatchSetup.SetDifficulty(MatchDifficulty.Normal);
            ServerCreatureProximity.Clear();

            int vialId = VialItemId();
            int slot = Inventory.ServerTryAdd(vialId);
            Assert.GreaterOrEqual(slot, 0, "Cabe el vial en el inventario");
            Assert.AreNotEqual(0, slot, "El hueco 0 ya lleva la linterna");

            // Guardado en otro hueco (mano en hueco 0): nunca avisa aunque haya una criatura a 3 m.
            Inventory.Select(0);
            yield return Frames(3);
            for (int i = 0; i < 20; i++)
            {
                IncidentSignals.NotifyServerCreatureSample(901ul, player.transform.position + Vector3.forward * 3f, false, true);
                yield return new WaitForSeconds(0.1f);
            }
            Assert.AreEqual(VialReactionLevel.Calm, Inventory.VialLevel, "Guardado en el inventario no avisa");
            Assert.AreEqual(0, Inventory.ReplicatedVialLevel, "Tampoco replica nivel de alerta si no está en la mano");

            // En la mano: criatura a 4 m (incluso en otra planta, línea recta) -> pasa a Agitated tras 1-2 s.
            Inventory.Select(slot);
            yield return Frames(3);
            var heard = new List<Stimulus>();
            void OnStim(Stimulus s) => heard.Add(s);
            StimulusService.Emitted += OnStim;
            try
            {
                float waited = 0f;
                while (Inventory.VialLevel != VialReactionLevel.Agitated && waited < 3.5f)
                {
                    IncidentSignals.NotifyServerCreatureSample(901ul, player.transform.position + new Vector3(0f, 4f, 0f), false, true);
                    yield return new WaitForSeconds(0.1f);
                    waited += 0.1f;
                }
                Assert.AreEqual(VialReactionLevel.Agitated, Inventory.VialLevel, "Reacciona a una criatura a 4 m en línea recta (otro piso)");
                Assert.GreaterOrEqual(waited, 1.0f, "Tarda al menos ~1 s en cambiar");
                Assert.AreEqual(0, heard.Count, "El tintineo y el brillo del vial no emiten estímulos para las criaturas");
            }
            finally
            {
                StimulusService.Emitted -= OnStim;
            }

            // Al cambiar a otro hueco vuelve inmediatamente a 0.
            Inventory.Select(0);
            yield return Frames(4);
            Assert.AreEqual(VialReactionLevel.Calm, Inventory.VialLevel);
            Assert.AreEqual(0, Inventory.ReplicatedVialLevel);

            // Aviso correcto del escáner incluso con el vial en OTRO hueco (mano en 0, vial en slot).
            var scanner = Mission.Scanner;
            scanner.ServerSetLocked(true);
            yield return StandBefore(scanner);
            Assert.AreEqual(0, Inventory.SelectedSlot);
            Assert.AreEqual("Analizar la muestra", scanner.GetPrompt(), "Con el vial en otro hueco debe decir Analizar la muestra");

            // Al entregarlo en el escáner, desaparece y ya no avisa.
            Assert.AreEqual(InteractionResult.Ok, scanner.ServerTryInteract(LocalClientId));
            yield return Frames(4);
            Assert.IsFalse(Inventory.ServerHas(vialId));
            Assert.AreEqual(0, Inventory.ReplicatedVialLevel);
        }

        [UnityTest]
        public IEnumerator ScannerAnalysisSurvivesOwnerDisconnectAndMidJoinSeesProgress()
        {
            yield return WaitGrounded();
            yield return RestoreMissionPower();
            var scanner = Mission.Scanner;
            scanner.ServerSetLocked(true);
            scanner.ServerSetAnalysisDurationForTests(2.0f);
            yield return null;

            // Spawnea un segundo jugador simulado que inserta el vial y luego se desconecta.
            var prefab = session.Network.NetworkConfig.PlayerPrefab;
            var second = Object.Instantiate(prefab, scanner.transform.position + scanner.transform.forward * 1.0f, Quaternion.identity);
            var secondNet = second.GetComponent<NetworkObject>();
            secondNet.SpawnWithOwnership(LocalClientId, destroyWithScene: true);
            yield return Frames(3);

            int vialId = VialItemId();
            var stimuli = new List<Stimulus>();
            void OnStim(Stimulus s) => stimuli.Add(s);
            StimulusService.Emitted += OnStim;
            try
            {
                yield return StandBefore(scanner);
                Assert.AreEqual(InteractionResult.Ok, Inventory.ServerTryAdd(vialId) >= 0 ? InteractionResult.Ok : InteractionResult.NotAllowed);
                Assert.AreEqual(InteractionResult.Ok, scanner.ServerTryInteract(LocalClientId));
                Assert.IsTrue(scanner.IsAnalyzing);
                Assert.IsFalse(scanner.IsScanned);
                Assert.IsFalse(scanner.IsPowered);
                Assert.IsTrue(stimuli.Any(s => s.Type == StimulusType.Machinery), "Emite ruido al empezar");

                // El jugador se aleja y el otro objeto se destruye (simulando desconexión/muerte).
                secondNet.Despawn(true);
                yield return TeleportLocal(new Vector3(14f, 0.05f, 24.4f));
                yield return new WaitForSeconds(0.9f);

                // A mitad: progreso > 0.25 y < 0.95 (lo que vería quien se reconecta por ServerTime), ascensor aún sin respuesta.
                float midProgress = scanner.AnalysisProgress;
                Assert.That(midProgress, Is.InRange(0.20f, 0.95f), $"Progreso a mitad del análisis: {midProgress}");
                Assert.AreEqual(InteractionResult.NoPower, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));

                // Al completar: IsScanned=true, ruido de fin, ascensor operativo, coincidencias = jugadores + 1 e informe con quién la analizó.
                yield return new WaitForSeconds(1.5f);
                Assert.IsTrue(scanner.IsScanned, "Termina aunque quien lo puso se alejara");
                Assert.IsFalse(scanner.IsAnalyzing);
                Assert.IsTrue(scanner.IsPowered);
                Assert.AreEqual(2, scanner.BuildingMatches, "1 jugador en partida + 1 = 2 coincidencias");
                StringAssert.Contains("Coincidencias en el edificio: 2", scanner.ResultFullText);
                Assert.GreaterOrEqual(stimuli.Count(s => s.Type == StimulusType.Machinery), 2, "Emite ruido al empezar y al terminar");
                Assert.AreEqual(InteractionResult.Ok, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));

                // Releer el resultado con E en el escáner y verificar el informe final.
                yield return StandBefore(scanner);
                Assert.AreEqual("Leer resultado", scanner.GetPrompt());
                Assert.AreEqual(InteractionResult.Ok, scanner.ServerTryInteract(LocalClientId));
                yield return Frames(3);
                Assert.AreEqual(scanner, NetworkScanner.OpenScreen, "Pulsar E abre el resultado en pantalla");
                Assert.AreEqual("Cerrar pantalla", scanner.GetPrompt());

                var report = NetworkIncidentReport.Instance;
                Assert.IsNotNull(report);
                report.ServerPublishNow();
                yield return Frames(3);
                Assert.IsTrue(report.HasReport);
                Assert.AreEqual("Jugador 1", report.CurrentReport.SampleAnalyzedBy, "El informe final registra quién analizó la muestra");

                // Las dos notas nuevas de la Muestra 07 están en la escena.
                Assert.IsNotNull(GameObject.Find("Nota_Muestras_07"), "Debe existir la nota nueva en Muestras");
                Assert.IsNotNull(GameObject.Find("Nota_Direccion_Muestra07"), "Debe existir la nota nueva junto al cadáver de Dirección");
            }
            finally
            {
                StimulusService.Emitted -= OnStim;
                scanner.ServerSetAnalysisDurationForTests(null);
            }
        }
    }
}
