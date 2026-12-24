using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Parte 4B: Sótano inundado (planta -1, y = -4).
    /// Comprueba las dos escaleras (Bombas y Dormitorios), navegación de criaturas a las 6 salas sin callejones,
    /// objetos alcanzables, ruido diferente en agua vs suelo seco, nivel del agua y panel de achique opcional.
    /// </summary>
    public class BasementTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static readonly Vector3 Security = new(0f, 0f, -18.6f);
        private static readonly Vector3 PumpsTop = new(17.5f, 0f, -8.6f);
        private static readonly Vector3 DormsTop = new(-10.6f, 0f, -6.8f);

        private static readonly (string name, Vector3 pos)[] Rooms =
        {
            ("Taller mantenimiento", new Vector3(-12f, -4f, -16f)),
            ("Archivo hundido", new Vector3(-12f, -4f, 2f)),
            ("Cisterna", new Vector3(5f, -4f, -15f)),
            ("Galería tuberías", new Vector3(5f, -4f, 3f)),
            ("Cuadros eléctricos", new Vector3(22f, -3.7f, -17f)),
            ("Sala de achique", new Vector3(20f, -4f, 4f)),
        };

        private static bool InBasement(Vector3 p) => p.y < -2f && p.x > -20f && p.x < 30f && p.z > -24f && p.z < 12f;

        private static NavMeshPath Path(Vector3 from, Vector3 to)
        {
            Assert.IsTrue(NavMesh.SamplePosition(from, out var a, 1.4f, NavMesh.AllAreas), $"Suelo navegable en {from}");
            Assert.IsTrue(NavMesh.SamplePosition(to, out var b, 1.4f, NavMesh.AllAreas), $"Suelo navegable en {to}");
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path), $"Camino de {from} a {to}");
            return path;
        }

        [UnityTest]
        public IEnumerator BothStairsConnectGroundFloorAndEveryBasementRoomForCreaturesAndPlayers()
        {
            yield return WaitGrounded();
            // Se baja y se sube por las dos escaleras (Bombas y Dormitorios) siempre abiertas.
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(PumpsTop, Rooms[5].pos).status, "Escalera 1: Bombas → Sala de achique");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Rooms[5].pos, PumpsTop).status, "Escalera 1: Sala de achique → Bombas");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(DormsTop, Rooms[0].pos).status, "Escalera 2: Dormitorios → Taller");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Rooms[0].pos, DormsTop).status, "Escalera 2: Taller → Dormitorios");

            // Las criaturas llegan desde Seguridad a las 6 salas del sótano y vuelven.
            foreach (var (name, pos) in Rooms)
            {
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Security, pos).status, $"Desde Seguridad hasta {name}");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(pos, Security).status, $"Vuelta desde {name} a Seguridad");
            }
            var rounds = GameObject.Find("Criatura").GetComponentsInChildren<Transform>()
                .Where(t => t.name.StartsWith("Ronda") && InBasement(t.position)).ToList();
            Assert.GreaterOrEqual(rounds.Count, 6, "Puntos de ronda en el sótano");
            foreach (var r in rounds)
                Assert.IsTrue(NavMesh.SamplePosition(r.position, out _, 1.0f, NavMesh.AllAreas), $"Ronda navegable en {r.position}");
        }

        /// <summary>Andando de verdad, no solo sobre el plano de navegación: ni escalones que frenen ni techos que tapen.</summary>
        [UnityTest]
        public IEnumerator APlayerWalksDownAndUpBothStairs()
        {
            yield return WaitGrounded();
            foreach (var (name, top, bottomZ, down) in new[] { ("Bombas", PumpsTop, -0.4f, 1f), ("Dormitorios", DormsTop, -13.8f, -1f) })
            {
                yield return TeleportLocal(top + Vector3.up * 0.05f);
                yield return Walk(down, z => (z - bottomZ) * down >= 0f);
                Assert.Less(player.transform.position.y, -3.7f, $"{name}: baja hasta el sótano, y está en {player.transform.position}");
                Assert.GreaterOrEqual((player.transform.position.z - bottomZ) * down, 0f, $"{name}: sale por abajo, y está en {player.transform.position}");
                yield return Walk(-down, z => (top.z - z) * down >= 0f);
                Assert.Greater(player.transform.position.y, -0.1f, $"{name}: vuelve a subir, y está en {player.transform.position}");
            }

            IEnumerator Walk(float direction, System.Func<float, bool> done)
            {
                var input = player.GetComponent<PlayerInputReader>();
                player.transform.rotation = Quaternion.Euler(0f, direction > 0f ? 0f : 180f, 0f);
                for (float end = Time.time + 10f; Time.time < end && !done(player.transform.position.z);)
                {
                    input.Simulated = new PlayerInputFrame { Move = Vector2.up };
                    yield return null;
                }
                input.Simulated = null;
            }
        }

        /// <summary>El ala se oculta de lejos, sus luces no se cuelan en la planta baja y al volver no enciende lo que ya estaba apagado.</summary>
        [UnityTest]
        public IEnumerator TheBasementHidesFromAfarAndItsLightsStayBelow()
        {
            yield return WaitGrounded();
            var wing = GameObject.Find("Ala_Sotano").GetComponent<WingVisibility>();
            var walls = GameObject.Find("Muros_Sotano").GetComponent<Renderer>();
            var red = GameObject.Find("Emergencia_Sot_6").GetComponentInChildren<Light>();
            Assert.IsFalse(GameObject.Find("Escaleras_Sotano").transform.IsChildOf(wing.transform), "Las escaleras se ven siempre");

            yield return TeleportLocal(Security);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(walls.enabled, "Desde Seguridad no se dibuja");
            Assert.IsFalse(red.enabled, "Ni luce");
            yield return TeleportLocal(PumpsTop);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(walls.enabled, "Desde Bombas se ve por el hueco");
            Assert.IsFalse(red.enabled, "La luz roja no atraviesa el suelo de Bombas");

            var off = GameObject.Find("Emergencia_Sot_1").GetComponent<Renderer>();
            yield return TeleportLocal(Rooms[5].pos);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(red.enabled && wing.Glow > 0.99f, "Abajo luce");
            off.enabled = false;
            yield return TeleportLocal(Security);
            yield return new WaitForSeconds(1f);
            yield return TeleportLocal(Rooms[5].pos);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(walls.enabled);
            Assert.IsFalse(off.enabled, "Lo apagado a propósito sigue apagado");
        }

        [UnityTest]
        public IEnumerator BasementSpotsAreReachableAndWaterChangesStepNoise()
        {
            yield return WaitGrounded();
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            Assert.IsTrue(scatter.LayoutValid, $"Reparto válido: {scatter.LastLayoutError}");
            var spots = scatter.Spots.Where(s => s.Zone == "Sotano").ToList();
            Assert.GreaterOrEqual(spots.Count, 8, "Puntos de objeto en el sótano");
            foreach (var s in spots)
            {
                Assert.AreEqual(-1, s.Floor, $"Planta -1 en {s.Id}");
                Assert.IsTrue(NavMesh.SamplePosition(s.Position, out _, 1.6f, NavMesh.AllAreas), $"Punto alcanzable: {s.Id}");
            }
            Assert.IsNotNull(GameObject.Find("Plano_Sotano"), "Plano del sótano colocado");

            // Ruido diferente en agua (Cisterna) vs suelo seco (Taller de mantenimiento).
            Vector3 wetPos = new(5f, -4f, -15f);
            Vector3 dryPos = new(-12f, -4f, -16f);
            Assert.IsTrue(FloodedWaterZone.IsFloodedAt(wetPos), "Cisterna empieza inundada");
            Assert.IsFalse(FloodedWaterZone.IsFloodedAt(dryPos), "Taller de mantenimiento está seco");
            Assert.IsTrue(FloodedWaterZone.TryGetStepFactor(wetPos, StimulusType.Walk, out float walkWet));
            Assert.IsTrue(FloodedWaterZone.TryGetStepFactor(wetPos, StimulusType.Run, out float runWet));
            Assert.Greater(walkWet, 1f, "Andar por agua hace más ruido");
            Assert.Greater(runWet, walkWet, "Correr por agua hace aún más ruido");
            Assert.IsFalse(FloodedWaterZone.TryGetStepFactor(dryPos, StimulusType.Walk, out _), "En seco no amplifica");
        }

        /// <summary>Usuario, 2026-12-24: compuerta bajo el agua, que solo se abre con el sótano vacío y siempre guarda algo.</summary>
        [UnityTest]
        public IEnumerator TheHatchOpensOnlyOnceTheWaterIsGoneAndHoldsItems()
        {
            yield return WaitGrounded();
            var panel = Find<BilgePumpPanel>("Panel_Achique");
            var hatch = Find<NetworkContainer>("Compuerta_Cisterna");
            var gun = Find<NetworkPickup>("Objeto_Compuerta_Lanzadardos");
            var syringe = Find<NetworkPickup>("Objeto_Compuerta_Jeringa");
            Vector3 mouth = new Vector3(hatch.transform.position.x, -4f, hatch.transform.position.z);

            // Pasar por encima de la tapa no hace caer a nadie.
            yield return TeleportLocal(mouth + Vector3.up * 0.15f);
            yield return Frames(20);
            Assert.Greater(player.transform.position.y, -4.05f, "Se puede pisar la tapa");
            yield return TeleportLocal(mouth + new Vector3(0f, 0.05f, 1.1f));
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(InteractionResult.Locked, hatch.ServerTryInteract(LocalClientId), "Con agua no se abre");
            StringAssert.Contains("vaciar el sótano", hatch.GetPrompt());
            PropPhoto.Take(mouth + new Vector3(0.9f, 1.5f, 1.6f), mouth, "compuerta_con_agua");
            Assert.IsTrue(NetworkContainer.Hides(gun.transform.position), "Con la tapa cerrada no se coge lo de dentro");

            panel.ServerSetWaterLevel(0f);
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(hatch.IsLocked, "En seco se suelta sola");
            Assert.IsFalse(hatch.IsOpen, "Pero la abre el jugador");
            PropPhoto.Take(mouth + new Vector3(0.9f, 1.5f, 1.6f), mouth, "compuerta_seca", 6f);
            Assert.AreEqual(InteractionResult.Ok, hatch.ServerTryInteract(LocalClientId), "En seco se abre");
            yield return new WaitForSeconds(1.6f);
            Assert.IsFalse(NetworkContainer.Hides(gun.transform.position), "Abierta se ve lo de dentro");
            PropPhoto.Take(mouth + new Vector3(0.35f, 1.5f, 1.0f), mouth, "compuerta_abierta", 6f);
            foreach (var item in new[] { gun, syringe })
            {
                Assert.AreEqual(InteractionResult.Ok, item.ServerTryInteract(LocalClientId), $"Se coge {item.name}");
                yield return new WaitForSeconds(0.6f);
            }
            // Con el hueco abierto, tampoco cabe una persona.
            yield return TeleportLocal(mouth + Vector3.up * 0.15f);
            yield return Frames(40);
            Assert.Greater(player.transform.position.y, -4.25f, "Nadie se cae dentro");
        }

        [UnityTest]
        public IEnumerator BilgePumpDrainsWaterEmitsNoiseAndIsOptionalForMission()
        {
            yield return WaitGrounded();
            var panel = Find<BilgePumpPanel>("Panel_Achique");
            Assert.IsNotNull(panel.Settings, "Panel de achique usa ScriptableObject");
            Assert.Greater(panel.WaterLevel01, 0.95f, "Empieza inundado");

            // Sin tocar el panel de achique, el reparto de la misión es completamente válido y se puede completar.
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            Assert.IsTrue(scatter.LayoutValid, "La misión es completable sin vaciar el sótano");

            int stimuliCount = 0;
            void OnStimulus(Stimulus s) { if (s.Type == StimulusType.Machinery) stimuliCount++; }
            StimulusService.Emitted += OnStimulus;
            try
            {
                // Puerta encadenada de la jaula del panel de achique (obliga a llevar Pinzas antes de poder llegar al panel).
                var cageDoor = Find<NetworkDoor>("Puerta_Jaula_Achique");
                Assert.IsTrue(cageDoor.IsLocked, "Puerta_Jaula_Achique empieza encadenada");
                Assert.IsNotNull(cageDoor.transform.Find("Hinge/Cadena"), "Puerta_Jaula_Achique muestra cadena");
                yield return TeleportLocal(cageDoor.DoorwayCenter + Vector3.left * 1.1f);
                Assert.AreEqual(InteractionResult.Locked, cageDoor.ServerTryInteract(LocalClientId), "Sin Pinzas no abre la jaula de achique");
                var inv = Object.FindAnyObjectByType<PlayerInventory>();
                var cageLock = cageDoor.GetComponent<KeyLock>();
                Assert.Greater(inv.ServerTryAdd(inv.Catalog.IdOf(cageLock.Key)), 0, "Añadir Pinzas al inventario");
                Assert.AreEqual(InteractionResult.Ok, cageDoor.ServerTryInteract(LocalClientId), "Cortar cadena de la jaula con Pinzas");
                Assert.IsFalse(cageDoor.IsLocked, "Jaula de achique desbloqueada");

                yield return TeleportLocal(panel.transform.position + Vector3.left * 1.1f);
                // Sin la herramienta requerida (Destornillador), el panel está bloqueado.
                Assert.IsTrue(panel.IsLocked, "El panel de achique empieza bloqueado");
                Assert.AreEqual(InteractionResult.Locked, panel.ServerTryInteract(LocalClientId), "Sin herramienta no se activa");

                // Con la herramienta requerida, se abre y activa el drenaje.
                var keyLock = panel.GetComponent<KeyLock>();
                Assert.IsNotNull(keyLock, "El panel tiene cerradura de herramienta");
                Assert.Greater(inv.ServerTryAdd(inv.Catalog.IdOf(keyLock.Key)), 0, "Añadir herramienta al inventario");

                Assert.AreEqual(InteractionResult.Ok, panel.ServerTryInteract(LocalClientId), "Activar bombas de achique con herramienta");
                yield return new WaitForSeconds(0.5f);
                Assert.IsFalse(panel.IsLocked, "Panel desbloqueado");
                Assert.IsTrue(panel.IsDraining, "Estado replicado drenando");
                Assert.Less(panel.WaterLevel01, 1f, "El nivel del agua baja");
                Assert.GreaterOrEqual(stimuliCount, 1, "Las bombas emiten ruido de maquinaria");

                // Al completar el drenaje, el suelo queda seco.
                panel.ServerSetWaterLevel(0f);
                yield return null;
                Assert.IsTrue(panel.IsDry, "Sótano drenado");
                Assert.IsFalse(FloodedWaterZone.IsFloodedAt(new Vector3(5f, -4f, -15f)), "Tras achicar ya no hay agua");

                // Puertas encadenadas del sótano (requieren Pinzas) presentes con su cadena visible.
                foreach (var doorName in new[] { "Puerta_Sot_Cisterna-Cuadros", "Puerta_Sot_Archivo-Galeria" })
                {
                    var door = Find<NetworkDoor>(doorName);
                    Assert.IsTrue(door.IsLocked, $"{doorName} empieza encadenada");
                    Assert.IsNotNull(door.transform.Find("Hinge/Cadena"), $"{doorName} muestra cadena");
                }
            }
            finally
            {
                StimulusService.Emitted -= OnStimulus;
            }
        }
    }
}
