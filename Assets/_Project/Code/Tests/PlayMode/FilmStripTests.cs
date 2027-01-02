using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Las dos películas de un mapa, fotograma a fotograma y con un reparto fijado, para verlas enteras en una hoja: BuildLogs/Captures/cine.
    /// SW_STRIP_FROM, SW_STRIP_TO y SW_STRIP_STEP (segundos) acotan el trozo; SW_STRIP_CAST, los personajes separados por comas.
    /// </summary>
    public abstract class FilmStripTests : HostSceneFixture
    {
        protected abstract string Map { get; }
        protected abstract Vector3 Gate { get; }
        protected abstract string[] Cast { get; }
        protected override bool IntroEnabled => true;

        private static float Setting(string name, float otherwise) =>
            float.TryParse(Environment.GetEnvironmentVariable(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : otherwise;

        private string[] Actors => Environment.GetEnvironmentVariable("SW_STRIP_CAST") is { Length: > 0 } given ? given.Split(',') : Cast;

        [UnityTest, Timeout(600000)]
        public IEnumerator StripOfTheIntro()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            yield return TeleportLocal(Gate);
            FilmCast.Preview = Actors;
            Assert.AreEqual(InteractionResult.Ok, LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId));
            IntroCamera.PreviewTime = 0f;
            yield return Frames(3);
            Assert.IsNotNull(IntroCamera.Script);
            yield return Strip("inicial", IntroCamera.Shots[^1].End, IntroCamera.Shots.Select(s => s.Start).ToArray(), () => IntroCamera.ActiveCamera, t => IntroCamera.PreviewTime = t);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator StripOfTheEnding()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            FilmCast.Preview = Actors;
            EscapeCamera.PreviewTime = 0f;
            EscapeSequence.Instance.ServerPlay(new[] { LocalClientId }, forcedCreatureIndex: 0, totalPlayersOverride: Actors.Length + 1);
            yield return Frames(3);
            Assert.AreEqual(Actors.Length, EscapeCamera.Riders);
            bool forest = Map == "bosque";
            yield return Strip("final", forest ? ForestEscapeFilm.EndAt : EscapeCamera.EndAt, forest ? ForestEscapeFilm.Cuts : EscapeCamera.Cuts, () => EscapeCamera.ActiveCamera, t => EscapeCamera.PreviewTime = t);
        }

        /// <summary>La pantalla tal cual, con diálogos y rótulos: necesita el editor con ventana.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator SubtitlesOnScreen()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana (sin -batchmode).");
            ScreenCaptureTests.SetGameView1080p();
            yield return WaitGrounded();
            yield return TeleportLocal(Gate);
            FilmCast.Preview = Actors;
            Directory.CreateDirectory("BuildLogs/Captures/cine/pantalla");
            Assert.AreEqual(InteractionResult.Ok, LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId));
            yield return Frames(3);
            yield return Screens("inicial", IntroSequence.Instance, IntroCamera.Script, IntroCamera.ObjectiveAt + 1.2f);
            IntroSequence.Instance.ServerToggleVote(LocalClientId);
            for (float left = 4f; IntroSequence.IsPlaying && left > 0f; left -= Time.unscaledDeltaTime) yield return null;
            Assert.IsFalse(IntroSequence.IsPlaying);
            LabMission.Instance.ServerForceEscape(); // con la misión completada, como al ganar: si no, encima sale el HUD de la partida
            yield return Frames(3);
            yield return Screens("final", EscapeSequence.Instance, EscapeCamera.Script, (Map == "bosque" ? ForestEscapeFilm.EndAt : EscapeCamera.EndAt) + 1.9f);
        }

        /// <summary>Salta al centro de cada frase moviendo el comienzo de la película, como si hubiera pasado ese tiempo.</summary>
        private IEnumerator Screens(string film, Component sequence, System.Collections.Generic.IReadOnlyList<FilmLine> script, float last)
        {
            var clock = (Unity.Netcode.NetworkVariable<double>)sequence.GetType().GetField("startedAt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(sequence);
            foreach (float at in script.Select(l => (l.At + l.Until) * 0.5f).Append(last))
            {
                clock.Value = Unity.Netcode.NetworkManager.Singleton.ServerTime.Time - at;
                yield return new WaitForSecondsRealtime(0.45f);
                yield return new WaitForEndOfFrame();
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes($"BuildLogs/Captures/cine/pantalla/{Map}_{film}_{at.ToString("00.0", CultureInfo.InvariantCulture)}.jpg", shot.EncodeToJPG(88));
                Object.Destroy(shot);
            }
        }

        private IEnumerator Strip(string film, float end, float[] cuts, Func<Camera> camera, Action<float> go)
        {
            float from = Setting("SW_STRIP_FROM", 0.3f), to = Mathf.Min(end - 0.02f, Setting("SW_STRIP_TO", end)), step = Setting("SW_STRIP_STEP", 0.8f);
            string folder = $"BuildLogs/Captures/cine/{Map}_{film}";
            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "*.jpg")) File.Delete(old);
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                for (float at = from; at < to; at += step)
                {
                    // Un instante antes, para que criaturas y partículas tengan movimiento; sin pasar por otro plano.
                    float cut = cuts.Where(c => c <= at).DefaultIfEmpty(0f).Max();
                    for (float t = Mathf.Max(cut, at - 0.25f); t < at; t += Mathf.Clamp(Time.deltaTime, 0.016f, 0.05f)) { go(t); yield return null; }
                    go(at);
                    yield return null;
                    var cam = camera();
                    Assert.IsNotNull(cam, $"Hay cámara de cine en {at:0.0}");
                    var late = cam.gameObject.AddComponent<RenderAfterPoses>();
                    string file = $"{folder}/{at.ToString("00.00", CultureInfo.InvariantCulture)}.jpg";
                    late.Shot = () =>
                    {
                        cam.targetTexture = rt;
                        cam.Render();
                        cam.targetTexture = null;
                        RenderTexture.active = rt;
                        var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                        shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                        RenderTexture.active = null;
                        File.WriteAllBytes(file, shot.EncodeToJPG(92));
                        Object.Destroy(shot);
                    };
                    yield return null;
                    yield return null;
                    Object.Destroy(late);
                }
            }
            finally
            {
                rt.Release();
                Object.Destroy(rt);
            }
        }

        [TearDown]
        public void Restore()
        {
            FilmCast.Preview = null;
            IntroCamera.PreviewTime = EscapeCamera.PreviewTime = null;
        }
    }

    public class FilmStripLabTests : FilmStripTests
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string Map => "laboratorio";
        protected override Vector3 Gate => new(2.5f, 0.05f, -25.6f);
        protected override string[] Cast => new[] { "Comunicador", "Tecnico", "Medico" };
    }

    public class FilmStripForestTests : FilmStripTests
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override string Map => "bosque";
        protected override Vector3 Gate => new(4.6f, 0.05f, -36.5f);
        protected override string[] Cast => new[] { "Vigia", "Logistica", "Investigador" };
    }
}
