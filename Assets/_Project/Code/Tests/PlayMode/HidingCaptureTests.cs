using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Secuencias de esconderse, por fuera y por dentro, para revisarlas a ojo. Necesita -Graphics.</summary>
    public class HidingCaptureTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private RenderTexture target;

        [UnityTest]
        public IEnumerator CaptureGettingIn()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var outside = new GameObject("Externa").AddComponent<Camera>();
            outside.fieldOfView = 50f;
            outside.nearClipPlane = 0.05f;
            outside.targetTexture = target;
            outside.enabled = false;
            player.GetComponent<PlayerFlashlight>().ServerUse();
            foreach (var (name, spotName, offset) in new[] { ("taquilla", "Escondite_Taquilla_Laboratorio", new Vector3(1.9f, 1.5f, -2.3f)), ("contenedor", "Escondite_Contenedor_Almacen", new Vector3(1.9f, 1.6f, -2.4f)), ("catre", "Escondite_Catre_2", new Vector3(1.4f, 1.4f, -2.6f)) })
            {
                var spot = Find<HidingSpot>(spotName);
                var lamp = new GameObject("Foco").AddComponent<Light>();
                lamp.transform.position = spot.transform.TransformPoint(new Vector3(-0.8f, 2.4f, -1.9f));
                lamp.range = 7f;
                lamp.intensity = 4f;
                outside.transform.position = spot.transform.TransformPoint(offset);
                outside.transform.LookAt(spot.transform.position + Vector3.up * 0.8f);
                for (int pass = 0; pass < 2; pass++)
                {
                    bool first = pass == 1;
                    yield return TeleportLocal(spot.ExitPosition);
                    player.transform.rotation = Quaternion.LookRotation(spot.transform.forward);
                    foreach (var r in player.GetComponentsInChildren<SkinnedMeshRenderer>()) r.enabled = !first;
                    yield return new WaitForSeconds(0.5f);
                    Time.captureDeltaTime = 1f / 60f;
                    spot.ServerTryInteract(LocalClientId);
                    for (int i = 0; i <= 66; i++)
                    {
                        yield return null;
                        if (i % 11 == 0) Save(first ? own : outside, $"esconder_{name}_{(first ? "dentro" : "fuera")}_{i:00}");
                    }
                    spot.ServerTryInteract(LocalClientId);
                    for (int i = 0; i < 70; i++) yield return null;
                    Time.captureDeltaTime = 0f;
                }
                Object.Destroy(lamp.gameObject);
            }
        }

        private void Save(Camera cam, string name)
        {
            var before = cam.targetTexture;
            cam.targetTexture = target;
            cam.Render();
            cam.targetTexture = before;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
