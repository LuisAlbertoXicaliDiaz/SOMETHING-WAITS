using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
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

        /// <summary>Capturas visuales (1280x720) de todo lo añadido en el Encargo 010. Necesita -Graphics.</summary>
        [UnityTest]
        public IEnumerator CaptureIdeas010Showcase()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita -Graphics.");
            yield return WaitGrounded();

            const int width = 1280, height = 720;
            var view = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            view.targetTexture = rt;

            // Enciende linterna para que se aprecien bien los detalles en pasillos oscuros
            var flash = player.GetComponent<PlayerFlashlight>();
            if (flash != null && !flash.IsOn) flash.ServerUse();

            string outDir = Path.GetFullPath("BuildLogs/Captures/Ideas010");
            Directory.CreateDirectory(outDir);

            void Save(string fileName)
            {
                view.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply(false);
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(outDir, fileName), tex.EncodeToPNG());
                Object.Destroy(tex);
            }

            IEnumerator LookAtTarget(Vector3 standPos, Vector3 lookTarget)
            {
                yield return TeleportLocal(standPos);
                Vector3 dir = lookTarget - (standPos + Vector3.up * 1.55f);
                Vector3 flat = new Vector3(dir.x, 0f, dir.z);
                if (flat.sqrMagnitude > 0.001f)
                    player.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                view.transform.LookAt(lookTarget);
                yield return Frames(4);
            }

            try
            {
                // 1) Válvula de vapor en Sala de lavado del Bioterio (activa con nube)
                var valveBio = Find<NetworkSteamValve>("Valvula_Vapor_Bioterio_Lavado");
                yield return TeleportLocal(new Vector3(23.4f, 0.05f, 41.2f));
                valveBio.ServerTryInteract(LocalClientId);
                yield return new WaitForSeconds(0.9f);
                yield return LookAtTarget(new Vector3(25.2f, 0.05f, 40.4f), valveBio.transform.position + Vector3.right * 0.4f);
                Save("01_valvula_vapor_bioterio.png");

                // 2) Válvula de vapor en pasillo Bombas-Muelle (activa)
                var valveCorridor = Find<NetworkSteamValve>("Valvula_Vapor_Pasillo_Bombas_Muelle");
                yield return TeleportLocal(new Vector3(33.0f, 0.05f, -7.75f));
                valveCorridor.ServerTryInteract(LocalClientId);
                yield return new WaitForSeconds(0.9f);
                yield return LookAtTarget(new Vector3(30.8f, 0.05f, -7.75f), valveCorridor.transform.position);
                Save("02_valvula_vapor_pasillo.png");

                // 3) Sensor de movimiento en Galería del Bioterio (armado, luz ámbar visible)
                var sensorBio = Find<NetworkMotionSensor>("Sensor_Movimiento_Bioterio_Galeria");
                yield return LookAtTarget(new Vector3(11.0f, 0.05f, 35.6f), sensorBio.transform.position);
                Save("03_sensor_bioterio_armado.png");

                // 4) Sensor de movimiento en Planta Alta (luz visible en pasillo)
                var sensorUpper = Find<NetworkMotionSensor>("Sensor_Movimiento_PlantaAlta_Pasillo");
                yield return LookAtTarget(new Vector3(19.6f, 4.05f, 1.4f), sensorUpper.transform.position);
                Save("04_sensor_planta_alta.png");

                // 5) Variación: puerta con cadena (Puerta_B-C_Norte bloqueada)
                var chainedDoor = Find<NetworkDoor>("Puerta_B-C_Norte");
                chainedDoor.ServerSetLocked(true);
                yield return Frames(3);
                yield return LookAtTarget(new Vector3(-0.3f, 0.05f, 7.2f), chainedDoor.DoorwayCenter);
                Save("05_variacion_puerta_cadena.png");
                chainedDoor.ServerSetLocked(false);

                // 6) Variación: puerta con placa atornillada (Puerta_B-D bloqueada)
                var boltedDoor = Find<NetworkDoor>("Puerta_B-D");
                boltedDoor.ServerSetLocked(true);
                yield return Frames(3);
                yield return LookAtTarget(new Vector3(0.3f, 0.05f, -6.2f), boltedDoor.DoorwayCenter);
                Save("06_variacion_puerta_tornillos.png");
                boltedDoor.ServerSetLocked(false);

                // 7) Panel de achique en Sótano con agua < 50 % y chispazos suaves
                var panel = Object.FindAnyObjectByType<BilgePumpPanel>();
                panel.ServerSetWaterLevel(0.35f);
                var sparks = panel.GetComponent<BilgePanelSparks>();
                var lightField = typeof(BilgePanelSparks).GetField("sparkLight", BindingFlags.Instance | BindingFlags.NonPublic);
                var psField = typeof(BilgePanelSparks).GetField("sparkParticles", BindingFlags.Instance | BindingFlags.NonPublic);
                if (lightField?.GetValue(sparks) is Light sl) { sl.enabled = true; sl.intensity = 1.6f; }
                if (psField?.GetValue(sparks) is ParticleSystem sp) sp.Emit(12);
                yield return LookAtTarget(new Vector3(24.0f, -3.75f, 5.0f), panel.transform.position + Vector3.up * 1.15f);
                Save("07_panel_achique_chispazos.png");

                // 8) Nota nueva en Dirección (pared sur despejada)
                var noteDir = GameObject.Find("Nota_Direccion_Fallo");
                yield return LookAtTarget(new Vector3(28.2f, 4.05f, 4.3f), noteDir.transform.position);
                Save("08_nota_direccion.png");
            }
            finally
            {
                view.targetTexture = null;
                rt.Release();
            }
        }
    }
}
