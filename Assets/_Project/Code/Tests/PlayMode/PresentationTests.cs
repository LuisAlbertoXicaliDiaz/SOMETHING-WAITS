using System.Collections;
using System.Reflection;
using NUnit.Framework;
using SomethingWaits.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>La pantalla con el nombre del autor, al abrir el juego. Necesita el editor con ventana.</summary>
    public class PresentationTests : HostSceneFixture
    {
        [UnityTest, Timeout(180000)]
        public IEnumerator TheNameComesFirstAndThenTheMenu()
        {
            if (Application.isBatchMode) Assert.Ignore("Necesita el editor con ventana.");
            yield return WaitGrounded();
            session.Leave();
            yield return new WaitForSeconds(3f);
            typeof(LoadingScreen).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            PresentationScreen.Forced = true;
            try
            {
                Object.Destroy(Object.FindAnyObjectByType<ConnectionMenu>().gameObject);
                yield return SceneManager.LoadSceneAsync(LabCaptureTests.LabScene);
                Assert.IsTrue(PresentationScreen.IsPlaying, "Sale al abrir el juego");
                Assert.IsTrue(AudioListener.pause, "El menú espera callado");
                System.IO.Directory.CreateDirectory("BuildLogs/Captures/presentacion");
                foreach (float at in new[] { 1.4f, 3.2f, PresentationScreen.SlashAt + 0.06f, 4.3f, 8f })
                {
                    PresentationScreen.PreviewTime = at;
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    var shot = ScreenCapture.CaptureScreenshotAsTexture();
                    System.IO.File.WriteAllBytes($"BuildLogs/Captures/presentacion/{at:00.0}.png", shot.EncodeToPNG());
                    Object.Destroy(shot);
                    Assert.IsTrue(LoadingScreen.IsOpen, "Debajo sigue la cortina");
                }
                PresentationScreen.PreviewTime = 0f;
                yield return null;
                PresentationScreen.PreviewTime = null;
                float from = Time.realtimeSinceStartup;
                while (PresentationScreen.IsPlaying && Time.realtimeSinceStartup - from < 30f) yield return null;
                Assert.IsFalse(PresentationScreen.IsPlaying, "Acaba sola");
                Assert.Greater(Time.realtimeSinceStartup - from, PresentationScreen.Length - 0.5f, "Y no antes de tiempo");
                Assert.IsFalse(AudioListener.pause, "Vuelve el sonido");
                yield return new WaitForSeconds(2f);
                Assert.IsFalse(LoadingScreen.IsOpen, "Y queda el menú");
                Assert.IsNotNull(MenuStage.Current, "Con su escena puesta");
            }
            finally
            {
                PresentationScreen.Forced = false;
                PresentationScreen.PreviewTime = null;
                AudioListener.pause = false;
                session = Object.FindAnyObjectByType<SomethingWaits.Net.SessionService>();
            }
        }
    }
}
