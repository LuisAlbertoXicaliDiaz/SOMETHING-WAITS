using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Misión sorpresa «La camioneta no arranca» colocada en Forest_01.</summary>
    public class SurpriseTests : HostSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override bool ScatterEnabled => true;
        protected override bool SurpriseEnabled => true;
        protected override SurpriseKind SurpriseForced => SurpriseKind.Truck;

        private static LabMission Mission => LabMission.Instance;
        private static TruckRepair Repair => Object.FindAnyObjectByType<TruckRepair>();
        private static TruckMount Mount => Object.FindAnyObjectByType<TruckMount>();
        private static BatteryCharger Charger => Object.FindAnyObjectByType<BatteryCharger>();

        private IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            for (float t = 0f; t < seconds && !condition(); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(condition(), what);
        }

        private IEnumerator OpenGate()
        {
            yield return TeleportLocal(new Vector3(4.6f, 0.05f, -36.5f));
            Assert.AreEqual(InteractionResult.Ok, Mission.EntryConsole.ServerTryInteract(LocalClientId));
            yield return Until(() => Mission.Stage == MissionStage.CollectSpecimens, 3f, "Al abrir la verja empieza la partida");
            yield return new WaitForSeconds(2.5f); // la verja termina de abrirse
        }

        private IEnumerator StandAt(NetworkInteractable target, float distance = 1.2f)
        {
            Vector3 at = target.transform.position;
            Vector3 best = at;
            bool found = false;
            Vector3 front = target.transform.forward;
            for (int i = 0; i < 12 && !found; i++)
            {
                Vector3 probe = at + Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * 20f * i, 0f) * front * distance;
                if (NavMesh.SamplePosition(probe, out var hit, 1.0f, NavMesh.AllAreas) && Vector3.Distance(hit.position, at) < 2.2f)
                {
                    best = hit.position;
                    found = true;
                }
            }
            Assert.IsTrue(found, $"Se llega a {target.name}");
            yield return TeleportLocal(best + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.55f);
        }

        private IEnumerator StandAtTruckFront()
        {
            Vector3 stand = Mount.transform.position + Mount.transform.forward * 0.9f;
            Assert.IsTrue(NavMesh.SamplePosition(stand, out var hit, 1.5f, NavMesh.AllAreas), "Suelo delante del capó");
            yield return TeleportLocal(hit.position + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.55f);
        }

        private IEnumerator StandAtCharger()
        {
            Vector3 stand = new Vector3(4.2f, 0.05f, -36.05f);
            Assert.IsTrue(NavMesh.SamplePosition(stand, out var hit, 1.0f, NavMesh.AllAreas), "Suelo frente al cargador de la garita");
            yield return TeleportLocal(hit.position + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.55f);
        }

        private IEnumerator TakePiece(MissionPieceId piece)
        {
            var spot = Repair.Spots.FirstOrDefault(s => s != null && s.Piece == piece);
            Assert.IsNotNull(spot, $"Debe haber un sitio con {piece}");
            yield return StandAt(spot, 1.0f);
            Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId), spot.name);
            yield return null;
            Assert.AreEqual(MissionPieceId.None, spot.Piece);
            Assert.IsTrue(Repair.Has(piece));
        }

        [UnityTest]
        public IEnumerator EveryPieceSpotIsReachableWithoutKeys()
        {
            yield return OpenGate();
            var repair = Repair;
            Assert.IsNotNull(repair);
            Assert.GreaterOrEqual(repair.Spots.Length, 10, "Al menos 10 sitios de pieza");
            Assert.GreaterOrEqual(repair.Spots.Select(s => s.Zone).Distinct().Count(), 8, "Al menos 8 zonas abiertas");

            var truck = GameObject.Find("Camioneta_verde").transform.position;
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0f, 0f, -30f), out var gate, 2f, NavMesh.AllAreas));
            var path = new NavMeshPath();

            foreach (var spot in repair.Spots)
            {
                Vector3 at = spot.transform.position;
                Assert.GreaterOrEqual(Vector3.Distance(at, truck), 20f, $"{spot.name} demasiado cerca de la camioneta");
                Assert.IsTrue(NavMesh.SamplePosition(at, out var dest, 1.2f, NavMesh.AllAreas), $"{spot.name} sin malla de navegación");
                Assert.IsTrue(NavMesh.CalculatePath(gate.position, dest.position, NavMesh.AllAreas, path), $"{spot.name} sin camino");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"{spot.name} no es alcanzable sin llaves");

                foreach (var c in Physics.OverlapBox(at + Vector3.up * 0.45f, new Vector3(0.20f, 0.30f, 0.20f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (c.transform.IsChildOf(spot.transform) || c.transform.IsChildOf(player.transform)) continue;
                    if (c.name.StartsWith("Terreno")) continue;
                    Assert.Fail($"{spot.name}: {c.name} sólido encima");
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheTruckMissionFromStartToFinish()
        {
            yield return OpenGate();
            var repair = Repair;
            Assert.AreSame(repair, SurpriseMission.Active);
            Assert.IsTrue(repair.IsActiveMission);
            yield return Until(() => repair.IsHoodOpen, 2f, "El capó se abre al acabar la introducción");

            var placed = repair.Spots.Where(s => s.Piece != MissionPieceId.None).ToArray();
            Assert.AreEqual(3, placed.Length, "Las tres piezas repartidas");
            Assert.AreEqual(3, placed.Select(s => s.Zone).Distinct().Count(), "En tres zonas distintas");

            yield return TakePiece(MissionPieceId.Battery);
            yield return TakePiece(MissionPieceId.Hose);
            yield return TakePiece(MissionPieceId.Jerrycan);
            Assert.AreEqual(3, repair.PiecesFound);

            // Sin luz, el cargador no funciona.
            yield return StandAtCharger();
            Assert.AreEqual(InteractionResult.NoPower, Charger.ServerTryInteract(LocalClientId));

            // Manguera y bidón sí se montan antes de la luz.
            yield return StandAtTruckFront();
            Assert.AreEqual(MissionPieceId.Hose, repair.NextToMount);
            Assert.AreEqual(InteractionResult.Ok, Mount.ServerTryInteract(LocalClientId));
            yield return Until(() => repair.IsMounted(MissionPieceId.Hose), repair.MountSeconds + 1.5f, "Montar manguera");
            Assert.AreEqual(MissionPieceId.Jerrycan, repair.NextToMount);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(InteractionResult.Ok, Mount.ServerTryInteract(LocalClientId));
            yield return Until(() => repair.IsMounted(MissionPieceId.Jerrycan), repair.MountSeconds + 1.5f, "Echar gasolina");
            Assert.AreEqual(MissionPieceId.None, repair.NextToMount);

            // Recoger las 6 muestras y encender los 3 generadores.
            foreach (var s in Mission.Specimens.Where(s => s.IsWaiting).ToArray())
            {
                Vector3 floor = s.transform.position.y > 0.6f ? s.transform.position + Vector3.down * 0.95f : s.transform.position;
                Assert.IsTrue(NavMesh.SamplePosition(floor, out var hit, 2.2f, NavMesh.AllAreas), s.name);
                yield return TeleportLocal(hit.position + Vector3.up * 0.05f);
                Assert.AreEqual(InteractionResult.Ok, s.ServerTryInteract(LocalClientId), s.name);
                yield return null;
            }
            yield return Until(() => Mission.Stage == MissionStage.ActivateGenerators, 3f, "A los generadores");
            foreach (var g in Mission.GeneratorCandidates.Where(g => g.IsCandidateActive).ToArray())
                g.ServerForcePowered();
            yield return Until(() => Mission.Stage == MissionStage.Surprise, 3f, "Pasa a la misión sorpresa");
            Assert.IsTrue(Mission.IsPowered);

            // Se puede abrir la barrera antes de terminar la camioneta.
            yield return StandAt(Mission.ExtractionConsole);
            Assert.AreEqual(InteractionResult.Ok, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));
            var exit = Object.FindAnyObjectByType<NetworkElevator>();
            yield return Until(() => exit.State == ElevatorState.Open, 30f, "La barrera se abre");
            yield return null;
            Assert.AreEqual(MissionStage.Surprise, Mission.Stage);
            StringAssert.Contains("La barrera ya está abierta.", Mission.Objective);

            // Con todos junto a la camioneta pero sin terminar, no hay cuenta atrás.
            yield return TeleportLocal(exit.transform.position + Vector3.right * 1.4f + Vector3.up * 0.05f);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(Mission.SecondsUntilDoorsClose, 0f, "Sin montar no debe empezar la cuenta atrás");

            // Cargar la batería (25 s reales).
            yield return StandAtCharger();
            Assert.AreEqual(InteractionResult.Ok, Charger.ServerTryInteract(LocalClientId));
            Assert.AreEqual(TruckChargeState.Charging, repair.ChargeState);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(InteractionResult.Busy, Charger.ServerTryInteract(LocalClientId));
            yield return Until(() => repair.ChargeProgress >= 1f, repair.ChargeSeconds + 3f, "Batería cargada");
            Assert.AreEqual(InteractionResult.Ok, Charger.ServerTryInteract(LocalClientId));
            Assert.AreEqual(TruckChargeState.Charged, repair.ChargeState);

            // Montar la batería, se cierra el capó, se encienden los faros y se sale.
            yield return StandAtTruckFront();
            Assert.AreEqual(MissionPieceId.Battery, repair.NextToMount);
            Assert.AreEqual(InteractionResult.Ok, Mount.ServerTryInteract(LocalClientId));
            yield return Until(() => repair.IsComplete, repair.MountSeconds + 1.5f, "Batería montada");
            Assert.IsTrue(repair.HeadlightsOn);
            Assert.IsFalse(repair.IsHoodOpen);
            yield return Until(() => Mission.Stage == MissionStage.Gather, 3f, "Ya se puede salir");
            yield return TeleportLocal(exit.transform.position + Vector3.right * 1.4f + Vector3.up * 0.05f);
            yield return Until(() => Mission.Stage == MissionStage.Completed, 12f, "Extracción completada");
        }

        [UnityTest]
        public IEnumerator LettingGoOrBeingDownedStartsTheMountOver()
        {
            yield return OpenGate();
            yield return TakePiece(MissionPieceId.Hose);
            yield return StandAtTruckFront();

            Assert.AreEqual(InteractionResult.Ok, Mount.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(1.5f);
            Assert.That(Mount.HoldProgressOf(LocalClientId), Is.InRange(0.2f, 0.85f));
            Mount.ServerRelease(LocalClientId);
            yield return Frames(2);
            Assert.Zero(Mount.HoldProgressOf(LocalClientId), "Al soltar vuelve a cero");
            Assert.IsFalse(Repair.IsMounted(MissionPieceId.Hose), "No se pierde ni se monta");

            Assert.AreEqual(InteractionResult.Ok, Mount.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(1.5f);
            Assert.That(Mount.HoldProgressOf(LocalClientId), Is.InRange(0.2f, 0.85f));
            Assert.IsTrue(player.GetComponent<PlayerVitals>().ServerHit(Mount.transform.position));
            yield return Frames(2);
            Assert.Zero(Mount.HoldProgressOf(LocalClientId), "Al caer vuelve a cero");
            Assert.IsFalse(Repair.IsMounted(MissionPieceId.Hose));
        }

        [UnityTest]
        public IEnumerator TwoPlayersCannotMountAtOnce()
        {
            yield return OpenGate();
            yield return TakePiece(MissionPieceId.Hose);
            yield return StandAtTruckFront();

            Assert.AreEqual(InteractionResult.Ok, Mount.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(0.6f); // ya pasado el enfriamiento
            Assert.AreEqual(InteractionResult.Busy, Mount.ServerCanMount(99UL));
            Mount.ServerRelease(LocalClientId);
        }

        [UnityTest]
        public IEnumerator PhotosOfTheTruckAndCharger()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            yield return OpenGate();
            var repair = Repair;
            yield return Until(() => repair.IsHoodOpen, 2f, "Capó abierto");
            for (int i = 0; i < 60; i++) yield return null; // deja abrir el capó entero

            var truck = GameObject.Find("Camioneta_verde").transform;
            Assert.IsFalse(repair.HeadlightsOn, "Sin montar, los faros deben estar apagados");
            Assert.IsFalse(repair.Headlights.Any(h => h != null && h.activeInHierarchy), "Los objetos de los faros deben seguir inactivos sin montar");
            Vector3 frontEye = truck.TransformPoint(new Vector3(-1.8f, 1.85f, 4.4f));
            Vector3 frontLook = truck.TransformPoint(new Vector3(0f, 0.9f, 1.4f));
            Directory.CreateDirectory("BuildLogs/Sorpresa");
            Shoot("BuildLogs/Sorpresa/camioneta_abierta_sin_montar.png", frontEye, Quaternion.LookRotation(frontLook - frontEye), flashlight: true);

            // Cargador con batería puesta.
            repair.ServerTakePiece(MissionPieceId.Battery);
            repair.ServerSetWorldState(isPowered: true, isBarrierOpen: false);
            Assert.IsTrue(repair.ServerBeginCharge());
            yield return Frames(6);
            Vector3 chargerPos = Charger.transform.position;
            Vector3 chargerEye = chargerPos + new Vector3(0.18f, 0.36f, -0.78f);
            Vector3 chargerLook = chargerPos + new Vector3(0.14f, 0.12f, 0f);
            Shoot("BuildLogs/Sorpresa/cargador_con_bateria.png", chargerEye, Quaternion.LookRotation(chargerLook - chargerEye), flashlight: true, fov: 50f, flashScale: 0.25f);

            // Camioneta montada, capó cerrado y faros encendidos.
            repair.ServerForceComplete();
            for (int i = 0; i < 10; i++) yield return null;
            Shoot("BuildLogs/Sorpresa/camioneta_montada.png", frontEye, Quaternion.LookRotation(frontLook - frontEye), flashlight: false);
        }

        internal static void Shoot(string file, Vector3 eye, Quaternion look, bool flashlight, float fov = 65f, float flashScale = 1f)
        {
            var go = new GameObject("Camara_Sorpresa");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
            go.transform.SetPositionAndRotation(eye, look);
            if (flashlight)
            {
                var lamp = new GameObject("Linterna").AddComponent<Light>();
                lamp.transform.SetParent(go.transform, false);
                lamp.transform.localPosition = new Vector3(0.15f, -0.15f, 0.15f);
                lamp.type = LightType.Spot;
                lamp.spotAngle = 62f;
                lamp.innerSpotAngle = 22f;
                lamp.range = 20f;
                float near = Physics.Raycast(eye, look * Vector3.forward, out var wall, 5f) ? wall.distance : 5f;
                lamp.intensity = 100f * flashScale * Mathf.Clamp(near * near / 25f, 0.08f, 1f);
                lamp.shadows = LightShadows.Soft;
            }
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(go);
            rt.Release();
        }
    }
}
