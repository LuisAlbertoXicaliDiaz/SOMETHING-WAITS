using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El mapa del bosque: la misión de las seis muestras de principio a fin y capturas para mirarlo.</summary>
    public class ForestTests : HostSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override bool ScatterEnabled => true;

        private static LabMission Mission => LabMission.Instance;

        private IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            for (float t = 0f; t < seconds && !condition(); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(condition(), what);
        }

        [UnityTest]
        public IEnumerator SixSamplesBringTheLightBackAndOpenTheWayOut()
        {
            Assert.AreEqual(MatchMap.Bosque, MatchMaps.Current);
            Assert.IsTrue(Mission.LayoutValid, Mission.LayoutErrorMessage);
            var here = Mission.Specimens.Where(s => s.IsWaiting).ToArray();
            Assert.AreEqual(SpecimenHunt.Required, here.Length);
            Assert.AreEqual(SpecimenHunt.Required, here.Select(s => s.Area).Distinct().Count());
            Assert.IsFalse(Mission.IsPowered);

            Mission.EntryConsole.GetType();
            yield return TeleportLocal(new Vector3(4.6f, 0.05f, -36.5f));
            Assert.AreEqual(InteractionResult.Ok, Mission.EntryConsole.ServerTryInteract(LocalClientId));
            yield return Until(() => Mission.Stage == MissionStage.CollectSpecimens, 3f, "Al abrir la verja empieza la búsqueda");
            foreach (var s in here)
            {
                Assert.AreEqual(MissionStage.CollectSpecimens, Mission.Stage);
                Assert.IsTrue(NavMesh.SamplePosition(Floor(s.transform.position), out var stand, 2.2f, NavMesh.AllAreas), $"Se llega a {s.name}");
                yield return TeleportLocal(stand.position + Vector3.up * 0.05f);
                Assert.AreEqual(InteractionResult.Ok, s.ServerTryInteract(LocalClientId), s.name);
                yield return null;
                Assert.IsFalse(s.IsAvailable);
            }
            yield return Until(() => Mission.Stage == MissionStage.ActivateGenerators, 3f, "Con las seis, a los generadores");
            Assert.AreNotEqual(InteractionResult.Ok, Mission.ExtractionConsole.ServerTryInteract(LocalClientId), "Sin corriente la barrera no se mueve");
            var machines = Mission.GeneratorCandidates.Where(g => g.IsCandidateActive).ToArray();
            Assert.AreEqual(3, machines.Length);
            int noises = 0;
            void Listen(Stimulus s) { if (s.Type == StimulusType.Machinery) noises++; }
            StimulusService.Emitted += Listen;
            try
            {
                foreach (var g in machines)
                {
                    yield return StandAt(g);
                    Assert.AreEqual(InteractionResult.Ok, g.ServerTryInteract(LocalClientId), g.name);
                    Assert.IsTrue(g.IsLoud, "Se le oye desde el primer tirón");
                }
                int first = noises;
                yield return Until(() => Mission.Stage == MissionStage.ActivateExtraction, 12f, "Con los tres en marcha, a la barrera");
                Assert.GreaterOrEqual(first, machines.Length, "Arrancarlo hace ruido");
                yield return Until(() => noises >= first + machines.Length, 12f, "Y sigue llamando a las criaturas un rato");
            }
            finally { StimulusService.Emitted -= Listen; }
            Assert.IsTrue(Mission.IsPowered);

            yield return StandAt(Mission.ExtractionConsole);
            Assert.AreEqual(InteractionResult.Ok, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));
            yield return Until(() => Mission.Stage == MissionStage.WaitForElevator, 3f, "La barrera se está levantando");
            var exit = Object.FindAnyObjectByType<NetworkElevator>();
            Assert.IsTrue(exit.ByRoad);
            var boom = exit.transform.Find("Barrera/Pluma");
            Quaternion down = boom.localRotation;
            yield return Until(() => exit.State == ElevatorState.Open, 30f, "La barrera termina de abrirse");
            Assert.Greater(Quaternion.Angle(down, boom.localRotation), 60f, "Deja paso a la camioneta");
        }

        /// <summary>De pie delante de lo que haya que usar, a la distancia de la mano y sin nada en medio.</summary>
        private IEnumerator StandAt(NetworkInteractable thing)
        {
            Vector3 target = thing.transform.position, front = thing is NetworkGenerator ? -thing.transform.forward : thing.transform.forward;
            Vector3 best = default;
            bool found = false;
            for (int i = 0; i < 12 && !found; i++)
            {
                Vector3 want = target + Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * 15f * i, 0f) * front * 1.25f;
                found = NavMesh.SamplePosition(want, out var stand, 0.9f, NavMesh.AllAreas) && Vector3.Distance(stand.position, target) < 2.1f;
                best = stand.position;
            }
            Assert.IsTrue(found, $"Se llega a {thing.name}");
            yield return TeleportLocal(best + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.6f); // la espera entre usos
        }

        [UnityTest]
        public IEnumerator EveryGeneratorCanBeReachedOnFoot()
        {
            Assert.GreaterOrEqual(Mission.GeneratorCandidates.Length, 6);
            var gate = new NavMeshPath();
            yield return TeleportLocal(new Vector3(4.6f, 0.05f, -36.5f));
            Assert.AreEqual(InteractionResult.Ok, Mission.EntryConsole.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(3f); // la verja termina de abrirse
            foreach (var g in Mission.GeneratorCandidates)
            {
                yield return StandAt(g);
                Assert.IsTrue(NavMesh.SamplePosition(player.transform.position, out var from, 1f, NavMesh.AllAreas), g.name);
                Assert.IsTrue(NavMesh.SamplePosition(Mission.ExtractionConsole.transform.position + Vector3.forward * 0.5f, out var to, 2f, NavMesh.AllAreas));
                Assert.IsTrue(NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, gate), g.name);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, gate.status, $"De {g.name} a la barrera");
            }
        }

        [UnityTest]
        public IEnumerator PhotosOfTheGeneratorsAndTheWayOut()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            yield return Frames(5);
            foreach (var g in Mission.GeneratorCandidates)
            {
                Vector3 eye = g.transform.TransformPoint(new Vector3(-1.5f, 1.6f, -2.9f));
                Shoot("bosque_" + g.name, eye, Quaternion.LookRotation(g.transform.position + Vector3.up * 0.65f - eye), flashlight: true);
            }
            var exit = Object.FindAnyObjectByType<NetworkElevator>();
            foreach (var (name, from, at) in new (string, Vector3, Vector3)[]
            {
                ("salida_camioneta", new(1.6f, 1.6f, -37.6f), new(-2.6f, 0.8f, -43.5f)), ("salida_barrera", new(-0.4f, 1.6f, -40.6f), new(0.6f, 0.9f, -46.75f)), ("salida_consola", new(1.2f, 1.6f, -41.8f), new(2.95f, 1.0f, -44.0f)),
                ("teleferico_tapiado", new(-20.2f, 1.6f, 34.6f), new(-21f, 1.3f, 38f)), ("lago_orilla", new(-3.6f, 1.6f, 25.6f), new(-8f, 0f, 33f)), ("lago_valla", new(-8f, 1.0f, 34f), new(-8f, 0.6f, 42f)),
            })
                Shoot("bosque_" + name, from, Quaternion.LookRotation(at - from), flashlight: true);
            yield return null;
        }

        /// <summary>La colonia del oeste: cada cabaña, por dentro y por fuera, y sus senderos.</summary>
        [UnityTest]
        public IEnumerator PhotosOfTheWesternCabins()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            foreach (var s in Mission.Specimens) s.ServerSetPresent(true);
            yield return Frames(10);
            foreach (var (name, eye, yaw, pitch) in new (string, Vector3, float, float)[]
            {
                ("01_cruce", new(-41.8f, 1.6f, -1.8f), -80f, 0f), ("02_cabana4_fuera", new(-45.2f, 1.6f, -2.4f), -66f, 0f), ("03_cabana4", new(-49.7f, 1.6f, -0.3f), -78f, 9f), ("04_cabana4_mesa", new(-53.6f, 1.6f, 0.6f), 128f, 10f),
                ("05_cabana5_fuera", new(-60.2f, 1.6f, 1.6f), -32f, 0f), ("06_cabana5", new(-62.7f, 1.6f, 6.7f), 0f, 10f), ("07_cabana5_oeste", new(-60.6f, 1.6f, 8.2f), -80f, 8f),
                ("08_cabana6_fuera", new(-57.6f, 1.6f, 14.4f), -30f, -2f), ("09_cabana6_sala", new(-61f, 1.6f, 20.6f), 22f, 8f), ("10_cabana6_sala_oeste", new(-58.4f, 1.6f, 22.6f), 262f, 8f), ("11_cabana6_dormitorio", new(-59f, 1.6f, 24.2f), -62f, 10f),
                ("12_cabana7_fuera", new(-50.8f, 1.6f, 25.4f), -26f, 0f), ("13_cabana7", new(-53f, 1.6f, 30.1f), 8f, 6f), ("14_cabana7_oeste", new(-51.4f, 1.6f, 31.2f), -70f, 8f),
                ("15_cabana8_fuera", new(-51.2f, 1.6f, -14.6f), 236f, 0f), ("16_cabana8", new(-55.7f, 1.6f, -18f), 270f, 9f), ("17_cabana8_norte", new(-57.6f, 1.6f, -19.4f), 350f, 6f),
                ("18_hoguera", new(-57.4f, 1.9f, 6.4f), 31f, 14f), ("19_mesa", new(-58.4f, 1.7f, 16.9f), 204f, 14f), ("19b_generador", new(-53.6f, 1.6f, 22.6f), 302f, 8f), ("19c_cabana8_ropero", new(-56.6f, 1.6f, -17.4f), 176f, 4f), ("20_senda_oeste", new(-68.6f, 1.6f, 7.4f), 0f, 0f), ("21_senda_sur", new(-51.4f, 1.6f, -10.4f), 200f, 0f), ("22_plano", new(-49.8f, 1.6f, 12.9f), 14f, 2f),
            })
                Shoot("colonia_" + name, eye, Quaternion.Euler(pitch, yaw, 0f), flashlight: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EverySampleSpotCanBeReachedByHand()
        {
            foreach (var s in Mission.Specimens)
            {
                Assert.IsTrue(NavMesh.SamplePosition(Floor(s.transform.position), out var stand, 2.2f, NavMesh.AllAreas), s.name);
                Vector3 eye = stand.position + Vector3.up * 1.6f, to = s.transform.position + Vector3.up * 0.2f - eye;
                Assert.Less(to.magnitude, 2.5f, s.name);
                foreach (var hit in Physics.RaycastAll(eye, to, to.magnitude - 0.12f, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(s.transform) && !hit.collider.transform.IsChildOf(player.transform)) Assert.Fail($"{s.name}: {hit.collider.name} tapa la mano");
            }
            yield return null;
        }

        private IEnumerator Do(ErrandPoint p)
        {
            Assert.IsTrue(NavMesh.SamplePosition(p.transform.position + p.transform.forward * 0.8f, out var stand, 1.2f, NavMesh.AllAreas), $"Se llega a {p.name}");
            Vector3 eye = stand.position + Vector3.up * 1.6f, hand = p.transform.position + p.transform.forward * 0.3f + Vector3.up * 1.4f;
            foreach (var hit in Physics.RaycastAll(eye, hand - eye, (hand - eye).magnitude - 0.1f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(p.transform) && !hit.collider.transform.IsChildOf(player.transform)) Assert.Fail($"{p.name}: {hit.collider.name} tapa la mano");
            yield return TeleportLocal(stand.position + Vector3.up * 0.05f);
            yield return new WaitForSeconds(0.6f); // la espera entre usos
            Assert.AreEqual(InteractionResult.Ok, p.ServerTryInteract(LocalClientId), p.name);
            yield return Frames(2);
        }

        /// <summary>El suelo de debajo: encima de las mesas también hay navegación, y ahí no se está de pie.</summary>
        private static Vector3 Floor(Vector3 at) => at.y > 0.6f ? at + Vector3.down * 0.95f : at;

        private static NetworkErrand Errand(string name) => NetworkErrand.All.Single(e => e.name == name);

        [UnityTest]
        public IEnumerator TheRoundAndTheLakeOpenTheirBoxes()
        {
            Assert.AreEqual(4, NetworkErrand.All.Count);
            var lake = Object.FindObjectsByType<LakeLight>(FindObjectsInactive.Include).Single();
            foreach (var name in new[] { "Encargo_1_Ronda", "Encargo_3_Lago" })
            {
                var errand = Errand(name);
                Assert.IsFalse(errand.IsComplete, name);
                Assert.IsTrue(errand.Reward.IsLocked, "Cerrado hasta acabar");
                foreach (var p in errand.Points.Reverse()) // da igual el orden
                {
                    yield return Do(p);
                    Assert.IsTrue(p.IsDone, p.name);
                    Assert.IsFalse(p.IsAvailable);
                }
                Assert.IsTrue(errand.IsComplete);
                Assert.IsFalse(errand.Reward.IsLocked);
                Assert.AreEqual(3, Object.FindObjectsByType<Inventory.NetworkPickup>().Count(p => p.name.Contains(errand.Reward.name)));
                Vector3 front = errand.Reward.transform.position + errand.Reward.transform.forward * -0.9f, back = errand.Reward.transform.position + errand.Reward.transform.forward * 0.9f;
                Assert.IsTrue(NavMesh.SamplePosition(front, out var stand, 0.6f, NavMesh.AllAreas) || NavMesh.SamplePosition(back, out stand, 0.6f, NavMesh.AllAreas), errand.Reward.name);
                yield return TeleportLocal(stand.position + Vector3.up * 0.05f);
                Assert.AreEqual(InteractionResult.Ok, errand.Reward.ServerTryInteract(LocalClientId), "Se abre a mano");
            }
            Assert.IsTrue(lake.gameObject.activeSelf, "Algo se mueve en el lago");
        }

        [UnityTest]
        public IEnumerator TheAntennaLineWantsItsOrderAndNamesThePlaces()
        {
            yield return TeleportLocal(new Vector3(4.6f, 0.05f, -36.5f));
            Mission.EntryConsole.ServerTryInteract(LocalClientId);
            yield return Until(() => Mission.Stage == MissionStage.CollectSpecimens, 3f, "Empieza la búsqueda");
            var line = Errand("Encargo_2_Linea");
            yield return Do(line.Points[0]);
            Assert.AreEqual(1, line.Done);
            yield return Do(line.Points[2]);
            Assert.AreEqual(0, line.Done, "A destiempo salta entera");
            StringAssert.Contains("faltan", Mission.Objective);
            foreach (var p in line.Points) yield return Do(p);
            Assert.IsTrue(Mission.SignalFound);
            StringAssert.Contains("la antena las oye en", Mission.Objective);
            foreach (var s in Mission.Specimens.Where(s => s.IsWaiting)) StringAssert.Contains(s.Place, Mission.Objective);
        }

        /// <summary>De la carretera a cada muestra y a cada punto de encargo andando: nada invisible ni ninguna rama cierra el paso.</summary>
        [UnityTest]
        public IEnumerator EveryPlaceCanBeWalkedTo()
        {
            NavMesh.SamplePosition(new Vector3(0f, 0f, -30f), out var from, 2f, NavMesh.AllAreas);
            var bad = new System.Collections.Generic.SortedSet<string>();
            var goals = Mission.Specimens.Where(s => !s.Locked).Select(s => (s.name, at: s.transform.position)).Concat(NetworkErrand.All.SelectMany(e => e.Points).Select(p => (p.name, at: p.transform.position + p.transform.forward * 0.8f)));
            foreach (var (name, at) in goals)
            {
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(Floor(at), out var to, 2.2f, NavMesh.AllAreas) || !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) { bad.Add($"{name}: sin camino, se corta en {(path.corners.Length > 0 ? path.corners[^1] : Vector3.zero)} hacia {to.position}; cerradas: {string.Join(", ", Object.FindObjectsByType<NetworkDoor>().Where(d => d.IsLocked).Select(d => d.name))}"); continue; }
                for (int i = 1; i < path.corners.Length; i++)
                    for (float d = 0f, l = Vector3.Distance(path.corners[i - 1], path.corners[i]); d < l; d += 0.3f)
                    {
                        Vector3 p = Vector3.Lerp(path.corners[i - 1], path.corners[i], d / l);
                        if (NavMesh.SamplePosition(p, out var ground, 2.5f, NavMesh.AllAreas)) p.y = ground.position.y;
                        foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.7f, p + Vector3.up * 1.55f, 0.2f, ~0, QueryTriggerInteraction.Ignore))
                            if (c.transform.root.name != name && c.name != name && !c.name.StartsWith("Terreno") && c.GetComponentInParent<NetworkDoor>() == null && c.GetComponentInParent<Unity.Netcode.NetworkObject>()?.IsPlayerObject != true && c.GetComponentInParent<CharacterController>() == null && c.GetComponentInParent<NavMeshAgent>() == null
                                && !(c.name == "Torre_Estructura" && !Physics.OverlapCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 0.95f, 0.2f, ~0, QueryTriggerInteraction.Ignore).Contains(c))) // bajo las aspas de la torre se pasa agachado
                                bad.Add($"{name}: {c.name} en ({p.x:0.0}, {p.z:0.0})");
                    }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad.Take(30)));
            yield return null;
        }

        private static readonly (float at, string name)[] EscapeShots = { (3.0f, "no_arranca"), (7.6f, "verja"), (10.1f, "barrera"), (13.0f, "persecucion"), (16.8f, "porton"), (20.8f, "se_queda"), (25.0f, "calma"), (32.6f, "ojos") };

        [UnityTest]
        public IEnumerator PhotosOfTheEscape()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            var seq = EscapeSequence.Instance;
            Assert.IsNotNull(seq, "El bosque también tiene final");
            var view = Object.FindAnyObjectByType<EscapeCamera>(FindObjectsInactive.Include);
            seq.ServerPlay(new[] { LocalClientId }, totalPlayersOverride: 1);
            yield return Frames(3);
            try
            {
                foreach (var (at, name) in EscapeShots)
                {
                    for (float t = at - 1f; t < at; t += Time.deltaTime) { EscapeCamera.PreviewTime = t; yield return null; }
                    yield return null;
                    var cam = view.Camera;
                    Shoot("bosque_huida_" + name, cam.transform.position, cam.transform.rotation, flashlight: false, fov: cam.fieldOfView);
                }
            }
            finally { EscapeCamera.PreviewTime = null; }
        }

        /// <summary>Lo que ve la cámara de la cinemática, ya con todas las posturas puestas.</summary>
        private static IEnumerator Frame(EscapeCamera view, RenderTexture rt, string file, System.Action aim = null)
        {
            var late = view.Camera.gameObject.AddComponent<RenderAfterPoses>();
            late.Shot = () =>
            {
                aim?.Invoke();
                view.Camera.targetTexture = rt;
                view.Camera.Render();
                view.Camera.targetTexture = null;
                RenderTexture.active = rt;
                var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(file, shot.EncodeToPNG());
                Object.Destroy(shot);
            };
            yield return null;
            yield return null;
            Object.Destroy(late);
        }

        /// <summary>Cada criatura en los momentos en que se la ve: viene por la verja, corre al lado, golpea el portón y se queda atrás.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator EveryCreatureChasesTheTruck()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            var seq = EscapeSequence.Instance;
            var view = Object.FindAnyObjectByType<EscapeCamera>(FindObjectsInactive.Include);
            var film = Object.FindAnyObjectByType<ForestEscapeFilm>(FindObjectsInactive.Include);
            EscapeCamera.PreviewPlayerCount = 3;
            Directory.CreateDirectory("BuildLogs/Captures/final_criaturas");
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                for (byte i = 0; i < MatchSetup.CountIn(MatchMap.Bosque); i++)
                {
                    EscapeCamera.PreviewTime = 0f;
                    seq.ServerPlay(new[] { LocalClientId }, forcedCreatureIndex: i, totalPlayersOverride: 3);
                    yield return Frames(3);
                    foreach (float at in new[] { 7.9f, 13.2f, 15.4f, 21.6f })
                    {
                        for (float t = at - 0.5f; t < at; t += Mathf.Min(Time.deltaTime, 0.05f)) { EscapeCamera.PreviewTime = t; yield return null; }
                        Assert.IsTrue(film.Creature.gameObject.activeInHierarchy, $"{i} en {at}");
                        yield return Frame(view, rt, $"BuildLogs/Captures/final_criaturas/{i}_{at:00.0}.png");
                    }
                    seq.ServerResetForTests();
                    yield return Frames(3);
                }
            }
            finally
            {
                EscapeCamera.PreviewTime = null;
                EscapeCamera.PreviewPlayerCount = null;
                rt.Release();
            }
        }

        /// <summary>
        /// Usuario, 2026-12-26: «el personaje no agarra el volante y se ve antinatural», y el sombrero salía por el techo. Con cada personaje:
        /// las dos palmas en el aro, la cabeza (y lo que lleve en ella) dentro de la cabina, y fotos de cerca para mirarlo.
        /// </summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator EveryoneCanDriveTheTruck()
        {
            var seq = EscapeSequence.Instance;
            var view = Object.FindAnyObjectByType<EscapeCamera>(FindObjectsInactive.Include);
            var film = Object.FindAnyObjectByType<ForestEscapeFilm>(FindObjectsInactive.Include);
            typeof(EscapeSequence).GetField("duration", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(seq, 3600f);
            EscapeCamera.PreviewPlayerCount = 3; // al volante, en la batea y de copiloto
            var wrong = new System.Collections.Generic.List<string>();
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var lamp = new GameObject("Luz_Foto").AddComponent<Light>(); // la cabina va a oscuras: así se ven las manos
            lamp.intensity = 1.6f;
            lamp.range = 5f;
            lamp.enabled = false;
            try
            {
                for (int look = 0; look < PlayerAppearance.Count; look++)
                {
                    player.GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)look);
                    yield return Frames(3);
                    EscapeCamera.PreviewTime = 0f;
                    seq.ServerPlay(new[] { LocalClientId }, forcedCreatureIndex: 0, totalPlayersOverride: 3);
                    yield return Frames(3);
                    foreach (float at in new[] { 15.7f, 24f })
                    {
                        for (float t = at - 0.3f; t < at; t += Mathf.Min(Time.deltaTime, 0.05f)) { EscapeCamera.PreviewTime = t; yield return null; }
                        yield return Frames(2);
                        var truck = film.Truck;
                        foreach (int seat in new[] { 0, 2 })
                        {
                            var body = film.Seats[seat];
                            float top = body.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.gameObject.activeInHierarchy).Max(r => Top(r, truck));
                            string who = $"{(PlayerLook)look} asiento {seat} en {at}: ";
                            Debug.Log($"[Conductor] {who}coronilla {top:0.000}");
                            if (top > ForestEscapeFilm.CabRoof) wrong.Add(who + $"la cabeza llega a {top:0.000}");
                            if (seat != 0) continue;
                            for (int s = 0; s < 2; s++)
                            {
                                string side = s == 0 ? "Left" : "Right";
                                Vector3 Bone(string n) => body.GetComponentsInChildren<Transform>().First(b => b.name == "SW_" + side + n).position;
                                Vector3 palm = truck.InverseTransformPoint((Bone("Hand") + Bone("Fingers1") * 2f) / 3f), tip = truck.InverseTransformPoint(Bone("Fingers3"));
                                float palmOff = ForestEscapeFilm.ToWheel(palm), tipOff = ForestEscapeFilm.ToWheel(tip);
                                Debug.Log($"[Conductor] {who}{side} palma {palmOff:0.000} dedos {tipOff:0.000}");
                                if (palmOff > 0.055f || tipOff > 0.05f) wrong.Add(who + $"mano {side} a {palmOff:0.000} (dedos {tipOff:0.000}) del aro");
                            }
                        }
                        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) continue;
                        foreach (var (name, eye, to) in new[] { ("frente", new Vector3(-0.75f, 1.62f, 1.75f), new Vector3(-0.30f, 1.28f, 0f)), ("dentro", new Vector3(0.62f, 1.52f, 0.52f), new Vector3(-0.38f, 1.20f, 0.10f)) })
                            if (at > 20f || look == 6)
                                yield return Frame(view, rt, $"BuildLogs/Captures/conductor_{look}_{at:00}_{name}.png", () =>
                                {
                                    view.Camera.transform.SetPositionAndRotation(truck.TransformPoint(eye), Quaternion.LookRotation(truck.TransformDirection(to - eye)));
                                    view.Camera.fieldOfView = name == "dentro" ? 74f : 40f;
                                    lamp.transform.position = truck.TransformPoint(Vector3.Lerp(eye, to, 0.25f) + Vector3.up * 0.1f);
                                    lamp.enabled = true;
                                });
                    }
                    seq.ServerResetForTests();
                    yield return Frames(3);
                }
            }
            finally
            {
                EscapeCamera.PreviewTime = null;
                EscapeCamera.PreviewPlayerCount = null;
                rt.Release();
                Object.Destroy(lamp.gameObject);
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));

            static float Top(SkinnedMeshRenderer skin, Transform truck)
            {
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                float top = baked.vertices.Select(v => truck.InverseTransformPoint(skin.transform.TransformPoint(v)).y).DefaultIfEmpty(0f).Max();
                Object.Destroy(baked);
                return top;
            }
        }

        private static int Number(string variable, int fallback) => int.TryParse(System.Environment.GetEnvironmentVariable(variable), out int n) ? n : fallback;

        /// <summary>La cinemática final entera, un fotograma cada 0,7 s con la cámara de verdad, para mirarla en una hoja.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator FilmstripOfTheEscape()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            var seq = EscapeSequence.Instance;
            var view = Object.FindAnyObjectByType<EscapeCamera>(FindObjectsInactive.Include);
            int crew = Number("SW_FILM_PLAYERS", 4), beast = Number("SW_FILM_CREATURE", 0);
            EscapeCamera.PreviewPlayerCount = crew;
            typeof(EscapeSequence).GetField("duration", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(seq, 3600f); // aquí el tiempo lo marca la prueba, más despacio
            seq.ServerPlay(new[] { LocalClientId }, forcedCreatureIndex: (byte)beast, totalPlayersOverride: crew);
            yield return Frames(3);
            Directory.CreateDirectory("BuildLogs/Captures/final");
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                float t = 0f;
                for (float at = 0.35f; at < 34f; at += 0.7f)
                {
                    for (; t < at; t += Mathf.Min(Time.deltaTime, 0.05f)) { EscapeCamera.PreviewTime = t; yield return null; }
                    yield return Frame(view, rt, $"BuildLogs/Captures/final/{at:00.00}.png");
                }
            }
            finally
            {
                EscapeCamera.PreviewTime = null;
                EscapeCamera.PreviewPlayerCount = null;
                rt.Release();
            }
        }

        /// <summary>La cinemática de inicio, con la cámara de verdad: tres fotos por plano y el cruce de la carretera.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator PhotosOfTheIntro()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            var intro = Object.FindAnyObjectByType<IntroSequence>();
            var camera = intro.GetComponent<IntroCamera>();
            camera.enabled = false; // la coloca la prueba
            float fog = RenderSettings.fogDensity;
            Assert.AreEqual(intro.Duration, IntroCamera.Shots[^1].End, 0.5f);
            var times = IntroCamera.Shots.SelectMany((s, i) => new[] { (i, 0.1f), (i, 0.55f), (i, 0.95f) }.Select(p => ($"{p.i + 1}_{s.Name}_{(int)(p.Item2 * 100):00}", Mathf.Lerp(s.Start, s.End, p.Item2))))
                .Append(("7_cruza", IntroCamera.GlimpseFrom + 1.2f)).Append(("8_mira", IntroCamera.GlimpseBolt - 0.1f)).Append(("9_huye", IntroCamera.GlimpseTo - 0.25f)).ToArray();
            yield return new WaitForSeconds(2f); // que las hogueras tengan ya su humo
            foreach (var (name, at) in times)
            {
                for (int k = 6; k >= 0; k--) { camera.ApplyPose(at - k * 0.02f, intro.Duration); yield return null; }
                var cam = camera.transform.Find("IntroCamera").GetComponent<Camera>(); // hay otra, la del final
                Shoot("bosque_intro_" + name, cam.transform.position, cam.transform.rotation, flashlight: false, fov: cam.fieldOfView);
            }
            camera.enabled = true;
            yield return Frames(2);
            Assert.AreEqual(fog, RenderSettings.fogDensity, 1e-4f, "La niebla del mapa vuelve a su sitio");
        }

        /// <summary>Las bocas del búnker, llanas: la tierra no se mete por delante de las puertas.</summary>
        [UnityTest]
        public IEnumerator TheBunkerDoorsStandOnLevelGround()
        {
            yield return Frames(5);
            foreach (var (from, to, side) in new[] { (new Vector3(36.4f, 2f, 21.4f), new Vector3(36.4f, 2f, 23.7f), Vector3.right), (new Vector3(23.4f, 2f, 29.5f), new Vector3(25.7f, 2f, 29.5f), Vector3.forward) })
                for (float t = 0f; t <= 1f; t += 0.125f)
                    foreach (float s in new[] { -0.85f, -0.4f, 0f, 0.4f, 0.85f })
                    {
                        Vector3 at = Vector3.Lerp(from, to, t) + side * s;
                        float highest = Physics.RaycastAll(at, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider.name.StartsWith("Terreno")).Select(h => h.point.y).DefaultIfEmpty(-1f).Max();
                        Assert.That(highest, Is.InRange(-0.1f, 0.05f), $"Suelo en {at}");
                    }
        }

        private static readonly (string name, Vector3 eye, float yaw, float pitch)[] Views =
        {
            ("01_verja", new(1.6f, 1.6f, -41.5f), -8f, 0f), ("02_carretera", new(1.2f, 1.6f, -30f), 0f, -3f), ("03_cruce", new(1.5f, 1.6f, -23.5f), 20f, 0f), ("04_estacion", new(1.0f, 1.6f, -15f), -4f, -4f),
            ("05_vestibulo", new(2.4f, 1.6f, -5.2f), -28f, 4f), ("06_laboratorio", new(-4.8f, 1.6f, -0.6f), 240f, 8f), ("07_pasillo", new(-12.2f, 1.6f, 2.2f), 90f, 2f), ("08_enfermeria", new(-6f, 1.6f, 4.2f), -50f, 6f),
            ("09_archivo", new(-0.4f, 1.6f, 4f), 10f, 8f), ("10_direccion", new(5f, 1.6f, 4.4f), 60f, 6f), ("11_control", new(4.8f, 1.6f, -0.6f), 125f, 6f),
            ("12_comedor_fuera", new(-13.5f, 1.6f, -8.4f), 262f, -2f), ("13_comedor", new(-22.8f, 1.6f, -10.4f), 262f, 4f), ("14_cocina", new(-31.6f, 1.6f, -9.8f), 225f, 6f), ("15_camara", new(-33.4f, 1.6f, -8.4f), 10f, 4f),
            ("16_acampada", new(-19.6f, 1.6f, -24.4f), 245f, 8f), ("17_cabanas", new(-25.6f, 1.6f, 7f), -60f, 0f), ("18_cabana1", new(-35.6f, 1.6f, 6.8f), 262f, 8f), ("19_cabana2", new(-36f, 1.6f, 17.2f), 5f, 8f),
            ("20_cabana3", new(-23f, 1.6f, 17.8f), 12f, 8f), ("21_guarda", new(-37.4f, 1.6f, 30.8f), 15f, 8f), ("22_lago", new(-10.4f, 1.6f, 26.4f), 40f, 2f), ("23_botes", new(-5.5f, 1.6f, 20f), 0f, 6f),
            ("24_muelle", new(-5.5f, 1.6f, 26.4f), 5f, 4f), ("25_teleferico_fuera", new(-20.6f, 1.6f, 25.5f), 0f, -4f), ("26_teleferico", new(-17f, 1.6f, 31.8f), -40f, 4f), ("27_antena", new(23.5f, 1.6f, 13f), 112f, -14f),
            ("28_transmision", new(28f, 1.6f, 2.9f), 190f, 8f), ("29_garaje_fuera", new(14f, 1.6f, -19.5f), 128f, 0f), ("30_garaje", new(19.8f, 1.6f, -25.6f), 78f, 4f), ("31_calderas", new(30.8f, 1.6f, -19f), 135f, 4f),
            ("32_bunker_fuera", new(37.6f, 1.6f, 16.5f), -8f, 0f), ("33_bunker_pasillo", new(26.8f, 1.6f, 29.5f), 90f, 2f), ("34_bunker_sala", new(34f, 1.6f, 31.6f), 40f, 6f), ("35_senda_norte", new(10f, 1.6f, 16f), 70f, -2f),
            ("36_senda_oeste", new(-14f, 1.6f, -24f), -75f, 0f), ("37_menu", new(-10.6f, 1.8f, 26.6f), 46f, -2f),
            ("38_reloj", new(1.9f, 1.6f, -32.2f), 90f, 4f), ("39_linea", new(24.2f, 1.6f, -12.6f), 200f, 0f), ("40_farol", new(-7.4f, 1.5f, 31.2f), 90f, 6f), ("46_matadero", new(-33.2f, 1.6f, -24.2f), 222f, 6f), ("47_calavera", new(-9.4f, 1.6f, -21.4f), -45f, 2f), ("49_niebla", new(18f, 1.6f, 13f), 20f, 6f), ("41_arcon", new(2.6f, 1.6f, -1.4f), 12f, 22f), ("42_orilla", new(-12.4f, 1.6f, 19.6f), 55f, 14f),
        };

        [UnityTest]
        public IEnumerator Photos()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            foreach (var s in Mission.Specimens) s.ServerSetPresent(true);
            foreach (var p in Errand("Encargo_3_Lago").Points) Errand("Encargo_3_Lago").ServerDo(System.Array.IndexOf(Errand("Encargo_3_Lago").Points, p));
            yield return Frames(20);
            foreach (var (name, eye, yaw, pitch) in Views)
                Shoot("bosque_" + name, eye, Quaternion.Euler(pitch, yaw, 0f), flashlight: true);
            Shoot("bosque_intro_hoguera_cerca", new Vector3(-22.1f, 1.5f, -25.6f), Quaternion.LookRotation(new Vector3(-1.9f, -0.9f, -1.4f)), flashlight: false, fov: 55f);
            Shoot("bosque_43_garita", new Vector3(4.4f, 1.6f, -36.9f), Quaternion.Euler(16f, 0f, 0f), flashlight: true);
            Shoot("bosque_44_bunker_sur", new Vector3(36.4f, 1.6f, 20.4f), Quaternion.Euler(12f, 0f, 0f), flashlight: true);
            Shoot("bosque_45_bunker_oeste", new Vector3(22.4f, 1.6f, 29.5f), Quaternion.Euler(12f, 90f, 0f), flashlight: true);
            // Las tres camionetas y las barcas, de cerca.
            foreach (var (name, at, yaw, from) in new (string, Vector3, float, Vector3)[]
            {
                ("50_camioneta_verde", new(-3.4f, 0f, -42.6f), 190f, new(-2.7f, 1.6f, 4.3f)), ("51_camioneta_amarilla", new(26.2f, 0f, -25.2f), -86f, new(2.9f, 1.7f, 4.1f)),
                ("52_camioneta_blanca", new(12.4f, 0f, -22.6f), 118f, new(2.9f, 1.7f, 4.3f)), ("53_barca_volcada", new(-11.6f, 0.2f, 24.6f), 34f, new(2.4f, 1.5f, -2.6f)), ("54_barca_hundida", new(-1.2f, -0.6f, 29.2f), -28f, new(1.2f, 3.0f, 3.6f)),
            })
            {
                Vector3 eye = at + Quaternion.Euler(0f, yaw, 0f) * from;
                Shoot("bosque_" + name, eye, Quaternion.LookRotation(at + Vector3.up * (name.Contains("camioneta") ? 0.8f : 0.2f) - eye), flashlight: true);
            }
            // Lloviendo.
            ForestRain.Forced = 1f;
            try
            {
                yield return new WaitForSeconds(4f);
                Shoot("bosque_55_lluvia_senda", new Vector3(10f, 1.6f, 16f), Quaternion.Euler(-2f, 70f, 0f), flashlight: true);
                Shoot("bosque_56_lluvia_garita", new Vector3(4.4f, 1.6f, -36.9f), Quaternion.Euler(4f, 0f, 0f), flashlight: true);
                Shoot("bosque_57_lluvia_dentro", new Vector3(2.6f, 1.6f, -1.4f), Quaternion.Euler(4f, 12f, 0f), flashlight: true);
            }
            finally { ForestRain.Forced = -1f; }
            var dolls = GameObject.Find("Munecos").transform.Cast<Transform>().Where(t => t.name.StartsWith("Muneco_")).ToArray();
            for (int i = 0; i < 3; i++)
            {
                Vector3 doll = dolls[i * 5].position + Vector3.down * 0.75f, from = doll + dolls[i * 5].parent.TransformDirection(Quaternion.Euler(0f, i * 70f, 0f) * new Vector3(0f, 0f, 2.6f));
                from.y = doll.y - 0.75f;
                Shoot($"bosque_48_muneco_{i}", from, Quaternion.LookRotation(doll - from), flashlight: true);
            }
            var one = Mission.Specimens.First(s => s.name == "Muestra_Merendero").transform.position;
            Shoot("bosque_muestra", one + new Vector3(0.25f, 0.35f, -0.62f), Quaternion.LookRotation(new Vector3(-0.25f, -0.20f, 0.62f)), flashlight: true, fov: 45f);
        }

        /// <summary>Lo que se asoma: aparece tras un pino que se ve y se esconde en cuanto se le mira.</summary>
        [UnityTest]
        public IEnumerator SomethingPeeksFromTheTreesAndHidesWhenLookedAt([Values(true, false)] bool onlyEyes)
        {
            var dread = Object.FindAnyObjectByType<ForestDread>();
            yield return TeleportLocal(new Vector3(-9f, 0.05f, -20.8f));
            yield return Frames(3);
            var view = new GameObject("Mirada").transform;
            view.SetPositionAndRotation(new Vector3(-9f, 1.6f, -20.8f), Quaternion.Euler(0f, 250f, 0f));
            bool found = false;
            for (int i = 0; i < 12 && !found; i++) { view.rotation = Quaternion.Euler(0f, 250f + i * 30f, 0f); found = dread.TryPeek(onlyEyes, view); }
            Assert.IsTrue(found, "Encuentra un pino");
            Vector3 at = dread.Shown.position + Vector3.up * (onlyEyes ? 0f : 1.7f);
            Assert.IsFalse(Physics.Linecast(view.position, at, ~((1 << 1) | (1 << 2)), QueryTriggerInteraction.Ignore), "Se ve");
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                Shoot("bosque_asoma_" + (onlyEyes ? "ojos" : "silueta"), view.position, view.rotation, flashlight: false);
                Shoot("bosque_asoma_" + (onlyEyes ? "ojos" : "silueta") + "_cerca", view.position, Quaternion.LookRotation(at - view.position), flashlight: false, fov: 16f);
            }
            var rig = player.GetComponent<PlayerCameraRig>();
            float end = Time.time + 6f;
            while (dread.Shown != null && Time.time < end)
            {
                rig.PlayerCamera.transform.rotation = Quaternion.LookRotation(at - rig.PlayerCamera.transform.position);
                yield return null;
                rig.PlayerCamera.transform.rotation = Quaternion.LookRotation(at - rig.PlayerCamera.transform.position);
            }
            Assert.IsNull(dread.Shown, "Se esconde");
        }

        /// <summary>Vista desde arriba con sol: la distribución entera.</summary>
        [UnityTest]
        public IEnumerator PhotoFromAbove()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.transform.rotation = Quaternion.Euler(60f, 30f, 0f);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = Color.gray;
            yield return Frames(3);
            Shoot("bosque_desde_arriba", new Vector3(-14f, 112f, -74f), Quaternion.Euler(58f, 0f, 0f), flashlight: false, fov: 60f);
            RenderSettings.fog = fog;
        }

        private static void Shoot(string file, Vector3 eye, Quaternion look, bool flashlight, float fov = 70f)
        {
            var go = new GameObject("Camara_Prueba");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
            go.transform.SetPositionAndRotation(eye, look);
            // Lo que mira a la cámara mira a la del jugador: aquí se gira hacia la de la foto.
            var halos = Object.FindObjectsByType<Renderer>().Where(r => r.name is "Resplandor" or "Cuerpo" && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null && f.sharedMesh.name == "Quad").ToArray(); // la camioneta y los generadores también tienen «Cuerpo»
            foreach (var h in halos) h.transform.rotation = Quaternion.LookRotation(h.transform.position - eye);
            if (flashlight)
            {
                var lamp = new GameObject("Linterna").AddComponent<Light>();
                lamp.transform.SetParent(go.transform, false);
                lamp.transform.localPosition = new Vector3(0.2f, -0.2f, 0.2f);
                lamp.type = LightType.Spot;
                lamp.spotAngle = 58f;
                lamp.innerSpotAngle = 20f;
                lamp.range = 24f;
                // Como la del juego: de cerca baja para no quemar lo que se lee.
                float near = Physics.Raycast(eye, look * Vector3.forward, out var wall, 5f) ? wall.distance : 5f;
                lamp.intensity = 120f * Mathf.Clamp(near * near / 25f, 0.08f, 1f);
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
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{file}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(go);
            rt.Release();
        }
    }
}
