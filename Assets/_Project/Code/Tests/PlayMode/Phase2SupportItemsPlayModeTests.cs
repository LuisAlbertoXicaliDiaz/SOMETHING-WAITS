using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Encargo 011 Fase 2: pruebas en el laboratorio real de bengala, jeringa de adrenalina y cuña para puertas.</summary>
    public class Phase2SupportItemsPlayModeTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private PlayerInventory Inventory => player.GetComponent<PlayerInventory>();

        private int IdOf(ItemKind kind)
        {
            var catalog = Inventory.Catalog;
            for (int i = 1; i <= catalog.Count; i++)
                if (catalog.Get(i) != null && catalog.Get(i).Kind == kind) return i;
            Assert.Fail($"No existe {kind} en el catálogo.");
            return 0;
        }

        [UnityTest]
        public IEnumerator FlareIlluminatesCreatureWithoutRevealingPlayerRespectsWallsAndBurnsOutAtThirtySeconds()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -12f));

            int slot = Inventory.ServerTryAdd(IdOf(ItemKind.Flare));
            Assert.GreaterOrEqual(slot, 0, "Cabe la bengala");

            // Primer uso: se enciende en la mano.
            Assert.AreEqual(ItemUseResult.FlareLit, Inventory.ServerUseFlare(slot, Vector3.forward));
            Assert.IsTrue(Inventory.HasLitFlare, "Bengala encendida en mano");
            float elapsedBeforeSwitch = Inventory.LitFlareElapsed;

            yield return new WaitForSeconds(0.45f);
            Assert.Greater(Inventory.LitFlareElapsed, elapsedBeforeSwitch + 0.35f, "El tiempo corre");

            // Segundo uso: se lanza y sigue ardiendo sin reiniciar el tiempo.
            float elapsedBeforeThrow = Inventory.LitFlareElapsed;
            int beforeCount = NetworkFlare.Active.Count;
            Assert.AreEqual(ItemUseResult.FlareThrown, Inventory.ServerUseFlare(slot, Vector3.forward));
            Assert.AreEqual(InventoryModel.Empty, Inventory.GetItem(slot), "Sale del inventario al lanzarla");
            Assert.AreEqual(beforeCount + 1, NetworkFlare.Active.Count, "Aparece la bengala en red");

            var flare = NetworkFlare.Active[NetworkFlare.Active.Count - 1];
            Assert.GreaterOrEqual(flare.Elapsed, elapsedBeforeThrow - 0.1f, "Lanzarla no reinicia el tiempo");

            // La colocamos en un punto limpio del pasillo y alejamos al jugador para verificar que LightFrom es la bengala.
            Vector3 flarePos = new Vector3(0f, 0.05f, -4f);
            flare.ServerPlaceOnGround(NetworkManager.Singleton.ServerTime.Time, flarePos);
            yield return TeleportLocal(new Vector3(-16f, 0.05f, -20f));

            var agent = UnityEngine.Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -1f), 42);
            try
            {
                yield return new WaitForSeconds(0.35f);
                Assert.IsTrue(agent.LastPercepts.InLight, "La bengala a ~3 m alumbra a la criatura (InLight)");
                Assert.IsTrue(agent.LastPercepts.LightFrom.HasValue, "LightFrom tiene posición");
                Assert.Less(Vector3.Distance(agent.LastPercepts.LightFrom.Value, flare.Position), 0.35f, "LightFrom es la bengala, nunca el jugador");
                Assert.Greater(Vector3.Distance(agent.LastPercepts.LightFrom.Value, player.transform.position), 10f, "No revela la posición del jugador");

                // Detrás de una pared (al otro lado del muro del pasillo en x = 2) NO atraviesa paredes.
                flare.ServerPlaceOnGround(NetworkManager.Singleton.ServerTime.Time, new Vector3(3.5f, 0.05f, -1f));
                yield return new WaitForSeconds(0.35f);
                Assert.IsFalse(agent.LastPercepts.InLight, "La luz de la bengala no atraviesa paredes");

                // A los 29,3 s sigue ardiendo; pasados los 30 s se apaga.
                flare.ServerPlaceOnGround(NetworkManager.Singleton.ServerTime.Time - 29.3d, flarePos);
                yield return null;
                Assert.IsTrue(flare.IsBurning, "Antes de 30 s sigue ardiendo");
                yield return new WaitForSeconds(0.95f);
                Assert.IsFalse(flare.IsBurning, "A los 30 s se apaga");
                Assert.IsTrue(flare.IsSpawned, "Queda el tubo inútil en el suelo");
            }
            finally
            {
                if (agent != null) UnityEngine.Object.Destroy(agent.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator LitFlareFallsBurningWhenPutAwayOrWhenHiding()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -12f));
            int slot = Inventory.ServerTryAdd(IdOf(ItemKind.Flare));
            Inventory.Select(slot);
            yield return Frames(3);
            Assert.AreEqual(ItemUseResult.FlareLit, Inventory.ServerUseFlare(slot, Vector3.forward));
            yield return new WaitForSeconds(0.4f);
            int before = NetworkFlare.Active.Count;
            Inventory.Select(0);
            yield return Frames(3);
            Assert.IsFalse(Inventory.HasLitFlare, "Encendida no se guarda");
            Assert.AreEqual(before + 1, NetworkFlare.Active.Count, "Cae al suelo");
            var fallen = NetworkFlare.Active[NetworkFlare.Active.Count - 1];
            Assert.IsTrue(fallen.IsBurning);
            Assert.Greater(fallen.Elapsed, 0.35f, "Sin reiniciar el tiempo");

            var spot = GameObject.Find("Escondite_Taquilla_Pasillo").GetComponent<HidingSpot>();
            yield return TeleportLocal(spot.ExitPosition);
            slot = Inventory.ServerTryAdd(IdOf(ItemKind.Flare));
            Inventory.Select(slot);
            yield return Frames(3);
            Inventory.ServerUseFlare(slot, Vector3.forward);
            Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId));
            yield return Frames(3);
            Assert.IsFalse(Inventory.HasLitFlare, "No entra encendida en el escondite");
            var outside = NetworkFlare.Active[NetworkFlare.Active.Count - 1];
            Assert.IsTrue(outside.IsBurning);
            Assert.Less(Vector3.Distance(outside.transform.position, spot.ExitPosition), 0.3f, "Queda ardiendo fuera");
            spot.ServerRelease();
        }

        private sealed class DummyRevivable : IRevivable
        {
            public ulong OwnerId => 9999UL;
            public Transform Root { get; set; }
            public Vector3 Center => Root.position + Vector3.up * 0.5f;
            public bool IsDowned { get; set; } = true;
            public bool IsDead { get; set; }
            public bool IsBeingRevived { get; private set; }
            public float LastDuration { get; private set; }
            private Action onCompleted;

            public bool ServerBeginFastRevive(ulong reviverClientId, float durationSeconds, Func<bool> canContinue, Action completed)
            {
                if (!IsDowned || IsDead || IsBeingRevived) return false;
                IsBeingRevived = true;
                LastDuration = durationSeconds;
                onCompleted = completed;
                return true;
            }

            public void CompleteNow()
            {
                IsBeingRevived = false;
                IsDowned = false;
                var cb = onCompleted;
                onCompleted = null;
                cb?.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator SyringeRevivesTeammateInOneSecondAndConsumesOnce()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -12f));

            int slot1 = Inventory.ServerTryAdd(IdOf(ItemKind.Syringe));
            int slot2 = Inventory.ServerTryAdd(IdOf(ItemKind.Syringe));
            Assert.GreaterOrEqual(slot1, 0);
            Assert.GreaterOrEqual(slot2, 0);

            var dummyGo = new GameObject("TeammateDowned_Test");
            dummyGo.transform.position = player.transform.position + Vector3.forward * 1.4f;
            var dummy = new DummyRevivable { Root = dummyGo.transform };
            RevivableRegistry.Add(dummy);
            try
            {
                Vector3 aimDir = (dummy.Center - (player.transform.position + Vector3.up * 1.45f)).normalized;
                Assert.AreEqual(ItemUseResult.SyringeStarted, Inventory.ServerUseSyringe(slot1, aimDir));
                Assert.AreEqual(1f, dummy.LastDuration, 0.01f, "Reanima en 1 s");
                // Todavía no ha terminado: la jeringa aún no se ha gastado.
                Assert.AreEqual(2, Inventory.CountOfKind(ItemKind.Syringe), "Solo se gasta al levantar");

                // Un segundo intento simultáneo mientras ya lo reaniman es rechazado.
                Assert.AreEqual(ItemUseResult.SyringeNoTarget, Inventory.ServerUseSyringe(slot2, aimDir));

                dummy.CompleteNow();
                yield return null;
                Assert.AreEqual(1, Inventory.CountOfKind(ItemKind.Syringe), "Al completarse se gasta una sola jeringa");
            }
            finally
            {
                RevivableRegistry.Remove(dummy);
                UnityEngine.Object.Destroy(dummyGo);
            }
        }

        [UnityTest]
        public IEnumerator DoorWedgeDelaysCreatureAndAnyPlayerRemovesAndRecoversItInOneSecond()
        {
            yield return WaitGrounded();
            var door = NetworkDoor.All.FirstOrDefault(d => d != null && d.IsHingedDoor && !d.IsLocked && d.HasPower);
            Assert.IsNotNull(door, "Existe al menos una puerta de bisagra desbloqueada en el laboratorio");
            door.ServerSetOpen(false);
            yield return new WaitForSeconds(0.15f);

            // Colocar al jugador frente a la puerta mirando hacia ella.
            Vector3 front = door.DoorwayCenter - door.transform.forward * 1.3f;
            front.y = door.transform.position.y + 0.05f;
            yield return TeleportLocal(front);

            int slot = Inventory.ServerTryAdd(IdOf(ItemKind.DoorWedge));
            Assert.GreaterOrEqual(slot, 0);

            Vector3 dir = (door.DoorwayCenter - (player.transform.position + Vector3.up * 1.45f)).normalized;
            Assert.AreEqual(ItemUseResult.WedgePlaced, Inventory.ServerPlaceWedge(slot, dir));
            Assert.IsTrue(door.IsWedged, "La puerta queda con cuña");
            Assert.AreEqual(5f, door.WedgeExtraSeconds, 0.01f, "Añade 5 s extra a la criatura");
            Assert.AreEqual(0, Inventory.CountOfKind(ItemKind.DoorWedge), "La cuña sale del inventario al colocarla");

            // Desde el OTRO lado de la puerta, cualquier jugador la quita en 1 s y la recupera.
            Vector3 back = door.DoorwayCenter + door.transform.forward * 1.25f;
            back.y = door.transform.position.y + 0.05f;
            yield return TeleportLocal(back);
            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId));
            Assert.IsTrue(door.IsRemovingWedge, "Inicia la retirada de 1 s desde el otro lado");

            yield return new WaitForSeconds(1.25f);
            Assert.IsFalse(door.IsWedged, "La cuña se ha quitado");
            Assert.AreEqual(1, Inventory.CountOfKind(ItemKind.DoorWedge), "El jugador recupera la cuña");

            // Ahora la volvemos a colocar y comprobamos que al abrirse a la fuerza (criatura) la cuña se rompe.
            int recoveredSlot = Enumerable.Range(0, Inventory.Capacity).First(i => Inventory.Catalog.Get(Inventory.GetItem(i))?.Kind == ItemKind.DoorWedge);
            Vector3 backDir = (door.DoorwayCenter - (player.transform.position + Vector3.up * 1.45f)).normalized;
            Assert.AreEqual(ItemUseResult.WedgePlaced, Inventory.ServerPlaceWedge(recoveredSlot, backDir));
            Assert.IsTrue(door.IsWedged);
            door.ServerSetOpen(true);
            yield return null;
            Assert.IsFalse(door.IsWedged, "Al forzarla la criatura, la cuña se rompe");
            Assert.AreEqual(0, Inventory.CountOfKind(ItemKind.DoorWedge), "Rota no vuelve al inventario");
        }

        [UnityTest]
        public IEnumerator CapturePhase2SupportItemsShowcase()
        {
            yield return WaitGrounded();
            var camGo = new GameObject("CaptureCam_Phase2");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);
            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;

            var keyLightGo = new GameObject("CaptureLight_Phase2");
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.6f;
            keyLight.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

            try
            {
                Vector3 floorSpot = new Vector3(0f, 0.05f, -12f);
                yield return TeleportLocal(new Vector3(-10f, 0.05f, -20f));

                // 1) Objetos en el suelo.
                var pFlare = Inventory.ServerSpawnItemAt(IdOf(ItemKind.Flare), floorSpot + new Vector3(-0.32f, 0f, 0f));
                var pSyringe = Inventory.ServerSpawnItemAt(IdOf(ItemKind.Syringe), floorSpot + new Vector3(0f, 0f, 0f));
                var pWedge = Inventory.ServerSpawnItemAt(IdOf(ItemKind.DoorWedge), floorSpot + new Vector3(0.32f, 0f, 0f));
                yield return null;
                yield return null;

                cam.transform.position = floorSpot + new Vector3(0f, 0.45f, -0.78f);
                cam.transform.LookAt(floorSpot + Vector3.up * 0.06f);
                cam.Render();
                SaveShot(rt, "phase2_items_floor");

                if (pFlare != null) pFlare.NetworkObject.Despawn(true);
                if (pSyringe != null) pSyringe.NetworkObject.Despawn(true);
                if (pWedge != null) pWedge.NetworkObject.Despawn(true);

                // 2) Bengala encendida en el suelo.
                int fSlot = Inventory.ServerTryAdd(IdOf(ItemKind.Flare));
                Inventory.ServerUseFlare(fSlot, Vector3.forward);
                Inventory.ServerUseFlare(fSlot, Vector3.forward);
                var flare = NetworkFlare.Active[NetworkFlare.Active.Count - 1];
                flare.ServerPlaceOnGround(NetworkManager.Singleton.ServerTime.Time, floorSpot);
                yield return new WaitForSeconds(0.25f);
                cam.transform.position = floorSpot + new Vector3(0.45f, 0.35f, -0.65f);
                cam.transform.LookAt(floorSpot + Vector3.up * 0.08f);
                cam.Render();
                SaveShot(rt, "phase2_flare_burning");

                // 3) Cuña colocada en una puerta de bisagra cerrada.
                var door = NetworkDoor.All.FirstOrDefault(d => d != null && d.CanBeWedged && d.transform.position.y < 0.5f && Mathf.Abs(d.transform.position.x) < 6f);
                if (door != null)
                {
                    door.ServerSetOpen(false);
                    door.ServerPlaceWedge(5f, 1f, LocalClientId);
                    yield return null;
                    Vector3 wedgePos = door.transform.TransformPoint(new Vector3(door.DoorSize.x * 0.78f, 0.05f, 0f));
                    cam.transform.position = wedgePos + door.transform.forward * 0.85f + Vector3.up * 0.35f;
                    cam.transform.LookAt(wedgePos);
                    cam.Render();
                    SaveShot(rt, "phase2_wedge_on_door");
                    door.ServerSetOpen(true);
                }

                // 4) Objetos en la mano (vista primera persona).
                yield return TeleportLocal(new Vector3(0f, 0.05f, -12f));
                var playerCam = player.GetComponentInChildren<Camera>(true);
                if (playerCam != null)
                {
                    var prevRt = playerCam.targetTexture;
                    playerCam.targetTexture = rt;
                    try
                    {
                        foreach (var (kind, shotName) in new[] { (ItemKind.Flare, "phase2_hand_flare"), (ItemKind.Syringe, "phase2_hand_syringe"), (ItemKind.DoorWedge, "phase2_hand_wedge") })
                        {
                            for (int i = 0; i < Inventory.Capacity; i++)
                                if (Inventory.GetItem(i) != InventoryModel.Empty && Inventory.Catalog.Get(Inventory.GetItem(i)).Kind != ItemKind.Flashlight)
                                    Inventory.ServerTryConsume(Inventory.GetItem(i));
                            int s = Inventory.ServerTryAdd(IdOf(kind));
                            Inventory.Select(s);
                            if (kind == ItemKind.Flare) { yield return Frames(3); Inventory.ServerUseFlare(s, player.transform.forward); }
                            yield return new WaitForSeconds(0.45f);
                            playerCam.Render();
                            SaveShot(rt, shotName);
                        }
                    }
                    finally
                    {
                        playerCam.targetTexture = prevRt;
                    }
                }
            }
            finally
            {
                cam.targetTexture = null;
                UnityEngine.Object.Destroy(rt);
                UnityEngine.Object.Destroy(camGo);
                UnityEngine.Object.Destroy(keyLightGo);
            }
        }

        private static void SaveShot(RenderTexture rt, string name)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
        }
    }

    /// <summary>Con el reparto de verdad encendido.</summary>
    public class SupportItemScatterPlayModeTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override bool ScatterEnabled => true;

        /// <summary>Usuario, 2026-12-23: más lanzadardos por el mapa, no solo el de Seguridad.</summary>
        [UnityTest]
        public IEnumerator DartGunsAreSpreadAroundTheMap()
        {
            yield return WaitGrounded();
            yield return Frames(3);
            var guns = UnityEngine.Object.FindObjectsByType<NetworkPickup>(FindObjectsSortMode.None).Where(p => p.IsSpawned && !p.IsTaken && p.Item != null && p.Item.Kind == ItemKind.DartGun).ToArray();
            foreach (var g in guns) Debug.Log($"[LANZADARDOS] {g.transform.position}");
            Assert.AreEqual(1 + SupportItemsSettings.Or(null).CountsFor(MatchSetup.Difficulty, 2).DartGuns, guns.Length);
            for (int i = 0; i < guns.Length; i++)
                for (int j = i + 1; j < guns.Length; j++) Assert.Greater(Vector3.Distance(guns[i].transform.position, guns[j].transform.position), 3f, "Repartidos, no juntos");
        }

        [UnityTest]
        public IEnumerator SyringesComeBackWhenATeammateJoins()
        {
            yield return WaitGrounded();
            var scatter = UnityEngine.Object.FindAnyObjectByType<SupportItemScatter>();
            Assert.IsNotNull(scatter);
            yield return Frames(3);
            int Count(ItemKind k) => UnityEngine.Object.FindObjectsByType<NetworkPickup>(FindObjectsSortMode.None).Count(p => p.IsSpawned && !p.IsTaken && p.Item != null && p.Item.Kind == k);
            var expected = SupportItemsSettings.Or(null).CountsFor(MatchSetup.Difficulty, 2);
            Assert.AreEqual(0, Count(ItemKind.Syringe), "A solas no hay jeringas");
            Assert.AreEqual(expected.Wedges + expected.Syringes, Count(ItemKind.DoorWedge));
            scatter.ServerRestoreSyringes();
            yield return null;
            Assert.AreEqual(expected.Syringes, Count(ItemKind.Syringe), "Con compañeros, sí");
            Assert.AreEqual(expected.Wedges, Count(ItemKind.DoorWedge));
        }
    }
}
