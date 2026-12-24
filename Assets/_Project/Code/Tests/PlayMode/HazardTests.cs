using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Propuesta 001: cristales y latas, salida de emergencia de Dirección y sobresalto de las cápsulas.</summary>
    public class HazardTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private readonly List<Stimulus> heard = new();

        [TearDown]
        public void StopListening() => StimulusService.Emitted -= heard.Add;

        private static NoisyGround Ground(string name) => NoisyGround.All.First(g => g.name == name);

        /// <summary>Cruza los restos de lado a lado y devuelve lo que se oyó encima.</summary>
        private IEnumerator Cross(NoisyGround ground, bool sprint, bool crouch)
        {
            var input = player.GetComponent<PlayerInputReader>();
            Vector3 at = ground.transform.position;
            yield return TeleportLocal(at + new Vector3(-1.3f, 0.05f, 0f));
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            heard.Clear();
            for (float end = Time.time + (crouch ? 3f : 1.4f); Time.time < end;)
            {
                // Va y viene para no salirse de los restos.
                if (Mathf.Abs(player.transform.position.x - at.x) > 1.35f)
                    player.transform.rotation = Quaternion.Euler(0f, player.transform.position.x > at.x ? -90f : 90f, 0f);
                input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = sprint, CrouchHeld = crouch };
                yield return null;
            }
            input.Simulated = null;
        }

        [UnityTest]
        public IEnumerator DebrisIsLoudUnlessYouSneak()
        {
            yield return WaitGrounded();
            StimulusService.Emitted += heard.Add;
            var settings = StimulusService.Instance.Settings;
            foreach (var (name, type) in new[] { ("Cristales_Contencion_Celda", StimulusType.BrokenGlass), ("Latas_Almacen", StimulusType.LooseCans) })
            {
                var ground = Ground(name);
                yield return Cross(ground, sprint: true, crouch: false);
                float run = heard.Where(s => s.Type == type).Select(s => s.Intensity).DefaultIfEmpty(0f).Max();
                Assert.AreEqual(settings.IntensityOf(type), run, 0.01f, $"{name}: corriendo, entero");
                Assert.Greater(run, settings.IntensityOf(StimulusType.Run), "Más que correr por suelo limpio");
                foreach (var s in heard.Where(s => s.Type == type)) Assert.AreEqual(ground, NoisyGround.At(s.Position), "Solo suena encima");

                yield return Cross(ground, sprint: false, crouch: false);
                Assert.IsTrue(heard.Any(s => s.Type == type && s.Intensity > settings.IntensityOf(StimulusType.Walk)), $"{name}: caminando también se nota");

                yield return Cross(ground, sprint: false, crouch: true);
                var sneaking = heard.Where(s => s.Time > heard[0].Time + 0.9).ToArray();
                Assert.IsNotEmpty(sneaking);
                Assert.LessOrEqual(sneaking.Max(s => s.Intensity), 5f, $"{name}: agachado casi no se oye");
                yield return new WaitForSeconds(0.5f);
            }
            Assert.Less(settings.IntensityOf(StimulusType.LooseCans), settings.IntensityOf(StimulusType.BrokenGlass), "Las latas suenan menos que el cristal");
        }

        [UnityTest]
        public IEnumerator EveryDebrisPatchIsOnOpenFloorAndCanBeAvoided()
        {
            yield return WaitGrounded();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(8, NoisyGround.All.Count);
            foreach (var g in NoisyGround.All)
            {
                Vector3 at = g.transform.position;
                Assert.IsTrue(Physics.Raycast(at + Vector3.up * 0.4f, Vector3.down, out var hit, 0.6f, ~0, QueryTriggerInteraction.Ignore), g.name);
                Assert.AreEqual(at.y, hit.point.y, 0.03f, $"{g.name} está en el suelo");
                int free = 0;
                for (int i = 0; i < 16; i++)
                {
                    Vector3 around = at + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * 2f;
                    if (NoisyGround.At(around) == null && NavMesh.SamplePosition(around, out var n, 0.4f, NavMesh.AllAreas) && Mathf.Abs(n.position.y - at.y) < 0.5f) free++;
                }
                Assert.GreaterOrEqual(free, 4, $"{g.name} se puede rodear");
            }
        }

        [UnityTest]
        public IEnumerator EmergencyExitOpensOnlyFromInside()
        {
            yield return WaitGrounded();
            var door = Find<NetworkDoor>("Puerta_Alta_Direccion_Emergencia");
            Vector3 threshold = door.DoorwayCenter;
            Vector3 outside = new(threshold.x - 1.1f, 4.05f, threshold.z), inside = new(threshold.x + 1.1f, 4.05f, threshold.z);
            yield return TeleportLocal(outside);
            Assert.AreEqual("Solo se abre desde dentro", door.GetPrompt());
            Assert.AreEqual(InteractionResult.Locked, door.ServerTryInteract(LocalClientId));
            Assert.IsFalse(door.CreatureCanPass, "Cerrada, tampoco pasa una criatura");

            yield return TeleportLocal(inside);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Abrir salida de emergencia", door.GetPrompt());
            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId));
            Assert.IsTrue(door.IsOpen);
            yield return new WaitForSeconds(1f);

            // Y se sale andando.
            var input = player.GetComponent<PlayerInputReader>();
            player.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            for (float end = Time.time + 4f; player.transform.position.x > outside.x && Time.time < end;)
            {
                input.Simulated = new PlayerInputFrame { Move = Vector2.up };
                yield return null;
            }
            input.Simulated = null;
            Assert.LessOrEqual(player.transform.position.x, outside.x + 0.05f, "La salida está despejada");
        }

        [UnityTest]
        public IEnumerator StaringAtTheCapsuleWakesItOnceAndHurtsNobody()
        {
            yield return WaitGrounded();
            var scare = Object.FindAnyObjectByType<CapsuleScare>();
            Assert.AreEqual(3, scare.Count);
            int chosen = scare.Chosen;
            Assert.That(chosen, Is.InRange(0, 2));
            var figure = scare.Figure(chosen);
            Vector3 rest = figure.position;
            Assert.IsFalse(scare.IsAwake(chosen));
            StimulusService.Emitted += heard.Add;
            yield return TeleportLocal(new Vector3(rest.x + 1.3f, 0.05f, rest.z));
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, scare.Plays, "De espaldas no pasa nada");

            player.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            yield return new WaitForSeconds(scare.StareSeconds * 0.5f);
            Assert.AreEqual(0, scare.Plays, "Un vistazo no basta");
            heard.Clear();
            for (float end = Time.time + scare.StareSeconds; scare.Plays == 0 && Time.time < end;) yield return null;
            Assert.AreEqual(1, scare.Plays);
            yield return new WaitForSeconds(0.12f);
            Assert.IsTrue(scare.IsAwake(chosen), "Despierta");
            Assert.Greater(figure.position.x, rest.x + 0.03f, "Se lanza hacia quien mira");
            for (int i = 0; i < 60 && scare.Glow(chosen).intensity < 3f; i++) yield return null;
            Save("capsula_susto");
            yield return new WaitForSeconds(2.5f);
            Assert.Less(Vector3.Distance(figure.position, rest), 0.001f, "Y vuelve a su sitio");
            Assert.IsFalse(scare.IsAwake(chosen), "Dormida otra vez");
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned);
            Assert.IsEmpty(heard, "Ninguna criatura se entera");
            Assert.AreEqual(-1, scare.Chosen, "Solo una vez por partida");
        }

        [UnityTest]
        public IEnumerator CapsuleScareDoesNotTriggerThroughWall()
        {
            yield return WaitGrounded();
            var scare = Object.FindAnyObjectByType<CapsuleScare>();
            int chosen = scare.Chosen;
            Vector3 rest = scare.Figure(chosen).position;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "ParedPruebaCapsula";
            wall.transform.position = new Vector3(rest.x + 0.85f, 1.2f, rest.z);
            wall.transform.localScale = new Vector3(0.15f, 2.5f, 2.5f);
            try
            {
                yield return TeleportLocal(new Vector3(rest.x + 1.5f, 0.05f, rest.z));
                player.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                yield return new WaitForSeconds(scare.StareSeconds + 0.5f);
                Assert.AreEqual(0, scare.Plays, "No debe saltar el susto a través de una pared");
            }
            finally
            {
                Object.Destroy(wall);
            }
        }

        [UnityTest]
        public IEnumerator CaptureHazards()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            player.GetComponent<PlayerFlashlight>().ServerUse();
            foreach (var g in NoisyGround.All.ToArray())
            {
                yield return Look(g.transform.position + new Vector3(0f, 0.05f, -2.1f), g.transform.position);
                Save("restos_" + g.name);
            }
            var door = Find<NetworkDoor>("Puerta_Alta_Direccion_Emergencia").DoorwayCenter;
            yield return Look(new Vector3(door.x + 2f, 4.05f, door.z), door);
            Save("emergencia_dentro");
            yield return Look(new Vector3(door.x - 2f, 4.05f, door.z), door);
            Save("emergencia_fuera");
            var bald = Object.FindAnyObjectByType<CapsuleScare>().Figure(0).position;
            yield return Look(new Vector3(bald.x + 1.5f, 0.05f, bald.z), bald + Vector3.up * 1.4f);
            Save("capsula_calvo");
            var tank = Object.FindAnyObjectByType<CapsuleScare>().Figure(1).position;
            yield return Look(new Vector3(tank.x + 1.6f, 0.05f, tank.z), tank + Vector3.up * 1.4f);
            Save("capsula_normal");
        }

        private IEnumerator Look(Vector3 from, Vector3 at)
        {
            yield return TeleportLocal(from);
            player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(at - from, Vector3.up));
            yield return new WaitForSeconds(0.5f);
            player.GetComponent<PlayerCameraRig>().PlayerCamera.transform.LookAt(at);
        }

        private void Save(string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(rt);
        }
    }
}
