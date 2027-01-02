using System.Collections;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Cinemática final del ascensor (D-20 / Fase 3): 6 criaturas, 1/2/6 personajes, omisión limpia y capturas.</summary>
    public class EscapeTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator PlaysWithWhoEscapedAndCanBeSkipped()
        {
            yield return WaitGrounded();
            var seq = EscapeSequence.Instance;
            var view = seq.GetComponent<EscapeCamera>();
            Assert.LessOrEqual(seq.Duration, 95f, "Minuto y medio, y se puede omitir");
            Assert.IsFalse(view.Set.activeSelf, "El decorado no está en la partida");
            seq.ServerPlay(new[] { LocalClientId });
            yield return Frames(2);
            Assert.IsTrue(EscapeSequence.IsPlaying);
            Assert.IsTrue(EscapeCamera.IsActive, "La cámara de la cinemática pinta encima");
            Assert.IsTrue(view.Set.activeSelf, "Se monta el decorado");
            Assert.AreEqual(1, view.Statues, "Va en la cabina quien escapó, con su personaje");
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(seq.HasFinished);
            seq.ServerToggleVote(LocalClientId);
            yield return Frames(2);
            Assert.IsFalse(EscapeSequence.IsPlaying, "Votan todos: se omite");
            Assert.IsTrue(seq.HasFinished && seq.WasSkipped);
            Assert.IsFalse(EscapeCamera.IsActive);
            Assert.IsFalse(view.Set.activeSelf, "Se recoge el decorado");
            Assert.AreEqual(0, view.Statues);
        }

        [UnityTest]
        public IEnumerator ShowsEveryCreatureOfTheMatchAndSkipAtAnyMomentCleansUp()
        {
            yield return WaitGrounded();
            var seq = EscapeSequence.Instance;
            var view = seq.GetComponent<EscapeCamera>();

            // Comprueba que cada una de las 6 criaturas queda seleccionada y replicada en EscapeSequence + EscapeCamera,
            // y que omitir en distintos instantes deja todo completamente recogido.
            float[] skipMoments = { 1.2f, 6.7f, 16.0f, 23.0f, 28.0f, 47.0f, 54.0f, 74.0f, 86.0f };
            for (byte i = 0; i < MatchSetup.CountIn(MatchMap.Laboratorio); i++)
            {
                seq.ServerResetForTests();
                EscapeCreatureTracker.Reset();
                EscapeCreatureTracker.ReportSpawned(MatchSetup.Creatures[i].Id);
                EscapeCreatureTracker.ReportChased(MatchSetup.Creatures[i].Id);

                seq.ServerPlay(new[] { LocalClientId }, totalPlayersOverride: i == 0 ? 2 : 1);
                yield return Frames(2);
                Assert.AreEqual(i, seq.CreatureIndex, $"Host elige {MatchSetup.Creatures[i].Id}");
                Assert.AreEqual(i, view.ActiveCreatureIndex, $"EscapeCamera activa {MatchSetup.Creatures[i].Id}");
                Assert.AreEqual(i == 0 ? 2 : 1, seq.TotalPlayersAtEscape, "Calcula el total de jugadores al escapar");

                EscapeCamera.PreviewTime = skipMoments[i];
                yield return Frames(2);
                EscapeCamera.PreviewTime = null;

                seq.ServerToggleVote(LocalClientId);
                yield return Frames(2);
                Assert.IsFalse(EscapeSequence.IsPlaying, $"Omitida en t={skipMoments[i]}");
                Assert.IsFalse(EscapeCamera.IsActive, "Cámara apagada");
                Assert.IsFalse(view.Set.activeSelf, "Decorado apagado");
                Assert.AreEqual(0, view.Statues, "Figuras destruidas");
            }
        }

        [UnityTest]
        public IEnumerator CaptureEscapeShots()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var seq = EscapeSequence.Instance;
            var view = seq.GetComponent<EscapeCamera>();
            SomethingWaits.Missions.LabMission.Instance.Scanner.ServerForceScanned();

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                // 1) Las 6 criaturas en el rellano (garra/carrera) y en el fondo del hueco.
                for (byte c = 0; c < MatchSetup.CountIn(MatchMap.Laboratorio); c++)
                {
                    seq.ServerResetForTests();
                    EscapeCamera.PreviewPlayerCount = 2;
                    EscapeCamera.PreviewTotalCount = 2;
                    seq.ServerPlay(new[] { LocalClientId }, forcedCreatureIndex: c, totalPlayersOverride: 2);
                    yield return Frames(3);
                    var cam = EscapeCamera.ActiveCamera;
                    Assert.IsNotNull(cam);

                    string id = MatchSetup.Creatures[c].Id;
                    foreach (var (name, at) in new[] { ("run", 5.6f), ("lunge", 6.9f), ("slam", 7.4f), ("pit", 18.5f), ("climb", 19.9f), ("visit", 74.0f) })
                        yield return TakeShot(cam, rt, at, $"BuildLogs/Captures/p3_{c}_{id}_{name}.png");
                    seq.ServerToggleVote(LocalClientId);
                    yield return Frames(2);
                }

                // 2) 1, 2 y 6 personajes dentro de la cabina y saliendo a la lluvia.
                foreach (var (count, total) in new[] { (1, 1), (2, 3), (6, 6) })
                {
                    seq.ServerResetForTests();
                    EscapeCamera.PreviewPlayerCount = count;
                    EscapeCamera.PreviewTotalCount = total;
                    seq.ServerPlay(new[] { LocalClientId }, forcedCreatureIndex: 0, totalPlayersOverride: total);
                    yield return Frames(3);
                    var cam = EscapeCamera.ActiveCamera;
                    Assert.IsNotNull(cam);
                    Assert.AreEqual(count, view.Statues, $"Debe haber {count} personajes");

                    foreach (float at in new[] { 1.2f, 2.4f, 3.6f, 12.4f, 13.7f, 23.0f, 38.5f, 48.2f, 59.0f, 66.0f, 74.0f })
                    {
                        yield return TakeShot(cam, rt, at, $"BuildLogs/Captures/p3_p{count}_{at:00.0}.png");
                        AssertApart(view, 0.36f);
                    }

                    seq.ServerToggleVote(LocalClientId);
                    yield return Frames(2);
                }
            }
            finally
            {
                EscapeCamera.PreviewTime = null;
                EscapeCamera.PreviewPlayerCount = null;
                EscapeCamera.PreviewTotalCount = null;
                rt.Release();
                Object.Destroy(rt);
            }
        }

        /// <summary>La película entera con tres personas de cuatro, a un fotograma por segundo: para ver el montaje de un vistazo.</summary>
        [UnityTest]
        public IEnumerator FilmstripOfTheElevator()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            SomethingWaits.Missions.LabMission.Instance.Scanner.ServerForceScanned();
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            EscapeCamera.PreviewPlayerCount = 3;
            EscapeCamera.PreviewTotalCount = 4;
            try
            {
                EscapeSequence.Instance.ServerPlay(new[] { LocalClientId }, forcedCreatureIndex: 0, totalPlayersOverride: 4);
                yield return Frames(3);
                for (float at = 0.6f; at < EscapeCamera.EndAt; at += 0.9f)
                    yield return TakeShot(EscapeCamera.ActiveCamera, rt, at, $"BuildLogs/Captures/final_lab/{at:00.0}.png", 0.7f);
            }
            finally
            {
                EscapeCamera.PreviewTime = null;
                EscapeCamera.PreviewPlayerCount = null;
                EscapeCamera.PreviewTotalCount = null;
                rt.Release();
                Object.Destroy(rt);
            }
        }

        private static void AssertApart(EscapeCamera view, float min)
        {
            var figures = new System.Collections.Generic.List<Transform>();
            foreach (var t in view.Set.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Figura_")) figures.Add(t);
            for (int i = 0; i < figures.Count; i++)
                for (int j = 0; j < i; j++)
                    Assert.Greater(Vector3.Distance(figures[i].position, figures[j].position), min, $"{figures[i].name} y {figures[j].name} no se atraviesan");
        }

        private static IEnumerator TakeShot(Camera cam, RenderTexture rt, float at, string file, float lead = 1.6f)
        {
            // Los animadores de las criaturas necesitan ver pasar el tiempo: se reproduce el último trozo.
            for (float from = Time.time, t = at - lead; t < at; t = at - lead + (Time.time - from))
            {
                EscapeCamera.PreviewTime = t;
                yield return null;
            }
            EscapeCamera.PreviewTime = at;
            yield return null;
            var late = cam.gameObject.AddComponent<RenderAfterPoses>();
            late.Shot = () =>
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = null;
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
                System.IO.File.WriteAllBytes(file, shot.EncodeToPNG());
                Object.Destroy(shot);
            };
            yield return null;
            yield return null;
            Assert.IsNull(late.Shot, $"Foto {file}");
            Object.Destroy(late);
        }
    }
}
