using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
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

        /// <summary>Los números de la memoria y del vial salen de sus archivos de ajustes, no de los valores por defecto del código.</summary>
        [UnityTest]
        public IEnumerator SettingsAssetsAreLinked()
        {
            yield return WaitGrounded();
            StringAssert.StartsWith("SampleVialSettings", Inventory.VialConfig.name);
            StringAssert.StartsWith("SampleVialSettings", Mission.Scanner.Config.name);
        }

        /// <summary>Una criatura de verdad cerca, sin avisos simulados.</summary>
        [UnityTest]
        public IEnumerator ARealCreatureStirsTheVial()
        {
            yield return WaitGrounded();
            MatchSetup.SetDifficulty(MatchDifficulty.Normal);
            Inventory.Select(Inventory.ServerTryAdd(VialItemId()));
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(VialReactionLevel.Calm, Inventory.VialLevel, "Sin criaturas, quieto");
            var spawner = Object.FindAnyObjectByType<SomethingWaits.Creatures.Core.CreatureSpawner>();
            var agent = spawner.ServerSpawn(player.transform.position + Vector3.forward * 5f, 5, "observador");
            Assert.IsNotNull(agent);
            float left = 4f;
            while (Inventory.VialLevel == VialReactionLevel.Calm && left > 0f) { left -= Time.deltaTime; yield return null; }
            Assert.AreNotEqual(VialReactionLevel.Calm, Inventory.VialLevel, "La criatura se nota en el vial");
            agent.NetworkObject.Despawn(true);
            left = 5f;
            while (Inventory.VialLevel != VialReactionLevel.Calm && left > 0f) { left -= Time.deltaTime; yield return null; }
            Assert.AreEqual(VialReactionLevel.Calm, Inventory.VialLevel, "Al irse, se calma");
        }

        [UnityTest]
        public IEnumerator CaptureScannerVialAndNotes()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            yield return RestoreMissionPower();
            var scanner = Mission.Scanner;
            scanner.ServerSetLocked(true);
            var eye = player.GetComponent<SomethingWaits.Players.PlayerCameraRig>().PlayerCamera;
            var go = new GameObject("Foto");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(eye);
            cam.fieldOfView = 60f;
            cam.enabled = false;
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point; lamp.range = 9f; lamp.intensity = 2.5f;
            var s = scanner.transform;
            yield return TeleportLocal(new Vector3(24f, 4.05f, 4.4f));
            yield return Shot(cam, new Vector3(25f, 5.6f, 5f), new Vector3(29f, 4.8f, 9f), "v13_direccion");
            yield return Shot(cam, new Vector3(27.2f, 5.6f, 6.6f), new Vector3(29.6f, 4.6f, 8.4f), "v13_cadaver");
            Vector3 near = s.position + s.forward * 0.75f + Vector3.up * 1.5f, face = s.position + Vector3.up * 1.1f;
            yield return Shot(cam, near, face, "v13_escaner_0");
            Give();
            yield return StandBefore(scanner);
            Assert.AreEqual(InteractionResult.Ok, scanner.ServerTryInteract(LocalClientId));
            yield return TeleportLocal(new Vector3(24f, 4.05f, 4.4f));
            yield return new WaitForSeconds(5f);
            yield return Shot(cam, near, face, "v13_escaner_1");
            yield return new WaitForSeconds(7f);
            yield return Shot(cam, near, face, "v13_escaner_2");
            foreach (var n in new[] { "Nota_Muestras_07", "Nota_Direccion_Muestra07" })
            {
                var t = GameObject.Find(n).transform;
                yield return Shot(cam, t.position + t.forward * 1.6f + Vector3.up * 0.1f, t.position, "v13_" + n);
            }
            lamp.enabled = false;
            yield return TeleportLocal(new Vector3(26f, 4.05f, 5f));
            Give();
            Inventory.Select(Enumerable.Range(0, Inventory.Capacity).First(i => Inventory.GetItem(i) == VialItemId()));
            for (int level = 0; level < 3; level++)
            {
                yield return Frames(2);
                Inventory.ServerSetVialLevelForTests((VialReactionLevel)level);
                yield return new WaitForSeconds(1.5f);
                yield return Shot(eye, null, default, "v13_vial_" + level);
                var vial = GameObject.Find("VialMano_Reaccion").transform;
                float fov = eye.fieldOfView;
                eye.fieldOfView = 14f;
                yield return Shot(eye, eye.transform.position, vial.position + vial.up * 0.05f, "v13_vial_cerca_" + level);
                eye.fieldOfView = fov;
            }
            Object.Destroy(go);

            void Give() => Assert.GreaterOrEqual(Inventory.ServerTryAdd(VialItemId()), 0);
        }

        private static IEnumerator Shot(Camera cam, Vector3? from, Vector3 at, string file)
        {
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            yield return null; // en batch no existe el fin de fotograma
            var rot = cam.transform.rotation;
            if (from.HasValue)
            {
                cam.transform.position = from.Value;
                cam.transform.rotation = Quaternion.LookRotation(at - from.Value);
            }
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            cam.transform.rotation = rot;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{file}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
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
                Assert.AreEqual(player.GetComponent<SomethingWaits.Players.PlayerIdentity>().DisplayName, report.CurrentReport.SampleAnalyzedBy, "El informe final registra quién analizó la muestra");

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

        private static readonly (string, string)[] Drawn =
        {
            ("pasillo", "rastreador"), ("pasillo", "huesped"), ("pasillo", "observador"), ("pasillo", "trepador"), ("puerta", "cabrio"),
            ("quirofano", "rastreador"), ("quirofano", "huesped"), ("quirofano", "trepador"),
        };

        /// <summary>
        /// Usuario, 2026-12-22: el escáner debe atraer a las criaturas. Con el jugador ya lejos, una criatura de la misma
        /// planta tiene que ir hacia él. De una en una: los cuerpos de las demás tapan el sonido como una pared.
        /// Sin el Residente, que vive en su pared (D-22). El Cabrío aparece comiendo y así solo atiende a ruidos
        /// fuertes: se prueba más cerca. El Observador, el de peor oído, no lo oye desde el quirófano (28 m y tres paredes).
        /// </summary>
        [UnityTest]
        public IEnumerator TheAnalysisDrawsTheCreatures(
            [ValueSource(nameof(Drawn))] (string from, string id) one)
        {
            var (from, id) = one;
            yield return WaitGrounded();
            yield return RestoreMissionPower();
            var scanner = Mission.Scanner;
            scanner.ServerSetLocked(true);
            yield return StandBefore(scanner);
            Inventory.ServerTryAdd(VialItemId());
            Vector3 start = from switch
            {
                "puerta" => new Vector3(20f, 4f, 5f),
                "pasillo" => new Vector3(20f, 4f, -8f),
                _ => new Vector3(24f, 4f, -18f),
            };
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(start, 40, id);
            Assert.IsNotNull(agent);
            yield return new WaitForSeconds(0.3f);
            float first = Vector3.Distance(agent.transform.position, scanner.transform.position), nearest = first;
            Assert.AreEqual(InteractionResult.Ok, scanner.ServerTryInteract(LocalClientId));
            yield return TeleportLocal(new Vector3(10f, 0.05f, 44f));

            var reasons = new List<string>();
            Vector3 source = scanner.transform.position + Vector3.up * 0.8f, ear = agent.transform.position + Vector3.up * 1.6f;
            int walls = Physics.RaycastAll(source, ear - source, Vector3.Distance(source, ear), ~0, QueryTriggerInteraction.Ignore)
                .Count(h => !h.collider.transform.IsChildOf(agent.transform));
            float until = Time.time + scanner.AnalysisDuration + 2f;
            while (Time.time < until && nearest > first * 0.5f)
            {
                yield return null;
                nearest = Mathf.Min(nearest, Vector3.Distance(agent.transform.position, scanner.transform.position));
                if (reasons.Count == 0 || reasons[^1] != agent.Brain.Reason) reasons.Add(agent.Brain.Reason);
            }
            string line = $"{from,-10}{id,-11}{first,5:0.0} m -> {nearest,5:0.0} m, {walls} paredes: {string.Join(" / ", reasons)}";
            File.AppendAllText("BuildLogs/escaner.txt", line + "\n");
            Assert.LessOrEqual(nearest, first * 0.5f, line);
        }
    }
}
