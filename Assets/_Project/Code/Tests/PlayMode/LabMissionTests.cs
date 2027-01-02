using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.DebugTools;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Hitos 6 y 7: laboratorio, misión y extracción en un host real.</summary>
    public class LabMissionTests : HostSceneFixture
    {
        private const ulong RemoteClient = 99;

        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private LabMission Mission => LabMission.Instance;
        private PlayerInventory Inventory => player.GetComponent<PlayerInventory>();

        [UnityTest]
        public IEnumerator EverySceneObjectIsSpawnedWithAUniqueId()
        {
            yield return WaitGrounded();
            var objects = Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include).Where(o => o.IsSceneObject != false).ToArray();
            Assert.Greater(objects.Length, 20);
            foreach (var o in objects) Assert.IsTrue(o.IsSpawned, $"{o.name} no ha aparecido en la red");
            Assert.AreEqual(objects.Length, objects.Select(o => o.NetworkObjectId).Distinct().Count());
            Assert.IsNotNull(Mission);
        }

        [UnityTest]
        public IEnumerator FullMissionFromEntranceToExtraction()
        {
            yield return WaitGrounded();
            var changes = new List<MissionStage>();
            void Record(MissionStage s) => changes.Add(s);
            LabMission.StageChanged += Record;
            try
            {
                Assert.AreEqual(MissionStage.Briefing, Mission.Stage);
                Assert.AreEqual(SessionPhase.Lobby, session.Phase);
                Assert.IsTrue(Mission.LayoutValid, $"Distribución inválida: {Mission.LayoutErrorMessage}");
                Assert.AreEqual(3, Mission.GeneratorsRequired);
                // Un fusible, como en Fácil: el panel de dos fusibles se prueba aparte (ContainerTests).
                Mission.Generator.ServerSetFusesRequired(1);
                yield return null;

                PromptsMatchActions("al empezar");
                yield return Use(new Vector3(2.5f, 0.05f, -25.6f), Mission.EntryConsole);
                Assert.IsFalse(Mission.EntryConsole.IsAvailable, "Ya usada, no ofrece nada");
                yield return Until(() => Mission.Stage == MissionStage.FindRedKeycard, 2f);
                Assert.AreEqual(SessionPhase.InMatch, session.Phase, "Al empezar ya no entran jugadores nuevos");
                Assert.IsTrue(Find<NetworkDoor>("Puerta_Acceso").IsOpen);

                // 1. Recoge Tarjeta roja -> pasa a buscar credenciales.
                var redCard = FindPickupByRole(MissionItemRole.RedKeycard);
                Assert.IsNotNull(redCard, "Debe existir Tarjeta roja en la escena");
                yield return PickupItem(redCard);
                yield return Until(() => Mission.Stage == MissionStage.FindCredentials, 2f);

                // 2. Recoge Tarjeta negra y Credencial -> abre Dirección (cerradura compuesta) y pasa a buscar fusible.
                var blackCard = FindPickupByRole(MissionItemRole.BlackKeycard);
                var credential = FindPickupByRole(MissionItemRole.Credential);
                Assert.IsNotNull(blackCard, "Debe existir Tarjeta negra");
                Assert.IsNotNull(credential, "Debe existir Credencial");

                // Sin llevar ambas credenciales, Puerta_Alta_Direccion permanece cerrada.
                yield return PickupItem(blackCard);
                var finalDoor = Find<NetworkDoor>("Puerta_Alta_Direccion");
                yield return TeleportLocal(finalDoor.DoorwayCenter + Vector3.back * 1.1f);
                Assert.AreEqual(InteractionResult.Locked, finalDoor.ServerTryInteract(LocalClientId), "Una sola credencial no debe abrir Dirección");

                // Libera un hueco si hace falta (suelta batería inicial) para recoger Credencial y probar la cerradura compuesta.
                DropBatteryIfFull();
                // Está en la celda de Dogdi: hace falta su llave y tres segundos con el candado.
                var cell = Find<NetworkDoor>("Puerta_CeldaDogdi");
                var padlock = Find<CellPadlock>("Candado_CeldaDogdi");
                yield return TeleportLocal(CellFront);
                yield return new WaitForSeconds(0.4f);
                Assert.AreEqual(InteractionResult.Locked, padlock.ServerTryInteract(LocalClientId), "Sin su llave no se abre");
                yield return PickupItem(FindPickupByRole(MissionItemRole.CellKey));
                yield return Use(CellFront, padlock);
                yield return Until(() => padlock.IsOpen, padlock.HoldSeconds + 1f);
                Assert.IsTrue(cell.IsOpen);
                yield return new WaitForSeconds(1f);
                yield return PickupItem(credential);
                yield return Until(() => Mission.Stage == MissionStage.FindFuse, 2f);

                yield return Use(finalDoor.DoorwayCenter + Vector3.back * 1.1f, finalDoor);
                Assert.IsFalse(finalDoor.IsLocked, "Tarjeta negra + Credencial deben abrir la zona final");

                // 3. Recoge el Fusible en la zona final y lo entrega en el concentrador de Zona E.
                DropNonObjectiveIfFull();
                var fuse = FindPickupByRole(MissionItemRole.Fuse);
                Assert.IsNotNull(fuse, "Debe existir Fusible");
                yield return PickupItem(fuse);
                yield return Until(() => Mission.Stage == MissionStage.DeliverFuse, 2f);

                Assert.AreEqual("Colocar fusible", Mission.Generator.GetPrompt(), "Con el fusible encima se ofrece colocarlo");
                PromptsMatchActions("con el fusible en la mano");
                yield return Use(new Vector3(10.5f, 0.05f, 6.5f), Mission.Generator);
                yield return Until(() => Mission.Stage == MissionStage.ActivateGenerators, 2f);
                Assert.IsFalse(Inventory.CarriesObjective, "El fusible se gasta al colocarlo");
                StringAssert.Contains("0/3", Mission.Objective);

                // 4. Comprueba que exactamente 3 generadores candidatos están activos y los arranca todos.
                var activeGens = Mission.GeneratorCandidates.Where(g => g != null && g.IsCandidateActive).ToArray();
                PromptsMatchActions("con el fusible puesto");
                foreach (var g in activeGens)
                {
                    Assert.IsTrue(g.IsAvailable, g.name);
                    Assert.AreEqual("Encender generador", g.GetPrompt());
                }
                var inactiveGens = Mission.GeneratorCandidates.Where(g => g != null && !g.IsCandidateActive).ToArray();
                Assert.AreEqual(3, activeGens.Length, "El host debe activar exactamente 3 generadores");
                Assert.GreaterOrEqual(inactiveGens.Length, 1, "Debe haber candidatos inactivos");

                // Un generador inactivo no puede arrancarse.
                yield return TeleportLocal(NearInteractable(inactiveGens[0]));
                Assert.AreNotEqual(InteractionResult.Ok, inactiveGens[0].ServerTryInteract(LocalClientId));

                // Sin los 3 generadores, Contención y Extracción siguen sin energía.
                yield return TeleportLocal(new Vector3(14f, 0.05f, 24.4f));
                Assert.AreEqual(InteractionResult.NoPower, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));

                for (int i = 0; i < activeGens.Length; i++)
                {
                    yield return Use(NearInteractable(activeGens[i]), activeGens[i]);
                    Assert.IsFalse(activeGens[i].IsAvailable, "Arrancado, no ofrece nada");
                }
                // D-20: con la luz de vuelta falta analizar el vial; sin él, el ascensor no responde.
                yield return Until(() => Mission.Stage == MissionStage.ScanSample, 8f);
                Assert.IsTrue(Mission.IsPowered, "La luz ya ha vuelto");
                Assert.IsFalse(Mission.Scanner.IsPowered, "Sin la muestra analizada no hay extracción");
                DropNonObjectiveIfFull();
                var vial = FindPickupByRole(MissionItemRole.Vial);
                Assert.IsNotNull(vial, "Debe existir el vial");
                yield return PickupItem(vial);
                yield return Use(NearInteractable(Mission.Scanner), Mission.Scanner);
                Assert.IsTrue(Mission.Scanner.IsAnalyzing, "El escáner empieza el análisis de 12 s");
                Assert.IsFalse(Mission.Scanner.IsScanned, "Todavía no está completado");
                Assert.AreEqual("Espera a que termine el análisis", Mission.Objective);
                yield return Until(() => Mission.Scanner.IsScanned, Mission.Scanner.AnalysisDuration + 3f);
                Assert.IsTrue(Mission.Scanner.IsScanned, "El escáner completa el análisis del vial");
                yield return Until(() => Mission.Stage == MissionStage.ActivateExtraction, 8f);
                Assert.IsTrue(Mission.IsPowered, "La luz y la energía se restauran al activar los 3 generadores");

                PromptsMatchActions("con la luz de vuelta");

                // 5. Cruza Contención, llama al ascensor y escapa.
                yield return Use(new Vector3(0f, 0.05f, 12.8f), Find<NetworkDoor>("Puerta_Contencion"));
                Assert.IsTrue(Find<NetworkDoor>("Puerta_Contencion").IsOpen);
                yield return Use(new Vector3(4.6f, 0.05f, 20f), Find<NetworkDoor>("Puerta_F-G"));
                Assert.IsTrue(Find<NetworkDoor>("Puerta_F-G").IsOpen, "Con la luz de vuelta se abre el paso a Extracción");

                yield return Use(new Vector3(14f, 0.05f, 24.4f), Mission.ExtractionConsole);
                yield return Until(() => Mission.Stage == MissionStage.WaitForElevator, 2f);
                yield return Until(() => Mission.Stage == MissionStage.Gather, Mission.Elevator.ArrivalSeconds + 3f);
                Assert.AreEqual(0, Mission.PlayersInside);

                yield return TeleportLocal(new Vector3(11f, 0.05f, 27.5f));
                yield return Until(() => Mission.PlayersInside == 1, 2f);
                yield return Until(() => Mission.Stage == MissionStage.Completed, 10f);
                Assert.Greater(Mission.ElapsedSeconds, 5f);
                Assert.AreEqual(ElevatorState.Departed, Mission.Elevator.State);
                CollectionAssert.AreEqual(new[]
                {
                    MissionStage.FindRedKeycard, MissionStage.FindCredentials, MissionStage.FindFuse,
                    MissionStage.DeliverFuse, MissionStage.ActivateGenerators, MissionStage.ScanSample, MissionStage.ActivateExtraction,
                    MissionStage.WaitForElevator, MissionStage.Gather, MissionStage.Completed,
                }, changes);
            }
            finally
            {
                LabMission.StageChanged -= Record;
            }
        }

        [UnityTest]
        public IEnumerator MultipleSeedsVaryLocationsAndGeneratorsWithoutSoftlocks()
        {
            yield return WaitGrounded();
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            Assert.IsNotNull(scatter, "Lab_01 debe tener ItemScatter");
            Assert.Greater(scatter.Spots.Count, 50, "Debe haber puntos reales en las salas del laboratorio");

            var candidates = LabMission.CollectGeneratorCandidates(Mission.GeneratorCandidates, out int nulls);
            Assert.Zero(nulls);
            Assert.GreaterOrEqual(candidates.Select(c => c.Zone).Distinct().Count(), 12, "Salas donde puede tocar un generador");

            // D-20: lo mismo que pide el host en Normal (tarjetas de color en muebles, dos fusibles, vial...).
            var itemSpecs = ItemScatter.SpecsFor(scatter.Items.Select(p => p.InitialRole).ToList(), MissionLayoutConfig.DefaultItems(MatchDifficulty.Normal), out _).ToList();
            var spotCandidates = scatter.Spots.Select((s, i) => new SpotCandidate(
                string.IsNullOrEmpty(s.Id) ? $"{s.Zone}_{i}" : s.Id,
                s.Zone, s.Floor, s.Surface, s.Position, scatter.AccessOf(s.Zone, s.RequiredAccess), s.AllowedRoles, s.NearGenerator)).ToList();

            var rules = MissionLayoutRules.Default;
            var redZones = new HashSet<string>();
            var genMasks = new HashSet<int>();
            for (int seed = 10; seed < 310; seed++)
            {
                var res = MissionLayoutPlan.Generate(itemSpecs, spotCandidates, candidates, rules, seed);
                Assert.IsTrue(res.IsValid, $"Semilla {seed} falló en Lab_01 real: {res.ErrorMessage}");
                Assert.AreEqual(3, res.ActiveGeneratorIndices.Length);
                Assert.IsTrue(LabMission.MaskMatchesNonNullCandidates(Mission.GeneratorCandidates, res.ActiveGeneratorMask, 3));
                int crowbar = itemSpecs.FindIndex(x => x.Role == MissionItemRole.Crowbar);
                Assert.AreNotEqual("Criogenia", spotCandidates[res.ItemSpotIndices[crowbar]].Zone, $"Semilla {seed}: la palanca quedaría encerrada tras su propia puerta");
                int redIdx = itemSpecs.FindIndex(x => x.Role == MissionItemRole.RedKeycard);
                redZones.Add(spotCandidates[res.ItemSpotIndices[redIdx]].Zone);
                genMasks.Add(res.ActiveGeneratorMask);
            }
            Assert.GreaterOrEqual(redZones.Count, 3, "La tarjeta roja debe variar de sala entre semillas");
            Assert.GreaterOrEqual(genMasks.Count, 4, "Los 3 generadores activos deben variar entre partidas");
        }

        /// <summary>Ninguna máquina de la misión se deja apuntar si pulsar no puede hacer nada.</summary>
        private void PromptsMatchActions(string when)
        {
            bool fuse = Mission.Generator.HasFuse;
            Assert.AreEqual(!fuse, Mission.Generator.IsAvailable, $"El panel central solo acepta el fusible ({when})");
            if (!fuse) Assert.AreEqual(Inventory.CarriesObjective ? "Colocar fusible" : "Requiere: Fusible", Mission.Generator.GetPrompt(), when);
            foreach (var g in Mission.GeneratorCandidates)
            {
                Assert.AreEqual(g.IsCandidateActive && (!fuse || g.State == GeneratorState.Off), g.IsAvailable, $"{g.name} ({when})");
                if (g.IsAvailable) Assert.AreEqual(fuse ? "Encender generador" : "Sin energía: arranca el generador", g.GetPrompt(), $"{g.name} ({when})");
            }
            foreach (var console in Mission.Systems)
            {
                Assert.IsFalse(console.IsAvailable, $"{console.name} no hace nada en esta misión ({when})");
                Assert.AreNotEqual(InteractionResult.Ok, console.ServerTryInteract(LocalClientId));
            }
        }

        /// <summary>Los generadores son las consolas con pantalla: de frente y mirándolas, se ofrecen y arrancan. Todas, salgan o no elegidas.</summary>
        [UnityTest]
        public IEnumerator EveryGeneratorConsoleCanBeAimedAtAndStarted()
        {
            yield return WaitGrounded();
            Assert.GreaterOrEqual(Mission.GeneratorCandidates.Length, 20);
            Assert.IsEmpty(Mission.Systems, "No quedan consolas de la misión antigua");
            foreach (var g in Mission.GeneratorCandidates) g.ServerSetCandidateActive(true);
            var interactor = player.GetComponent<PlayerInteractor>();
            var eyes = (Transform)typeof(PlayerInteractor).GetField("viewPoint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(interactor);
            foreach (var g in Mission.GeneratorCandidates)
            {
                yield return TeleportLocal(g.transform.position - g.transform.forward * 1.3f + Vector3.up * 0.05f);
                yield return new WaitForSeconds(0.4f);
                eyes.LookAt(g.transform.position + Vector3.up * 1.1f);
                Assert.AreEqual(g, interactor.FindTarget(), $"Sin fusible también se apunta a {g.name}");
                Assert.AreEqual("Sin energía: arranca el generador", g.GetPrompt());
                Assert.AreEqual(InteractionResult.MissingFuse, g.ServerTryInteract(LocalClientId), g.name);
            }
            for (int f = 0; f < 4 && !Mission.Generator.HasFuse; f++) Mission.Generator.ServerInstallFuse();
            foreach (var g in Mission.GeneratorCandidates) g.ServerEnableByExternalFuse();
            foreach (var g in Mission.GeneratorCandidates)
            {
                yield return TeleportLocal(g.transform.position - g.transform.forward * 1.3f + Vector3.up * 0.05f);
                yield return new WaitForSeconds(0.4f);
                eyes.LookAt(g.transform.position + Vector3.up * 1.1f);
                Assert.AreEqual(g, interactor.FindTarget(), $"Se apunta a {g.name}");
                Assert.AreEqual("Encender generador", g.GetPrompt());
                Assert.AreEqual(InteractionResult.Ok, g.ServerTryInteract(LocalClientId), g.name);
                yield return Until(() => g.IsPowered, g.StartupSeconds + 1f);
                eyes.LookAt(g.transform.position + Vector3.up * 1.1f);
                Assert.AreNotEqual(g, interactor.FindTarget(), "En marcha, ya no ofrece nada");
            }
        }

        /// <summary>Las consolas cambian de sitio en cada partida: en ninguno se meten dentro de otra cosa ni quedan separadas de la pared.</summary>
        [UnityTest]
        public IEnumerator NoGeneratorConsoleOverlapsAnything()
        {
            yield return WaitGrounded();
            foreach (var g in Mission.GeneratorCandidates) g.ServerSetCandidateActive(true);
            yield return Frames(3);
            var bad = new List<string>();
            foreach (var g in Mission.GeneratorCandidates)
            {
                var t = g.transform;
                foreach (var c in Physics.OverlapBox(t.position + Vector3.up * 0.75f, new Vector3(0.37f, 0.65f, 0.26f), t.rotation, ~0, QueryTriggerInteraction.Ignore))
                    if (!c.transform.IsChildOf(t)) bad.Add($"{g.name} toca {c.name}");
                foreach (float side in new[] { -0.3f, 0f, 0.3f })
                    if (!Physics.Raycast(t.position + Vector3.up * 1.6f + t.right * side, t.forward, 0.4f, ~0, QueryTriggerInteraction.Ignore)) bad.Add($"{g.name} no tiene pared detrás");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>De pie al final del camino, el objeto queda al alcance de la mano y a la vista.</summary>
        private bool InReach(GridNavigator map, Vector3 from, Vector3 at)
        {
            if (map.CanReach(from, at, 1.4f)) return true;
            Vector3 top = at + Vector3.up * 0.12f;
            for (float x = -2.4f; x <= 2.4f; x += 0.4f)
                for (float z = -2.4f; z <= 2.4f; z += 0.4f)
                {
                    var path = map.FindPath(from, new Vector3(at.x + x, from.y, at.z + z), 0.2f);
                    if (path == null) continue;
                    Vector3 eyes = path[^1].point + Vector3.up * (path[^1].crouch ? 1f : 1.6f);
                    if (Vector3.Distance(eyes, top) <= player.GetComponent<PlayerInteractor>().Range && !Physics.Linecast(eyes, top, ~0, QueryTriggerInteraction.Ignore)) return true;
                }
            return false;
        }

        /// <summary>
        /// El reparto garantiza una ruta suponiendo qué hace falta para entrar en cada sala. Aquí se comprueba con las puertas reales
        /// que, llevando justo eso y sin luz, se llega a pie a cada sitio y a cada generador.
        /// </summary>
        [UnityTest]
        public IEnumerator RealDoorsMatchTheAccessThePlanAssumes()
        {
            yield return WaitGrounded();
            // D-20: el cierre de cada mueble ya va en el acceso de su sitio; aquí se mira si se llega hasta él.
            foreach (var box in NetworkContainer.All) box.ServerSetOpen(true);
            yield return new WaitForSeconds(1.2f);
            Physics.SyncTransforms();
            var area = new Rect(-21f, -33f, 88f, 96f); // hasta x 67 y z 63: incluye el muelle y el bioterio
            Vector3 spawn = new(0f, 0f, -28.4f), south = new(10.4f, 4f, -22.3f);
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            var places = scatter.Spots.Where(s => !scatter.IsUnused(s.Id)).Select(s => (s.Zone, s.Position, Access: scatter.AccessOf(s.Zone, s.RequiredAccess)))
                .Concat(Mission.GeneratorCandidates.Select(g => (Zone: g.name, g.transform.position, Access: scatter.AccessOf(g.ZoneName, g.RequiredAccess) & ~MissionAccessFlags.FuseInstalled))).ToArray();
            static MissionAccessFlags Needs(NetworkDoor door)
            {
                var access = MissionAccessFlags.None;
                if (!door.TryGetComponent(out KeyLock keys)) return access;
                foreach (var item in keys.AdditionalKeys.Append(keys.Key)) if (item != null) access |= MissionItemSpec.DefaultGrants(item.EffectiveRole);
                Assert.AreNotEqual(MissionAccessFlags.None, access, $"{door.name} pide algo que existe");
                Assert.IsFalse(keys.ConsumeKey, $"{door.name} no gasta lo que otra puerta puede necesitar");
                return access;
            }
            var lost = new List<string>();
            foreach (var group in places.GroupBy(p => p.Access))
            {
                bool Passable(NetworkDoor d) => d.HasPower && (!d.IsLocked || d.name == "Puerta_CeldaDogdi" && (group.Key & MissionAccessFlags.CellKey) != 0 || (d.GetComponent<KeyLock>() != null && (Needs(d) & ~group.Key) == 0));
                var low = new GridNavigator(area, Passable);
                var high = new GridNavigator(area, Passable, 4f);
                var basement = new GridNavigator(area, Passable, -4f);
                Vector3 basementStart = new(17.5f, -4f, -0.5f);
                Assert.IsTrue(low.CanReach(spawn, new Vector3(7.5f, 0f, -22.4f), 0.6f), "La escalera siempre es accesible");
                Assert.IsTrue(low.CanReach(spawn, new Vector3(17.5f, 0f, -8.4f), 0.6f), "La escalera al sótano en Bombas siempre es accesible");
                foreach (var (zone, at, _) in group)
                {
                    bool ok = at.y > 2.5f ? InReach(high, south, at)
                        : at.y < -2f ? InReach(basement, basementStart, at)
                        : zone == "CeldaDogdi" ? low.CanReach(spawn, CellCredentialFront, 0.4f)
                        : InReach(low, spawn, at);
                    if (!ok) lost.Add($"con [{group.Key}] no se llega a {zone} {at}");
                }
            }
            Assert.IsEmpty(lost, string.Join("\n", lost));
        }

        [UnityTest]
        public IEnumerator EveryZoneAndObjectIsReachable()
        {
            yield return WaitGrounded();
            var area = new Rect(-21f, -33f, 88f, 96f); // hasta x 67 y z 63: incluye el muelle y el bioterio
            Vector3 spawn = new Vector3(0f, 0f, -28.4f);
            var open = new GridNavigator(area);
            var zones = new (string name, Vector3 at)[]
            {
                ("A", new Vector3(0f, 0f, -18f)), ("B", new Vector3(0f, 0f, 4f)), ("C", new Vector3(-10f, 0f, 4f)), ("C despacho", new Vector3(-16f, 0f, 8f)),
                ("D", new Vector3(6f, 0f, -8f)), ("E", new Vector3(8f, 0f, 4f)), ("F", new Vector3(0f, 0f, 20f)), ("F celda abierta", new Vector3(-6f, 0f, 23.8f)),
                ("H vestuarios", new Vector3(-8.2f, 0f, -21.6f)), ("H dormitorios", new Vector3(-9.2f, 0f, -11.6f)), ("I bombas", new Vector3(18.4f, 0f, -8.6f)), ("I archivo", new Vector3(18.4f, 0f, 6.4f)),
                ("J", new Vector3(19f, 0f, 12.2f)), ("K", new Vector3(-16f, 0f, 21f)),
                ("G", new Vector3(11f, 0f, 20f)), ("Ascensor", new Vector3(11f, 0f, 27.6f)),
            };
            foreach (var (name, at) in zones) Assert.IsTrue(open.CanReach(spawn, at, 0.6f), $"No se llega a la zona {name}");
            foreach (var target in Object.FindObjectsByType<NetworkInteractable>())
                if (target is not NetworkDoor && target.transform.position.y is > -1.5f and < 1.9f)
                {
                    // Un mueble se usa desde su frente (D-20): la jaula es más honda que el margen.
                    var at = target is NetworkContainer ? target.transform.position + target.transform.forward * 0.9f : target.transform.position;
                    if (target.name == "Nota_DiarioNoche") at += new Vector3(-0.9f, 0f, -0.9f); // en las manos del cuidador: se lee de pie delante, no encima de sus piernas
                    if (target.name == "Objeto_Credencial") at = CellCredentialFront; // detrás del cuerpo: se coge por encima (CellTests.TakingTheCredentialLootsTheCell)
                    Assert.IsTrue(open.CanReach(spawn, at, 1.6f), $"No se llega a {target.name}");
                }
            // Sótano (planta -1): se entra por las escaleras de Bombas/Dormitorios y se llega a todos sus interactivos.
            var below = new GridNavigator(area, null, -4f);
            Vector3 basementEntry = new(17.5f, -4f, -0.5f);
            Assert.IsTrue(open.CanReach(spawn, new Vector3(17.5f, 0f, -8.4f), 0.6f), "Pie de la escalera de Bombas al sótano");
            foreach (var target in Object.FindObjectsByType<NetworkInteractable>())
                if (target is not NetworkDoor && target.transform.position.y < -1.5f)
                {
                    var at = target is NetworkContainer ? target.transform.position + target.transform.forward * 0.9f : target.transform.position;
                    Assert.IsTrue(below.CanReach(basementEntry, at, 1.6f), $"No se llega en el sótano a {target.name}");
                }

            // Planta alta: se entra por cualquiera de las dos escaleras y se llega a todo.
            var above = new GridNavigator(area, null, 4f);
            Vector3 south = new Vector3(10.4f, 4f, -22.3f), east = new Vector3(34f, 4f, 1.5f);
            Assert.IsTrue(open.CanReach(spawn, new Vector3(7.5f, 0f, -22.4f), 0.6f), "Pie de la escalera sur");
            Assert.IsTrue(open.CanReach(spawn, new Vector3(31.5f, 0f, 1.6f), 0.6f), "Pie de la escalera este");
            Assert.IsTrue(above.CanReach(south, east, 0.6f), "Las dos escaleras se comunican arriba");
            foreach (var (name, at) in new[] { ("Quirófano", new Vector3(27f, 4f, -18.2f)), ("Depósito", new Vector3(10.6f, 4f, -6f)), ("Observación", new Vector3(8.4f, 4f, 2.4f)), ("Nido", new Vector3(24.4f, 4f, -8.6f)), ("Dirección", new Vector3(25f, 4f, 5.4f)), ("Fondo", new Vector3(20f, 4f, 8f)) })
                Assert.IsTrue(above.CanReach(south, at, 0.6f), $"No se llega a {name}");
            foreach (var target in Object.FindObjectsByType<NetworkInteractable>())
                if (target is not NetworkDoor && target.transform.position.y > 3.9f) Assert.IsTrue(above.CanReach(south, target is NetworkContainer ? target.transform.position + target.transform.forward * 0.9f : target.transform.position, 1.6f), $"No se llega a {target.name}");
            Assert.IsFalse(new GridNavigator(area, d => !d.name.StartsWith("Puerta_Alta_Direccion"), 4f).CanReach(south, new Vector3(25f, 4f, 5.4f), 0.6f), "Dirección solo se abre con la llave");

            // Sin energía, lo único cerrado es el paso a Extracción; a Contención ya se entra (usuario, 2027-01-01).
            var dark = new GridNavigator(area, d => d.HasPower);
            Assert.IsTrue(dark.CanReach(spawn, new Vector3(0f, 0f, 20f), 0.6f), "A Contención se entra sin energía");
            Assert.IsFalse(dark.CanReach(spawn, new Vector3(11f, 0f, 20f), 0.6f), "Extracción debe exigir energía");
            foreach (var (name, at) in zones.Where(z => z.name[0] is 'H' or 'I' or 'J' or 'K')) Assert.IsTrue(dark.CanReach(spawn, at, 0.6f), $"{name} se puede explorar sin energía");
            Vector3 lab = new Vector3(-10f, 0f, 4f), hall = new Vector3(0f, 0f, 4f), power = new Vector3(8f, 0f, 4f);
            Assert.IsTrue(new GridNavigator(area, d => d.name is "Puerta_Acceso").CanReach(spawn, lab, 0.6f), "Conducto A-C");
            Assert.IsTrue(new GridNavigator(area, d => d.name is "Puerta_Acceso" or "Puerta_A-D" or "Puerta_B-D").CanReach(spawn, hall, 0.6f), "Ruta por el almacén");
            Assert.IsTrue(new GridNavigator(area, d => d.name is "Puerta_Acceso" or "Puerta_A-D" or "Puerta_D-E_Llave").CanReach(spawn, power, 0.6f), "Atajo con llave");
        }

        [UnityTest]
        public IEnumerator DoorsThatGateTheMissionCannotBeForced()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -25f));
            Assert.AreEqual(InteractionResult.RemoteControlled, Find<NetworkDoor>("Puerta_Acceso").ServerTryInteract(LocalClientId));
            yield return TeleportLocal(new Vector3(0f, 0.05f, 12.8f));
            Assert.AreEqual(InteractionResult.Ok, Find<NetworkDoor>("Puerta_Contencion").ServerTryInteract(LocalClientId), "A Contención se entra sin luz (usuario, 2027-01-01)");
            yield return TeleportLocal(new Vector3(4.6f, 0.05f, 20f));
            Assert.AreEqual(InteractionResult.NoPower, Find<NetworkDoor>("Puerta_F-G").ServerTryInteract(LocalClientId), "La que pide la corriente es la de Extracción");
            yield return TeleportLocal(new Vector3(-10.6f, 0.05f, 20f));
            Assert.AreEqual(InteractionResult.Ok, Find<NetworkDoor>("Puerta_K-F").ServerTryInteract(LocalClientId), "Entre Contención y Criogenia se pasa sin luz");
            yield return TeleportLocal(new Vector3(10.5f, 0.05f, 6.5f));
            Assert.AreEqual(InteractionResult.MissingFuse, Mission.Generator.ServerTryInteract(LocalClientId));
            yield return TeleportLocal(new Vector3(9f, 0.05f, -3.2f));
            Assert.AreEqual(InteractionResult.Locked, Find<NetworkDoor>("Puerta_D-E_Llave").ServerTryInteract(LocalClientId));
            yield return TeleportLocal(new Vector3(14f, 0.05f, 24.4f));
            Assert.AreEqual(InteractionResult.NoPower, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));
        }

        [UnityTest]
        public IEnumerator DroppingTheFuseGoesBackToSearching()
        {
            yield return WaitGrounded();
            yield return Use(new Vector3(2.5f, 0.05f, -25.6f), Mission.EntryConsole);
            yield return PickupItem(FindPickupByRole(MissionItemRole.Fuse));
            yield return Until(() => Mission.Stage == MissionStage.DeliverFuse, 2f);
            int slot = Enumerable.Range(0, Inventory.Capacity).First(i => Inventory.Catalog.Get(Inventory.GetItem(i))?.Kind == ItemKind.Objective);
            Assert.IsNotNull(Inventory.ServerDrop(slot));
            yield return Until(() => Mission.Stage is MissionStage.FindFuse or MissionStage.FindRedKeycard or MissionStage.FindCredentials, 2f);
        }

        [UnityTest]
        public IEnumerator ElevatorReopensIfSomeoneStepsOut()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(11f, 0.05f, 27.5f));
            Mission.Elevator.ServerCall();
            yield return Frames(2);
            // El aviso del HUD lee una cuenta atrás replicada (hora del servidor), no la del host.
            Assert.That(Mission.Elevator.SecondsLeft, Is.InRange(Mission.Elevator.ArrivalSeconds - 1f, Mission.Elevator.ArrivalSeconds));
            yield return Until(() => Mission.Elevator.State == ElevatorState.Open, Mission.Elevator.ArrivalSeconds + 2f);
            yield return Until(() => Mission.SecondsUntilDoorsClose >= 0f, 2f);
            var facts = ExtractionHud.Gather(Mission, player.transform, null);
            Assert.IsTrue(facts.Inside, "Dentro de la cabina");
            Assert.That(facts.CloseIn, Is.InRange(0f, 3.01f));
            StringAssert.Contains("se cierran en", ExtractionHud.Describe(facts).Detail);
            yield return Until(() => Mission.Elevator.State == ElevatorState.Closing, 6f);
            Assert.Less(Mission.SecondsUntilDoorsClose, 0f, "Ya cerrando: sin cuenta atrás de espera");
            yield return TeleportLocal(new Vector3(11f, 0.05f, 23f));
            yield return Until(() => Mission.Elevator.State == ElevatorState.Open, 2f);
            facts = ExtractionHud.Gather(Mission, player.transform, null);
            Assert.IsFalse(facts.Inside);
            StringAssert.Contains("Alguien ha salido", ExtractionHud.Describe(facts).Alert, "Explica por qué se reabren");
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(ElevatorState.Open, Mission.Elevator.State, "Con alguien fuera no se cierra");
        }

        [UnityTest]
        public IEnumerator FuseIsLeftOnTheFloorWhenItsCarrierDisconnects()
        {
            yield return WaitGrounded();
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(-8f, 0.05f, -2f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(RemoteClient, destroyWithScene: true);
            yield return Frames(3);
            var inventory = go.GetComponent<PlayerInventory>();
            var catalog = inventory.Catalog;
            int fuse = Enumerable.Range(1, 12).First(id => catalog.Get(id) != null && catalog.Get(id).Kind == ItemKind.Objective);
            int tool = Enumerable.Range(1, 12).First(id => catalog.Get(id) != null && catalog.Get(id).Kind == ItemKind.Tool);
            Assert.GreaterOrEqual(inventory.ServerTryAdd(fuse), 0);
            Assert.GreaterOrEqual(inventory.ServerTryAdd(tool), 0);
            int beforeFuses = CountSpawned(ItemKind.Objective);
            int beforeTools = CountSpawned(ItemKind.Tool);
            go.GetComponent<NetworkObject>().Despawn();
            yield return Frames(3);
            Assert.AreEqual(beforeFuses + 1, CountSpawned(ItemKind.Objective), "El fusible debe quedar en el suelo sin duplicarse");
            Assert.AreEqual(beforeTools + 1, CountSpawned(ItemKind.Tool), "Las herramientas críticas también deben quedar en el suelo");

            static int CountSpawned(ItemKind kind) => Object.FindObjectsByType<NetworkPickup>().Count(p => p.IsSpawned && p.Item != null && p.Item.Kind == kind);
        }

        [UnityTest]
        public IEnumerator LeavingResetsTheSceneAndANewMatchCanStart()
        {
            yield return WaitGrounded();
            yield return PickupItem(FindPickupByRole(MissionItemRole.Fuse));
            var old = session;
            session.Leave();
            float end = Time.realtimeSinceStartup + 10f;
            SessionService fresh = null;
            while (fresh == null && Time.realtimeSinceStartup < end)
            {
                yield return null;
                fresh = Object.FindObjectsByType<SessionService>().FirstOrDefault(s => s != null && s != old);
            }
            Assert.IsNotNull(fresh, "Debe haber una sesión nueva tras recargar");
            session = fresh;
            yield return Frames(3);
            Assert.AreEqual(1, Object.FindObjectsByType<NetworkManager>().Length);
            Assert.IsTrue(session.StartHost(TestPort));
            yield return Frames(20);
            Assert.IsNotNull(session.Network.LocalClient?.PlayerObject);
            Assert.IsTrue(Find<NetworkPickup>("Objeto_Fusible").IsSpawned, "El fusible vuelve a su sitio");
        }

        private static readonly Vector3 CellFront = new(22.7f, 0.05f, 56.9f);
        /// <summary>Desde donde CellTests coge la credencial de verdad.</summary>
        private static readonly Vector3 CellCredentialFront = new(22.4f, 0f, 60.4f);

        private NetworkPickup FindPickupByRole(MissionItemRole role) =>
            Object.FindObjectsByType<NetworkPickup>().FirstOrDefault(p => p.IsSpawned && p.Item != null && p.Item.EffectiveRole == role);

        private IEnumerator PickupItem(NetworkPickup pickup)
        {
            Assert.IsNotNull(pickup, "Objeto de misión no encontrado en la escena");
            yield return Use(NearInteractable(pickup), pickup);
        }

        private void DropBatteryIfFull()
        {
            if (!Inventory.IsFull) return;
            for (int i = 0; i < Inventory.Capacity; i++)
            {
                var def = Inventory.Catalog.Get(Inventory.GetItem(i));
                if (def != null && def.Kind == ItemKind.Battery)
                {
                    Inventory.ServerDrop(i);
                    return;
                }
            }
        }

        private void DropNonObjectiveIfFull()
        {
            if (!Inventory.IsFull) return;
            for (int i = 0; i < Inventory.Capacity; i++)
            {
                var def = Inventory.Catalog.Get(Inventory.GetItem(i));
                if (def != null && def.Kind is not (ItemKind.Objective or ItemKind.Flashlight))
                {
                    Inventory.ServerDrop(i);
                    return;
                }
            }
        }

        private static Vector3 NearInteractable(NetworkInteractable target)
        {
            Vector3 at = target.transform.position;
            float floorY = at.y > 2.5f ? 4.05f : at.y < -2f ? -3.95f : 0.05f; // planta alta, sótano o planta baja
            Vector3 probe = new(at.x, floorY, at.z);
            if (UnityEngine.AI.NavMesh.SamplePosition(probe, out var hit, 2.2f, UnityEngine.AI.NavMesh.AllAreas))
                return hit.position + Vector3.up * 0.05f;
            return new Vector3(at.x, floorY, at.z) - target.transform.forward * 0.9f;
        }

        private IEnumerator Use(Vector3 from, NetworkInteractable target)
        {
            yield return TeleportLocal(from);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, target.ServerTryInteract(LocalClientId), target.name);
            yield return null;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition(), "No ocurrió a tiempo");
        }
    }
}
