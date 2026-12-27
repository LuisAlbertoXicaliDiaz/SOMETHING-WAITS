using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// D-20 (usuario, 2026-12-17) en el laboratorio real: muebles que se abren, tarjetas de color, cadena, persiana,
    /// caja fuerte con código, escáner del vial y dos fusibles; y que el reparto real funciona en cada dificultad.
    /// </summary>
    public class ContainerTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private PlayerInventory Inventory => player.GetComponent<PlayerInventory>();

        private int IdOf(MissionItemRole role)
        {
            var catalog = Inventory.Catalog;
            for (int id = 1; catalog.Get(id) != null; id++)
                if (catalog.Get(id).EffectiveRole == role) return id;
            Assert.Fail($"El catálogo no tiene {role}");
            return 0;
        }

        private void Give(MissionItemRole role) => Assert.AreNotEqual(-1, Inventory.ServerTryAdd(IdOf(role)), $"Cabe {role}");

        private IEnumerator StandBefore(Component target, float away = 1.0f)
        {
            var t = target.transform;
            var at = t.position + t.forward * away;
            at.y = (t.position.y < 2f ? 0f : 4f) + 0.05f;
            yield return TeleportLocal(at);
            yield return new WaitForSeconds(0.6f); // el enfriamiento entre acciones
        }

        /// <summary>Usuario, 2026-12-24: las dos cajas fuertes guardan siempre un objeto, toque o no la tarjeta negra.</summary>
        [UnityTest]
        public IEnumerator BothSafesAlwaysHoldAnItem()
        {
            yield return WaitGrounded();
            foreach (var name in new[] { "CajaFuerte_Despacho", "CajaFuerte_Oficina_Muelle" })
            {
                var safe = Find<NetworkContainer>(name);
                var item = Find<NetworkPickup>("Objeto_" + name);
                Assert.IsTrue(NetworkContainer.Hides(item.transform.position), $"{name}: está dentro y cerrada no se coge");
                Assert.Greater(Vector3.Distance(item.transform.position, safe.Inside), 0.15f, $"{name}: deja libre el sitio de la tarjeta negra");
                safe.ServerSetLocked(false);
                safe.ServerSetOpen(true);
                yield return StandBefore(safe, 0.95f);
                yield return new WaitForSeconds(0.8f);
                Assert.IsFalse(NetworkContainer.Hides(item.transform.position), $"{name}: abierta se ve");
                PropPhoto.Take(safe.transform.TransformPoint(new Vector3(-0.25f, 0.75f, 1.3f)), item.transform.position, "guardado_" + name, 5f);
                Assert.AreEqual(InteractionResult.Ok, item.ServerTryInteract(LocalClientId), $"{name}: se coge");
                yield return new WaitForSeconds(0.5f);
            }
        }

        [UnityTest]
        public IEnumerator TheRealLabHasAReachableLayoutInEveryDifficulty()
        {
            yield return WaitGrounded();
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            var roles = scatter.Items.Select(p => p.InitialRole).ToList();
            Assert.AreEqual(2, roles.Count(r => r == MissionItemRole.Fuse), "Hay un segundo fusible");
            foreach (var r in new[] { MissionItemRole.BlueKeycard, MissionItemRole.GreenKeycard, MissionItemRole.YellowKeycard, MissionItemRole.BoltCutter, MissionItemRole.Vial, MissionItemRole.Crank, MissionItemRole.CodeNote })
                Assert.Contains(r, roles, $"{r} está en el reparto");
            var spots = scatter.Spots.Select((s, i) => new SpotCandidate(string.IsNullOrEmpty(s.Id) ? $"{s.Zone}_{i}" : s.Id,
                s.Zone, s.Floor, s.Surface, s.Position, scatter.AccessOf(s.Zone, s.RequiredAccess), s.AllowedRoles, s.NearGenerator)).ToList();
            Assert.GreaterOrEqual(spots.Count(s => s.Surface.StartsWith(ItemScatter.SurfaceContainer)), 25, "Sitios dentro de muebles");
            var generators = LabMission.CollectGeneratorCandidates(Mission.GeneratorCandidates, out _);
            foreach (var difficulty in new[] { MatchDifficulty.Facil, MatchDifficulty.Normal, MatchDifficulty.Dificil, MatchDifficulty.Pesadilla })
            {
                var specs = ItemScatter.SpecsFor(roles, MissionLayoutConfig.DefaultItems(difficulty), out _);
                var where = new HashSet<string>();
                for (int seed = 0; seed < 120; seed++)
                {
                    var result = MissionLayoutPlan.Generate(specs, spots, generators, MissionLayoutRules.Default, seed);
                    Assert.IsTrue(result.IsValid, $"{difficulty}, semilla {seed}: {result.ErrorMessage}");
                    for (int i = 0; i < specs.Length; i++)
                    {
                        if (result.ItemSpotIndices[i] < 0) continue;
                        var spot = spots[result.ItemSpotIndices[i]];
                        Assert.IsTrue(specs[i].Fits(spot), $"{difficulty}/{seed}: {specs[i].Role} en {spot.Id}");
                        if (specs[i].Role == MissionItemRole.BlueKeycard) where.Add(spot.Id);
                    }
                }
                Assert.GreaterOrEqual(where.Count, 4, $"{difficulty}: la tarjeta azul cambia de mueble entre partidas");
            }
        }

        private LabMission Mission => LabMission.Instance;

        [UnityTest]
        public IEnumerator AClosedContainerHidesItsItemAndOpeningItMakesNoise()
        {
            yield return WaitGrounded();
            var locker = Find<NetworkContainer>("Taquilla_Vestuarios");
            Assert.IsFalse(locker.IsLocked);
            var pickup = Object.FindObjectsByType<NetworkPickup>().First(p => p.InitialRole == MissionItemRole.Battery);
            pickup.ServerSetPlace(locker.Inside);
            yield return StandBefore(locker);
            yield return null;
            var eye = player.transform.position + Vector3.up * 1.6f;
            var aim = pickup.transform.position + Vector3.up * 0.06f - eye;
            Assert.IsTrue(Physics.Raycast(eye, aim, out var hit, aim.magnitude + 0.2f, ~0, QueryTriggerInteraction.Ignore), "Algo se interpone o se ve");
            Assert.AreEqual(locker, hit.collider.GetComponentInParent<NetworkContainer>(), "Cerrada, la puerta tapa la batería");
            Assert.IsFalse(pickup.IsAvailable, "Dentro de un mueble cerrado no se apunta");
            Assert.AreNotEqual(InteractionResult.Ok, pickup.ServerTryInteract(LocalClientId), "Ni se coge");
            Assert.AreEqual("Abrir taquilla", locker.GetPrompt());

            var heard = new List<StimulusType>();
            void Listen(Stimulus s) => heard.Add(s.Type);
            StimulusService.Emitted += Listen;
            try { Assert.AreEqual(InteractionResult.Ok, locker.ServerTryInteract(LocalClientId)); }
            finally { StimulusService.Emitted -= Listen; }
            Assert.IsTrue(locker.IsOpen);
            Assert.Contains(StimulusType.DoorSlow, heard, "Abrirla se oye");
            yield return new WaitForSeconds(0.8f);
            Physics.SyncTransforms();
            Assert.IsTrue(pickup.IsAvailable, "Abierta, se apunta");
            Assert.IsFalse(Physics.Linecast(eye, pickup.transform.position + Vector3.up * 0.06f, out hit, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<NetworkPickup>() == null,
                $"Abierta se ve la batería (tapa {hit.collider?.name})");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(InteractionResult.Ok, pickup.ServerTryInteract(LocalClientId), "Y se coge");
        }

        [UnityTest]
        public IEnumerator ColourLocksOpenWithTheirCardAndKeepIt()
        {
            yield return WaitGrounded();
            foreach (var (name, role) in new[] { ("Vitrina_Azul_Laboratorio", MissionItemRole.BlueKeycard), ("Taquilla_Encargado", MissionItemRole.GreenKeycard), ("Cuadro_Taller", MissionItemRole.YellowKeycard), ("Jaula_Muelle", MissionItemRole.BoltCutter), ("Caja_Almacen", MissionItemRole.Crowbar) })
            {
                var box = Find<NetworkContainer>(name);
                Assert.IsTrue(box.IsLocked, $"{name} empieza cerrada");
                yield return StandBefore(box);
                Assert.AreEqual(InteractionResult.Locked, box.ServerTryInteract(LocalClientId), name);
                StringAssert.StartsWith("Requiere:", box.GetPrompt(), name);
                Give(role);
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(InteractionResult.Ok, box.ServerTryInteract(LocalClientId), $"{name} con {role}");
                Assert.IsFalse(box.IsLocked);
                Assert.IsTrue(box.IsOpen);
                Assert.IsTrue(Inventory.ServerHas(IdOf(role)), $"{role} no se gasta");
                Inventory.ServerTryConsume(IdOf(role)); // deja sitio para el siguiente
            }
        }

        [UnityTest]
        public IEnumerator ColourDoorsShutterAndChainNeedTheirItem()
        {
            yield return WaitGrounded();
            foreach (var (name, role) in new[] { ("Puerta_Alta_Muestras_Rellano", MissionItemRole.BlueKeycard), ("Puerta_Oficina_Muelle", MissionItemRole.GreenKeycard), ("Puerta_Muelle_Bombas", MissionItemRole.BoltCutter), ("Persiana_Escalera_Este-Muelle", MissionItemRole.Crank) })
            {
                var door = Find<NetworkDoor>(name);
                Assert.IsTrue(door.IsLocked, name);
                var center = door.GetComponentInChildren<Renderer>().bounds.center;
                var stand = center + door.transform.forward * 1.0f;
                stand.y = (center.y < 3f ? 0f : 4f) + 0.05f;
                yield return TeleportLocal(stand);
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(InteractionResult.Locked, door.ServerTryInteract(LocalClientId), name);
                Give(role);
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId), $"{name} con {role}");
                Assert.IsTrue(door.IsOpen, name);
                Inventory.ServerTryConsume(IdOf(role));
            }
            yield return new WaitForSeconds(3.5f);
            var chain = Find<NetworkDoor>("Puerta_Muelle_Bombas").transform.Find("Hinge/Cadena");
            Assert.IsNotNull(chain);
            Assert.IsFalse(chain.gameObject.activeSelf, "Cortada, la cadena ya no está");
            var shutter = Find<NetworkDoor>("Persiana_Escalera_Este-Muelle").transform.Find("Hinge");
            Assert.Less(shutter.localScale.y, 0.1f, "La persiana se ha recogido");
            Assert.AreEqual("Cerrar persiana", Find<NetworkDoor>("Persiana_Escalera_Este-Muelle").GetPrompt());
        }

        [UnityTest]
        public IEnumerator TheSafeOpensOnlyWithTheCodeTypedByHand()
        {
            yield return WaitGrounded();
            // Sin ventana Unity no captura el ratón: el juego se cree en pausa y el teclado de la caja no atiende.
            if (Application.isBatchMode && Cursor.lockState != CursorLockMode.Locked) Assert.Ignore("Necesita ventana (captura del ratón).");
            var safe = Find<NetworkContainer>("CajaFuerte_Despacho");
            yield return StandBefore(safe);
            Assert.AreEqual(InteractionResult.Locked, safe.ServerTryInteract(LocalClientId));
            Assert.AreEqual("Marcar el código", safe.GetPrompt());
            Give(MissionItemRole.CodeNote);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(SafeCombination.Known);
            // Usuario, 2026-12-23: el código se marca a mano. Llevar la nota ya no la abre sola, ni el aviso enseña el número.
            Assert.AreEqual("Marcar el código", safe.GetPrompt());
            Assert.AreEqual(InteractionResult.Locked, safe.ServerTryInteract(LocalClientId));
            safe.RequestInteract();
            Assert.AreEqual(safe.GetComponent<CodeLock>(), CodeLock.Open, "Se abre el teclado");
            yield return null;
            yield return null;
            void Type(int code) { foreach (char c in code.ToString()) SomethingWaits.UI.KeypadHud.Press(c == '0' ? SomethingWaits.UI.KeypadHud.Zero : c - '1'); }
            Type(SafeCombination.Code == 1234 ? 4321 : 1234);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(safe.IsLocked, "Con otro número sigue cerrada");
            Assert.IsNotNull(CodeLock.Open, "Y se puede volver a probar");
            Assert.IsEmpty(SomethingWaits.UI.KeypadHud.Typed);
            Type(SafeCombination.Code);
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(safe.IsLocked);
            Assert.IsTrue(safe.IsOpen);
            Assert.IsNull(CodeLock.Open, "Al abrirse se quita el teclado");
            Assert.IsTrue(Inventory.ServerHas(IdOf(MissionItemRole.CodeNote)), "La nota no se gasta");
            // Usuario, 2026-12-17: el código se lee en la propia hoja, con la nota en la mano; no en el aviso de recogerla.
            var note = Object.FindObjectsByType<NetworkPickup>().First(p => p.InitialRole == MissionItemRole.CodeNote);
            StringAssert.DoesNotContain(SafeCombination.Spaced(SafeCombination.Code), note.GetPrompt());
            int slot = Enumerable.Range(0, Inventory.Capacity).First(i => Inventory.GetItem(i) == IdOf(MissionItemRole.CodeNote));
            Inventory.Select(slot);
            yield return null;
            Assert.IsFalse(PlayerInventory.ReadingCodeNote);
            Inventory.RequestUseSelected();
            Assert.IsTrue(PlayerInventory.ReadingCodeNote, "Usar la nota la abre para leerla");
            Inventory.Select((slot + 1) % Inventory.Capacity);
            yield return null;
            Assert.IsFalse(PlayerInventory.ReadingCodeNote, "Cambiar de objeto la cierra");
        }

        [UnityTest]
        public IEnumerator TheKeypadClosesWhenYouWalkAwayOrFall()
        {
            yield return WaitGrounded();
            var safe = Find<NetworkContainer>("CajaFuerte_Despacho");
            var keypad = safe.GetComponent<CodeLock>();
            yield return StandBefore(safe);
            safe.RequestInteract();
            Assert.IsNotNull(CodeLock.Open);
            yield return TeleportLocal(new Vector3(0f, 0.05f, -19f));
            yield return null;
            yield return null;
            Assert.IsNull(CodeLock.Open);
            Assert.AreEqual(InteractionResult.TooFar, keypad.ServerTryCode(LocalClientId, SafeCombination.Code), "De lejos no vale");
            yield return StandBefore(safe);
            safe.RequestInteract();
            Assert.IsNotNull(CodeLock.Open);
            player.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
            yield return null;
            yield return null;
            Assert.IsNull(CodeLock.Open, "Derribado no se marca nada");
            Assert.IsTrue(safe.IsLocked);
        }

        [UnityTest]
        public IEnumerator WithoutTheScannedSampleTheElevatorDoesNotAnswer()
        {
            yield return WaitGrounded();
            yield return RestoreMissionPower();
            var scanner = Mission.Scanner;
            Assert.IsNotNull(scanner, "La misión tiene escáner");
            scanner.ServerSetLocked(true); // como al empezar: sin muestra
            yield return null;
            Assert.AreEqual(MissionStage.ScanSample, Mission.Stage);
            yield return TeleportLocal(new Vector3(14f, 0.05f, 24.4f));
            Assert.AreEqual(InteractionResult.NoPower, Mission.ExtractionConsole.ServerTryInteract(LocalClientId), "Sin vial, el ascensor no responde");

            yield return StandBefore(scanner);
            Assert.AreEqual(InteractionResult.Locked, scanner.ServerTryInteract(LocalClientId));
            Give(MissionItemRole.Vial);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual("Analizar la muestra", scanner.GetPrompt(), "Con el vial en cualquier hueco ofrece analizar");
            Assert.AreEqual(InteractionResult.Ok, scanner.ServerTryInteract(LocalClientId));
            Assert.IsTrue(scanner.IsAnalyzing, "El análisis tarda 12 s antes de completarse");
            Assert.IsFalse(scanner.IsScanned, "A mitad del análisis todavía no cuenta como analizado");
            Assert.IsFalse(scanner.IsLocked, "Ya tiene el vial dentro");
            Assert.IsFalse(Inventory.ServerHas(IdOf(MissionItemRole.Vial)), "El vial se queda en el escáner");
            Assert.AreEqual("Espera a que termine el análisis", Mission.Objective);
            yield return TeleportLocal(new Vector3(14f, 0.05f, 24.4f));
            Assert.AreEqual(InteractionResult.NoPower, Mission.ExtractionConsole.ServerTryInteract(LocalClientId), "A mitad del análisis el ascensor sigue sin responder");

            float wait = scanner.AnalysisDuration + 2f;
            while (!scanner.IsScanned && wait > 0f) { wait -= Time.deltaTime; yield return null; }
            Assert.IsTrue(scanner.IsScanned, "Al completar los 12 s cuenta como analizado");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(MissionStage.ActivateExtraction, Mission.Stage);
            yield return TeleportLocal(new Vector3(14f, 0.05f, 24.4f));
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(InteractionResult.Ok, Mission.ExtractionConsole.ServerTryInteract(LocalClientId));
        }

        [UnityTest]
        public IEnumerator TheCentralPanelTakesTwoFusesOnNormal()
        {
            yield return WaitGrounded();
            var generator = Mission.Generator;
            generator.ServerSetFusesRequired(2);
            yield return null;
            yield return TeleportLocal(new Vector3(10.5f, 0.05f, 6.5f));
            yield return new WaitForSeconds(0.6f);
            Give(MissionItemRole.Fuse);
            StringAssert.Contains("(0/2)", generator.GetPrompt());
            Assert.AreEqual(InteractionResult.Ok, generator.ServerTryInteract(LocalClientId), "Coloca el primero");
            Assert.IsFalse(generator.HasFuse, "Con uno no basta");
            Assert.AreEqual(1, generator.FusesPlaced);
            StringAssert.Contains("(1/2)", generator.GetPrompt());
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(InteractionResult.MissingFuse, generator.ServerTryInteract(LocalClientId));
            Give(MissionItemRole.Fuse);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(InteractionResult.Ok, generator.ServerTryInteract(LocalClientId), "Coloca el segundo");
            Assert.IsTrue(generator.HasFuse);
        }
    }
}
