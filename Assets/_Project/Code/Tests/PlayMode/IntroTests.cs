using System.Collections;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Introducción sincronizada y votación para omitirla (propuesta 001 §2.1).</summary>
    public class IntroTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override bool IntroEnabled => true;
        protected override bool CreatureEnabled => true;

        private IEnumerator Authorize()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));
            Assert.IsFalse(IntroSequence.IsPlaying, "En la esclusa todavía no empieza");
            Assert.AreEqual(InteractionResult.Ok, LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId));
            Assert.IsTrue(IntroSequence.IsPlaying);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HoldsTheGateAndTheControlsUntilEveryoneSkips()
        {
            CreatureSpawner.DelayOverride = 1f;
            var gate = Find<NetworkDoor>("Puerta_Acceso");
            yield return Authorize();
            var intro = IntroSequence.Instance;
            PlayerCameraRig.SetCursorLocked(true);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(gate.IsOpen, "La compuerta espera a la introducción");
            Assert.AreEqual(MissionStage.Briefing, LabMission.Instance.Stage);
            Assert.IsTrue(ControlInput.GameplayMenuOpen, "Nadie se mueve a ciegas");
            Assert.IsNull(Object.FindAnyObjectByType<CreatureSpawner>().Current, "La criatura no gana ventaja durante el texto");
            Assert.AreEqual(1, intro.Players);

            intro.ServerToggleVote(LocalClientId);
            Assert.IsTrue(intro.LocalVoted);
            intro.ServerToggleVote(LocalClientId);
            yield return null;
            Assert.AreEqual(0, intro.Votes, "El voto se puede retirar");
            Assert.IsTrue(IntroSequence.IsPlaying);
            intro.ServerToggleVote(999);
            Assert.AreEqual(0, intro.Votes, "Un desconocido no vota");

            intro.RequestToggleVote(); // por la red, como al pulsar Enter
            for (float end = Time.time + 2f; IntroSequence.IsPlaying && Time.time < end;) yield return null;
            Assert.IsFalse(IntroSequence.IsPlaying, "Con todos los votos se omite");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(gate.IsOpen);
            Assert.AreNotEqual(MissionStage.Briefing, LabMission.Instance.Stage);
            for (float end = Time.time + 4f; Object.FindAnyObjectByType<CreatureSpawner>().Current == null && Time.time < end;) yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<CreatureSpawner>().Current, "Y la criatura sale con su margen de siempre");
            CreatureSpawner.DelayOverride = null;
        }

        [UnityTest]
        public IEnumerator EndsByItselfIfNobodyVotes()
        {
            yield return Authorize();
            var intro = IntroSequence.Instance;
            Assert.Less(intro.Duration, 25f);
            Time.timeScale = 4f;
            for (float end = Time.realtimeSinceStartup + 30f; IntroSequence.IsPlaying && Time.realtimeSinceStartup < end;) yield return null;
            Time.timeScale = 1f;
            Assert.IsFalse(IntroSequence.IsPlaying, "Nadie se queda bloqueado");
            yield return null;
            Assert.IsTrue(Find<NetworkDoor>("Puerta_Acceso").IsOpen);
        }

        /// <summary>Textos a la vista. Necesita el editor con ventana: en batch se omite.</summary>
        [UnityTest]
        public IEnumerator CaptureIntroAndNote()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            yield return Authorize();
            PlayerCameraRig.SetCursorLocked(true);
            var intro = IntroSequence.Instance;
            yield return new WaitForSeconds(intro.FirstLineAt + intro.SecondsPerLine * 1.5f);
            yield return Shot("ui_intro_texto");
            yield return new WaitForSeconds(intro.ObjectiveAt + 1.2f - intro.Elapsed);
            yield return Shot("ui_intro_objetivo");
            while (IntroSequence.IsPlaying) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ui_intro_aclarando");
            yield return new WaitForSeconds(0.8f);
            yield return Shot("ui_intro_compuerta");
            yield return new WaitForSeconds(1f);
            var note = Find<ReadableNote>("Nota_Seguridad");
            yield return TeleportLocal(new Vector3(note.transform.position.x, 0.05f, note.transform.position.z - 1.1f));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("ui_nota_sin_abrir");
            note.RequestInteract();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("ui_nota_abierta");
        }

        private static IEnumerator Shot(string name)
        {
            System.IO.Directory.CreateDirectory("BuildLogs/Captures");
            ScreenCapture.CaptureScreenshot($"BuildLogs/Captures/{name}.png");
            yield return Frames(3);
        }

        [TearDown]
        public void Restore()
        {
            Time.timeScale = 1f;
            CreatureSpawner.DelayOverride = null;
        }
    }
}
