using System.Collections;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Cinemática final del ascensor (D-20): la ven todos, lleva a quienes escaparon, se omite por votación y deja paso a los resultados.</summary>
    public class EscapeTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator PlaysWithWhoEscapedAndCanBeSkipped()
        {
            yield return WaitGrounded();
            var seq = EscapeSequence.Instance;
            var view = seq.GetComponent<EscapeCamera>();
            Assert.IsFalse(view.Set.activeSelf, "El decorado no está en la partida");
            seq.ServerPlay(new[] { LocalClientId });
            yield return Frames(2);
            Assert.IsTrue(EscapeSequence.IsPlaying);
            Assert.IsTrue(EscapeCamera.IsActive, "La cámara de la cinemática pinta encima");
            Assert.IsTrue(view.Set.activeSelf, "Se monta el decorado");
            Assert.AreEqual(1, view.Statues, "Va en la cabina quien escapó, con su personaje");
            yield return new WaitForSeconds(1f);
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
        public IEnumerator CaptureEscapeShots()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var seq = EscapeSequence.Instance;
            SomethingWaits.Missions.LabMission.Instance.Scanner.ServerSetLocked(false); // el vial ya analizado
            seq.ServerPlay(new[] { LocalClientId });
            yield return Frames(3);
            var cam = EscapeCamera.ActiveCamera;
            Assert.IsNotNull(cam);
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                foreach (float at in new[] { 1.6f, 6.55f, 7.2f, 10.0f, 14.2f, 16.6f, 19.0f, 21.5f, 24.6f, 27.0f })
                {
                    // Se fija el instante y se espera un fotograma: el dibujo por GPU recoge las posiciones al final del anterior.
                    EscapeCamera.PreviewTime = at;
                    yield return null;
                    yield return null;
                    var late = cam.gameObject.AddComponent<RenderAfterPoses>();
                    string file = $"BuildLogs/Captures/escape_{at:00.0}.png";
                    late.Shot = () =>
                    {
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
                    Assert.IsNull(late.Shot, $"Foto {file}");
                    Object.Destroy(late);
                }
            }
            finally
            {
                EscapeCamera.PreviewTime = null;
                rt.Release();
                Object.Destroy(rt);
            }
        }
    }
}
