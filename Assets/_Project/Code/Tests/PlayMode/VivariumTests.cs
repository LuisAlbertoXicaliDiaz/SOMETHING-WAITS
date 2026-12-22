using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Parte 3B: Bioterio (ala norte, planta baja).
    /// Comprueba las tres entradas con sus cerraduras, que no se pueda entrar en Criogenia ni Invernadero
    /// sin tarjeta/herramienta desde el Bioterio, navegación de criaturas a las 7 salas, objetos alcanzables,
    /// puertas de jaula y dispensador de pienso.
    /// </summary>
    public class VivariumTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static readonly Vector3 Security = new(0f, 0f, -18.6f);
        private static readonly Vector3 DockNorth = new(47.5f, 0f, 18f);
        private static readonly Vector3 CryoInside = new(-15.2f, 0f, 21f);
        private static readonly Vector3 GreenhouseInside = new(24f, 0f, 18f);

        private static readonly (string name, Vector3 pos)[] Rooms =
        {
            ("Recepción", new Vector3(-8f, 0f, 39f)),
            ("Galería", new Vector3(10f, 0f, 39f)),
            ("Lavado", new Vector3(29f, 0f, 39f)),
            ("Cuidador", new Vector3(-10f, 0f, 54f)),
            ("Frigorífica", new Vector3(-1f, 0f, 54f)),
            ("Corrales", new Vector3(14f, 0f, 51f)),
            ("Quirófano", new Vector3(30f, 0f, 50f)),
        };

        private static bool InVivarium(Vector3 p) => p.x > -14f && p.x < 36f && p.z > 32f && p.z < 62f && p.y < 2f;

        private static NavMeshPath Path(Vector3 from, Vector3 to)
        {
            Assert.IsTrue(NavMesh.SamplePosition(from, out var a, 1.2f, NavMesh.AllAreas), $"Suelo navegable en {from}");
            Assert.IsTrue(NavMesh.SamplePosition(to, out var b, 1.2f, NavMesh.AllAreas), $"Suelo navegable en {to}");
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path), $"Camino de {from} a {to}");
            return path;
        }

        [UnityTest]
        public IEnumerator FreeEntrance3WorksAndLockedWingsCannotBeBypassedFromVivarium()
        {
            yield return WaitGrounded();
            // Sin desbloquear nada, la Entrada 3 desde el Muelle permite llegar a todas las salas del Bioterio.
            var fromDock = Path(DockNorth, Rooms[1].pos);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, fromDock.status, "Entrada 3 libre desde el Muelle");

            // Las puertas hacia Criogenia (Tarjeta roja + Palanca) y hacia Invernadero (Desarmador) deben empezar cerradas con cerradura.
            var cryoOut = Find<NetworkDoor>("Puerta_Criogenia-Bioterio");
            var cryoIn = Find<NetworkDoor>("Puerta_Bioterio_Criogenia");
            var greenOut = Find<NetworkDoor>("Puerta_Invernadero-Bioterio");
            var dockOut = Find<NetworkDoor>("Puerta_Muelle-Bioterio");
            var dockIn = Find<NetworkDoor>("Puerta_Bioterio_Muelle");

            Assert.IsTrue(cryoOut.IsLocked, "Puerta Criogenia-Bioterio debe exigir Tarjeta roja");
            Assert.IsTrue(cryoIn.IsLocked, "Puerta Bioterio_Criogenia debe exigir Palanca");
            Assert.IsTrue(greenOut.IsLocked, "Puerta Invernadero-Bioterio debe exigir Desarmador");
            Assert.IsFalse(dockOut.IsLocked, "Entrada 3 (Muelle-Bioterio) siempre abierta sin cerradura");
            Assert.IsFalse(dockIn.IsLocked, "Entrada 3 (Bioterio-Muelle) siempre abierta sin cerradura");

            // Sin tarjeta ni herramienta, NO hay camino navegable desde el Bioterio hacia Criogenia ni hacia el Invernadero.
            yield return new WaitForSeconds(0.35f);
            Assert.AreNotEqual(NavMeshPathStatus.PathComplete, Path(Rooms[0].pos, CryoInside).status, "Sin llaves no se entra a Criogenia desde el Bioterio");
            Assert.AreNotEqual(NavMeshPathStatus.PathComplete, Path(Rooms[2].pos, GreenhouseInside).status, "Sin desarmador no se entra al Invernadero desde el Bioterio");

            // Al desbloquear cada entrada con lo que pide, se entra y se sale por las tres.
            cryoOut.ServerSetLocked(false);
            cryoIn.ServerSetLocked(false);
            greenOut.ServerSetLocked(false);
            yield return new WaitForSeconds(0.35f);

            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(CryoInside, Rooms[0].pos).status, "Entrada 1 (Criogenia ↔ Bioterio)");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Rooms[0].pos, CryoInside).status, "Salida 1 (Bioterio → Criogenia)");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(GreenhouseInside, Rooms[2].pos).status, "Entrada 2 (Invernadero ↔ Bioterio)");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Rooms[2].pos, GreenhouseInside).status, "Salida 2 (Bioterio → Invernadero)");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Rooms[2].pos, DockNorth).status, "Salida 3 (Bioterio → Muelle)");
        }

        [UnityTest]
        public IEnumerator CreaturesReachEveryRoomAndReturnWithNoDeadEnds()
        {
            yield return WaitGrounded();
            foreach (var (name, pos) in Rooms)
            {
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Security, pos).status, $"Camino desde Seguridad hasta {name}");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(pos, Security).status, $"Camino de vuelta desde {name} hasta Seguridad");
            }
            // Nada pisable sobre los techos del Bioterio.
            foreach (var (_, pos) in Rooms)
            {
                if (NavMesh.SamplePosition(pos + Vector3.up * 3.3f, out var roof, 0.5f, NavMesh.AllAreas))
                    Assert.Less(roof.position.y, 1.0f, $"No debe haber NavMesh sobre el techo en {pos}");
            }
            var rounds = GameObject.Find("Criatura").GetComponentsInChildren<Transform>()
                .Where(t => t.name.StartsWith("Ronda") && InVivarium(t.position)).ToList();
            Assert.GreaterOrEqual(rounds.Count, 10, "Puntos de ronda repartidos por el Bioterio");
            foreach (var r in rounds)
                Assert.IsTrue(NavMesh.SamplePosition(r.position, out _, 1.0f, NavMesh.AllAreas), $"Ronda válida en {r.position}");
        }

        [UnityTest]
        public IEnumerator VivariumSpotsAreReachableAndMissionLayoutRemainsValid()
        {
            yield return WaitGrounded();
            var scatter = Object.FindAnyObjectByType<ItemScatter>();
            Assert.IsNotNull(scatter);
            Assert.IsTrue(scatter.LayoutValid, $"El reparto de la misión debe ser válido: {scatter.LastLayoutError}");
            var vivSpots = scatter.Spots.Where(s => s.Zone == "Bioterio").ToList();
            Assert.GreaterOrEqual(vivSpots.Count, 8, "Debe haber puntos de objeto en el Bioterio");
            foreach (var s in vivSpots)
                Assert.IsTrue(NavMesh.SamplePosition(s.Position, out _, 1.6f, NavMesh.AllAreas), $"Punto de objeto alcanzable: {s.Id}");
            Assert.IsNotNull(GameObject.Find("Plano_Bioterio"), "Plano del Bioterio colocado");
        }

        [UnityTest]
        public IEnumerator CageDoorAndFeedDispenserEmitNoiseAndRespectCooldown()
        {
            yield return WaitGrounded();
            var cageDoor = Find<NetworkDoor>("Puerta_Jaula_1");
            var dispenser = Find<FeedDispenser>("Dispensador_Pienso");
            Assert.IsNotNull(dispenser.Settings, "El dispensador usa ScriptableObject de balance");

            int stimuliCount = 0;
            void OnStimulus(Stimulus s) { stimuliCount++; }
            StimulusService.Emitted += OnStimulus;
            try
            {
                // Abrir puerta de jaula emite ruido que oyen las criaturas.
                yield return TeleportLocal(cageDoor.transform.position + Vector3.back * 1.1f);
                cageDoor.ServerTryInteract(LocalClientId);
                yield return null;
                Assert.GreaterOrEqual(stimuliCount, 1, "La puerta de jaula debe emitir estímulo sonoro");

                // Activar dispensador de pienso emite ruido, pasa a estado activo y bloquea reintentos inmediatos.
                int before = stimuliCount;
                yield return TeleportLocal(dispenser.transform.position + Vector3.back * 1.2f);
                Assert.AreEqual(InteractionResult.Ok, dispenser.ServerTryInteract(LocalClientId), "Primer uso del dispensador");
                yield return null;
                Assert.IsTrue(dispenser.IsDispensing, "Estado replicado en marcha");
                Assert.Greater(stimuliCount, before, "El dispensador emite estímulo sonoro para atraer criaturas");
                Assert.AreEqual(InteractionResult.Busy, dispenser.ServerTryInteract(LocalClientId), "Respeta la espera / bloqueo mientras suena");
            }
            finally
            {
                StimulusService.Emitted -= OnStimulus;
            }
        }
    }
}
