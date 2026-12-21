using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Cabrío en el laboratorio real.</summary>
    public class GoatTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "cabrio";

        private static CreatureAgent Spawn(Vector3 at, float yaw)
        {
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(at, 11);
            agent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return agent;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition(), what);
        }

        [UnityTest]
        public IEnumerator BleatsAndGoresWhoeverStays()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var agent = Spawn(new Vector3(0f, 0f, -4.5f), 0f);
            var vitals = player.GetComponent<PlayerVitals>();
            yield return Until(() => agent.State == CreatureState.Alert, 8f, "Levanta la cabeza. " + agent.Brain.Reason);
            float warned = Time.time;
            yield return Until(() => vitals.IsDowned, 8f, "Cornea a quien se queda quieto. " + agent.Brain.Reason);
            Assert.Greater(Time.time - warned, 1.9f, "Avisa con tiempo");
            yield return Until(() => agent.State == CreatureState.Retreat, 3f, "Se marcha");
        }

        [UnityTest]
        public IEnumerator SteppingAsideMakesItMiss()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 1f));
            var agent = Spawn(new Vector3(0f, 0f, -4.5f), 0f);
            bool crashed = false;
            agent.Acted += a => crashed |= a == CreatureAction.Crash;
            yield return Until(() => agent.State == CreatureState.Pounce, 12f, agent.Brain.Reason);
            Vector3 at = agent.transform.position;
            yield return TeleportLocal(new Vector3(1.5f, 0.05f, 1f));
            yield return Until(() => agent.State == CreatureState.Recover, 4f, agent.Brain.Reason);
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned, "Apartarse basta");
            Assert.Greater(Vector3.Distance(at, agent.transform.position), 3f, "Pasa de largo");
            Assert.Less(Mathf.Abs(agent.transform.position.x), 0.6f, "En línea recta");
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(crashed, "No se estampa ni se aturde");
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(agent.transform.position, out _, 0.5f, UnityEngine.AI.NavMesh.AllAreas), "No atraviesa la pared");
        }

        /// <summary>
        /// Partida del usuario (2026-12-14): se chocaba con cualquier cosa y se quedaba aturdido. En salas con muebles en medio
        /// debe rodearlos y acabar corneando a quien no se mueve, sin choques y sin quedarse clavado.
        /// </summary>
        public static readonly string[] FurnitureRooms = { "Laboratorio", "Laboratorio 2", "Almacén", "Bombas", "Archivo", "Dormitorios", "Quirófano", "Observación" };

        private static (Vector3 prey, Vector3 goat) FurnitureCase(string room) => room switch
        {
            "Laboratorio" => (new(-16f, 0f, 3.2f), new(-5f, 0f, -2.6f)),
            "Laboratorio 2" => (new(-9.8f, 0f, 7.6f), new(-15.6f, 0f, -2.6f)),
            "Almacén" => (new(12.6f, 0f, -9.8f), new(5.6f, 0f, -5.4f)),
            "Bombas" => (new(27.4f, 0f, -5f), new(18.4f, 0f, -8.6f)),
            "Archivo" => (new(26.4f, 0f, 6.8f), new(18.4f, 0f, 6.4f)),
            "Dormitorios" => (new(-16.4f, 0f, -11.6f), new(-9.2f, 0f, -11.6f)),
            "Quirófano" => (new(26.8f, 4f, -17f), new(22.4f, 4f, -21f)),
            _ => (new(8.4f, 4f, 2f), new(15f, 4f, 4.2f)),
        };

        /// <summary>
        /// Partida del usuario (2026-12-14): se chocaba con cualquier cosa y se quedaba aturdido. En salas con muebles en medio
        /// debe rodearlos y acabar corneando a quien no se mueve, sin choques y sin quedarse clavado.
        /// Una partida por sala: a la tercera cornada el jugador ya no se levanta.
        /// </summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator FindsItsWayAroundFurniture([ValueSource(nameof(FurnitureRooms))] string room)
        {
            yield return WaitGrounded();
            var vitals = player.GetComponent<PlayerVitals>();
            var (prey, goat) = FurnitureCase(room);
            yield return TeleportLocal(prey + Vector3.up * 0.05f);
            Assert.IsFalse(vitals.IsDowned);
            var agent = Spawn(goat, Quaternion.LookRotation(prey - goat).eulerAngles.y);
            int crashes = 0, charges = 0;
            agent.Acted += a => { if (a == CreatureAction.Crash) crashes++; if (a == CreatureAction.Leap) charges++; };
            float start = Time.time, still = 0f, worst = 0f, noise = 0f;
            Vector3 last = agent.transform.position;
            while (!vitals.IsDowned && Time.time - start < 30f)
            {
                if (Time.time >= noise)
                {
                    noise = Time.time + 2f;
                    SomethingWaits.World.StimulusService.TryEmit(SomethingWaits.World.StimulusType.StructureHit, player.transform.position, LocalClientId);
                }
                yield return null;
                bool should = agent.State is CreatureState.Chase or CreatureState.Investigate && agent.Brain.Speed > 0.1f && !agent.IsForcingDoor;
                still = should && Vector3.Distance(last, agent.transform.position) < 0.2f * Time.deltaTime ? still + Time.deltaTime : 0f;
                last = agent.transform.position;
                worst = Mathf.Max(worst, still);
            }
            string line = $"{room}: {(vitals.IsDowned ? "cornea" : "NO LLEGA")} en {Time.time - start:0.0} s, embestidas {charges}, choques {crashes}, parado {worst:0.0} s, {agent.State}/{agent.Brain.Reason} en {agent.transform.position}";
            Debug.Log("[Cabrío] " + line);
            Assert.Zero(crashes, line);
            Assert.Less(worst, 1f, line);
            Assert.IsTrue(vitals.IsDowned, line);
        }

        private static SomethingWaits.World.HidingSpot FindPasilloLocker()
        {
            SomethingWaits.World.HidingSpot best = null;
            float near = float.PositiveInfinity;
            var target = new Vector3(1.5f, 0f, 2.3f);
            foreach (var h in SomethingWaits.World.HidingSpot.All)
            {
                float d = Vector3.Distance(h.transform.position, target);
                if (d < near) { near = d; best = h; }
            }
            Assert.IsNotNull(best, "Debe existir un escondite en el pasillo central");
            return best;
        }

        [UnityTest]
        public IEnumerator SeesPlayerEnterHideoutAndFindsThemImmediately()
        {
            yield return WaitGrounded();
            var spot = FindPasilloLocker();
            // Jugador delante de la taquilla y a la vista del Cabrío en el pasillo.
            yield return TeleportLocal(spot.ExitPosition);
            var agent = Spawn(new Vector3(0f, 0f, -2.5f), 0f);
            var vitals = player.GetComponent<PlayerVitals>();

            // Espera a que el Cabrío lo vea claramente (atención suficiente) y luego el jugador entra en la taquilla delante de él.
            yield return Until(() => agent.Senses.AttentionOn(LocalClientId) >= 0.7f, 5f, "El Cabrío debe verlo antes de esconderse");
            Assert.AreEqual(SomethingWaits.World.InteractionResult.Ok, spot.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(SomethingWaits.World.HidingSpot.MoveSeconds + 0.1f);
            Assert.IsTrue(vitals.IsHidden);

            yield return Until(() => agent.State == CreatureState.Inspect || vitals.IsDowned, 8f, "Debe recordar el escondite e ir a buscarlo: " + agent.Brain.Reason);
            yield return Until(() => vitals.IsDowned, 8f, "Debe sacar al jugador que vio esconderse: " + agent.Brain.Reason);
        }

        [UnityTest]
        public IEnumerator HiddenPlayerSafeWithoutCluesAndFoundWithNearbyClue()
        {
            yield return WaitGrounded();
            var spot = FindPasilloLocker();
            var vitals = player.GetComponent<PlayerVitals>();
            // Apaga la linterna y se esconde sin que el Cabrío lo vea.
            var torch = player.GetComponent<PlayerFlashlight>();
            if (torch != null && torch.IsOn) torch.ServerUse();
            yield return TeleportLocal(spot.ExitPosition);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(SomethingWaits.World.InteractionResult.Ok, spot.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(SomethingWaits.World.HidingSpot.MoveSeconds + 0.1f);
            Assert.IsTrue(vitals.IsHidden);

            // El Cabrío aparece en el pasillo SIN haberlo visto esconderse.
            var agent = Spawn(new Vector3(0f, 0f, -5.5f), 0f);
            // Ruido lejos de la taquilla (6 m): no debe delatar el escondite.
            SomethingWaits.World.StimulusService.TryEmit(SomethingWaits.World.StimulusType.StructureHit, new Vector3(0f, 0f, -3.5f), LocalClientId);
            yield return new WaitForSeconds(3.5f);
            Assert.IsFalse(vitals.IsDowned, "Sin pistas junto al escondite no debe adivinar que el jugador está dentro");

            // Ahora se emite un ruido fuerte justo al lado de la taquilla: debe ir, inspeccionar y encontrarlo.
            // Con pista solo hay una probabilidad de dar con él: aquí se fuerza para que la prueba no dependa del azar.
            var sure = SomethingWaits.World.MatchDifficultySettings.DefaultNormal;
            sure.HideoutFindChance = 1f;
            agent.Brain.SetDifficulty(sure);
            SomethingWaits.World.StimulusService.TryEmit(SomethingWaits.World.StimulusType.StructureHit, spot.transform.position + Vector3.left * 0.5f, LocalClientId);
            yield return Until(() => agent.State == CreatureState.Inspect || vitals.IsDowned, 10f, "Con pista cercana debe revisar la taquilla: " + agent.Brain.Reason);
            yield return Until(() => vitals.IsDowned, 10f, "Al revisar con pista cercana debe descubrir al jugador: " + agent.Brain.Reason);
        }

        [UnityTest]
        public IEnumerator HoofFootstepsAndDistantCallUse3DSpatialAudioAndIntensifyWhenApproaching()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 10f));
            var agent = Spawn(new Vector3(0f, 0f, -8f), 0f);
            yield return Frames(3);
            var presence = agent.GetComponent<GoatPresence>();
            Assert.IsNotNull(presence);

            // Verifica configuración espacial 3D y alcance a distancia.
            Assert.AreEqual(1f, presence.FeetAudio.spatialBlend, 0.01f, "Pezuñas deben ser audio 3D");
            Assert.AreEqual(1f, presence.ThroatAudio.spatialBlend, 0.01f, "Gruñidos/llamadas deben ser audio 3D");
            Assert.AreEqual(AudioRolloffMode.Logarithmic, presence.FeetAudio.rolloffMode);
            Assert.GreaterOrEqual(presence.FeetAudio.maxDistance, 38f, "Las pezuñas deben oírse desde lejos");
            Assert.GreaterOrEqual(presence.ThroatAudio.maxDistance, 44f, "La llamada demoníaca debe oírse a distancia");
            Assert.IsNotNull(GoatSounds.HoofHeavy);
            Assert.IsNotNull(GoatSounds.DemonicGrowl);

            // Atrae al Cabrío hacia el jugador para que camine y dispare pasos de pezuñas.
            SomethingWaits.World.StimulusService.TryEmit(SomethingWaits.World.StimulusType.Machinery, new Vector3(0f, 0f, 6f), LocalClientId);
            float distFar = Vector3.Distance(agent.transform.position, player.transform.position);
            yield return Until(() => presence.HoofStepCount >= 3, 8f, "Deben sonar las pezuñas al moverse");
            float distNear = Vector3.Distance(agent.transform.position, player.transform.position);
            Assert.Less(distNear, distFar, "El Cabrío debe acercarse al origen del ruido");

            // Comprueba atenuación logarítmica 3D: más volumen/intensidad al acercarse (minDistance / distance).
            float gainFar = presence.FeetAudio.minDistance / Mathf.Max(presence.FeetAudio.minDistance, distFar);
            float gainNear = presence.FeetAudio.minDistance / Mathf.Max(presence.FeetAudio.minDistance, distNear);
            Assert.Greater(gainNear, gainFar, "Las pezuñas deben ganar claridad y volumen al acercarse");
        }

        [UnityTest]
        public IEnumerator CapturePoses()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            var stage = new CreatureStage();
            var agent = Spawn(new Vector3(0f, 0f, -29.4f), 0f);
            yield return Frames(3);
            agent.enabled = false;
            agent.GetComponent<GoatPresence>().enabled = false;
            agent.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            var body = agent.GetComponent<GoatAnimator>();
            IEnumerator Take(string name, CreatureState state, float yaw, float speed, CreatureAction action = CreatureAction.None, int frames = 0)
            {
                body.Shown = state;
                yield return stage.Walk(agent.transform, yaw, speed, 80);
                if (action != CreatureAction.None)
                {
                    body.OnActed(action);
                    yield return stage.Walk(agent.transform, yaw, 0f, frames);
                }
                stage.Shoot("cabrio_" + name);
            }
            stage.Camera.fieldOfView = 44f;
            yield return Take("1_quieto", CreatureState.Roam, 20f, 0f);
            yield return Take("2_anda", CreatureState.Roam, 90f, 1.5f);
            yield return Take("3_come", CreatureState.Feed, 60f, 0f);
            yield return Take("4_espalda", CreatureState.Roam, 200f, 0f);
            yield return Take("5_persigue", CreatureState.Chase, 55f, 3.7f);
            yield return Take("6_bala", CreatureState.Alert, 25f, 0f, CreatureAction.Screech, 40);
            yield return Take("7_rasca", CreatureState.Attack, 70f, 0f);
            yield return Take("8_embiste", CreatureState.Pounce, 65f, 8.5f);
            yield return Take("8b_cornea", CreatureState.Recover, 55f, 0f, CreatureAction.Strike, 14);
            yield return Take("8c_aturdido", CreatureState.Recover, 35f, 0f, CreatureAction.Crash, 50);
            var cam = stage.Camera;
            cam.transform.position = new Vector3(0.35f, 1.80f, -27.6f);
            cam.transform.LookAt(new Vector3(0f, 1.72f, -28.9f));
            cam.fieldOfView = 38f;
            body.Shown = CreatureState.Roam;
            yield return stage.Walk(agent.transform, 0f, 0f, 160); // que se le pase el aturdimiento
            yield return Take("9_cara", CreatureState.Roam, 0f, 0f);
            yield return Take("9b_cara", CreatureState.Alert, 0f, 0f, CreatureAction.Screech, 40);
            agent.GetComponent<GoatPresence>().enabled = true;
            yield return stage.Scare(agent.GetComponent<GoatJumpscare>(), player, "cabrio");
            stage.Release();
        }
    }
}
