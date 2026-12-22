using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Muelle de carga (D-19, usuario 2026-12-17): ala nueva al este, abierta siempre.
    /// Se llega andando por sus dos entradas, tiene escondites, rondas y sitio para objetos y consolas.
    /// </summary>
    public class DockTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static readonly Vector3 Security = new(0f, 0f, -18.6f), Pumps = new(22f, 0f, -7f), Workshop = new(16f, 0f, -18f),
            DockCenter = new(51f, 0f, -5f), DockOffice = new(40f, 0f, 18f), DockBays = new(60f, 0f, -27f);

        private static bool InDock(Vector3 p) => p.x > 36f && p.x < 66f && p.z > -32f && p.z < 22f && p.y < 2f;

        private static NavMeshPath Path(Vector3 from, Vector3 to)
        {
            Assert.IsTrue(NavMesh.SamplePosition(from, out var a, 1f, NavMesh.AllAreas), $"Suelo navegable en {from}");
            Assert.IsTrue(NavMesh.SamplePosition(to, out var b, 1f, NavMesh.AllAreas), $"Suelo navegable en {to}");
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path), $"Camino de {from} a {to}");
            return path;
        }

        [UnityTest]
        public IEnumerator TheDockIsReachableFromTheStartThroughBothEntrances()
        {
            yield return null;
            // Cerrada, la puerta verde corta el paso a la criatura (como las de la tarjeta roja). Aquí se mira el trazado.
            Find<NetworkDoor>("Puerta_Oficina_Muelle").ServerSetLocked(false);
            Find<NetworkDoor>("Puerta_Muelle_Bombas").ServerSetLocked(false); // la cadena, igual hasta usar la cizalla
            yield return new WaitForSeconds(0.3f);
            foreach (var target in new[] { DockCenter, DockOffice, DockBays })
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Security, target).status, $"Desde Seguridad se llega a {target}");
            // Las dos entradas llevan a la nave: desde la sala de bombas y desde el taller, sin pasar por la otra.
            var fromPumps = Path(Pumps, DockCenter);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, fromPumps.status);
            Assert.IsTrue(fromPumps.corners.Any(c => c.x > 30f && c.x < 36.5f && c.z > -9f && c.z < -6.5f), "Desde bombas entra por su pasillo");
            var fromWorkshop = Path(Workshop, DockBays);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, fromWorkshop.status);
            Assert.IsTrue(fromWorkshop.corners.Any(c => c.z < -25.5f && c.x < 36.5f), "Desde el taller entra por el pasillo sur");
            // Y se puede dar la vuelta entera: bombas → muelle → taller sin volver por el laboratorio.
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(new Vector3(33f, 0f, -7.75f), new Vector3(28f, 0f, -27f)).status, "Bucle bombas-muelle-taller");
        }

        [UnityTest]
        public IEnumerator TheDockHasDoorsHidingSpotsAndRounds()
        {
            yield return null;
            var doors = Object.FindObjectsByType<NetworkDoor>().Select(d => d.name).ToList();
            foreach (var name in new[] { "Puerta_Bombas-Muelle", "Puerta_Muelle_Bombas", "Puerta_Taller-Muelle", "Puerta_Muelle_Taller" })
                Assert.Contains(name, doors, "Puerta " + name);
            var hides = Object.FindObjectsByType<HidingSpot>().Where(h => InDock(h.transform.position)).ToList();
            Assert.GreaterOrEqual(hides.Count, 4, "Escondites en el muelle");
            foreach (var h in hides)
                Assert.IsTrue(NavMesh.SamplePosition(h.transform.position + h.transform.forward * -0.9f, out _, 1.2f, NavMesh.AllAreas) ||
                              NavMesh.SamplePosition(h.transform.position, out _, 1.5f, NavMesh.AllAreas), $"Se llega a {h.name}");
            var rounds = GameObject.Find("Criatura").GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Ronda") && InDock(t.position)).ToList();
            Assert.GreaterOrEqual(rounds.Count, 8, "Las criaturas hacen ronda por el muelle");
            foreach (var r in rounds) Assert.IsTrue(NavMesh.SamplePosition(r.position, out _, 1f, NavMesh.AllAreas), $"Ronda en suelo: {r.position}");
            var consoles = Object.FindObjectsByType<NetworkGenerator>().Where(g => g.ZoneName == "Muelle").ToList();
            Assert.GreaterOrEqual(consoles.Count, 1, "Hay sitio para una consola de generador en el muelle");
            Assert.IsNotNull(GameObject.Find("Plano_Muelle"), "Plano de evacuación dentro del muelle");
        }

        [UnityTest]
        public IEnumerator TheUpperFloorExtensionConnectsTheNestTheLandingAndTheDock()
        {
            yield return null;
            // Cerradas, las puertas de color cortan el paso a la criatura (como las de la tarjeta roja). Aquí se mira el trazado.
            foreach (var name in new[] { "Puerta_Alta_Muestras_Rellano", "Puerta_Alta_Muestras_Nido", "Puerta_Alta_Caseta_Entreplanta" })
                Find<NetworkDoor>(name).ServerSetLocked(false);
            yield return new WaitForSeconds(0.3f);
            Vector3 samples = new(33f, 4f, -6f), mezzanine = new(38.6f, 4f, 1.5f), technical = new(26f, 4f, -10.6f), underStair = new(40.2f, 0f, -11.5f);
            foreach (var target in new[] { samples, mezzanine })
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(Security, target).status, $"Desde Seguridad se llega a {target}");
            // Muestras tiene dos puertas: el ala técnica (el nido) y el rellano de la escalera este.
            var fromNest = Path(technical, samples);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, fromNest.status);
            Assert.Less(PathLength(fromNest), 14f, "Del ala técnica a Muestras por su puerta, sin rodear");
            // La entreplanta baja a la nave por su escalera, sin dar la vuelta por la planta baja.
            var down = Path(mezzanine, underStair);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, down.status);
            Assert.Less(PathLength(down), 20f, "De la entreplanta a la nave por su escalera");
            foreach (var name in new[] { "Escondite_Taquilla_Muestras", "Escondite_Taquilla_Entreplanta" })
            {
                var hide = GameObject.Find(name);
                Assert.IsNotNull(hide, name);
                Assert.IsTrue(NavMesh.SamplePosition(hide.transform.position, out _, 1.5f, NavMesh.AllAreas), $"Se llega a {name}");
            }
            // Bajo la escalera no se pasa: hueco sin suelo navegable a media altura.
            Assert.IsFalse(NavMesh.SamplePosition(new Vector3(40.2f, 0f, -4.5f), out var under, 0.3f, NavMesh.AllAreas) && under.position.y < 0.5f,
                "No hay suelo navegable bajo la escalera de la entreplanta");
        }

        private static float PathLength(NavMeshPath path)
        {
            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return length;
        }

        [UnityTest]
        public IEnumerator NothingWalkableOnTopOfTheRacks()
        {
            yield return null;
            // Encima de una estantería (4,4 m) no puede haber suelo navegable: las criaturas aparecerían ahí arriba.
            foreach (float x in new[] { 42f, 48f, 54f, 60f })
                foreach (float z in new[] { -13f, 3f })
                    if (NavMesh.SamplePosition(new Vector3(x, 4.5f, z), out var hit, 0.6f, NavMesh.AllAreas))
                        Assert.Less(hit.position.y, 0.5f, $"Suelo navegable encima de la estantería en {x}, {z}");
        }

        [UnityTest]
        public IEnumerator TheCargoContainerCanBeEnteredByPlayersAndCreatures()
        {
            yield return WaitGrounded();
            Vector3 cargoDeep = new(57.1f, 0.1f, 17.4f);

            // Navegación completa de la nave al fondo del contenedor y de vuelta (las criaturas entran y salen).
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(DockCenter, cargoDeep).status, "Camino de la nave al fondo del contenedor");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Path(cargoDeep, DockCenter).status, "Camino del fondo del contenedor de vuelta a la nave");
            if (NavMesh.SamplePosition(new Vector3(56.5f, 2.7f, 17.4f), out var roofHit, 0.5f, NavMesh.AllAreas))
                Assert.Less(roofHit.position.y, 1.0f, "No debe haber suelo navegable encima del techo del contenedor");

            // El jugador entra de pie por la rampa hasta el fondo (> 3,5 m libres) y vuelve a salir.
            yield return TeleportLocal(new Vector3(52.2f, 0.05f, 17.4f));
            var input = player.GetComponent<PlayerInputReader>();
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            for (float end = Time.time + 5f; Time.time < end && player.transform.position.x < 57.0f;)
            {
                input.Simulated = new PlayerInputFrame { Move = Vector2.up };
                yield return null;
            }
            Assert.GreaterOrEqual(player.transform.position.x, 56.9f, "El jugador llega al fondo del contenedor de pie");
            Assert.GreaterOrEqual(player.transform.position.y, 0.08f, "El jugador pisa el suelo del contenedor (0,1 m)");

            player.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            for (float end = Time.time + 5f; Time.time < end && player.transform.position.x > 52.4f;)
            {
                input.Simulated = new PlayerInputFrame { Move = Vector2.up };
                yield return null;
            }
            input.Simulated = null;
            Assert.LessOrEqual(player.transform.position.x, 52.5f, "El jugador sale del contenedor sin atascarse");

            // Motivo para entrar (punto de objeto y nota), pero no es un escondite.
            static bool InCargo(Vector3 p) => p.x > 53.5f && p.x < 59.5f && p.z > 16.2f && p.z < 18.6f;
            Assert.IsTrue(Object.FindAnyObjectByType<ItemScatter>().Spots.Any(s => InCargo(s.Position)), "Debe haber al menos un punto de objeto dentro del contenedor");
            Assert.IsFalse(Object.FindObjectsByType<HidingSpot>().Any(h => InCargo(h.transform.position)), "El contenedor no debe ser un escondite");
            Assert.IsNotNull(GameObject.Find("Nota_Contenedor_Muelle"), "Debe existir la nota breve dentro del contenedor");
        }
    }
}
