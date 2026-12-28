using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Hound;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Dogdi en el Bioterio de verdad: aparece, sus rincones son justos, las puertas lo paran y no sale de allí.</summary>
    public class HoundTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static HoundHome Home => HoundHome.Current;

        private static HoundBrain BrainOf(CreatureAgent a) => (HoundBrain)a.Brain;

        private IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            var log = new List<string>();
            for (float t = 0f; t < seconds && !done(); t += Time.deltaTime)
            {
                if (Home.Agent != null && Home.Agent.Brain != null && (log.Count == 0 || !log[^1].EndsWith(Home.Agent.Brain.Reason))) log.Add($"{t:0.00} {Home.Agent.transform.position} {Home.Agent.State}: {Home.Agent.Brain.Reason}");
                yield return null;
            }
            var a = Home.Agent;
            Assert.IsTrue(done(), a == null ? what : $"{what}. Está en {a.transform.position}, {a.State} ({a.Brain.Reason}), rincón {BrainOf(a).Den}, a {Vector3.Distance(a.transform.position, player.transform.position):0.0} m; persona en {player.transform.position}\n{string.Join("\n", log)}");
        }

        /// <summary>El primer rincón desde el que se ve a alguien de pie a 5,5 m, y ese sitio.</summary>
        private static (int den, Vector3 at) OpenDen()
        {
            for (int i = 0; i < Home.Dens.Count; i++)
                for (int a = 0; a < 360; a += 15)
                {
                    Vector3 at = Home.Dens[i] + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 5.5f;
                    if (Vector3.Distance(at, Home.CellDoor) < 8f || !NavMesh.SamplePosition(at, out var hit, 0.3f, NavMesh.AllAreas)) continue;
                    if (NavMesh.Raycast(Home.Dens[i], hit.position, out _, NavMesh.AllAreas) || Physics.Linecast(Home.Dens[i] + Vector3.up * 0.8f, hit.position + Vector3.up * 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (NetworkDoor.All.Any(d => !d.IsOpen && Vector3.Distance(d.DoorwayCenter, hit.position) + Vector3.Distance(d.DoorwayCenter, Home.Dens[i]) < 7f)) continue;
                    return (i, hit.position);
                }
            throw new AssertionException("Ningún rincón con sitio delante");
        }

        private CreatureAgent SpawnAt(int den, Vector3 facing)
        {
            var agent = Home.ServerSpawn(7);
            agent.GetComponent<NavMeshAgent>().Warp(Home.Dens[den]);
            agent.transform.rotation = Quaternion.LookRotation(new Vector3(facing.x - Home.Dens[den].x, 0f, facing.z - Home.Dens[den].z));
            return agent;
        }

        [UnityTest]
        public IEnumerator AppearsInEveryLabMatchBesidesTheChosenOnes()
        {
            yield return WaitGrounded();
            HoundHome.Enabled = true;
            CreatureSpawner.Enabled = true;
            CreatureSpawner.DelayOverride = 0.5f;
            yield return RestoreMissionPower();
            yield return Until(() => CreatureAgent.All.Count == 2, 8f, "Dogdi y la elegida");
            CreatureSpawner.DelayOverride = null;
            Assert.AreEqual(MatchSetup.HoundId, Home.Agent.CreatureId);
            CollectionAssert.DoesNotContain(Object.FindAnyObjectByType<CreatureSpawner>().Spawned, Home.Agent, "No cuenta como una de las elegidas");
            Assert.IsTrue(Home.Territory.Contains(Home.Agent.transform.position + Vector3.up));
        }

        [UnityTest]
        public IEnumerator DensAreFairAndTwoStayDarkWithPower()
        {
            yield return WaitGrounded();
            var bad = new List<string>();
            Assert.That(Home.Dens.Count, Is.InRange(8, 10));
            var keys = Object.FindAnyObjectByType<ItemScatter>().Spots.Where(s => (s.AllowedRoles & MissionItemRole.CellKey) != 0).Select(s => s.Position).ToArray();
            Assert.GreaterOrEqual(keys.Length, 4);
            static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
            var path = new NavMeshPath();
            for (int i = 0; i < Home.Dens.Count; i++)
            {
                Vector3 den = Home.Dens[i];
                if (!NavMesh.SamplePosition(den, out _, 0.3f, NavMesh.AllAreas)) bad.Add($"{i} {den} no está en suelo pisable");
                if (Home.Cell.Contains(den + Vector3.up)) bad.Add($"{i} {den} dentro de la celda");
                foreach (var door in NetworkDoor.All) if (Flat(den, door.DoorwayCenter) < 3f) bad.Add($"{i} {den} junto a {door.name}");
                foreach (var k in keys) if (Flat(den, k) < 3f) bad.Add($"{i} {den} junto a un sitio de la llave {k}");
                for (int j = 0; j < i; j++)
                {
                    if (!NavMesh.CalculatePath(den, Home.Dens[j], NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) bad.Add($"Sin camino {i}-{j}");
                    else if (path.corners.Any(c => !Home.Territory.Contains(c + Vector3.up))) bad.Add($"De {i} a {j} sale del Bioterio");
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
            Assert.IsTrue(NavMesh.SamplePosition(Home.GuardPost, out _, 0.4f, NavMesh.AllAreas), "Puesto de guardia pisable");
            Assert.That(Flat(Home.GuardPost, Home.CellDoor), Is.InRange(5f, 7f));
            for (int i = 0; i < Home.Dens.Count; i++) Assert.IsTrue(Home.IsDark(i), $"Sin corriente, {i} está a oscuras");
            yield return RestoreMissionPower();
            yield return new WaitForSeconds(1f);
            Assert.GreaterOrEqual(Enumerable.Range(0, Home.Dens.Count).Count(Home.IsDark), 2, "Con corriente");
            Assert.Less(Enumerable.Range(0, Home.Dens.Count).Count(Home.IsDark), Home.Dens.Count, "Y otras se encienden");
        }

        [UnityTest]
        public IEnumerator BarksLeapsAndBringsYouDown()
        {
            yield return WaitGrounded();
            var (den, at) = OpenDen();
            yield return TeleportLocal(at);
            var agent = SpawnAt(den, at);
            var acted = new List<(CreatureAction action, float time)>();
            agent.Acted += a => acted.Add((a, Time.time));
            float seen = Time.time;
            yield return Until(() => acted.Any(a => a.action == CreatureAction.Leap), 6f, "Salta");
            Assert.GreaterOrEqual(acted.First(a => a.action == CreatureAction.Screech).time - seen, 1.45f, "Los ojos, antes");
            Assert.AreEqual(1, agent.GetComponent<HoundPresence>().VoiceCount, "Un ladrido, y no antes");
            Assert.IsTrue(agent.GetComponent<HoundPresence>().IsAudible);
            Assert.AreEqual("Salto", agent.GetComponent<HoundAnimator>().Playing);
            Assert.That(acted.First(a => a.action == CreatureAction.Leap).time - acted.First(a => a.action == CreatureAction.Screech).time, Is.InRange(0.6f, 0.95f));
            yield return Until(() => player.GetComponent<IVitals>().IsDowned, 4f, "Lo derriba");
            yield return Until(() => agent.State == CreatureState.Retreat, 1f, "Y se va");
            yield return new WaitForSeconds(4f);
            Assert.Greater(Vector3.Distance(agent.transform.position, player.transform.position), 5f);
        }

        [UnityTest]
        public IEnumerator AClosedDoorStopsItAndItPicksAnotherDen()
        {
            yield return WaitGrounded();
            var home = Home;
            // Recepción: con todas sus puertas cerradas, no puede salir.
            int inside = Enumerable.Range(0, home.Dens.Count).First(i => home.Dens[i].x < -2.5f && home.Dens[i].z < 45.5f);
            var agent = home.ServerSpawn(7);
            agent.GetComponent<NavMeshAgent>().Warp(home.Dens[inside]);
            foreach (var door in NetworkDoor.All) if (door.IsOpen) door.ServerSetOpen(false);
            yield return new WaitForSeconds(1f);
            var closed = NetworkDoor.All.Where(d => !d.IsOpen).ToArray();
            var tried = new HashSet<int>();
            agent.ServerStun(0.2f); // al espabilarse busca otro rincón
            for (float t = 0f; t < 16f; t += Time.deltaTime)
            {
                if (agent.State == CreatureState.Retreat) tried.Add(BrainOf(agent).Den);
                yield return null;
            }
            foreach (var door in closed) Assert.IsFalse(door.IsOpen, $"Ha abierto {door.name}");
            Assert.Greater(tried.Count, 1, "Prueba más de un rincón");
            Assert.IsFalse(agent.IsForcingDoor);
        }

        [UnityTest]
        public IEnumerator AfterAClosedDoorItStillReachesADenItCanReach()
        {
            yield return WaitGrounded();
            var home = Home;
            // Con las puertas cerradas no llega a todos, pero de la galería sale a los corrales.
            int[] gallery = Enumerable.Range(0, home.Dens.Count).Where(i => home.Dens[i].x > -2f && home.Dens[i].x < 22f && home.Dens[i].z < 46f).ToArray();
            var agent = home.ServerSpawn(7);
            agent.GetComponent<NavMeshAgent>().Warp(home.Dens[gallery[0]]);
            foreach (var door in NetworkDoor.All) if (door.IsOpen) door.ServerSetOpen(false);
            yield return new WaitForSeconds(1f);
            agent.ServerStun(0.2f);
            yield return Until(() => agent.State == CreatureState.Retreat && !gallery.Contains(BrainOf(agent).Den), 3f, "Elige uno cerrado");
            yield return Until(() => agent.State == CreatureState.Stalk, 25f, "Se esconde");
            Assert.AreNotEqual(gallery[0], BrainOf(agent).Den);
            Assert.Less(Vector3.Distance(agent.transform.position, home.Dens[BrainOf(agent).Den]), 1.6f, "En un rincón de verdad, no plantado ante una puerta");
        }

        [UnityTest]
        public IEnumerator WithTwoInSightItKeepsAfterTheOneItBarkedAt()
        {
            yield return WaitGrounded();
            var (den, at) = OpenDen();
            yield return TeleportLocal(at);
            Vector3 side = Vector3.Cross(Vector3.up, Home.Dens[den] - at).normalized;
            Vector3 beside = NavMesh.SamplePosition(at + side, out var hit, 0.6f, NavMesh.AllAreas) ? hit.position : at - side;
            var mate = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, beside + Vector3.up * 0.05f, Quaternion.identity);
            mate.GetComponent<Unity.Netcode.NetworkObject>().SpawnWithOwnership(77, destroyWithScene: true);
            yield return Frames(3);
            var agent = SpawnAt(den, at);
            yield return Until(() => agent.State == CreatureState.Alert, 8f, "Ladra");
            ulong target = agent.Brain.TargetId;
            bool leapt = false;
            agent.Acted += a => leapt |= a == CreatureAction.Leap;
            var victim = target == LocalClientId ? player.gameObject : mate;
            yield return Until(() => victim.GetComponent<IVitals>().IsDowned, 5f, "Derriba a quien ladró");
            Assert.IsTrue(leapt, "Y le salta");
            Assert.AreEqual(target, agent.Brain.TargetId);
        }

        [UnityTest]
        public IEnumerator ReadingANoteKeepsYouSafe()
        {
            yield return WaitGrounded();
            var note = Object.FindObjectsByType<ReadableNote>().First(n => n.name == "Nota_AvisoCelda");
            yield return TeleportLocal(note.transform.position + note.transform.forward * 1.1f - Vector3.up * note.transform.position.y + Vector3.up * 0.05f);
            motor.transform.rotation = Quaternion.LookRotation(-note.transform.forward);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(ReadableNote.ServerIsReading(LocalClientId));
            Assert.AreEqual(InteractionResult.Ok, note.ServerTryInteract(LocalClientId));
            yield return Frames(5);
            Assert.AreSame(note, ReadableNote.Open);
            Assert.IsTrue(ReadableNote.ServerIsReading(LocalClientId), "El host lo sabe");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(InteractionResult.Ok, note.ServerTryInteract(LocalClientId));
            yield return Frames(5);
            Assert.IsFalse(ReadableNote.ServerIsReading(LocalClientId), "Al dejarla");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(InteractionResult.Ok, note.ServerTryInteract(LocalClientId));
            yield return Frames(5);
            Assert.IsTrue(ReadableNote.ServerIsReading(LocalClientId));
            yield return TeleportLocal(new Vector3(10f, 0.05f, 50f));
            yield return Frames(10);
            Assert.IsFalse(ReadableNote.ServerIsReading(LocalClientId), "Al apartarse");
        }

        [UnityTest]
        public IEnumerator StaysInTheVivariumWhenYouRunOut()
        {
            yield return WaitGrounded();
            var agent = Home.ServerSpawn(7);
            // Junto a la salida del Muelle, con la puerta abierta y la presa ya fuera.
            Find<NetworkDoor>("Puerta_Bioterio_Muelle").ServerSetOpen(true);
            yield return new WaitForSeconds(1f);
            agent.GetComponent<NavMeshAgent>().Warp(new Vector3(33f, 0f, 37f));
            agent.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return TeleportLocal(new Vector3(35f, 0.05f, 37f) + Vector3.right * 2.5f);
            for (float t = 0f; t < 8f; t += Time.deltaTime)
            {
                Assert.IsTrue(Home.Territory.Contains(agent.transform.position + Vector3.up), $"{agent.transform.position}");
                yield return null;
            }
            Assert.IsFalse(player.GetComponent<IVitals>().IsDowned);
        }

        [UnityTest]
        public IEnumerator TheFeedSirenCallsItToo()
        {
            yield return WaitGrounded();
            var agent = Home.ServerSpawn(7);
            yield return new WaitForSeconds(0.5f);
            Vector3 trough = Home.Dens.OrderBy(d => Vector3.Distance(d, agent.transform.position)).ElementAt(1);
            Assert.IsTrue(agent.ServerCallToEat(trough, trough + Vector3.forward, 4f, 2f));
            Assert.IsTrue(agent.IsCalledToEat);
            yield return Until(() => agent.IsEating, 20f, "Llega y come");
        }

        [UnityTest]
        public IEnumerator TheTorchUpCloseDoesNotSaveYou()
        {
            yield return WaitGrounded();
            var (den, at) = OpenDen();
            yield return TeleportLocal(at);
            var agent = SpawnAt(den, at);
            Vector3 to = agent.transform.position + Vector3.up * 0.7f - (at + Vector3.up * 1.6f);
            motor.transform.rotation = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
            yield return Frames(3);
            var torch = player.GetComponent<SomethingWaits.Players.PlayerFlashlight>();
            if (!torch.IsOn) torch.RequestToggle();
            var acted = new List<CreatureAction>();
            agent.Acted += acted.Add;
            yield return Until(() => acted.Contains(CreatureAction.Growl), 1.4f, "Alumbrado, gruñe y se planta");
            Assert.IsTrue(torch.IsOn);
            yield return Until(() => acted.Contains(CreatureAction.Leap), 4f, "Y salta igual");
            yield return Until(() => player.GetComponent<IVitals>().IsDowned, 4f, "Lo derriba");
        }

        [UnityTest]
        public IEnumerator StalkingShowsOnlyItsEyes()
        {
            yield return WaitGrounded();
            var (den, at) = OpenDen();
            yield return TeleportLocal(at);
            var agent = SpawnAt(den, at);
            var animator = agent.GetComponent<HoundAnimator>();
            var presence = agent.GetComponent<HoundPresence>();
            Vector3 to = Home.Dens[den] - at;
            motor.transform.rotation = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
            yield return Until(() => agent.State == CreatureState.Stalk, 0.4f, "Acecha");
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                Assert.AreEqual(CreatureState.Stalk, agent.State);
                Assert.IsFalse(presence.IsAudible, "Acechando no se le oye");
                if (t > 0.6f) Assert.Less(ThreatSense.Level, 0.01f, "Ni lo delata el latido"); // el de la ronda tarda medio segundo en callarse
                yield return null;
            }
            Assert.IsTrue(presence.EyesOpen);
            Assert.AreEqual(1f, animator.EyeOpenness, 0.01f);
            Assert.AreEqual(0, presence.VoiceCount);
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;

            // Lo que ve la persona, con y sin él: solo pueden cambiar dos puntos rojos.
            var view = player.GetComponent<SomethingWaits.Players.PlayerCameraRig>().PlayerCamera;
            var (seen, w) = Shoot(view, "dogdi_acecho");
            foreach (var r in agent.GetComponentsInChildren<Renderer>()) r.enabled = false;
            yield return null;
            var (empty, _) = Shoot(view, "dogdi_acecho_sin");
            Vector3 head = view.WorldToViewportPoint(animator.Head.position);
            int red = 0, body = 0, h = seen.Length / w;
            for (int i = 0; i < seen.Length; i++)
            {
                if (Mathf.Abs(i % w / (float)w - head.x) > 0.12f || Mathf.Abs(i / w / (float)h - head.y) > 0.35f) continue;
                if (seen[i].r > 150 && seen[i].g < seen[i].r / 2 + 30 && empty[i].r < 120) red++;
                else if (Mathf.Abs(seen[i].g - empty[i].g) > 26) body++;
            }
            Assert.Greater(red, 12, "Los dos ojos se ven");
            Assert.Less(body, red * 6 + 60, "El cuerpo no");
        }

        [UnityTest]
        public IEnumerator EveryDarkDenIsDarkEnoughForItsSmile()
        {
            yield return WaitGrounded();
            var agent = Home.ServerSpawn(7);
            var smile = agent.GetComponent<HoundSmile>();
            yield return Frames(3);
            var wrong = new List<string>();
            for (int i = 0; i < Home.Dens.Count; i++)
            {
                Vector3 face = Home.Dens[i] + Vector3.up * 0.75f;
                float most = smile.BrightestLamp(face, out var lamp);
                Debug.Log($"[Prueba] rincón {i} {Home.Dens[i]} oscuro={Home.IsDark(i)} luz={most:0.000} de {(lamp != null ? lamp.name + " en " + lamp.transform.parent?.name + " a " + Vector3.Distance(lamp.transform.position, face).ToString("0.0") : "nadie")}");
                if (Home.IsDark(i) && smile.IsInLight(face)) wrong.Add($"{i}: {lamp.name} {most:0.000}");
            }
            Assert.IsEmpty(wrong, "Rincones a oscuras donde no sonríe: " + string.Join("; ", wrong));
        }

        [UnityTest]
        public IEnumerator ItsTeethGlowInTheDarkAndNeverInTheLight()
        {
            yield return WaitGrounded();
            var (den, at) = OpenDen();
            yield return TeleportLocal(at);
            var agent = SpawnAt(den, at);
            var animator = agent.GetComponent<HoundAnimator>();
            Vector3 to = Home.Dens[den] + Vector3.up * 0.7f - (at + Vector3.up * 1.6f);
            motor.transform.rotation = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
            yield return Until(() => agent.State == CreatureState.Stalk && animator.SmileGlow > 0.95f, 1.2f, "A oscuras le brillan los dientes");
            bool draws = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            var view = player.GetComponent<SomethingWaits.Players.PlayerCameraRig>().PlayerCamera;
            if (draws) Assert.Greater(RedInTheMouth("dogdi_sonrisa"), 12, "La sonrisa se ve en rojo");
            var torch = player.GetComponent<SomethingWaits.Players.PlayerFlashlight>();
            if (!torch.IsOn) torch.RequestToggle();
            yield return Until(() => animator.SmileGlow < 0.01f, 0.6f, "Alumbrado, se apagan");
            if (draws) Assert.Less(RedInTheMouth("dogdi_sonrisa_luz"), 4, "Con luz son dientes normales");
            yield return TeleportLocal(new Vector3(0f, 0.05f, -20f)); // la luz ya no lo echa: que no tenga a quién atacar
            yield return new WaitForSeconds(torch.Settings.ToggleCooldownSeconds + 0.05f); // dos pulsaciones seguidas: la segunda se ignora
            torch.RequestToggle();
            yield return Until(() => !torch.IsOn, 1f, "Apaga la linterna");
            // Alumbrado, se ha ido a otro rincón: por el camino puede pasar bajo una lámpara.
            yield return Until(() => agent.State == CreatureState.Stalk && animator.SmileGlow > 0.95f, 40f, "Otra vez a oscuras, vuelven");

            var lamp = new GameObject("Lampara de prueba").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 8f;
            lamp.intensity = 3f;
            lamp.transform.position = animator.Head.position + Vector3.up * 1.5f;
            lamp.transform.SetParent(animator.transform, true);
            animator.GetComponent<HoundSmile>().FindLamps();
            yield return Until(() => animator.SmileGlow < 0.01f, 0.6f, "Bajo una lámpara encendida, tampoco");
            lamp.enabled = false;
            yield return Until(() => animator.SmileGlow > 0.95f, 3f, "Si se apaga, sí");

            // Lo que añade la boca: por debajo de los ojos, para no contarlos a ellos.
            int RedInTheMouth(string name)
            {
                var (seen, w) = Shoot(view, name);
                int h = seen.Length / w, red = 0;
                float eyes = Mathf.Min(view.WorldToViewportPoint(animator.Bone("LeftEye").position).y, view.WorldToViewportPoint(animator.Bone("RightEye").position).y);
                Vector3 jaw = view.WorldToViewportPoint(animator.Bone("Jaw").position);
                for (int i = 0; i < seen.Length; i++)
                {
                    float x = i % w / (float)w, y = i / w / (float)h;
                    if (Mathf.Abs(x - jaw.x) < 0.05f && y < eyes - 0.024f && y > eyes - 0.09f && seen[i].r > 110 && seen[i].g < seen[i].r / 2) red++;
                }
                Debug.Log($"[Prueba] {name}: {red} puntos rojos en la boca");
                return red;
            }
        }

        /// <summary>De frente y a oscuras, a varias distancias: fotos para mirar que solo se ve una boca.</summary>
        [UnityTest]
        public IEnumerator OneSmileFromEveryDistance()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita gráficos");
            yield return WaitGrounded();
            var (den, at) = OpenDen();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -20f));
            var agent = SpawnAt(den, at);
            var animator = agent.GetComponent<HoundAnimator>();
            yield return Until(() => agent.State == CreatureState.Stalk && animator.SmileGlow > 0.95f, 5f, "A oscuras");
            var view = new GameObject("Camara de prueba").AddComponent<Camera>();
            view.CopyFrom(player.GetComponent<SomethingWaits.Players.PlayerCameraRig>().PlayerCamera);
            view.enabled = false;
            foreach (float away in new[] { 5f, 3f, 2.2f, 1.7f, 1.2f })
            {
                Vector3 face = animator.Head.position;
                view.transform.position = face + animator.Head.forward * away;
                view.transform.LookAt(face);
                Shoot(view, $"dogdi_una_sonrisa_{away * 10f:00}");
                yield return null;
            }
            Object.Destroy(view.gameObject);
        }

        private static (Color32[] pixels, int width) Shoot(Camera view, string name)
        {
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var before = view.targetTexture;
            view.targetTexture = target;
            view.Render();
#if UNITY_EDITOR
            // El editor compila los sombreadores aparte y mientras tanto no pinta lo que los usa: la foto buena es la de después.
            UnityEngine.Rendering.AsyncGPUReadback.Request(target).WaitForCompletion(); // hasta que no dibuja de verdad no los pide
            for (int i = 0; i < 500 && UnityEditor.ShaderUtil.anythingCompiling; i++) System.Threading.Thread.Sleep(10);
            view.Render();
#endif
            view.targetTexture = before;
            var pixels = Save(target, name);
            target.Release();
            return (pixels, 1280);
        }

        private static Color32[] Save(RenderTexture target, string name)
        {
            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            System.IO.Directory.CreateDirectory("BuildLogs/Captures");
            System.IO.File.WriteAllBytes($"BuildLogs/Captures/{name}.png", image.EncodeToPNG());
            var pixels = image.GetPixels32();
            Object.Destroy(image);
            return pixels;
        }

        [UnityTest]
        public IEnumerator EyesStayVisibleFromOutsideTheWing()
        {
            yield return WaitGrounded();
            var agent = Home.ServerSpawn(7);
            var own = agent.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(own, "Tiene cuerpo");
            foreach (var wing in Object.FindObjectsByType<WingVisibility>())
                foreach (var r in own) Assert.IsFalse(r.transform.IsChildOf(wing.transform));
            yield return TeleportLocal(new Vector3(0f, 0.05f, -20f));
            yield return new WaitForSeconds(0.5f);
            foreach (var r in own) Assert.IsTrue(r.enabled, r.name);
        }

        [UnityTest]
        public IEnumerator LightClosesItsEyesAndItsClawsAreHeard()
        {
            yield return WaitGrounded();
            var (den, at) = OpenDen();
            yield return TeleportLocal(at);
            var agent = SpawnAt(den, at);
            var presence = agent.GetComponent<HoundPresence>();
            Vector3 to = Home.Dens[den] - at;
            motor.transform.rotation = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
            yield return Frames(3);
            // Tras un ataque descansa, y entonces la luz sí lo echa.
            BrainOf(agent).RestForTests(20f);
            var torch = player.GetComponent<SomethingWaits.Players.PlayerFlashlight>();
            if (!torch.IsOn) torch.RequestToggle();
            yield return Until(() => agent.State == CreatureState.Retreat, 1.4f, "Se va");
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(presence.EyesOpen);
            Assert.Less(agent.GetComponent<HoundAnimator>().EyeOpenness, 0.05f, "Párpados cerrados");
            Assert.Greater(presence.ClawCount, 0, "Uñas en el suelo");
            Assert.AreEqual("Huida", agent.GetComponent<HoundAnimator>().Playing);
        }

        [UnityTest]
        public IEnumerator HowlsFarAwayOnlyWhenNobodyIsNear()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -20f));
            var presence = Home.ServerSpawn(7).GetComponent<HoundPresence>();
            yield return Until(() => presence.VoiceCount > 0, 6f, "Se le oye al empezar");
            Assert.IsTrue(presence.IsAudible);
        }

        /// <summary>Fotos de cada postura en el juego y del susto. Se miran a mano.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator PhotographIt()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            yield return WaitGrounded();
            Vector3 center = new(0f, 0f, -29.4f);
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31.5f));
            var prefab = session.Network.NetworkConfig.Prefabs.NetworkPrefabsLists.SelectMany(l => l.PrefabList).Select(p => p.Prefab).First(p => p.GetComponent<HoundAnimator>() != null);
            var go = Object.Instantiate(prefab, center, Quaternion.Euler(0f, 24f, 0f));
            foreach (var b in go.GetComponents<Behaviour>()) if (b is CreatureAgent or HoundPresence or NavMeshAgent) b.enabled = false;
            var animator = go.GetComponent<HoundAnimator>();
            var cam = new GameObject("Camara_Dogdi").AddComponent<Camera>();
            cam.enabled = false;
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 34f;
            var flash = new GameObject("Flash").AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.spotAngle = 80f;
            flash.range = 6f;
            flash.intensity = 16f;
            flash.shadows = LightShadows.Soft;
            foreach (var (name, at) in new[] { ("Sentado", 1f), ("Acecho", 1f), ("Aviso", 0.5f), ("Ladrido", 0.18f), ("Salto", 0.42f), ("Carrera", 0.1f), ("Mordisco", 0.42f), ("Huida", 0.2f), ("Comer", 0.42f), ("Aullido", 1.4f), ("Susto", 1.05f) })
            {
                animator.enabled = false;
                animator.Hold(name, at);
                cam.transform.position = center + new Vector3(0.75f, 0.85f, 2.3f);
                cam.transform.LookAt(center + Vector3.up * 0.5f);
                flash.transform.SetPositionAndRotation(cam.transform.position + new Vector3(-0.3f, 0.4f, 0f), cam.transform.rotation);
                yield return null;
                yield return null;
                Shoot(cam, "dogdi_" + name.ToLowerInvariant());
            }
            animator.enabled = true;
            flash.enabled = false;
            var view = player.GetComponent<SomethingWaits.Players.PlayerCameraRig>().PlayerCamera;
            var scare = go.GetComponent<HoundJumpscare>();
            // La cámara dibuja sola en la textura: la cara se coloca al final de cada fotograma, después de esta prueba.
            var screen = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            view.targetTexture = screen;
            scare.Play(view);
            Assert.IsTrue(scare.IsPlaying);
            float from = Time.time + CreatureJumpscare.JoltSeconds + CreatureJumpscare.BlackSeconds;
            foreach (float t in new[] { 0.2f, 0.52f, 0.8f, 1.0f, 1.3f })
            {
                while (Time.time < from + t) yield return null;
                Save(screen, $"dogdi_susto_{t * 100:000}");
            }
            view.targetTexture = null;
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(scare.IsPlaying);
        }
    }
}
