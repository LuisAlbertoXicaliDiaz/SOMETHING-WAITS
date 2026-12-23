using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El espejo de la sala de aparición: foto de lo que ve el jugador (BuildLogs/Captures/espejo_*.png) y que no deje nada cambiado.</summary>
    public class FullBodyMirrorTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator ThePlayerSeesTheirWholeBody()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var mirror = Object.FindAnyObjectByType<FullBodyMirror>();
            Assert.IsNotNull(mirror, "Falta el espejo en la escena");
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var input = player.GetComponent<PlayerInputReader>();
            var motor = player.GetComponent<PlayerMotor>();
            foreach (var (name, look, at) in new[] { ("frente", PlayerLook.Medico, new Vector3(-1.2f, 0.05f, -26.1f)), ("lado", PlayerLook.Tecnico, new Vector3(-1.7f, 0.05f, -26.3f)) })
            {
                player.GetComponent<PlayerAppearance>().ServerSetLook(look);
                motor.TeleportOwner(at);
                // Gira como un jugador, con la entrada de siempre, hasta mirar al espejo.
                for (int i = 0; i < 150; i++)
                {
                    if (i < 60 && Vector3.Distance(player.transform.position, at) > 0.3f) motor.TeleportOwner(at); // al aparecer, el host aún puede recolocarlo
                    Vector3 to = own.transform.InverseTransformDirection(mirror.transform.position + Vector3.down * 0.15f - own.transform.position);
                    float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, up = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                    input.Simulated = new PlayerInputFrame { Look = new Vector2(yaw, up) * 2f };
                    yield return null;
                }
                input.Simulated = default(PlayerInputFrame);
                yield return null; // sin WaitForEndOfFrame: en segundo plano no llega nunca
                own.targetTexture = target;
                own.Render();
                own.targetTexture = null;
                RenderTexture.active = target;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null;
                Directory.CreateDirectory("BuildLogs/Captures");
                File.WriteAllBytes($"BuildLogs/Captures/espejo_{name}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
                Assert.IsTrue(player.GetComponentsInChildren<SkinnedMeshRenderer>().All(r => !r.enabled), "El cuerpo propio queda oculto fuera del espejo");
                Assert.IsFalse(Camera.allCameras.Any(c => c.transform.IsChildOf(mirror.transform)), "La cámara del espejo nunca está activa");
            }
        }
    }
}
