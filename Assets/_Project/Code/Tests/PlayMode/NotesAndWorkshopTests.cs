using System.Collections;
using System.Collections.Generic;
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
    /// <summary>Propuesta 001: notas legibles, taller con conducto, goteras, vuelta de la luz y sirena del ascensor.</summary>
    public class NotesAndWorkshopTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private readonly List<Stimulus> heard = new();

        [TearDown]
        public void StopListening() => StimulusService.Emitted -= heard.Add;

        private void LookAt(Vector3 target)
        {
            Vector3 to = target - player.GetComponent<IPrey>().Eyes;
            player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(to, Vector3.up));
        }

        [UnityTest]
        public IEnumerator EveryNoteIsOnAWallAndCanBeRead()
        {
            yield return WaitGrounded();
            yield return new WaitForSeconds(0.5f);
            var notes = Object.FindObjectsByType<ReadableNote>().Where(n => !n.IsMap && n.name != "Nota_DiarioNoche").ToArray(); // el diario está en el regazo del cuidador, no en una pared: CellTests
            Assert.AreEqual(55, notes.Length); // 25 (con la de los tubos), las 21 de historia (Lore_), las 3 de fallos del encargo 010, las 2 de la Muestra 07 (encargo 013) las 3 del ala oeste y el aviso de la celda
            Assert.IsTrue(notes.Any(n => n.name == "Nota_Muestras_07"), "Falta la nota de la Muestra 07 en Muestras");
            Assert.IsTrue(notes.Any(n => n.name == "Nota_Direccion_Muestra07"), "Falta la nota junto al cadáver de Dirección");
            var expectedCreatures = new[]
            {
                "Nota_Criatura_Rastreador", "Nota_Criatura_Huesped", "Nota_Criatura_Observador",
                "Nota_Criatura_Trepador", "Nota_Criatura_Residente", "Nota_Criatura_Cabrio",
            };
            foreach (var name in expectedCreatures)
                Assert.IsTrue(notes.Any(n => n.name == name), $"Falta el documento de criatura: {name}");
            var hidingSpots = Object.FindObjectsByType<HidingSpot>();
            var doors = NetworkDoor.All;
            StimulusService.Emitted += heard.Add;
            foreach (var note in notes)
            {
                Vector3 outward = -note.transform.forward, at = note.transform.position;
                float floor = at.y > 2.5f ? 4f : at.y < -1f ? -4f : 0f;
                Assert.IsTrue(Physics.Raycast(at + outward * 0.3f, -outward, out var wall, 0.6f, ~0, QueryTriggerInteraction.Ignore), $"{note.name}: hay pared detrás");
                Assert.Less(Mathf.Abs(Vector3.Dot(wall.point - at, outward)), 0.06f, $"{note.name}: pegada a la pared");
                Assert.IsFalse(Physics.CheckSphere(at + outward * 0.22f, 0.12f, ~0, QueryTriggerInteraction.Ignore), $"{note.name}: el frente no debe quedar dentro de una pared ni mueble");
                foreach (var spot in hidingSpots)
                {
                    if (Mathf.Abs(spot.transform.position.y - floor) > 1.5f) continue;
                    Vector2 d = new(spot.transform.position.x - at.x, spot.transform.position.z - at.z);
                    Assert.GreaterOrEqual(d.magnitude, 0.85f, $"{note.name}: no debe tapar el escondite {spot.name}");
                }
                foreach (var door in doors)
                {
                    if (door == null || Mathf.Abs(door.transform.position.y - floor) > 1.5f) continue;
                    Vector2 d = new(door.DoorwayCenter.x - at.x, door.DoorwayCenter.z - at.z);
                    Assert.GreaterOrEqual(d.magnitude, 1.0f, $"{note.name}: no debe tapar la puerta {door.name}");
                }
                Assert.IsNotEmpty(note.Title);
                Assert.That(note.Body.Length, Is.InRange(60, 650), note.name);

                Vector3 stand = at + outward * 1.1f;
                stand.y = floor;
                Assert.IsTrue(NavMesh.SamplePosition(stand, out var near, 0.7f, NavMesh.AllAreas), $"{note.name}: se llega andando");
                yield return TeleportLocal(near.position + Vector3.up * 0.05f);
                LookAt(at);
                yield return Frames(3);
                Assert.AreEqual(note, player.GetComponent<PlayerInteractor>().FindTarget(), $"{note.name}: se puede apuntar a ella");
                heard.Clear();
                note.RequestInteract();
                yield return Frames(3);
                Assert.AreEqual(note, ReadableNote.Open, note.name);
                Assert.AreEqual("Dejar de leer", note.GetPrompt());
                Assert.IsEmpty(heard.Where(s => s.Type is not (StimulusType.Walk or StimulusType.Crouch or StimulusType.Run)), "Leer no hace ruido");
            }

            // Se cierra al mirar a otro lado, al alejarse y al volver a pulsar.
            var last = ReadableNote.Open;
            player.transform.rotation *= Quaternion.Euler(0f, 180f, 0f);
            yield return Frames(3);
            Assert.IsNull(ReadableNote.Open, "Dar la espalda la cierra");
            LookAt(last.transform.position);
            yield return new WaitForSeconds(0.5f);
            last.RequestInteract();
            yield return Frames(3);
            Assert.AreEqual(last, ReadableNote.Open);
            yield return new WaitForSeconds(0.5f);
            last.RequestInteract();
            yield return Frames(3);
            Assert.IsNull(ReadableNote.Open);
        }

        [UnityTest]
        public IEnumerator EveryFloorPlanCanBeOpenedClosedAndClearsDoors()
        {
            yield return WaitGrounded();
            yield return new WaitForSeconds(0.4f);
            var plans = Object.FindObjectsByType<ReadableNote>().Where(n => n.IsMap).ToArray();
            Assert.AreEqual(8, plans.Length, "Deben existir los 8 planos de pared (con muelle, bioterio, sótano y ala oeste)");
            foreach (var name in new[] { "Plano_Seguridad", "Plano_Taller", "Plano_Recepcion", "Plano_CruceEste", "Plano_Muelle", "Plano_Bioterio", "Plano_Sotano" })
                Assert.IsTrue(plans.Any(p => p.name == name), $"Falta el plano interactuable: {name}");

            var doors = NetworkDoor.All;
            foreach (var plan in plans)
            {
                Assert.IsNotNull(plan.MapTexture, $"{plan.name}: debe tener textura de planta");
                Vector3 outward = -plan.transform.forward, at = plan.transform.position;
                float floor = at.y > 2.5f ? 4f : at.y < -1f ? -4f : 0f;
                Assert.IsTrue(Physics.Raycast(at + outward * 0.3f, -outward, out var wall, 0.6f, ~0, QueryTriggerInteraction.Ignore), $"{plan.name}: hay pared detrás");
                Assert.Less(Mathf.Abs(Vector3.Dot(wall.point - at, outward)), 0.06f, $"{plan.name}: pegado a la pared");
                Assert.IsFalse(Physics.CheckSphere(at + outward * 0.22f, 0.12f, ~0, QueryTriggerInteraction.Ignore), $"{plan.name}: el frente no debe quedar dentro de una pared");
                foreach (var door in doors)
                {
                    if (door == null || Mathf.Abs(door.transform.position.y - floor) > 1.5f) continue;
                    Vector2 d = new(door.DoorwayCenter.x - at.x, door.DoorwayCenter.z - at.z);
                    Assert.GreaterOrEqual(d.magnitude, 1.0f, $"{plan.name}: no debe tapar la puerta {door.name}");
                }

                Vector3 stand = at + outward * 1.25f;
                stand.y = floor;
                Assert.IsTrue(NavMesh.SamplePosition(stand, out var near, 0.7f, NavMesh.AllAreas), $"{plan.name}: se llega andando");
                yield return TeleportLocal(near.position + Vector3.up * 0.05f);
                LookAt(at);
                yield return Frames(3);
                Assert.AreEqual(plan, player.GetComponent<PlayerInteractor>().FindTarget(), $"{plan.name}: se puede apuntar al plano");
                Assert.AreEqual("Ver mapa", plan.GetPrompt(), plan.name);

                plan.RequestInteract();
                yield return Frames(3);
                Assert.AreEqual(plan, ReadableNote.Open, $"{plan.name}: pulsar E abre el mapa");
                Assert.AreEqual("Cerrar mapa", plan.GetPrompt(), plan.name);

                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null
                    && (plan.name == "Plano_Seguridad" || plan.name == "Plano_Recepcion"))
                {
                    string file = plan.name == "Plano_Seguridad" ? "BuildLogs/Captures/mapa_planta_baja.png" : "BuildLogs/Captures/mapa_planta_alta.png";
                    yield return CaptureMapPreview(plan, file);
                }

                yield return new WaitForSeconds(0.4f);
                plan.RequestInteract();
                yield return Frames(3);
                Assert.IsNull(ReadableNote.Open, $"{plan.name}: volver a pulsar E cierra el mapa");
            }

            // Se cierra solo al alejarse.
            var first = plans[0];
            Vector3 front = first.transform.position - first.transform.forward * 1.25f;
            front.y = (first.transform.position.y > 4f ? 4f : 0f) + 0.05f;
            yield return TeleportLocal(front);
            LookAt(first.transform.position);
            yield return new WaitForSeconds(0.4f);
            first.RequestInteract();
            yield return Frames(3);
            Assert.AreEqual(first, ReadableNote.Open);
            yield return TeleportLocal(new Vector3(0f, 0.05f, 0f));
            yield return Frames(3);
            Assert.IsNull(ReadableNote.Open, "Al alejarse el mapa se cierra solo");
        }

        private IEnumerator CaptureMapPreview(ReadableNote plan, string file)
        {
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var late = cam.gameObject.AddComponent<RenderAfterPoses>();
            late.Shot = () =>
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null;

                // Oscurece el fondo y compone el plano en grande con el punto rojo de «usted está aquí» (equivalente visual a NoteHud.DrawMap).
                var bg = shot.GetPixels32();
                for (int i = 0; i < bg.Length; i++)
                {
                    bg[i].r = (byte)(bg[i].r * 0.35f);
                    bg[i].g = (byte)(bg[i].g * 0.35f);
                    bg[i].b = (byte)(bg[i].b * 0.35f);
                }
                shot.SetPixels32(bg);

                var tex = plan.MapTexture;
                int imgH = 576;
                int imgW = Mathf.RoundToInt(imgH * ((float)tex.width / tex.height));
                var mapRt = RenderTexture.GetTemporary(imgW, imgH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tex, mapRt);
                RenderTexture.active = mapRt;
                var mapTex = new Texture2D(imgW, imgH, TextureFormat.RGB24, false);
                mapTex.ReadPixels(new Rect(0, 0, imgW, imgH), 0, 0);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(mapRt);

                int ox = (1280 - imgW) / 2, oy = (720 - imgH) / 2;
                shot.SetPixels(ox, oy, imgW, imgH, mapTex.GetPixels());
                int mx = ox + Mathf.RoundToInt(imgW * Mathf.Clamp01(plan.MapMarkerUv.x));
                int my = oy + Mathf.RoundToInt(imgH * Mathf.Clamp01(plan.MapMarkerUv.y));
                for (int dy = -9; dy <= 9; dy++)
                    for (int dx = -9; dx <= 9; dx++)
                        if (dx * dx + dy * dy <= 81)
                            shot.SetPixel(Mathf.Clamp(mx + dx, 0, 1279), Mathf.Clamp(my + dy, 0, 719), dx * dx + dy * dy <= 49 ? new Color(0.95f, 0.14f, 0.12f) : Color.white);
                shot.Apply();

                System.IO.Directory.CreateDirectory("BuildLogs/Captures");
                System.IO.File.WriteAllBytes(file, shot.EncodeToPNG());
                Object.Destroy(mapTex);
                Object.Destroy(shot);
            };
            yield return null;
            yield return null;
            Assert.IsNull(late.Shot, $"Foto {file} generada");
            Object.Destroy(late);
            rt.Release();
            Object.Destroy(rt);
        }

        [UnityTest]
        public IEnumerator TheWorkshopHasTwoWaysOutAndTheCrawlwayIsCrossedCrouching()
        {
            yield return WaitGrounded();
            var door = Find<NetworkDoor>("Puerta_D-Taller");
            Assert.IsFalse(door.IsLocked);
            Assert.GreaterOrEqual(Object.FindAnyObjectByType<ItemScatter>().Spots.Count(s => s.Zone == "Taller"), 3, "Puede haber objetos");
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(23.6f, 0f, -18.5f), out _, 0.4f, NavMesh.AllAreas), "Las criaturas entran en el conducto, reptando (usuario, 2026-12-15)");

            yield return TeleportLocal(new Vector3(20.6f, 0.05f, -18.5f));
            var input = player.GetComponent<PlayerInputReader>();
            // De pie no se entra.
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            for (float end = Time.time + 1.5f; Time.time < end;)
            {
                input.Simulated = new PlayerInputFrame { Move = Vector2.up };
                yield return null;
            }
            Assert.Less(player.transform.position.x, 22.1f, "De pie no cabe");
            bool echoed = false;
            foreach (var target in new[] { new Vector3(25f, 0f, -18.5f), new Vector3(25f, 0f, -12.9f) })
            {
                for (float end = Time.time + 8f; Time.time < end;)
                {
                    Vector3 to = Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up);
                    if (to.magnitude < 0.25f) break;
                    player.transform.rotation = Quaternion.LookRotation(to);
                    input.Simulated = new PlayerInputFrame { Move = Vector2.up, CrouchHeld = true };
                    echoed |= MetalCrawlway.Covers(player.transform.position);
                    yield return null;
                }
                Assert.Less(Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).magnitude, 0.35f, $"Llega a {target}");
            }
            input.Simulated = null;
            Assert.IsTrue(echoed, "Dentro suena a chapa");
            Assert.IsFalse(MetalCrawlway.Covers(player.transform.position), "Fuera, no");
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition());
        }

        [UnityTest]
        public IEnumerator SteamBlowsNowAndThenAndNobodyHearsIt()
        {
            yield return WaitGrounded();
            var vent = Object.FindAnyObjectByType<SteamVent>();
            StimulusService.Emitted += heard.Add;
            heard.Clear();
            yield return Until(() => vent.IsBlowing, 8f);
            yield return Until(() => vent.Particles > 20, 2f);
            yield return Until(() => !vent.IsBlowing, 4f);
            yield return Until(() => vent.Particles == 0, 3f);
            Assert.IsEmpty(heard, "Las criaturas no lo oyen");
        }

        [UnityTest]
        public IEnumerator LightsStutterWhenPowerReturnsAndTheLiftSoundsTheAlarm()
        {
            yield return WaitGrounded();
            var lamp = Find<PoweredLights>("Luz_Taller_1");
            var light = lamp.GetComponentInChildren<Light>(true);
            Assert.IsFalse(light.enabled, "Sin energía");
            float full = light.intensity;
            yield return RestoreMissionPower();
            float min = full;
            for (float end = Time.time + 2f; Time.time < end;)
            {
                min = Mathf.Min(min, light.intensity);
                yield return null;
            }
            Assert.IsTrue(light.enabled);
            Assert.Less(min, full * 0.5f, "Al volver la corriente titubea");
            Assert.AreEqual(full, light.intensity, full * 0.01f, "Y luego se queda fija");

            var lift = Object.FindAnyObjectByType<NetworkElevator>();
            Assert.IsFalse(lift.AlarmOn);
            lift.ServerCall();
            yield return Frames(3);
            Assert.IsTrue(lift.AlarmOn);
            Assert.IsTrue(lift.transform.Find("Baliza").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator CaptureWorkshopAndNotes()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var views = new (string name, Vector3 from, Vector3 at)[]
            {
                ("taller_puerta", new Vector3(13.7f, 0.05f, -11.4f), new Vector3(13.7f, 1.4f, -14f)),
                ("taller_tablero", new Vector3(16.4f, 0.05f, -19.0f), new Vector3(16.2f, 1.4f, -21.8f)),
                ("taller_sala", new Vector3(13.4f, 0.05f, -15.0f), new Vector3(19.5f, 0.9f, -19.5f)),
                ("taller_conducto", new Vector3(19.2f, 0.05f, -18.2f), new Vector3(22f, 0.9f, -18.4f)),
                ("taller_bombas", new Vector3(25.0f, 0.05f, -11.9f), new Vector3(25.0f, 0.9f, -14f)),
                ("charco_bombas", new Vector3(19.4f, 0.05f, -8.2f), new Vector3(19.6f, 0.3f, -5.4f)),
            };
            foreach (var (name, from, at) in views)
            {
                yield return Look(from, at);
                Save(name);
            }
            foreach (var (name, from, at) in new (string, Vector3, Vector3)[]
            {
                ("plano_seguridad", new Vector3(-4.5f, 0.05f, -19.2f), new Vector3(-5.84f, 1.6f, -19.2f)),
                ("plano_taller", new Vector3(13.5f, 0.05f, -16.9f), new Vector3(12.16f, 1.6f, -16.9f)),
                ("plano_recepcion", new Vector3(13.7f, 4.05f, -15.5f), new Vector3(13.7f, 5.6f, -14.16f)),
                ("plano_cruce", new Vector3(23.7f, 4.05f, 1.5f), new Vector3(23.7f, 5.6f, 2.84f)),
            })
            {
                yield return Look(from, at);
                Save(name);
            }
            var vent = Object.FindAnyObjectByType<SteamVent>();
            player.GetComponent<PlayerInputReader>().Simulated = new PlayerInputFrame { CrouchHeld = true };
            yield return Look(new Vector3(25f, 0.05f, -14.2f), new Vector3(25f, 0.7f, -18f));
            yield return Until(() => vent.IsBlowing, 11f);
            yield return new WaitForSeconds(1.6f);
            player.GetComponent<PlayerCameraRig>().PlayerCamera.transform.LookAt(new Vector3(25f, 0.7f, -18f));
            Save("conducto_vapor");
            player.GetComponent<PlayerInputReader>().Simulated = null;
            yield return new WaitForSeconds(0.5f);
            foreach (var note in Object.FindObjectsByType<ReadableNote>().Where(n => !n.IsMap))
            {
                Vector3 at = note.transform.position, from = at - note.transform.forward * 1.5f;
                from.y = (at.y > 4f ? 4f : 0f) + 0.05f;
                yield return Look(from, at);
                Save("nota_" + note.name);
            }
            yield return RestoreMissionPower();
            yield return new WaitForSeconds(2f);
            foreach (var (name, from, at) in views.Skip(1).Take(2))
            {
                yield return Look(from, at);
                Save(name + "_luz");
            }
            Object.FindAnyObjectByType<NetworkElevator>().ServerCall();
            yield return Look(new Vector3(11f, 0.05f, 21.0f), new Vector3(11f, 1.8f, 26f));
            Save("ascensor_sirena");
        }

        [UnityTest]
        public IEnumerator CaptureLoreNotes()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var safe = Find<NetworkContainer>("CajaFuerte_Despacho");
            for (int i = 0; i < 2; i++)
            {
                Vector3 side = safe.transform.forward * 1.25f + safe.transform.right * 0.35f;
                yield return Look(safe.transform.position + side + Vector3.up * 0.05f, safe.transform.position + Vector3.up * 0.45f);
                Save(i == 0 ? "caja_3d_cerrada" : "caja_3d_abierta");
                if (i > 0) break;
                safe.GetComponent<CodeLock>().RequestCode(SafeCombination.Code);
                yield return new WaitForSeconds(2.5f); // el código correcto ya la abre
            }
            foreach (var note in Object.FindObjectsByType<ReadableNote>().Where(n => n.name.StartsWith("Nota_Lore_") || n.name == "Nota_Criogenia_Tubos"))
            {
                Vector3 at = note.transform.position, from = at - note.transform.forward * 1.4f;
                from.y = (at.y > 4f ? 4f : at.y < -1f ? -4f : 0f) + 0.05f;
                yield return Look(from, at);
                Save(note.name);
            }
        }

        private IEnumerator Look(Vector3 from, Vector3 at)
        {
            yield return TeleportLocal(from);
            player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(at - from, Vector3.up));
            yield return new WaitForSeconds(0.4f);
            player.GetComponent<PlayerCameraRig>().PlayerCamera.transform.LookAt(at);
        }

        private void Save(string name)
        {
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            System.IO.Directory.CreateDirectory("BuildLogs/Captures");
            System.IO.File.WriteAllBytes($"BuildLogs/Captures/p1_{name}.png", shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(rt);
        }
    }
}
