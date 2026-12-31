using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Lo que recupera quien vuelve (T-21), pieza a pieza, en un host real.</summary>
    public sealed class ReturnStateTests : HostSceneFixture
    {
        protected override bool RolesEnabled => true;

        internal static NetworkObject Spawn(SessionService session, ulong owner, Vector3 at)
        {
            var o = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, at, Quaternion.identity).GetComponent<NetworkObject>();
            o.SpawnWithOwnership(owner, destroyWithScene: true);
            return o;
        }

        internal static PlayerRecord Remember(NetworkObject body)
        {
            var record = new PlayerRecord();
            foreach (var part in body.GetComponents<IRemembered>()) part.ServerRemember(record);
            return record;
        }

        private static void Restore(NetworkObject body, PlayerRecord record)
        {
            foreach (var part in body.GetComponents<IRemembered>()) part.ServerRestore(record);
        }

        private static int IdOf(PlayerInventory inventory, System.Func<ItemDefinition, bool> which)
        {
            for (int i = 1; i <= inventory.Catalog.Count; i++) if (inventory.Catalog.Get(i) != null && which(inventory.Catalog.Get(i))) return i;
            Assert.Fail("No está en el catálogo");
            return 0;
        }

        private static int OnTheFloor(int item) => Object.FindObjectsByType<NetworkPickup>().Count(p => p.IsSpawned && p.ItemId == item);

        [UnityTest]
        public IEnumerator EverythingComesBackAndWhatTheTeamNeedsStaysOnTheFloor()
        {
            yield return WaitGrounded();
            var gone = Spawn(session, 98, new Vector3(2f, 0.05f, -14f));
            gone.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Logistica);
            gone.GetComponent<PlayerIdentity>().ServerSetName("Ana");
            yield return new WaitForSeconds(1.5f); // el rol ya le ha dado su hueco y su batería de más
            var bag = gone.GetComponent<PlayerInventory>();
            int capacity = bag.Capacity, battery = IdOf(bag, i => i.Kind == ItemKind.Battery), torch = IdOf(bag, i => i.Kind == ItemKind.Flashlight);
            Assert.Greater(capacity, InventoryModel.DefaultCapacity);
            while (bag.CountOfKind(ItemKind.Battery) > 1) bag.ServerTryConsume(battery);
            int key = IdOf(bag, i => i.Kind == ItemKind.Key), note = IdOf(bag, i => i.EffectiveRole == MissionItemRole.CodeNote), dart = IdOf(bag, i => i.Kind == ItemKind.DartGun);
            foreach (int item in new[] { key, note, dart }) Assert.GreaterOrEqual(bag.ServerTryAdd(item), 0);
            int dartSlot = Enumerable.Range(0, capacity).First(i => bag.GetItem(i) == dart);
            Assert.IsTrue(bag.ServerSelect(dartSlot));
            Assert.IsTrue(gone.GetComponent<PlayerRole>().ServerUse(out string why), why);
            int uses = gone.GetComponent<PlayerRole>().UsesLeft;
            float wait = gone.GetComponent<PlayerRole>().CooldownLeft;
            gone.GetComponent<PlayerFlashlight>().ServerSetCharge(0.25f);
            var vitals = gone.GetComponent<PlayerVitals>();
            vitals.ServerHit(Vector3.zero);
            vitals.ServerRecover();
            int keys = OnTheFloor(key), notes = OnTheFloor(note), darts = OnTheFloor(dart);

            var record = Remember(gone);
            gone.Despawn();
            yield return Frames(3);
            Assert.AreEqual((keys + 1, notes + 1, darts), (OnTheFloor(key), OnTheFloor(note), OnTheFloor(dart)), "Lo imprescindible se queda; el dardo se va con ella");

            var back = Spawn(session, 97, record.Position);
            Restore(back, record);
            var bag2 = back.GetComponent<PlayerInventory>();
            Assert.AreEqual(capacity, bag2.Capacity);
            Assert.AreEqual((1, 1), (bag2.CountOfKind(ItemKind.Battery), bag2.CountOfKind(ItemKind.Flashlight)), "Ni se duplica ni se repone el equipo inicial");
            Assert.AreEqual((0, 0), (bag2.CountOfKind(ItemKind.Key), Enumerable.Range(0, capacity).Count(i => bag2.GetItem(i) == note)), "No hay dos llaves");
            Assert.AreEqual(dart, bag2.GetItem(dartSlot), "En su hueco");
            Assert.AreEqual(dartSlot, bag2.ReplicatedSlot, "Y en la mano");
            Assert.IsTrue(bag2.ServerHas(torch));
            Assert.IsTrue(back.GetComponent<PlayerFlashlight>().IsEquipped);
            Assert.AreEqual(0.25f, back.GetComponent<PlayerFlashlight>().Charge01, 0.01f);
            Assert.AreEqual(PlayerLook.Logistica, back.GetComponent<PlayerAppearance>().Look);
            Assert.IsFalse(back.GetComponent<PlayerAppearance>().ServerTryTake(PlayerLook.Tecnico), "Volver no sirve para cambiar de personaje");
            Assert.AreEqual("Ana", back.GetComponent<PlayerIdentity>().DisplayName);
            Assert.IsFalse(back.GetComponent<PlayerIdentity>().ServerSetName("Otra"));
            Assert.AreEqual(uses, back.GetComponent<PlayerRole>().UsesLeft);
            Assert.AreEqual(wait, back.GetComponent<PlayerRole>().CooldownLeft, 1f);
            Assert.AreEqual((LifeState.Standing, 1), (back.GetComponent<PlayerVitals>().Life, back.GetComponent<PlayerVitals>().Downs));
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(1, bag2.CountOfKind(ItemKind.Battery), "El rol no vuelve a dar su batería de más");
        }

        [UnityTest]
        public IEnumerator WhileTheMapLoadsNothingHuntsThem()
        {
            yield return WaitGrounded();
            var gone = Spawn(session, 98, new Vector3(2f, 0.05f, -14f));
            yield return Frames(3);
            var record = Remember(gone);
            gone.Despawn();
            var back = Spawn(session, 97, record.Position).GetComponent<PlayerVitals>();
            Restore(back.NetworkObject, record);
            Assert.IsTrue(back.IsArriving);
            Assert.IsFalse(back.CanBeHunted);
            Assert.IsFalse(back.ServerHit(Vector3.zero));
            typeof(PlayerVitals).GetMethod("OnArrived", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(back, new object[] { 97ul });
            Assert.IsFalse(back.IsArriving);
            yield return new WaitForSeconds(back.Settings.ProtectedSeconds + 0.3f);
            Assert.IsTrue(back.CanBeHunted, "Solo unos segundos");
        }

        [UnityTest]
        public IEnumerator TheDeadReturnDeadAndTheDownedDowned()
        {
            yield return WaitGrounded();
            int falls = 0;
            void Count(PlayerVitals who, bool down) { if (down) falls++; }
            foreach (int hits in new[] { 1, 3 })
            {
                var gone = Spawn(session, 98, new Vector3(2f, 0.05f, -14f)).GetComponent<PlayerVitals>();
                yield return Frames(3);
                var until = typeof(PlayerVitals).GetField("protectedUntil", BindingFlags.Instance | BindingFlags.NonPublic);
                for (int i = 0; i < hits; i++)
                {
                    until.SetValue(gone, 0f);
                    Assert.IsTrue(gone.ServerHit(Vector3.zero));
                    if (i < hits - 1) gone.ServerRecover();
                }
                var record = Remember(gone.NetworkObject);
                gone.NetworkObject.Despawn();
                PlayerVitals.Changed += Count;
                var back = Spawn(session, 97, record.Position).GetComponent<PlayerVitals>();
                Restore(back.NetworkObject, record);
                yield return Frames(2);
                PlayerVitals.Changed -= Count;
                Assert.AreEqual((hits == 1 ? LifeState.Downed : LifeState.Dead, hits), (back.Life, back.Downs));
                back.NetworkObject.Despawn();
                yield return null;
            }
            Assert.AreEqual(0, falls, "No es una caída nueva: ni sangre ni aviso");
        }
    }

    /// <summary>Lo que necesita el laboratorio: los escondites y el menú mientras se vuelve, que tapa, cuenta atrás, reintenta tras recargar el mapa y se puede dejar.</summary>
    public sealed class ReturnInLabTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        private FakeRooms rooms;

        [OneTimeSetUp] public void Fake() => SessionService.RoomsFactory = () => rooms = new FakeRooms { Port = TestPort, Answer = RoomError.NoService };
        [OneTimeTearDown] public void Real() => SessionService.RoomsFactory = () => new EpicRooms();

        private IEnumerator UntilANewScene(SessionService old)
        {
            for (float limit = Time.unscaledTime + 30f; Time.unscaledTime < limit && (old != null || LoadingScreen.IsTravelling || Object.FindAnyObjectByType<SessionService>() == null);) yield return null;
            Assert.IsTrue(old == null, "El menú recarga la escena");
            session = Object.FindAnyObjectByType<SessionService>();
        }

        [UnityTest]
        public IEnumerator SomeoneHiddenReturnsOutside()
        {
            yield return WaitGrounded();
            var spot = HidingSpot.All.First(s => s.IsAvailable);
            var gone = ReturnStateTests.Spawn(session, 98, spot.transform.position);
            ((NetworkVariable<ulong>)typeof(HidingSpot).GetField("occupant", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spot)).Value = 98;
            var record = ReturnStateTests.Remember(gone);
            Assert.Less(Vector3.Distance(record.Position, spot.ExitPosition), 0.05f);
            gone.Despawn();
            yield return Frames(2);
            Assert.IsFalse(spot.IsOccupied, "Y el escondite queda libre");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheGuestReloadsTheMapKeepsTryingAndCanGiveUp()
        {
            yield return WaitGrounded();
            var old = session;
            old.Leave();
            yield return UntilANewScene(old);
            yield return new WaitForSeconds(0.5f);

            // Un invitado al que se le corta: hace falta otro equipo para tenerlo dentro de verdad, así que aquí se finge la entrada.
            rooms.Answer = RoomError.None;
            Assert.IsTrue(session.Rooms.Join(FakeRooms.TheCode));
            yield return null;
            Set(session, "accepted", true);
            Set(session, "lost", RoomError.Lost);
            session.Rooms.Entered();
            old = session;
            session.Network.Shutdown();
            yield return Until(() => old.IsReturning);
            var said = LoadingScreen.Returning();
            Assert.IsTrue(said.HasValue);
            StringAssert.Contains("Volviendo a la partida", said.Value.Line);
            StringAssert.Contains("60 s", said.Value.Line);
            yield return UntilANewScene(old);

            Assert.IsTrue(session.IsReturning, "La recarga no lo olvida");
            yield return Until(() => rooms.Returns >= 2);
            Assert.IsTrue(LoadingScreen.Covers, "Tapado mientras lo intenta");
            Assert.IsTrue(LoadingScreen.CanCancel);
            Assert.Less(session.ReturnSecondsLeft, 60);
            if (!Application.isBatchMode) // con ventana, para mirarla
                foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
                {
                    ScreenCaptureTests.SetGameViewSize(w, h, $"{w}x{h} Preview");
                    yield return ScreenCaptureTests.Shot($"reconexion_{h}");
                }
            session.Leave();
            yield return Until(() => !LoadingScreen.IsOpen);
            Assert.IsFalse(session.IsReturning);
            Assert.IsNull(LoadingScreen.Returning());
            Assert.IsFalse(session.Network.IsListening);
            rooms.Answer = RoomError.None;
            Assert.IsTrue(session.Rooms.Create(), "Y se puede jugar otra cosa");
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds = 20f)
        {
            for (float limit = Time.unscaledTime + seconds; Time.unscaledTime < limit && !done();) yield return null;
            Assert.IsTrue(done());
        }

        private static void Set(object on, string field, object value) =>
            on.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(on, value);
    }
}
