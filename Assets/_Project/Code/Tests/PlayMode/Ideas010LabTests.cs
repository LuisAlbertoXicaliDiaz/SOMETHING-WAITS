using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Pruebas del Encargo 010 sobre el laboratorio real (Lab_01.unity):
    /// válvulas y sensores alcanzables, mensajes con Desarmador, informe solo al final,
    /// chispazos del panel de achique, 3 notas nuevas y variaciones con 500 semillas sobre el mapa real.
    /// </summary>
    public class Ideas010LabTests : HostSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Lab_01.unity";

        [UnityTest]
        public IEnumerator FourSteamValvesAndFourMotionSensorsExistAreReachableAndUseDesarmador()
        {
            yield return WaitGrounded();

            var valves = Object.FindObjectsByType<NetworkSteamValve>();
            Assert.AreEqual(4, valves.Length, "Deben existir exactamente 4 válvulas de vapor en Lab_01");
            foreach (var v in valves)
            {
                Assert.IsNotNull(v.Settings, $"{v.name} debe tener SteamValveSettings asignado");
                var matField = typeof(NetworkSteamValve).GetField("steamParticleMaterial", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(matField?.GetValue(v), $"{v.name} debe tener steamParticleMaterial asignado");

                Vector3 front = v.transform.position + v.transform.forward * 1.0f;
                Assert.IsTrue(NavMesh.SamplePosition(new Vector3(front.x, v.transform.position.y - 1.35f, front.z), out var hit, 2.0f, NavMesh.AllAreas),
                    $"La válvula {v.name} debe ser alcanzable desde el NavMesh");
                float reachDist = v.DistanceFrom(hit.position + Vector3.up * NetworkInteractable.PlayerCenterHeight);
                Assert.LessOrEqual(reachDist, v.InteractionRange + NetworkInteractable.ServerSlack,
                    $"La válvula {v.name} debe quedar al alcance de interacción");
            }

            var sensors = Object.FindObjectsByType<NetworkMotionSensor>();
            Assert.AreEqual(4, sensors.Length, "Deben existir exactamente 4 sensores de movimiento en Lab_01");
            var hidingSpots = Object.FindObjectsByType<HidingSpot>();
            foreach (var s in sensors)
            {
                Assert.IsNotNull(s.Settings, $"{s.name} debe tener MotionSensorSettings asignado");
                var keyLock = s.GetComponent<KeyLock>();
                Assert.IsNotNull(keyLock, $"{s.name} debe usar KeyLock");
                Assert.IsFalse(keyLock.ConsumeKey, $"{s.name} no debe gastar el Desarmador");
                Assert.AreEqual("Desarmador", keyLock.Key != null ? keyLock.Key.DisplayName : null);
                Assert.IsFalse(s.GetPrompt().ToLowerInvariant().Contains("destornillador"),
                    $"El texto de {s.name} no debe decir 'destornillador'");

                string missingMsg = s.DescribeRejectionForClient(InteractionResult.Locked, LocalClientId);
                Assert.AreEqual("Te falta: Desarmador", missingMsg, $"{s.name} debe indicar «Te falta: Desarmador»");

                // Ninguno debe estar pegado a un escondite (> 3 m)
                foreach (var hide in hidingSpots)
                {
                    float distToHide = Vector3.Distance(s.transform.position, hide.transform.position);
                    Assert.Greater(distToHide, 3.0f, $"{s.name} está demasiado cerca del escondite {hide.name}");
                }

                Vector3 front = s.transform.position + s.transform.forward * 1.0f;
                Assert.IsTrue(NavMesh.SamplePosition(new Vector3(front.x, s.transform.position.y - 2.25f, front.z), out var hit, 2.0f, NavMesh.AllAreas),
                    $"El sensor {s.name} debe ser alcanzable desde el NavMesh");
                float reachDist = s.DistanceFrom(hit.position + Vector3.up * NetworkInteractable.PlayerCenterHeight);
                Assert.LessOrEqual(reachDist, s.InteractionRange + NetworkInteractable.ServerSlack,
                    $"El sensor {s.name} debe quedar al alcance de interacción");
            }
        }

        [UnityTest]
        public IEnumerator IncidentReportInLabStaysHiddenDuringMatchAndPublishesOnlyAtEnd()
        {
            yield return WaitGrounded();
            var report = NetworkIncidentReport.Instance;
            Assert.IsNotNull(report, "Lab_01 debe tener NetworkIncidentReport");
            Assert.IsFalse(report.HasReport, "Durante la partida no se muestra ni envía el informe");

            report.ServerSetRecording(true);
            StimulusService.TryEmit(StimulusType.BrokenGlass, Vector3.zero, LocalClientId);
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(report.HasReport, "Sigue oculto mientras la partida está en curso");

            report.ServerPublishNow();
            yield return null;
            Assert.IsTrue(report.HasReport, "Al terminar la partida se publica el informe");
            Assert.AreEqual(1, report.CurrentReport.LoudNoises);

            report.ServerReset();
            yield return null;
            Assert.IsFalse(report.HasReport, "Al reiniciar la partida vuelve a quedar vacío");
        }

        [UnityTest]
        public IEnumerator BilgePanelSparksActivateBelowFiftyPercentWithoutEmittingStimuli()
        {
            yield return WaitGrounded();
            var panel = Object.FindAnyObjectByType<BilgePumpPanel>();
            Assert.IsNotNull(panel, "Lab_01 debe tener BilgePumpPanel");
            var sparks = panel.GetComponent<BilgePanelSparks>();
            Assert.IsNotNull(sparks, "BilgePumpPanel debe tener BilgePanelSparks");

            panel.ServerSetWaterLevel(0.8f);
            yield return null;
            Assert.IsFalse(sparks.IsActive, "Por encima del 50 % no debe chisporrotear");

            int emitted = 0;
            void Count(Stimulus _) => emitted++;
            StimulusService.Emitted += Count;
            try
            {
                panel.ServerSetWaterLevel(0.45f);
                yield return new WaitForSeconds(0.2f);
                Assert.IsTrue(sparks.IsActive, "Por debajo del 50 % deben activarse los chispazos visuales");
                Assert.AreEqual(0, emitted, "Los chispazos del panel de achique no deben emitir estímulos para criaturas");
            }
            finally
            {
                StimulusService.Emitted -= Count;
            }
        }

        [UnityTest]
        public IEnumerator ThreeNewLoreNotesExistInLab()
        {
            yield return WaitGrounded();
            foreach (string noteName in new[] { "Nota_Bioterio_Cuidador_Fallo", "Nota_Sotano_Cuadros_Fallo", "Nota_Direccion_Fallo" })
            {
                var go = GameObject.Find(noteName);
                Assert.IsNotNull(go, $"Falta la nota {noteName} en Lab_01");
                Assert.IsNotNull(go.GetComponent<ReadableNote>(), $"{noteName} debe tener ReadableNote");
            }
        }

        [UnityTest]
        public IEnumerator RealLabVariationsPassAcrossFiveHundredSeedsAndBlockCreaturesOnLockedDoors()
        {
            yield return WaitGrounded();
            var variations = NetworkMatchVariations.Instance;
            Assert.IsNotNull(variations, "Lab_01 debe tener NetworkMatchVariations");
            Assert.IsNotNull(variations.Config, "NetworkMatchVariations debe tener MatchVariationConfig");

            // Verifica que ninguna luz candidata sea una luz de escalera
            foreach (var l in variations.LightSlots)
            {
                Assert.IsFalse(l.Id.Contains("Escalera"), $"La luz {l.Id} no puede ser candidata a fundirse");
            }

            // 500 semillas reales sobre la topología real de Lab_01
            var signatures = new HashSet<string>();
            for (int seed = 1; seed <= 500; seed++)
            {
                var res = variations.ResolveForSeed(seed);
                Assert.IsTrue(res.IsValid, $"Semilla {seed} inválida: {res.Diagnostic}");
                Assert.IsFalse(res.UsedFallback, $"Semilla {seed} cayó en respaldo en Lab_01");
                signatures.Add(string.Join(",", res.ChainedShortcutIds) + "|" + string.Join(",", res.BoltedGrateIds) + "|" + string.Join(",", res.DeadLightIds));
            }
            Assert.Greater(signatures.Count, 15, "Las 500 semillas deben producir variaciones reales");

            // Aplica una semilla concreta en el host y comprueba bloqueo a criaturas y luces fundidas
            Assert.IsTrue(variations.ServerApplyForSeed(77));
            yield return null;
            Assert.AreNotEqual(0, variations.DeadLightsMask, "Debe haber al menos una luz fundida en la máscara replicada");

            int lockedDoors = 0;
            foreach (var slot in variations.DoorSlots)
            {
                if (slot.Door != null && slot.Door.IsLocked)
                {
                    lockedDoors++;
                    Assert.IsFalse(slot.Door.CreatureCanPass, $"La puerta variada {slot.Id} debe bloquear también a las criaturas");
                }
            }
            Assert.Greater(lockedDoors, 0, "Debe haberse bloqueado al menos una puerta/rejilla secundaria");

            variations.ServerClearVariations();
            yield return null;
            Assert.AreEqual(0, variations.DeadLightsMask);
        }
    }
}
