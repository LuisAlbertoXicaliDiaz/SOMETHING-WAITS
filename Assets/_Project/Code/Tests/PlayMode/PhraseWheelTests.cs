using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Frases rápidas con un mando de mentira, de la rueda a la pantalla de todos.</summary>
    public sealed class PhraseWheelTests : HostSceneFixture
    {
        [UnityTest, Timeout(90000)]
        public IEnumerator HoldPointAndReleaseSaysItWithoutTurningTheView()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana: sin ella el ratón no se captura y el juego se da por parado.");
            yield return WaitGrounded();
            Phrases.Clear();
            var settings = InputSystem.settings;
            var (background, editor) = (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var pad = InputSystem.AddDevice<Gamepad>();
            var who = player.GetComponent<PlayerIdentity>();
            try
            {
                PlayerCameraRig.SetCursorLocked(true);
                ControlInput.SetGameplayMenuOpen(false);
                yield return Frames(3);
                float yaw = player.transform.eulerAngles.y;
                var held = new GamepadState { rightStick = Vector2.right }.WithButton(GamepadButton.RightStick);
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.RightStick));
                yield return Frames(2);
                Assert.IsTrue(PhraseWheel.IsOpen, "La rueda se abre");
                InputSystem.QueueStateEvent(pad, held);
                yield return Frames(20);
                Assert.AreEqual(yaw, player.transform.eulerAngles.y, 0.5f, "La vista no gira");
                InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.right });
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return Frames(4);
                Assert.IsFalse(PhraseWheel.IsOpen);
                Assert.AreEqual(1, Phrases.Recent.Count);
                Assert.AreEqual(who, Phrases.Recent[0].Who);
                Assert.That(Phrases.Recent[0].Phrase, Is.InRange(1, 2), "A la derecha");
                Assert.IsFalse(who.ServerSay(0), "Con calma: no se llena la pantalla");
                yield return new WaitForSecondsRealtime(Phrases.Wait);
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.RightStick));
                yield return Frames(3);
                ControlInput.SetGameplayMenuOpen(true);
                yield return Frames(3);
                Assert.IsFalse(PhraseWheel.IsOpen, "Un menú la cierra sin decir nada");
                ControlInput.SetGameplayMenuOpen(false);
                Assert.IsTrue(who.ServerSay(0));
                yield return new WaitForSecondsRealtime(Phrases.Wait);
                var life = (NetworkVariable<LifeState>)typeof(PlayerVitals).GetField("life", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(player.GetComponent<PlayerVitals>());
                life.Value = LifeState.Dead;
                Assert.IsFalse(who.ServerSay(1), "D-16: un muerto no avisa a los vivos");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
                ControlInput.SetGameplayMenuOpen(false);
                (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode) = (background, editor);
                Phrases.Clear();
            }
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Capture()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            Directory.CreateDirectory("BuildLogs/Captures");
            yield return WaitGrounded();
            PlayerCameraRig.SetCursorLocked(true);
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera.transform;
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * 3f, Quaternion.LookRotation(-cam.forward));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            yield return Frames(20);
            go.GetComponent<PlayerIdentity>().ServerSay(5);
            player.GetComponent<PlayerIdentity>().ServerSay(0);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("BuildLogs/Captures/frases_dichas.png");
            yield return Frames(3);
            PhraseWheel.ShowForCapture(3);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("BuildLogs/Captures/frases_rueda.png");
            yield return Frames(3);
            PhraseWheel.EndCapture();
        }
    }
}
