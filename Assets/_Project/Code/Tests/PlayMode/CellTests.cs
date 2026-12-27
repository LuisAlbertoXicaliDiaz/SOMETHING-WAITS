using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>La celda de Dogdi en los corrales: su candado, la puerta, lo que se ve desde fuera y la oscuridad (Docs/design/DOGDI.md).</summary>
    public class CellTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static readonly Vector3 Outside = new(22.7f, 0.05f, 56.9f), Inside = new(22.2f, 0.05f, 59.4f);

        private PlayerInventory Bag => player.GetComponent<PlayerInventory>();
        private static CellPadlock Padlock => Find<CellPadlock>("Candado_CeldaDogdi");
        private static NetworkDoor Gate => Find<NetworkDoor>("Puerta_CeldaDogdi");
        private int KeyId => Bag.Catalog.IdOf(Padlock.Key);

        private void Give(int id)
        {
            if (Bag.IsFull)
                for (int i = 0; i < Bag.Capacity && Bag.IsFull; i++)
                    if (Bag.Catalog.Get(Bag.GetItem(i))?.Kind != ItemKind.Flashlight) Bag.ServerDrop(i);
            Assert.GreaterOrEqual(Bag.ServerTryAdd(id), 0, "Cabe en la mochila");
        }

        [UnityTest]
        public IEnumerator WithoutTheKeyTheCellStaysShut()
        {
            yield return WaitGrounded();
            Give(Enumerable.Range(1, 40).First(i => Bag.Catalog.Get(i) != null && Bag.Catalog.Get(i).EffectiveRole == MissionItemRole.BoltCutter));
            yield return TeleportLocal(Outside);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Locked, Padlock.ServerTryInteract(LocalClientId), "Las pinzas no valen");
            Assert.AreEqual("Candado blindado: hace falta su llave", Padlock.GetPrompt());
            Assert.AreEqual("Candado blindado: hace falta su llave", Padlock.DescribeRejectionForClient(InteractionResult.Locked, LocalClientId));
            Assert.AreEqual(InteractionResult.Locked, Gate.ServerTryInteract(LocalClientId));
            Assert.AreEqual("La cierra un candado blindado: ábrelo con su llave", Gate.GetPrompt());
            yield return new WaitForSeconds(3.5f);
            Assert.IsFalse(Padlock.IsOpen);
            Assert.IsTrue(Gate.IsLocked);
        }

        [UnityTest]
        public IEnumerator HoldingWithTheKeyOpensItAndUsesItUp()
        {
            yield return WaitGrounded();
            Give(KeyId);
            yield return TeleportLocal(Outside);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual("Mantén para abrir el candado", Padlock.GetPrompt());
            var noise = new List<StimulusType>();
            void Heard(Stimulus s) => noise.Add(s.Type);
            StimulusService.Emitted += Heard;
            try
            {
                Assert.AreEqual(InteractionResult.Ok, Padlock.ServerTryInteract(LocalClientId));
                yield return new WaitForSeconds(1.5f);
                Assert.That(Padlock.HoldProgressOf(LocalClientId), Is.InRange(0.3f, 0.8f));
                Padlock.ServerRelease(LocalClientId);
                yield return new WaitForSeconds(0.5f);
                Assert.Zero(Padlock.HoldProgressOf(LocalClientId), "Al soltar se pierde");
                Assert.IsTrue(Bag.ServerHas(KeyId), "Y la llave sigue");

                Assert.AreEqual(InteractionResult.Ok, Padlock.ServerTryInteract(LocalClientId));
                yield return new WaitForSeconds(2.5f);
                Assert.IsFalse(Padlock.IsOpen, "Tarda tres segundos");
                yield return new WaitForSeconds(1f);
            }
            finally { StimulusService.Emitted -= Heard; }
            Assert.IsTrue(Padlock.IsOpen);
            Assert.IsTrue(Gate.IsOpen);
            Assert.IsFalse(Bag.ServerHas(KeyId), "La llave se gasta");
            Assert.IsFalse(Padlock.IsAvailable, "El candado desaparece");
            CollectionAssert.Contains(noise, StimulusType.DoorFast, "Se oye");
        }

        [UnityTest]
        public IEnumerator WalkingAwayLosesTheProgress()
        {
            yield return WaitGrounded();
            Give(KeyId);
            yield return TeleportLocal(Outside);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(InteractionResult.Ok, Padlock.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(1f);
            yield return TeleportLocal(new Vector3(14f, 0.05f, 55f));
            yield return new WaitForSeconds(3f);
            Assert.IsFalse(Padlock.IsOpen);
            Assert.IsTrue(Bag.ServerHas(KeyId));
        }

        [UnityTest]
        public IEnumerator TheKeyFallsWithWhoeverCarriesIt([Values] bool disconnects)
        {
            yield return WaitGrounded();
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(-8f, 0.05f, -2f), Quaternion.identity);
            go.GetComponent<Unity.Netcode.NetworkObject>().SpawnWithOwnership(77, destroyWithScene: true);
            yield return Frames(3);
            int key = KeyId, before = OnTheFloor();
            Assert.GreaterOrEqual(go.GetComponent<PlayerInventory>().ServerTryAdd(key), 0);
            if (disconnects) go.GetComponent<Unity.Netcode.NetworkObject>().Despawn();
            else Assert.IsTrue(go.GetComponent<IPrey>().ServerHit(go.transform.position + Vector3.forward), "Derribado");
            yield return Frames(3);
            Assert.AreEqual(before + 1, OnTheFloor(), "La llave queda en el suelo para los demás");

            int OnTheFloor() => Object.FindObjectsByType<NetworkPickup>().Count(p => p.IsSpawned && p.ItemId == key);
        }

        [UnityTest]
        public IEnumerator FromInsideItAlwaysOpens()
        {
            yield return WaitGrounded();
            Give(KeyId);
            yield return TeleportLocal(Outside);
            yield return new WaitForSeconds(0.4f);
            Padlock.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(3.4f);
            Assert.IsTrue(Gate.IsOpen);
            yield return TeleportLocal(Inside);
            Gate.ServerSetOpen(false);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(Gate.IsOpen);
            Assert.AreEqual(InteractionResult.Ok, Gate.ServerTryInteract(LocalClientId), "Nadie se queda encerrado");
            Assert.IsTrue(Gate.IsOpen);
        }

        [UnityTest]
        public IEnumerator TakingTheCredentialLootsTheCell()
        {
            yield return WaitGrounded();
            Assert.IsFalse(Padlock.IsLooted);
            var credential = Object.FindObjectsByType<NetworkPickup>().First(p => p.InitialRole == MissionItemRole.Credential);
            yield return TeleportLocal(new Vector3(22.4f, 0.05f, 60.4f));
            yield return new WaitForSeconds(0.4f);
            Bag.ServerDrop(1);
            // Se coge mirando por encima del cuerpo, como lo haría un jugador.
            var interactor = player.GetComponent<PlayerInteractor>();
            var eyes = (Transform)typeof(PlayerInteractor).GetField("viewPoint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(interactor);
            eyes.rotation = Quaternion.LookRotation(credential.transform.position + Vector3.up * 0.1f - eyes.position);
            Assert.AreSame(credential, interactor.FindTarget(), "Desde dentro se apunta a ella");
            Assert.AreEqual(InteractionResult.Ok, credential.ServerTryInteract(LocalClientId));
            yield return Frames(3);
            Assert.IsTrue(Padlock.IsLooted);
        }

        /// <summary>Desde cualquier sitio al otro lado de la reja el cuerpo la tapa; se usa su malla de verdad, no su colisión.</summary>
        [UnityTest]
        public IEnumerator TheCredentialCannotBeSeenFromOutside()
        {
            yield return WaitGrounded();
            var cell = GameObject.Find("Celda_Dogdi").transform;
            var shields = new[] { "Cuidador_de_noche", "Paja" }.Select(n =>
            {
                var c = cell.Find(n).gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = c.GetComponent<MeshFilter>().sharedMesh;
                return c;
            }).ToArray();
            Physics.SyncTransforms();
            var item = Object.FindAnyObjectByType<ItemScatter>().Spots.First(s => s.Zone == "CeldaDogdi").Position + Vector3.up * 0.02f;
            var seen = new List<string>();
            var from = new List<Vector3>();
            for (float x = 19.9f; x < 23.7f; x += 0.3f) from.Add(new Vector3(x, 0f, 55.8f));
            for (float z = 57.9f; z < 61.7f; z += 0.3f) from.Add(new Vector3(17.8f, 0f, z));
            foreach (var p in from)
                foreach (float eye in new[] { 1.05f, 1.6f })
                {
                    Vector3 o = p + Vector3.up * eye, d = item - o;
                    if (!shields.Any(s => s.Raycast(new Ray(o, d.normalized), out _, d.magnitude - 0.01f))) seen.Add($"{o}");
                }
            Assert.IsEmpty(seen, string.Join("; ", seen));
            // Dentro hay que rodear el cuerpo: se ve desde varios sitios pisables al alcance de la mano.
            int good = 0, stand = 0, close = 0;
            for (float x = 20.2f; x < 23.8f; x += 0.3f)
                for (float z = 58.2f; z < 61.8f; z += 0.3f)
                {
                    if (!UnityEngine.AI.NavMesh.SamplePosition(new Vector3(x, 0f, z), out var hit, 0.1f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    foreach (float eye in new[] { 1.05f, 1.6f })
                    {
                        Vector3 o = hit.position + Vector3.up * eye, w = item - o;
                        stand++;
                        if (w.magnitude < 2.5f) close++;
                        if (w.magnitude < 2.5f && !shields.Any(s => s.Raycast(new Ray(o, w.normalized), out _, w.magnitude - 0.01f))) good++;
                    }
                }
            Debug.Log($"La credencial se ve desde {good} sitios de dentro");
            Assert.GreaterOrEqual(good, 4, $"Desde dentro sí se ve: {stand} sitios, {close} al alcance, credencial en {item}");
        }

        [UnityTest]
        public IEnumerator TheCorralsAlwaysKeepADoorOpen()
        {
            yield return WaitGrounded();
            var variations = NetworkMatchVariations.Instance;
            var ways = new[] { "Puerta_Viv_Galeria-Corrales_O", "Puerta_Viv_Galeria-Corrales_E", "Puerta_Viv_Frigorifica-Corrales", "Puerta_Viv_Corrales-Quirofano" }.Select(Find<NetworkDoor>).ToArray();
            for (int seed = 1; seed <= 200; seed++)
            {
                Assert.IsTrue(variations.ServerApplyForSeed(seed), $"Semilla {seed}");
                Assert.IsTrue(ways[0].enabled && !ways[0].IsLocked, $"Semilla {seed}: la puerta oeste de la Galería es la que queda libre");
            }
            variations.ServerClearVariations();
        }

        [UnityTest]
        public IEnumerator TheCellHoldsOnlyWhatItShould()
        {
            yield return WaitGrounded();
            var area = Rect.MinMaxRect(19.7f, 57.7f, 24f, 62f);
            var found = Object.FindObjectsByType<NetworkInteractable>().Where(i => i.transform.position.y < 3f && area.Contains(new Vector2(i.transform.position.x, i.transform.position.z))).Select(i => i.name).OrderBy(n => n).ToArray();
            CollectionAssert.AreEquivalent(new[] { "Puerta_CeldaDogdi", "Candado_CeldaDogdi", "Nota_DiarioNoche", "Objeto_Credencial" }, found);
            Assert.IsNotNull(GameObject.Find("Nota_AvisoCelda"));
        }

        /// <summary>Está en el regazo del cuidador: desde delante del cuerpo se apunta a él y se abre.</summary>
        [UnityTest]
        public IEnumerator TheKeepersDiaryCanBeRead()
        {
            yield return WaitGrounded();
            var diary = Object.FindObjectsByType<ReadableNote>().Single(n => n.name == "Nota_DiarioNoche");
            yield return TeleportLocal(new Vector3(22.4f, 0.05f, 60.4f));
            yield return new WaitForSeconds(0.4f);
            var interactor = player.GetComponent<PlayerInteractor>();
            var eyes = (Transform)typeof(PlayerInteractor).GetField("viewPoint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(interactor);
            player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(diary.transform.position - eyes.position, Vector3.up));
            // Mirando hacia abajo de verdad, no girando los ojos un fotograma: la nota se cierra si se deja de mirar.
            Vector3 to = diary.transform.position - eyes.position;
            float down = Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            typeof(PlayerMotor).GetField("pitch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(player.GetComponent<PlayerMotor>(), down);
            yield return Frames(3);
            Assert.AreSame(diary, interactor.FindTarget(), "Se apunta al diario");
            diary.RequestInteract();
            yield return new WaitForSeconds(0.2f);
            Assert.AreSame(diary, ReadableNote.Open, "Se abre");
            yield return new WaitForSeconds(1f);
            Assert.AreSame(diary, ReadableNote.Open, "Y sigue abierto mientras se mira");
            StringAssert.Contains("Dogdi", diary.Body, "Aquí se descubre su nombre");
            Assert.That(diary.Body.Length, Is.InRange(60, 650));
        }

        [UnityTest]
        public IEnumerator TheLampByTheCellStaysDeadWithThePowerBack()
        {
            yield return WaitGrounded();
            yield return RestoreMissionPower();
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(Find<PoweredLights>("Luz_Viv_Corrales_1").IsLit);
            Assert.IsFalse(Find<PoweredLights>("Luz_Viv_Corrales_2").IsLit);
            Assert.IsFalse(Find<PoweredLights>("Luz_Viv_Corrales_2").GetComponentInChildren<Light>(true).enabled);
        }

        /// <summary>Fotos para mirarlas (necesita -Graphics): los corrales sin y con corriente, la celda y la llave.</summary>
        [UnityTest]
        public IEnumerator CaptureTheCell()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var light = player.GetComponent<PlayerFlashlight>();
            foreach (string power in new[] { "sin_luz", "con_luz" })
            {
                if (power == "con_luz") { yield return RestoreMissionPower(); yield return new WaitForSeconds(2.5f); }
                yield return Shot($"corrales_{power}", new Vector3(8f, 0.05f, 48.5f), new Vector3(20f, 1.2f, 58f), false);
                yield return Shot($"celda_{power}", new Vector3(19.6f, 0.05f, 54.2f), new Vector3(22f, 0.9f, 58.5f), false);
                yield return Shot($"celda_linterna_{power}", new Vector3(20.6f, 0.05f, 55.2f), new Vector3(22.6f, 0.7f, 60.5f), true);
            }
            yield return Shot("candado", new Vector3(22.9f, 0.05f, 56.95f), Padlock.transform.position, true);
            yield return Shot("aviso", new Vector3(22.5f, 0.05f, 56.7f), new Vector3(23.84f, 1.5f, 56.7f), true);
            Give(KeyId);
            int slot = Enumerable.Range(0, Bag.Capacity).First(i => Bag.GetItem(i) == KeyId);
            Bag.Select(slot);
            yield return new WaitForSeconds(1f);
            yield return Shot("llave_en_mano", new Vector3(22.6f, 0.05f, 56.6f), new Vector3(22.8f, 1.1f, 58f), true);
            yield return TeleportLocal(Outside);
            yield return new WaitForSeconds(0.4f);
            Padlock.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(4.5f);
            yield return Shot("celda_abierta", new Vector3(22.4f, 0.05f, 55.6f), new Vector3(22.6f, 0.8f, 60f), true);
            yield return Shot("cuidador", new Vector3(21.8f, 0.05f, 59.6f), new Vector3(23.2f, 0.4f, 61.2f), true);
            yield return Shot("credencial", new Vector3(22.7f, 0.05f, 60.7f), new Vector3(23.6f, 0.1f, 61.6f), true);

            IEnumerator Shot(string name, Vector3 at, Vector3 look, bool torch)
            {
                if (light.IsOn != torch) light.RequestToggle();
                yield return TeleportLocal(at);
                Vector3 to = look - (at + Vector3.up * 1.6f);
                motor.transform.rotation = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
                yield return Frames(20);
                var view = player.GetComponent<PlayerCameraRig>().PlayerCamera;
                view.transform.rotation = Quaternion.LookRotation(look - view.transform.position);
                var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                view.targetTexture = target;
                view.Render();
                var before = RenderTexture.active;
                RenderTexture.active = target;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = before;
                view.targetTexture = null;
                Directory.CreateDirectory("BuildLogs/Captures");
                File.WriteAllBytes($"BuildLogs/Captures/celda_{name}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
                target.Release();
            }
        }
    }
}
