using System.Collections;
using NUnit.Framework;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Las salas en el laboratorio de verdad, por el camino del menú y sin Epic: crear, salir, volver a crear, fallar y jugar solo.</summary>
    public sealed class RoomSessionTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        private FakeRooms rooms;

        [OneTimeSetUp] public void Fake() => SessionService.RoomsFactory = () => rooms = new FakeRooms { Port = TestPort };
        [OneTimeTearDown] public void Real() => SessionService.RoomsFactory = () => new EpicRooms();

        private IEnumerator BackToTheMenu()
        {
            var old = session;
            if (old != null) old.Leave();
            // La escena se recarga: hasta que la sesión vieja no desaparece, la nueva aún no ha llegado.
            float limit = Time.unscaledTime + 20f;
            while (Time.unscaledTime < limit && (old != null || LoadingScreen.IsTravelling || Object.FindAnyObjectByType<SessionService>() == null)) yield return null;
            Assert.IsTrue(old == null, "El menú recarga la escena");
            yield return new WaitForSeconds(0.5f);
            session = Object.FindAnyObjectByType<SessionService>();
            Assert.IsFalse(session.Network.IsListening);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ARoomOpensShowsItsCodeClosesAndAnotherOneOpens()
        {
            yield return WaitGrounded();
            for (int i = 0; i < 2; i++)
            {
                yield return BackToTheMenu();
                var mine = rooms;
                Assert.IsNull(session.Rooms.Code);
                Assert.IsTrue(session.Rooms.Create());
                Assert.IsFalse(session.Rooms.Create(), "Pulsar dos veces no abre dos");
                Assert.AreEqual((1, RoomState.Open, FakeRooms.TheCode), (mine.Created, session.Rooms.State, session.Rooms.Code));
                Assert.IsTrue(session.Network.IsHost);
                yield return new WaitForSeconds(0.5f);
                Assert.IsNotNull(session.Network.LocalClient.PlayerObject, "Se entra con cuerpo");
                session.Leave();
                yield return new WaitForSeconds(0.3f);
                Assert.AreEqual(1, mine.Left, "Al salir se cierra la sala");
            }
            yield return BackToTheMenu(); // que no quede una carga a medias
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WithoutEpicTheGameStillPlaysAlone()
        {
            yield return WaitGrounded();
            yield return BackToTheMenu();
            rooms.Answer = RoomError.NoService;
            Assert.IsTrue(session.Rooms.Create());
            Assert.AreEqual((RoomState.Failed, RoomError.NoService), (session.Rooms.State, session.Rooms.Error));
            Assert.IsFalse(session.Network.IsListening);
            Assert.IsTrue(session.StartAlone(), "Jugar solo no necesita Epic");
            yield return new WaitForSeconds(0.5f);
            Assert.IsNotNull(session.Network.LocalClient.PlayerObject);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AHostThatNeverAnswersEndsInAnErrorAndCanBeRetried()
        {
            yield return WaitGrounded();
            yield return BackToTheMenu();
            Assert.IsTrue(session.Rooms.Join("k7rm4x"));
            Assert.AreEqual(RoomState.Entering, session.Rooms.State);
            Assert.IsTrue(session.Network.IsListening);
            float limit = Time.unscaledTime + (float)RoomFlow.Patience + 5f;
            while (session.Rooms.State == RoomState.Entering && Time.unscaledTime < limit) yield return null;
            Assert.AreEqual(RoomState.Failed, session.Rooms.State);
            while (session.Network.IsListening && Time.unscaledTime < limit + 3f) yield return null;
            Assert.IsFalse(session.Network.IsListening, "La red se para sola");
            Assert.AreEqual(1, rooms.Left);
            Assert.IsTrue(session.Rooms.Create(), "Y se puede crear otra sin reiniciar");
            Assert.IsTrue(session.Network.IsHost);
        }

        /// <summary>Las tres pantallas y todos los avisos, para mirarlos. Con ventana.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureTheRoomScreens()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            var before = AccessibilityPreferences.TextSize;
            var others = new System.Collections.Generic.List<Unity.Netcode.NetworkObject>();
            ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
            try
            {
                AccessibilityPreferences.TextSize = TextSizeOption.Normal;
                yield return WaitGrounded();
                yield return BackToTheMenu();
                yield return new WaitForSeconds(2f);
                var menu = Object.FindAnyObjectByType<ConnectionMenu>();
                var sizes = new[] { (1920, 1080, "1080", TextSizeOption.Normal), (1280, 720, "720", TextSizeOption.Normal), (2560, 1080, "ancha", TextSizeOption.Normal), (1280, 720, "720_grande", TextSizeOption.MuyGrande) };
                foreach (var (w, h, name, text) in sizes)
                {
                    ScreenCaptureTests.SetGameViewSize(w, h, $"{w}x{h} Preview");
                    AccessibilityPreferences.TextSize = text;
                    menu.ShowForCapture("Host");
                    yield return ScreenCaptureTests.Shot($"sala_crear_{name}");
                    rooms.Answer = RoomError.NoService;
                    session.Rooms.Create();
                    yield return ScreenCaptureTests.Shot($"sala_crear_error_{name}");
                    session.Rooms.Cancel();
                    menu.ShowForCapture("Join");
                    foreach (char c in "k7rm") Assert.IsTrue(JoinRoomHud.Entry.Type(c));
                    yield return ScreenCaptureTests.Shot($"sala_unirse_{name}");
                    Assert.IsTrue(JoinRoomHud.Entry.Paste("Código: k7rm-4x"));
                    foreach (var e in new[] { RoomError.NotFound, RoomError.Full, RoomError.InMatch, RoomError.OtherVersion, RoomError.NoService, RoomError.NoKeys, RoomError.HostLeft })
                    {
                        if (name != "1080" && e is not (RoomError.OtherVersion or RoomError.NoKeys)) continue;
                        rooms.Answer = e;
                        Assert.IsTrue(session.Rooms.Join(JoinRoomHud.Code));
                        yield return ScreenCaptureTests.Shot($"sala_unirse_{e}_{name}");
                        Assert.AreEqual("K7RM4X", JoinRoomHud.Code, "Un error no borra lo escrito");
                    }
                    rooms.Silent = true;
                    session.Rooms.Join(JoinRoomHud.Code);
                    yield return ScreenCaptureTests.Shot($"sala_unirse_buscando_{name}");
                    session.Rooms.Cancel();
                    rooms.Silent = false;
                }
                rooms.Answer = RoomError.None;
                TeamLobby.Enabled = true;
                Assert.IsTrue(menu.HostForTests(room: true));
                yield return new WaitForSeconds(1.5f);
                player = session.Network.LocalClient.PlayerObject;
                for (ulong id = 91; id < 94; id++)
                {
                    var o = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.02f, -26f), Quaternion.identity).GetComponent<Unity.Netcode.NetworkObject>();
                    o.SpawnWithOwnership(id, destroyWithScene: true);
                    others.Add(o);
                }
                foreach (var (w, h, name, text) in sizes)
                {
                    ScreenCaptureTests.SetGameViewSize(w, h, $"{w}x{h} Preview");
                    AccessibilityPreferences.TextSize = text;
                    yield return ScreenCaptureTests.Shot($"sala_espera_{name}");
                }
            }
            finally
            {
                AccessibilityPreferences.TextSize = before;
                TeamLobby.Enabled = false;
                ConnectionMenu.SetPreviewDeviceForCapture(null);
                ScreenCaptureTests.SetGameView1080p();
                foreach (var o in others) if (o != null && o.IsSpawned) o.Despawn();
            }
        }
    }
}
