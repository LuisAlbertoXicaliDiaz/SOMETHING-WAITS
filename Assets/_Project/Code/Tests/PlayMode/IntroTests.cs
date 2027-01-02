using System.Collections;
using System.Linq;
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
            Assert.IsTrue(IntroCamera.IsActive, "La cámara de la cinemática debe estar activa");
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
            Assert.IsTrue(intro.WasSkipped, "Debe marcarse como omitida para el fundido rápido");
            yield return Frames(2);
            Assert.IsFalse(IntroCamera.IsActive, "Al saltar, la cámara de la cinemática se desactiva");
            Assert.IsTrue(player.GetComponent<PlayerCameraRig>().PlayerCamera.enabled, "La cámara vuelve al jugador");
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
            Assert.That(intro.Duration, Is.InRange(44f, 50f), "La cinemática dura unos 47 s (usuario, 2027-01-01)");
            yield return Frames(2);
            Assert.IsTrue(IntroCamera.IsActive, "La cámara de la cinemática debe estar activa");
            Time.timeScale = 4f;
            for (float end = Time.realtimeSinceStartup + intro.Duration + 10f; IntroSequence.IsPlaying && Time.realtimeSinceStartup < end;) yield return null;
            Time.timeScale = 1f;
            Assert.IsFalse(IntroSequence.IsPlaying, "Nadie se queda bloqueado");
            Assert.IsFalse(intro.WasSkipped, "No se omitió por votación");
            yield return Frames(2);
            Assert.IsFalse(IntroCamera.IsActive, "Al terminar, la cámara vuelve al jugador");
            Assert.IsNull(GameObject.Find("Solo_Inicial"), "El patio se recoge");
            Assert.IsNull(GameObject.Find("Reparto_Intro"), "Y los actores");
            Assert.IsNull(IntroCamera.Script);
            Assert.IsTrue(player.GetComponent<PlayerCameraRig>().PlayerCamera.enabled, "La cámara del jugador queda activa");
            Assert.IsTrue(Find<NetworkDoor>("Puerta_Acceso").IsOpen);
        }

        /// <summary>El grupo lleva las linternas encendidas en su plano, y en Criogenia no hay criatura (usuario, 2026-12-26).</summary>
        [UnityTest]
        public IEnumerator TheGroupCarriesItsTorchesAndCriogeniaIsEmpty()
        {
            yield return Authorize();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -28.4f)); // ante la compuerta: a la vista del espejo
            var torch = player.GetComponent<PlayerFlashlight>();
            try
            {
                foreach (var shot in IntroCamera.Shots)
                {
                    IntroCamera.PreviewTime = (shot.Start + shot.End) * 0.5f;
                    yield return Frames(4);
                    if (shot.Name == "grupo")
                    {
                        yield return new WaitForSeconds(0.5f);
                        var rig = player.GetComponent<HandRig>();
                        var hand = player.GetComponentsInChildren<CharacterSkeleton>().First(c => c.gameObject.activeInHierarchy).Real[(int)CharacterBone.RightHand];
                        Vector3 held = Vector3.zero, wrist = Vector3.zero;
                        var late = player.gameObject.AddComponent<RenderAfterPoses>();
                        late.Shot = () => { held = rig.Grip.position; wrist = hand.position; };
                        yield return Frames(2);
                        Object.Destroy(late);
                        Assert.Less(Vector3.Distance(held, wrist), 0.14f, $"La linterna va en la mano: soporte {held}, muñeca {wrist}, cuerpo {rig.BodyGrip}");
                        Assert.IsTrue(torch.Beam.enabled, "La luz, encendida");
                        Assert.IsTrue(player.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.transform.GetComponentsInParent<Transform>().Any(t => t.name == "Torch")), "Y la linterna, en la mano");
                    }
                    if (shot.Name == "criogenia")
                        Assert.IsNull(GameObject.Find("Intro_Criatura"), "Nadie sale de la nada");
                }
            }
            finally { IntroCamera.PreviewTime = null; }
        }

        /// <summary>Fotos de todos los planos de la cinemática en batchmode con -Graphics (sin WaitForEndOfFrame).</summary>
        [UnityTest]
        public IEnumerator CaptureIntroShots()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return Authorize();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -28.4f)); // con el grupo, ante la compuerta
            yield return Frames(2);
            var intro = IntroSequence.Instance;
            var introCamComp = intro.GetComponent<IntroCamera>();
            var cam = IntroCamera.ActiveCamera;
            Assert.IsNotNull(cam, "Debe existir IntroCamera activa");
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                var takes = new System.Collections.Generic.List<(string name, float at)>();
                for (int i = 0; i < IntroCamera.Shots.Length; i++)
                    foreach (float k in new[] { 0.15f, 0.55f, 0.9f })
                        takes.Add(($"{i + 1}_{IntroCamera.Shots[i].Name}_{(int)(k * 100):00}", Mathf.Lerp(IntroCamera.Shots[i].Start, IntroCamera.Shots[i].End, k)));
                takes.Add(("z_silueta_avanza", (IntroCamera.GlimpseFrom + IntroCamera.GlimpseStop) * 0.5f));
                takes.Add(("z_silueta_mira", (IntroCamera.GlimpseStop + IntroCamera.GlimpseBolt) * 0.5f));
                takes.Add(("z_silueta_se_lanza", IntroCamera.GlimpseBolt + 0.4f));
                takes.Add(("z_silueta_z_encima", IntroCamera.GlimpseTo - 0.12f));
                foreach (var (name, mid) in takes)
                {
                    // Para la silueta, medio segundo de movimiento antes: su animación sale de la velocidad.
                    if (name.Contains("_silueta_"))
                    {
                        for (float t = mid - 0.5f; t < mid; t += Time.deltaTime)
                        {
                            IntroCamera.PreviewTime = t;
                            yield return null;
                        }
                    }
                    IntroCamera.PreviewTime = mid;
                    var late = cam.gameObject.AddComponent<RenderAfterPoses>();
                    string file = $"BuildLogs/Captures/intro_{name}.png";
                    late.Shot = () =>
                    {
                        // Orden 500: corre después de IntroCamera.LateUpdate (95) para fotografiar el plano exacto.
                        introCamComp.ApplyPose(mid, intro.Duration);
                        cam.targetTexture = rt;
                        cam.Render();
                        cam.targetTexture = null;
                        RenderTexture.active = rt;
                        var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                        shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                        RenderTexture.active = null;
                        System.IO.Directory.CreateDirectory("BuildLogs/Captures");
                        System.IO.File.WriteAllBytes(file, shot.EncodeToPNG());
                        Object.Destroy(shot);
                    };
                    yield return null;
                    yield return null;
                    Assert.IsNull(late.Shot, $"Foto {file} generada");
                    Object.Destroy(late);
                    Assert.AreEqual(name.Contains("valla") || name.Contains("superficie") || name.Contains("caras"), GameObject.Find("Solo_Inicial") != null, "El patio solo se monta en sus planos");
                }
            }
            finally
            {
                IntroCamera.PreviewTime = null;
                rt.Release();
                Object.Destroy(rt);
            }
        }

        /// <summary>Textos a la vista. Necesita el editor con ventana: en batch se omite.</summary>
        [UnityTest]
        public IEnumerator CaptureIntroAndNote()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            yield return Authorize();
            PlayerCameraRig.SetCursorLocked(true);
            var intro = IntroSequence.Instance;
            yield return new WaitForSeconds(2.4f);
            yield return Shot("ui_intro_texto");
            yield return new WaitForSeconds(IntroCamera.ObjectiveAt + 1.2f - intro.Elapsed);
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
