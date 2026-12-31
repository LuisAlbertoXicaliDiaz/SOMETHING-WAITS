using System.Collections;
using NUnit.Framework;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.Voice;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>La voz en una partida de verdad con una sala fingida: distancia, silencio, muertos, sala de espera, cortes y salidas.</summary>
    public sealed class VoiceChatTests : HostSceneFixture
    {
        private const string Theirs = "voz-99";
        private FakeRooms rooms;
        private PlayerVitals mate;
        private PlayerIdentity who;
        private bool openBefore;

        [OneTimeSetUp] public void Fake() => SessionService.RoomsFactory = () => rooms = new FakeRooms { Port = TestPort };
        [OneTimeTearDown] public void Real() => SessionService.RoomsFactory = () => new EpicRooms();
        [SetUp] public void Remember() { openBefore = VoicePreferences.OpenMicrophone; VoicePreferences.OpenMicrophone = false; }
        [TearDown] public void Restore() { VoicePreferences.OpenMicrophone = openBefore; VoiceChat.SimulatedTalk = null; TeamLobby.IsOpen = false; }

        /// <summary>El arranque común es sin sala: se cierra y se abre una con voz.</summary>
        private IEnumerator Room()
        {
            var old = session;
            old.Leave();
            float limit = Time.unscaledTime + 20f;
            while (Time.unscaledTime < limit && (old != null || LoadingScreen.IsTravelling || Object.FindAnyObjectByType<SessionService>() == null)) yield return null;
            yield return new WaitForSeconds(0.5f);
            session = Object.FindAnyObjectByType<SessionService>();
            Assert.IsTrue(session.Rooms.Create());
            yield return new WaitForSeconds(0.5f);
            player = session.Network.LocalClient.PlayerObject;
            Assert.AreEqual("voz-0", player.GetComponent<PlayerIdentity>().VoiceId, "El anfitrión también tiene identidad de voz");
            motor = player.GetComponent<PlayerMotor>();
            rooms.Line.People[Theirs] = new VoiceBuffer();
        }

        private IEnumerator Mate(float metres)
        {
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + player.transform.forward * metres, Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            mate = go.GetComponent<PlayerVitals>();
            who = go.GetComponent<PlayerIdentity>();
            who.ServerSetVoice(Theirs);
            yield return Frames(3);
        }

        private IEnumerator Say(float seconds = 0.3f)
        {
            var loud = new short[960];
            System.Array.Fill(loud, (short)12000);
            for (float until = Time.unscaledTime + seconds; Time.unscaledTime < until;)
            {
                rooms.Line.People[Theirs].Write(loud, 1, 48000);
                yield return null;
            }
        }

        /// <summary>
        /// El menú sigue en «Crear partida» o «Unirse» debajo de la partida: volver con Esc desde la pausa lo cerraba con su apagón
        /// y cancelaba la sala, y con ella la voz (usuario, 2026-12-30: «parpadea y se deja de escuchar»).
        /// </summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator GoingBackFromThePauseMenuDoesNotCloseTheRoom([Values("Host", "Join")] string cameFrom)
        {
            yield return Room();
            var menu = Object.FindAnyObjectByType<ConnectionMenu>();
            var settings = UnityEngine.InputSystem.InputSystem.settings;
            var (background, editor) = (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode);
            settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keys = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            try
            {
                menu.ShowForCapture(cameFrom);
                PlayerCameraRig.SetCursorLocked(false);
                menu.ShowForCapture("pauseOptions");
                yield return Frames(3);
                int before = rooms.Left;
                bool heard = false;
                for (int press = 0; press < 3; press++) // de Opciones a la pausa, y de la pausa a jugar; de sobra, por si algo se queda una
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
                    for (int i = 0; i < 3; i++) { yield return null; heard |= ControlInput.CancelPressed; }
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                    for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { Assert.IsFalse(PageTurn.Leaving, "Sin apagón en plena partida"); yield return null; }
                    if (Cursor.lockState == CursorLockMode.Locked) break;
                }
                Assert.IsTrue(heard, "La tecla ha llegado");
                Assert.AreEqual(before, rooms.Left, "La sala sigue abierta");
                Assert.AreEqual(VoiceLineState.On, VoiceChat.State);
            }
            finally
            {
                UnityEngine.InputSystem.InputSystem.RemoveDevice(keys);
                (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode) = (background, editor);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AMateIsHeardFromTheirHeadUntilTheyAreFarOrMuted()
        {
            yield return Room();
            yield return Mate(2f);
            CollectionAssert.IsEmpty(VoiceChat.Speaking, "Callado no aparece");
            yield return Say();
            var speaker = VoiceChat.SpeakerOf(who);
            Assert.IsTrue(speaker.IsPlaying);
            CollectionAssert.AreEqual(new[] { who }, VoiceChat.Speaking);
            Assert.Less(Vector3.Distance(speaker.transform.position, mate.Eyes), 0.1f);
            Assert.AreEqual(1f, speaker.Source.spatialBlend);
            float metres = Vector3.Distance(mate.Eyes, Ears.Current().transform.position);
            Assert.AreEqual(AudioMix.VoiceGain * VoiceRules.Gain(metres, VoiceSettings.Current), speaker.Gain, 0.05f);

            VoiceChat.SetMuted(who, true);
            yield return Say();
            Assert.IsFalse(speaker.IsPlaying);
            CollectionAssert.IsEmpty(VoiceChat.Speaking);
            VoiceChat.SetMuted(who, false);

            mate.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false; // si no, la red lo devuelve a su sitio
            mate.transform.position = player.transform.position + Vector3.forward * 60f;
            yield return Say();
            Assert.IsFalse(speaker.IsPlaying, "A 60 m no se oye ni gasta");
            CollectionAssert.IsEmpty(VoiceChat.Speaking, "Ni se delata");

            TeamLobby.IsOpen = true;
            yield return Say();
            Assert.AreEqual(0f, speaker.Source.spatialBlend, "En la sala no hay distancia");
            CollectionAssert.AreEqual(new[] { who }, VoiceChat.Speaking);
            TeamLobby.IsOpen = false;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AWallMuffles()
        {
            yield return Room();
            yield return Mate(4f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            yield return Say();
            var speaker = VoiceChat.SpeakerOf(who);
            wall.transform.SetPositionAndRotation((mate.Eyes + player.GetComponent<PlayerVitals>().Eyes) * 0.5f, player.transform.rotation);
            wall.transform.localScale = new Vector3(6f, 6f, 0.3f);
            Physics.SyncTransforms();
            yield return Say(0.8f);
            Assert.IsTrue(speaker.IsMuffled);
            float behind = speaker.Gain;
            Object.Destroy(wall);
            yield return Say(0.8f);
            Assert.IsFalse(speaker.IsMuffled);
            Assert.Greater(speaker.Gain, behind * 1.5f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DownedTalksDeadDoesNotAndLeavingCleansUp()
        {
            yield return Room();
            yield return Mate(2f);
            Assert.IsTrue(mate.ServerHit(Vector3.zero));
            yield return Say();
            CollectionAssert.AreEqual(new[] { who }, VoiceChat.Speaking, "Derribado pide ayuda");
            var life = (NetworkVariable<LifeState>)typeof(PlayerVitals).GetField("life", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(mate);
            life.Value = LifeState.Dead;
            yield return Say();
            CollectionAssert.IsEmpty(VoiceChat.Speaking, "Muerto no informa a los vivos (D-16)");
            Assert.IsFalse(VoiceChat.SpeakerOf(who).IsPlaying);

            var gone = VoiceChat.SpeakerOf(who);
            mate.NetworkObject.Despawn();
            yield return Frames(3);
            Assert.IsTrue(gone == null, "Se va con él");
            CollectionAssert.IsEmpty(VoiceChat.Others);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheMicrophoneFollowsTheKeyAndClosesOnLeaving()
        {
            yield return Room();
            var line = rooms.Line;
            Assert.IsFalse(line.Sending, "Se entra callado");
            VoiceChat.SimulatedTalk = true;
            yield return Frames(2);
            Assert.IsTrue(line.Sending);
            line.State = VoiceLineState.Connecting;
            yield return Frames(2);
            Assert.IsFalse(line.Sending);
            Assert.IsTrue(VoiceChat.IsTryingInVain, "Se avisa de que no le oyen");
            line.State = VoiceLineState.On;
            yield return Frames(2);
            Assert.IsTrue(line.Sending, "Al volver la voz, sigue");
            VoiceChat.SimulatedTalk = null;
            VoicePreferences.OpenMicrophone = true;
            yield return Frames(2);
            Assert.IsTrue(line.Sending);
            session.Leave();
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(line.Sending, "Fuera de la partida, micrófono cerrado");
            Assert.AreEqual(VoiceLineState.Off, VoiceChat.State);
            yield return new WaitForSeconds(3f);
        }

        /// <summary>Visto por el usuario el 2026-12-30: silenció a un compañero, se cayó la voz y ya no pudo volver a oírlo.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator AMutedMateCanAlwaysBeUnmutedEvenIfVoiceDrops()
        {
            yield return Room();
            yield return Mate(2f);
            yield return Say();
            VoiceChat.SetMuted(who, true);
            foreach (var down in new[] { VoiceLineState.Connecting, VoiceLineState.Unavailable, VoiceLineState.Off })
            {
                rooms.Line.State = down;
                rooms.Line.People.Remove(Theirs);
                yield return Frames(3);
                CollectionAssert.AreEqual(new[] { who }, VoiceChat.Others, $"{down}: sigue en Opciones");
                Assert.IsTrue(VoiceChat.IsMuted(who), $"{down}: y sigue silenciado");
            }
            rooms.Line.People[Theirs] = new VoiceBuffer();
            rooms.Line.State = VoiceLineState.On;
            VoiceChat.SetMuted(who, false);
            yield return Say();
            CollectionAssert.AreEqual(new[] { who }, VoiceChat.Speaking, "Al volver la voz se le oye otra vez");
            VoiceChat.SimulatedTalk = true;
            yield return Frames(2);
            Assert.IsTrue(rooms.Line.Sending, "Y él a nosotros");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WithoutARoomThereIsNoVoiceAndNothingBreaks()
        {
            yield return WaitGrounded();
            VoiceChat.SimulatedTalk = true;
            yield return Frames(5);
            Assert.AreEqual(VoiceLineState.Off, VoiceChat.State);
            Assert.IsFalse(VoiceChat.IsSending);
            Assert.AreEqual(string.Empty, player.GetComponent<PlayerIdentity>().VoiceId);
            var names = new System.Collections.Generic.List<string>();
            Assert.DoesNotThrow(() => VoiceChat.ListMicrophones(names));
        }

        /// <summary>Quién habla en partida y en la sala, y la sección de Opciones. Con ventana.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator CaptureTheVoiceScreens()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.KeyboardMouse);
            try
            {
                yield return Room();
                yield return Mate(2f);
                ScreenCaptureTests.SetGameView1080p();
                var runner = Object.FindAnyObjectByType<ConnectionMenu>();
                runner.StartCoroutine(Say(12f));
                VoiceChat.SimulatedTalk = true;
                yield return ScreenCaptureTests.Shot("voz_partida");
                PlayerCameraRig.SetCursorLocked(false);
                var menu = runner;
                menu.ShowForCapture("pauseOptions");
                menu.ShowForCapture("OptionsSound@5");
                yield return new WaitForSeconds(1f);
                yield return ScreenCaptureTests.Shot("voz_opciones");
                TeamLobby.IsOpen = true;
                yield return new WaitForSeconds(1.5f);
                yield return ScreenCaptureTests.Shot("voz_sala");
                ConnectionMenu.SetPreviewDeviceForCapture(ControlInput.DeviceKind.Xbox);
                yield return ScreenCaptureTests.Shot("voz_sala_mando");
            }
            finally { ConnectionMenu.SetPreviewDeviceForCapture(null); }
        }
    }
}
