using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Fase 2: el Rastreador en el laboratorio real, con host real.</summary>
    public class CreatureTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [TearDown] public void WallBack() => SomethingWaits.Creatures.Resident.ResidentWallBody.ForceOff = false;

        private CreatureSpawner Spawner => Object.FindAnyObjectByType<CreatureSpawner>();
        private PlayerVitals Vitals => player.GetComponent<PlayerVitals>();

        private CreatureAgent Spawn(Vector3 at, float yaw)
        {
            var agent = Spawner.ServerSpawn(at, 11);
            agent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return agent;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition(), what);
        }

        private static bool Reaches(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var a, 1f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var b, 1f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        /// <summary>Salas que empiezan cerradas con palanca, desarmador o tarjeta roja: despacho, invernadero, criogenia y observación (arriba).</summary>
        private static bool InLockedRoom(Vector3 p) => p.y < 2f
            ? (p.x < -13.2f && p.z is > 5f and < 12f) || (p.x is > 16f and < 30f && p.z is > 10f and < 24.5f) || (p.x < -12f && p.z is > 12f and < 26.5f) // invernadero y criogenia sin muelle ni bioterio
            : p.x is > 6f and < 18f && p.z is > -4f and < 10f || p.x < 6f && p.z > 2f // Observación; subestación y galería, detrás de ella
              || p.x is > 30f and < 36.5f && p.z is > -14f and < 0f // D-20: Muestras, tras las puertas azules
              || p.x is > 35.5f and < 39.6f && p.z is > 6.4f and < 13.5f; // D-20: la caseta de la entreplanta, tras la verde

        /// <summary>Usuario, 2026-12-15: entran en el conducto detrás de quien huye, más despacio y reptando por debajo del techo.</summary>
        /// <summary>Partida del usuario (2026-12-15): al aparecer una criatura el juego daba un tirón generando sus sonidos.</summary>
        [UnityTest]
        public IEnumerator CreatureSoundsAreReadyBeforeAnyCreatureAppears()
        {
            Assert.AreEqual(MatchSetup.Creatures.Length + 1, CreatureSoundWarmup.Registered, // y Dogdi, que no entra en el sorteo
                 "Todas las criaturas registran sus sonidos");
            yield return new WaitForSeconds(4f); // la generación previa reparte el trabajo en fotogramas
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -6f), 1, "huesped");
            watch.Stop();
            Assert.IsNotNull(agent);
            Assert.Less(watch.ElapsedMilliseconds, 60, "Aparecer ya no genera sonidos en ese momento");
            Object.Destroy(agent.gameObject);
        }

        [UnityTest]
        public IEnumerator ItCrawlsThroughTheDuctAfterSomeone()
        {
            SomethingWaits.Creatures.Resident.ResidentWallBody.ForceOff = true; // el de la pared no usa conductos (D-22); se prueba el antiguo
            yield return WaitGrounded();
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(-4f, 0f, -15.5f), out var a, 1f, NavMesh.AllAreas), "Suelo en la boca de A");
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(-4f, 0f, -4.5f), out var c, 1f, NavMesh.AllAreas), "Suelo en la boca de C");
            Assert.IsTrue(NavMesh.CalculatePath(a.position, c.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "Hay camino por dentro del conducto A-C");
            Camera cam = null;
            RenderTexture rt = null;
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                cam = new GameObject("Foto_Conducto").AddComponent<Camera>();
                cam.fieldOfView = 70f;
                cam.nearClipPlane = 0.05f;
                rt = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam.targetTexture = rt;
                cam.enabled = false;
            }
            foreach (var (id, name) in MatchSetup.Creatures.Take(MatchSetup.CountIn(MatchMap.Laboratorio)))
            {
                var agent = Spawner.ServerSpawn(new Vector3(0f, 0f, 0f), 11, id);
                var pose = agent.GetComponent<CreatureBodyPose>();
                Assert.IsNotNull(pose, $"{name}: lleva la postura de reptar");
                var nav = agent.GetComponent<NavMeshAgent>();
                yield return null;
                nav.Warp(new Vector3(-4f, 0f, -10f));
                agent.transform.rotation = Quaternion.identity;
                yield return new WaitForSeconds(0.6f);
                Assert.IsTrue(agent.IsCrawling, $"{name}: dentro del conducto repta");
                Assert.AreEqual(1f, pose.Amount, 1e-3f, name);
                Assert.LessOrEqual(pose.LastHeight, CreatureBodyPose.MaxCrawlHeight + 0.08f, $"{name}: no atraviesa el techo del conducto (1,25 m)");
                var bones = agent.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s => s.bones).Where(b => b != null).Distinct().ToArray();
                float floor = agent.transform.position.y;
                float highest = bones.Max(b => b.position.y - floor);
                float lowestLimb = bones.Where(b => b.name.Contains("Hand") || b.name.Contains("Foot") || b.name.Contains("Fingers")).Min(b => b.position.y - floor);
                float widest = bones.Max(b => Mathf.Abs(b.position.x + 4f));
                Assert.Less(highest, 1.1f, $"{name}: hueso más alto ({highest:0.00} m) por debajo de 1,1 m");
                Assert.Less(lowestLimb, 0.12f, $"{name}: manos o pies deben tocar el suelo ({lowestLimb:0.00} m < 0,12 m)");
                Assert.Less(widest, 0.72f, $"{name}: ningún hueso debe salirse por las paredes del conducto (|x+4| = {widest:0.00} m < 0,72 m)");
                if (cam != null)
                {
                    // Fotos para revisar a ojo: de frente dentro del conducto y desde la boca de C, con una luz.
                    var light = new GameObject("Luz").AddComponent<Light>();
                    light.type = LightType.Point;
                    light.range = 6f;
                    light.intensity = 5f;
                    light.transform.position = new Vector3(-4f, 1f, -8.5f);
                    foreach (var (tag, from) in new[] { ("frente", new Vector3(-4f, 0.6f, -7.6f)), ("lado", new Vector3(-4.55f, 0.9f, -11.4f)) })
                    {
                        Vector3 at = agent.transform.position + Vector3.up * 0.35f;
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                        var late = cam.gameObject.AddComponent<RenderAfterPoses>();
                        string file = $"BuildLogs/Captures/conducto_{id}_{tag}.png";
                        late.Shot = () =>
                        {
                            cam.Render();
                            RenderTexture.active = rt;
                            var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                            shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                            RenderTexture.active = null;
                            System.IO.Directory.CreateDirectory("BuildLogs/Captures");
                            System.IO.File.WriteAllBytes(file, shot.EncodeToPNG());
                            Object.Destroy(shot);
                        };
                        yield return null;
                        yield return null;
                        Object.Destroy(late);
                    }
                    Object.Destroy(light.gameObject);
                }
                nav.Warp(new Vector3(0f, 0f, 0f));
                yield return new WaitForSeconds(0.6f);
                Assert.IsFalse(agent.IsCrawling, $"{name}: fuera, de pie");
                Assert.AreEqual(0f, pose.Amount, 1e-3f, name);
                agent.GetComponent<NetworkObject>().Despawn();
                yield return null;
            }
            if (cam != null) { Object.Destroy(cam.gameObject); rt.Release(); }
        }

        /// <summary>Usuario, 2026-12-15: las 6 criaturas ven y consiguen agarrar/golpear a un jugador agachado dentro del conducto.</summary>
        [UnityTest]
        public IEnumerator EveryCreatureCanSeeAndStrikeInTheDuct(
            [Values("rastreador", "huesped", "observador", "trepador", "residente", "cabrio")] string creatureId)
        {
            SomethingWaits.Creatures.Resident.ResidentWallBody.ForceOff = true; // el de la pared no usa conductos (D-22); se prueba el antiguo
            yield return WaitGrounded();
            var input = player.GetComponent<PlayerInputReader>();
            input.Simulated = new PlayerInputFrame { CrouchHeld = true };
            try
            {
                yield return TeleportLocal(new Vector3(-4f, 0.05f, -9.5f));
                player.transform.rotation = Quaternion.identity; // mirando a +Z, de espaldas a la criatura
                yield return new WaitForSeconds(0.4f);

                var agent = Spawner.ServerSpawn(new Vector3(-4f, 0f, -12.0f), 11, creatureId);
                agent.transform.rotation = Quaternion.identity; // mirando a +Z hacia el jugador
                yield return null;
                // Un sonido en el sitio del jugador evita que el Observador gire hacia una ronda detrás antes de fijarse (igual que ObserverTests).
                StimulusService.TryEmit(StimulusType.StructureHit, player.transform.position, LocalClientId);
                yield return Until(() => agent.IsCrawling, 1f, $"{creatureId}: debe estar reptando dentro del conducto");
                yield return Until(() => agent.LastPercepts.SeesPrey, 3f, $"{creatureId}: debe ver al jugador dentro del conducto");
                yield return Until(() => Vitals.IsDowned, 12f, $"{creatureId}: su golpe debe alcanzar al jugador dentro del conducto (estado={agent.State})");
            }
            finally
            {
                input.Simulated = null;
            }
        }

        [UnityTest]
        public IEnumerator NavigationCoversTheLabAndRespectsLockedDoorsAndTheDuct()
        {
            yield return WaitGrounded();
            Vector3 corridor = new(0f, 0f, 0f), containment = new(0f, 0f, 17.2f);
            foreach (var t in Spawner.Territory)
                Assert.AreEqual(!InLockedRoom(t.position) && !(t.position.z is > 14f and < 26.5f && t.position.x is > -12f and < 16f), Reaches(corridor, t.position), $"{t.name} {t.position} sin energía");
            // Un punto de aparición solo puede ser inaccesible por estar en una sala cerrada (CreatureSpawner lo descarta), y deben quedar varios.
            foreach (var t in Spawner.SpawnPoints)
                Assert.IsTrue(InLockedRoom(t.position) || Reaches(corridor, t.position), $"{t.name} {t.position}");
            Assert.GreaterOrEqual(Spawner.SpawnPoints.Count(t => Reaches(corridor, t.position)), 5, "Sitios donde puede aparecer");
            Assert.GreaterOrEqual(Spawner.Ducts.Length, 12);
            foreach (var t in Spawner.Ducts)
            {
                Assert.IsTrue(InLockedRoom(t.position) || Reaches(corridor, t.position), $"{t.name} {t.position}: la rejilla da a un sitio alcanzable, o a una sala cerrada de la que se sale por la propia rejilla");
                Assert.IsTrue(NavMesh.SamplePosition(t.position, out var front, 0.25f, NavMesh.AllAreas) && Mathf.Abs(front.position.y - t.position.y) < 0.2f, $"{t.name} {t.position}: cabe delante de la rejilla");
            }
            Assert.IsFalse(NavMesh.SamplePosition(new Vector3(0f, 3.5f, 0f), out _, 0.3f, NavMesh.AllAreas), "Los tejados no son suelo");
            // Usuario, 2026-12-15: las criaturas siguen a los jugadores por el conducto, reptando (antes era un refugio).
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(-4f, 0f, -10f), out var duct, 0.5f, NavMesh.AllAreas), "Las criaturas caben en el conducto A-C");
            Assert.AreEqual(1 << MetalCrawlway.NavArea, duct.mask, "Dentro es la zona «gatear»");
            Assert.IsFalse(Reaches(corridor, new Vector3(0f, 0f, -28f)), "La esclusa está cerrada antes de empezar");

            // La energía vuelve cuando la misión tiene el fusible y sus generadores en marcha. El recorrido a pie lo prueba LabMissionTests.
            var mission = LabMission.Instance;
            yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));
            Assert.AreEqual(InteractionResult.Ok, mission.EntryConsole.ServerTryInteract(LocalClientId));
            for (int f = 0; f < 4 && !mission.Generator.HasFuse; f++) mission.Generator.ServerInstallFuse();
            foreach (var g in mission.GeneratorCandidates) if (g.IsCandidateActive) g.ServerForcePowered();
            yield return Until(() => mission.IsPowered, 3f, "La misión restaura la energía");
            yield return Until(() => Reaches(corridor, containment), 3f, "Con energía puede entrar en contención");

            foreach (var door in NetworkDoor.All.ToArray()) if (door.CreatureCanPass) door.ServerSetOpen(true);
            yield return new WaitForSeconds(2.5f);
            // La cerradura manda aunque haya energía. El invernadero y criogenia tienen otra entrada, por la contención.
            foreach (var t in Spawner.Territory)
            {
                bool otherWayIn = t.position.y < 2f && t.position.z > 12f;
                Assert.AreEqual(!InLockedRoom(t.position) || otherWayIn, Reaches(corridor, t.position), $"{t.name} {t.position} con energía");
            }
            foreach (var door in NetworkDoor.All.ToArray())
                if (door.IsLocked)
                {
                    door.ServerSetLocked(false);
                    door.ServerSetOpen(true);
                }
            yield return new WaitForSeconds(2.5f);
            foreach (var t in Spawner.Territory) Assert.IsTrue(Reaches(corridor, t.position), $"{t.name} con las puertas abiertas");
        }

        [UnityTest]
        public IEnumerator SeesWarnsChasesAndDownsAPlayerAndTheMissionIsLost()
        {
            yield return WaitGrounded();
            var entry = LabMission.Instance.EntryConsole;
            yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));
            entry.ServerTryInteract(LocalClientId);
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            player.GetComponent<PlayerFlashlight>().ServerUse(); // con luz avisa antes de perseguir
            var agent = Spawn(new Vector3(0f, 0f, -8f), 0f);
            float spawned = Time.time;
            yield return Until(() => agent.State == CreatureState.Alert, 5f, "Debe verlo");
            Assert.IsFalse(Vitals.IsDowned);
            yield return Until(() => agent.State == CreatureState.Chase, 3f, "Debe perseguir");
            yield return Until(() => Vitals.IsDowned, 10f, "Debe alcanzarlo si no se mueve");
            Assert.Greater(Time.time - spawned, 2.5f, "Nunca sin margen de reacción");
            Assert.AreEqual(CreatureState.Retreat, agent.State);
            yield return Until(() => Vitals.WillRecover, 1f, "En solitario hay una segunda oportunidad");
            yield return Until(() => Vector3.Distance(agent.transform.position, player.transform.position) > 5f, Vitals.Settings.SecondWindSeconds, "Se aleja antes de que se levante. " + agent.transform.position + " → " + agent.Brain.Goal);
            Assert.AreNotEqual(MissionStage.Failed, LabMission.Instance.Stage);
            yield return Until(() => !Vitals.IsDowned, Vitals.Settings.SecondWindSeconds, "Se levanta por su cuenta");
            yield return new WaitForSeconds(Vitals.Settings.ProtectedSeconds + 0.1f);
            Assert.IsTrue(Vitals.ServerHit(Vector3.zero));
            yield return Until(() => LabMission.Instance.Stage == MissionStage.Failed, 4f, "La segunda caída es la derrota");
        }

        /// <summary>Usuario, 2026-12-23: sin linterna también ataca. Se acerca callado y salta desde la oscuridad.</summary>
        [UnityTest]
        public IEnumerator WithoutATorchItCreepsUpAndPounces()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            var agent = Spawn(new Vector3(0f, 0f, -8f), 0f);
            float spawned = Time.time;
            yield return Until(() => agent.State == CreatureState.Stalk, 5f, "Se acerca callado. " + agent.Brain.Reason);
            yield return Until(() => agent.State == CreatureState.Pounce, 8f, "Salta sin avisar con un chillido");
            yield return Until(() => Vitals.IsDowned, 12f, "Si no te mueves, te alcanza");
            Assert.Greater(Time.time - spawned, 2.5f, "Nunca sin margen de reacción");
        }

        [UnityTest]
        public IEnumerator DoesNotSeeThroughWalls()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(4f, 0.05f, -8f)); // almacén, tabique por medio
            var agent = Spawn(new Vector3(0f, 0f, -8f), 90f);
            yield return Frames(3);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(agent.LastPercepts.SeesPrey);
            Assert.Zero(agent.Senses.AttentionOn(LocalClientId));
        }

        [UnityTest]
        public IEnumerator ForcesAClosedDoorToReachANoise()
        {
            yield return WaitGrounded();
            var door = Find<NetworkDoor>("Puerta_B-D");
            var agent = Spawn(new Vector3(0f, 0f, -6f), 0f);
            yield return Frames(5);
            StimulusService.TryEmit(StimulusType.StructureHit, new Vector3(6f, 0f, -6f), StimulusService.Instance ? LocalClientId : 0);
            yield return Until(() => agent.State == CreatureState.Investigate, 1f, "Debe oírlo");
            yield return Until(() => agent.IsForcingDoor, 4f, "Debe pararse en la puerta");
            float started = Time.time;
            Assert.IsFalse(door.IsOpen);
            yield return Until(() => door.IsOpen, 5f, "Debe forzarla");
            Assert.Greater(Time.time - started, agent.Definition.DoorSecondsCalm * 0.8f, "Cerrar la puerta da tiempo");
            yield return Until(() => agent.transform.position.x > 4f, 6f, "Y pasar");
        }

        [UnityTest]
        public IEnumerator FollowsATrailRoundTheCorner()
        {
            yield return WaitGrounded();
            Find<NetworkDoor>("Puerta_B-C_Sur").ServerSetOpen(true);
            yield return new WaitForSeconds(1.2f);
            var agent = Spawn(new Vector3(0f, 0f, -9f), 180f);
            double now = Time.timeAsDouble;
            var trail = TrailService.Instance.Field;
            for (int i = 0; i < 7; i++) trail.Add(42, new Vector3(0f, 0f, -8f + i), now - 20 + i);
            for (int i = 0; i < 10; i++) trail.Add(42, new Vector3(-1f - i, 0f, -2f), now - 13 + i);
            yield return Until(() => agent.State == CreatureState.Track, 2f, "Debe oler el rastro");
            yield return Until(() => Vector3.Distance(agent.transform.position, new Vector3(-10f, 0f, -2f)) < 1.6f, 14f, "Debe llegar al final del rastro");
        }

        [UnityTest]
        public IEnumerator WaterBreaksTheTrail()
        {
            yield return WaitGrounded();
            var field = TrailService.Instance.Field;
            field.Clear();
            var scent = player.GetComponent<TrailEmitter>();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -4f));
            yield return TeleportLocal(new Vector3(0f, 0.05f, -6f));
            int before = field.Count;
            Assert.Greater(before, 0, "Al moverse deja rastro");
            yield return TeleportLocal(new Vector3(-0.35f, 0.05f, -11.4f));
            Assert.IsTrue(scent.IsWashed);
            int wet = field.Count;
            yield return TeleportLocal(new Vector3(0f, 0.05f, -8f));
            yield return TeleportLocal(new Vector3(0f, 0.05f, -2f));
            Assert.AreEqual(wet, field.Count, "Mojado no deja rastro");
        }

        [UnityTest]
        public IEnumerator FollowsANoiseUpTheStairs()
        {
            yield return WaitGrounded();
            foreach (string d in new[] { "Puerta_A-Escalera", "Puerta_Alta_Recepcion" }) Find<NetworkDoor>(d).ServerSetOpen(true);
            yield return new WaitForSeconds(1.2f);
            var agent = Spawn(new Vector3(7.6f, 0f, -22.4f), 90f);
            yield return Frames(5);
            StimulusService.TryEmit(StimulusType.StructureHit, new Vector3(11.0f, 4f, -22.2f), LocalClientId);
            yield return Until(() => agent.transform.position.y > 3.7f, 16f, "Sube la escalera hasta el ruido");
        }

        [UnityTest]
        public IEnumerator OnlyTheHostCanWriteItsState()
        {
            yield return WaitGrounded();
            var agent = Spawn(new Vector3(0f, 0f, -9f), 0f);
            yield return null;
            foreach (var field in typeof(CreatureAgent).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                if (field.GetValue(agent) is NetworkVariableBase v) Assert.AreEqual(NetworkVariableWritePermission.Server, v.WritePerm);
            Assert.AreEqual(Unity.Netcode.Components.NetworkTransform.AuthorityModes.Server, agent.GetComponent<Unity.Netcode.Components.NetworkTransform>().AuthorityMode);
        }
    }

    /// <summary>La aparición automática: solo tras autorizar la entrada y con margen.</summary>
    public class CreatureSpawnTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override bool CreatureEnabled => true;

        [UnityTest]
        public IEnumerator EveryCreatureOfTheRosterIsReadyToBeSent()
        {
            yield return WaitGrounded();
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            Assert.GreaterOrEqual(spawner.Roster.Entries.Length, 3);
            foreach (var e in spawner.Roster.Entries)
            {
                Assert.Greater(e.Weight, 0f, e.Id);
                Assert.IsNotNull(e.Prefab.GetComponent<CreatureAgent>().Definition, e.Id);
                Assert.IsNotNull(e.Prefab.GetComponent<CreatureJumpscare>(), e.Id + " tiene su propio susto");
                Assert.IsTrue(session.Network.NetworkConfig.Prefabs.NetworkPrefabsLists.Any(l => l.Contains(e.Prefab.gameObject)), e.Id + " está en la lista de red");
            }
        }

        [UnityTest]
        public IEnumerator AppearsFarAwayAfterTheEntryIsAuthorized()
        {
            yield return WaitGrounded();
            Assert.IsEmpty(CreatureAgent.All);
            yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));
            LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(2f);
            Assert.IsEmpty(CreatureAgent.All, "Hay un margen de entrada");
            Time.timeScale = 8f;
            try { yield return new WaitForSeconds(25f); }
            finally { Time.timeScale = 1f; }
            yield return Frames(5);
            Assert.AreEqual(1, CreatureAgent.All.Count);
            // Una sola y la misma hasta el final: volver a pedirla no la cambia.
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            Assert.AreEqual("rastreador", spawner.ChosenId);
            CreatureSpawner.ForcedId = null;
            for (int seed = 1; seed < 20; seed++) Assert.AreEqual("rastreador", spawner.ServerChoose(seed));
            Assert.Greater(Vector3.Distance(CreatureAgent.All[0].transform.position, player.transform.position), 12f);
        }
    }
}
