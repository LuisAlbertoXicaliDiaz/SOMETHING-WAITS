using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Pruebas de PlayMode en una escena creada íntegramente por código (sin Lab_01):
    /// 1) Válvula de vapor: corta la vista de la criatura pero no su oído.
    /// 2) Sensor de movimiento viejo: salta al cruzar de pie y no agachado.
    /// 3) Sensor de movimiento viejo: se desactiva para el resto de la partida con el destornillador, sin gastarlo.
    /// </summary>
    public class Ideas009PlayModeTests
    {
        private const ushort TestPort = 7798;

        private static int scenes;
        private Scene testScene;
        private NetworkManager networkManager;
        private StimulusService stimulusService;
        private StimulusSettings stimulusSettings;
        private ItemCatalog catalog;
        private ItemDefinition screwdriver;
        private NetworkObject playerNetObj;
        private PlayerInventory playerInventory;
        private TestPlayerBody playerBody;
        private readonly List<Object> createdAssets = new();

        private sealed class TestPlayerBody : MonoBehaviour, IStealthMovement, IPrey
        {
            public ulong ClientId;
            public bool Sneaking;
            public bool IsSneaking => Sneaking;

            public ulong PreyId => ClientId;
            public Transform Root => transform;
            public Vector3 Feet => transform.position;
            public Vector3 Eyes => transform.position + Vector3.up * 1.6f;
            public Vector3 Gaze => transform.forward;
            public bool CanWatch => true;
            public float Visibility => Sneaking ? 0.55f : 1f;
            public bool IsHidden => false;
            public bool TryGetBeam(out Vector3 origin, out Vector3 direction, out float halfAngle)
            {
                origin = direction = default;
                halfAngle = 0f;
                return false;
            }
            public bool CanBeHunted => true;
            public bool ServerHit(Vector3 from) => true;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            testScene = SceneManager.CreateScene($"Test_Ideas009_CodeScene_{++scenes}");
            SceneManager.SetActiveScene(testScene);
            // En la tanda completa, la prueba anterior puede haber dejado cargado el laboratorio con sus servicios.
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var previous = SceneManager.GetSceneAt(i);
                if (previous.isLoaded && (previous.name == "Lab_01" || previous.name.StartsWith("Test_Ideas009")) && previous != testScene)
                    yield return SceneManager.UnloadSceneAsync(previous);
            }

            // Suelo plano para evitar caídas o física inesperada
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            // Catálogo en memoria con un Desarmador
            screwdriver = ScriptableObject.CreateInstance<ItemDefinition>();
            SetPrivate(screwdriver, "displayName", "Desarmador");
            SetPrivate(screwdriver, "kind", ItemKind.Tool);
            SetPrivate(screwdriver, "missionRole", MissionItemRole.Screwdriver);
            createdAssets.Add(screwdriver);

            catalog = ScriptableObject.CreateInstance<ItemCatalog>();
            SetPrivate(catalog, "items", new[] { screwdriver });
            catalog.AssignIds();
            createdAssets.Add(catalog);

            // StimulusService en escena
            stimulusSettings = ScriptableObject.CreateInstance<StimulusSettings>();
            createdAssets.Add(stimulusSettings);
            var stimGo = new GameObject("StimulusService");
            stimGo.SetActive(false);
            stimulusService = stimGo.AddComponent<StimulusService>();
            SetPrivate(stimulusService, "settings", stimulusSettings);
            stimGo.SetActive(true);

            // NetworkManager + UnityTransport (host local sin escenas ni prefabs externos)
            var nmGo = new GameObject("NetworkManager");
            networkManager = nmGo.AddComponent<NetworkManager>();
            var transport = nmGo.AddComponent<UnityTransport>();
            transport.ConnectionData.Address = "127.0.0.1";
            transport.ConnectionData.Port = TestPort;
            transport.ConnectionData.ServerListenAddress = "0.0.0.0";
            networkManager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,
            };

            Assert.IsTrue(networkManager.StartHost(), "El host de prueba debe arrancar");
            yield return null;

            // Jugador de prueba en red
            var playerGo = new GameObject("TestPlayer");
            playerGo.SetActive(false);
            playerNetObj = playerGo.AddComponent<NetworkObject>();
            AssignNetworkHash(playerNetObj, 9001u);
            playerInventory = playerGo.AddComponent<PlayerInventory>();
            SetPrivate(playerInventory, "catalog", catalog);
            playerBody = playerGo.AddComponent<TestPlayerBody>();
            playerBody.ClientId = networkManager.LocalClientId;
            playerGo.SetActive(true);

            playerNetObj.SpawnAsPlayerObject(networkManager.LocalClientId);
            PreyRegistry.Add(playerBody);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (playerBody != null) PreyRegistry.Remove(playerBody);
            if (networkManager != null)
            {
                if (networkManager.IsListening) networkManager.Shutdown();
                while (networkManager.ShutdownInProgress) yield return null;
                Object.Destroy(networkManager.gameObject);
            }
            yield return null;
            for (int i = 0; i < createdAssets.Count; i++)
                if (createdAssets[i] != null) Object.Destroy(createdAssets[i]);
            createdAssets.Clear();

            if (testScene.IsValid() && SceneManager.sceneCount > 1) // la última no se puede descargar: lo hace el siguiente SetUp
                yield return SceneManager.UnloadSceneAsync(testScene);
        }

        [UnityTest]
        public IEnumerator SteamCloudBlocksCreatureSightButNotHearing()
        {
            // Coloca jugador y ojos de criatura mirándose sin muros entre ellos
            playerNetObj.transform.position = new Vector3(0f, 0f, 8f);
            var creatureRoot = new GameObject("CreatureRoot").transform;
            creatureRoot.position = new Vector3(0f, 0f, 0f);
            creatureRoot.forward = Vector3.forward;
            var creatureHead = new GameObject("Head").transform;
            creatureHead.SetParent(creatureRoot, false);
            creatureHead.localPosition = new Vector3(0f, 1.6f, 0f);

            var def = ScriptableObject.CreateInstance<TrackerDefinition>();
            createdAssets.Add(def);
            var senses = new CreatureSenses(def, creatureRoot, creatureHead);

            // Sin vapor, la criatura ve al jugador
            Assert.IsTrue(senses.CanSee(playerBody), "Sin vapor la criatura debe ver al jugador");

            // Crea válvula de vapor justo en medio del pasillo (z = 4) y la activa el jugador
            var valveSettings = ScriptableObject.CreateInstance<SteamValveSettings>();
            valveSettings.CloudDurationSeconds = 6f;
            valveSettings.CooldownSeconds = 10f;
            valveSettings.CloudRadius = 2.5f;
            valveSettings.ClearSightDistance = 1.5f;
            createdAssets.Add(valveSettings);

            var valveGo = new GameObject("SteamValve");
            valveGo.transform.position = new Vector3(0f, 0f, 4f);
            var valveNet = valveGo.AddComponent<NetworkObject>();
            AssignNetworkHash(valveNet, 9002u);
            var valve = valveGo.AddComponent<NetworkSteamValve>();
            valve.ConfigureForTest(valveSettings);
            valveNet.Spawn();
            yield return null;

            // Acerca al jugador para interactuar y abrir la válvula
            playerNetObj.transform.position = new Vector3(0f, 0f, 5.2f);
            Stimulus? heardOnOpen = null;
            void Capture(Stimulus s) { if (s.Type == StimulusType.Machinery) heardOnOpen = s; }
            StimulusService.Emitted += Capture;
            try
            {
                Assert.AreEqual(InteractionResult.Ok, valve.ServerTryInteract(networkManager.LocalClientId));
            }
            finally
            {
                StimulusService.Emitted -= Capture;
            }
            Assert.IsTrue(valve.IsCloudActive, "La nube de vapor debe quedar activa");
            Assert.IsTrue(heardOnOpen.HasValue, "Abrir la válvula debe emitir StimulusType.Machinery");

            // Vuelve al otro lado de la nube (z = 8): la criatura YA NO ve a través del vapor
            playerNetObj.transform.position = new Vector3(0f, 0f, 8f);
            Assert.IsFalse(senses.CanSee(playerBody), "La nube de vapor debe cortar la línea de visión de la criatura");

            // Pero la criatura SIGUE OYENDO un ruido emitido al otro lado del vapor
            var noise = new Stimulus(1, StimulusType.Run, stimulusSettings.IntensityOf(StimulusType.Run), new Vector3(0f, 0f, 8f), networkManager.LocalClientId, Time.timeAsDouble);
            senses.Hear(in noise, stimulusService.Attenuation);
            var percepts = senses.Sense(0.1f, def.CreateBrain(new CreatureHabitat(null), 1), arrived: false);
            Assert.IsTrue(percepts.Heard, "El vapor no debe cortar el oído de la criatura");
            Assert.IsFalse(percepts.SeesPrey, "La criatura no debe ver al jugador a través del vapor");
        }

        [UnityTest]
        public IEnumerator MotionSensorTriggersStandingAndNotCrouchingAndDisablesWithScrewdriver()
        {
            var sensorSettings = ScriptableObject.CreateInstance<MotionSensorSettings>();
            sensorSettings.MinTriggerSpeed = 0.5f;
            sensorSettings.AlarmDurationSeconds = 1.2f;
            sensorSettings.CooldownSeconds = 2f;
            createdAssets.Add(sensorSettings);

            var sensorGo = new GameObject("MotionSensor");
            sensorGo.transform.position = new Vector3(0f, 0f, 0f);
            sensorGo.SetActive(false);
            var sensorNet = sensorGo.AddComponent<NetworkObject>();
            AssignNetworkHash(sensorNet, 9003u);
            var sensor = sensorGo.AddComponent<NetworkMotionSensor>();
            sensor.ConfigureForTest(sensorSettings, offset: new Vector3(0f, 1f, 2f), halfExtents: new Vector3(2f, 1.5f, 2f), locked: true);
            var keyLock = sensorGo.AddComponent<KeyLock>();
            SetPrivate(keyLock, "catalog", catalog);
            SetPrivate(keyLock, "key", screwdriver);
            SetPrivate(keyLock, "consumeKey", false);
            sensorGo.SetActive(true);

            sensorNet.Spawn();
            yield return null;

            // 1) Cruza AGACHADO por la zona avanzando por tiempo: entra en la zona y NO debe saltar
            playerBody.Sneaking = true;
            bool enteredCrouched = false;
            int alarmStimuli = 0;
            void OnStim(Stimulus s) { if (s.Type == sensor.AlarmStimulus) alarmStimuli++; }
            StimulusService.Emitted += OnStim;
            try
            {
                yield return TraverseZoneByTime(sensor, startX: -2.5f, endX: 2.5f, z: 2f, speed: 2.5f, () => enteredCrouched = true);
                Assert.IsTrue(enteredCrouched, "El jugador agachado debe haber atravesado realmente la zona del sensor");
                Assert.AreEqual(0, sensor.TriggerCount, "Agachado no debe disparar el sensor");
                Assert.AreEqual(0, alarmStimuli, "Agachado no debe emitir estímulo de alarma");

                // 2) Repite exactamente el mismo recorrido DE PIE: entra en la zona y SÍ debe saltar
                playerBody.Sneaking = false;
                bool enteredStanding = false;
                yield return TraverseZoneByTime(sensor, startX: -2.5f, endX: 2.5f, z: 2f, speed: 2.5f, () => enteredStanding = true);
                Assert.IsTrue(enteredStanding, "El jugador de pie debe haber atravesado la zona del sensor");
                Assert.AreEqual(1, sensor.TriggerCount, "Andando de pie debe disparar el sensor");
                Assert.AreEqual(1, alarmStimuli, "La alarma debe emitir estímulo perceptible para las criaturas");
            }
            finally
            {
                StimulusService.Emitted -= OnStim;
            }

            // 3) Intentar desactivar SIN Desarmador: rechazado como Locked y mensaje concreto «Te falta: Desarmador»
            playerNetObj.transform.position = new Vector3(0f, 0f, 0.8f);
            yield return null;
            Assert.AreEqual(InteractionResult.Locked, sensor.ServerTryInteract(networkManager.LocalClientId));
            Assert.AreEqual("Te falta: Desarmador", sensor.DescribeRejectionForClient(InteractionResult.Locked, networkManager.LocalClientId));
            Assert.IsFalse(sensor.IsDisabled);

            // 4) Con destornillador en inventario: se desactiva y NO se gasta la herramienta
            int screwdriverId = catalog.IdOf(screwdriver);
            Assert.GreaterOrEqual(playerInventory.ServerTryAdd(screwdriverId), 0);
            yield return new WaitForSeconds(0.45f); // supera el cooldown base de interacción (0.35 s)

            Assert.AreEqual(InteractionResult.Ok, sensor.ServerTryInteract(networkManager.LocalClientId));
            Assert.IsTrue(sensor.IsDisabled, "El sensor debe quedar desactivado para el resto de la partida");
            Assert.AreEqual(MotionSensorState.Disabled, sensor.State);
            Assert.IsTrue(playerInventory.ServerHas(screwdriverId), "El destornillador NO debe gastarse al desactivar el sensor");
        }

        [UnityTest]
        public IEnumerator IncidentReportStaysHiddenDuringMatchAndPublishesOnlyAtEnd()
        {
            var reportGo = new GameObject("IncidentReport");
            var reportNet = reportGo.AddComponent<NetworkObject>();
            AssignNetworkHash(reportNet, 9004u);
            var report = reportGo.AddComponent<NetworkIncidentReport>();
            reportNet.Spawn();
            yield return null;

            report.ServerSetRecording(true);
            StimulusService.TryEmit(StimulusType.BrokenGlass, Vector3.zero, networkManager.LocalClientId);
            IncidentSignals.NotifyServerDowned();
            IncidentSignals.NotifyServerRevived();
            IncidentSignals.NotifyServerCreatureSample(101ul, playerNetObj.transform.position + Vector3.forward * 2f, seesAnyone: false, isPresent: true);
            yield return new WaitForSeconds(0.15f);

            // Durante la partida no se publica ni muestra nada (D-07, D-16)
            Assert.IsFalse(report.HasReport, "El informe no debe enviarse durante la partida");

            // Al terminar se envía el resumen completo
            report.ServerPublishNow();
            yield return null;
            Assert.IsTrue(report.HasReport, "Al terminar la partida debe llegar el informe");
            Assert.Greater(report.CurrentReport.DurationSeconds, 0f);
            Assert.AreEqual(1, report.CurrentReport.LoudNoises);
            Assert.AreEqual(1, report.CurrentReport.Downs);
            Assert.AreEqual(1, report.CurrentReport.Revives);
            Assert.AreEqual(1, report.CurrentReport.UnseenCloseEncounters);

            // Al reiniciar para otra partida se limpia
            report.ServerReset();
            yield return null;
            Assert.IsFalse(report.HasReport, "Al empezar otra partida el informe debe reiniciarse");
            Assert.AreEqual(0, report.CurrentReport.LoudNoises);
        }

        private IEnumerator TraverseZoneByTime(
            NetworkMotionSensor sensor,
            float startX,
            float endX,
            float z,
            float speed,
            System.Action onInsideZone)
        {
            playerNetObj.transform.position = new Vector3(startX, 0f, z);
            yield return null; // inicializa lastPosition en el host sin pico de teletransporte
            float duration = Mathf.Abs(endX - startX) / Mathf.Max(0.1f, speed);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                playerNetObj.transform.position = new Vector3(Mathf.Lerp(startX, endX, t), 0f, z);
                Vector3 local = sensor.transform.InverseTransformPoint(playerNetObj.transform.position + Vector3.up * 0.9f);
                if (MotionSensorModel.IsInsideLocalBox(local, sensor.ZoneOffset, sensor.ZoneHalfExtents))
                    onInsideZone?.Invoke();
                yield return null;
            }
        }

        private static void AssignNetworkHash(NetworkObject no, uint hash)
        {
            var field = typeof(NetworkObject).GetField("GlobalObjectIdHash", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(no, hash);
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo privado '{fieldName}' en {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
