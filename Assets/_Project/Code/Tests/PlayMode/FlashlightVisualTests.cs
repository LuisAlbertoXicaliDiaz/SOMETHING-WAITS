using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Mide en la imagen renderizada cuánto se nota la linterna, propia y de otro jugador.
    /// Necesita tarjeta gráfica: Tools/run-editmode-tests.ps1 -Platform PlayMode -Graphics.
    /// Guarda las capturas en BuildLogs/Captures. El jugador remoto se simula en el host con un
    /// propietario que no es el jugador local: usa la misma rama de código que un jugador ajeno real.
    /// </summary>
    public class FlashlightVisualTests : HostSceneFixture
    {
        private const ulong RemoteClient = 99;
        private const int Width = 640, Height = 360;

        private RenderTexture target;
        private Camera view;
        private PlayerFlashlight own;
        private PlayerFlashlight remote;

        [UnitySetUp]
        public IEnumerator SetUpView()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            own = player.GetComponent<PlayerFlashlight>();
            view = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            view.targetTexture = target;
        }

        [TearDown]
        public void ReleaseView()
        {
            if (view != null) view.targetTexture = null;
            if (target != null) target.Release();
        }

        [UnityTest]
        public IEnumerator RemoteFlashlightFacingMeIsClearlyVisible()
        {
            yield return TeleportLocal(new Vector3(0f, 0.05f, -8f));
            yield return SpawnRemote(new Vector3(0f, 0.05f, -2f), 180f);
            yield return CompareRemote("remota_de_frente", 10f);
        }

        [UnityTest]
        public IEnumerator RemoteFlashlightSeenFromTheSideIsClearlyVisible()
        {
            yield return TeleportLocal(new Vector3(0f, 0.05f, -8f));
            yield return SpawnRemote(new Vector3(-2.5f, 0.05f, -2f), 90f);
            yield return CompareRemote("remota_de_lado", 10f);
        }

        [UnityTest]
        public IEnumerator RemoteFlashlightLightsTheWallInFrontOfUs()
        {
            yield return TeleportLocal(new Vector3(-6f, 0.05f, 9f));
            yield return SpawnRemote(new Vector3(-4.5f, 0.05f, 10f), 0f);
            yield return CompareRemote("remota_pared", 20f);
        }

        [UnityTest]
        public IEnumerator OwnFlashlightMakesAClearDifferenceInTheTunnel()
        {
            yield return TeleportLocal(new Vector3(-8f, 0.05f, -1.5f));
            yield return CompareOwn("propia_tunel", 35f);
        }

        [UnityTest]
        public IEnumerator OwnFlashlightMakesAClearDifferenceInTheDarkRoom()
        {
            yield return TeleportLocal(new Vector3(-16f, 0.05f, 18f));
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return CompareOwn("propia_sala", 25f);
        }

        private IEnumerator CompareRemote(string name, float minimum)
        {
            yield return Frames(3);
            var off = Capture(name + "_apagada");
            remote.ServerUse();
            yield return Frames(5);
            Assert.IsTrue(remote.IsOn);
            AssertDifference(name, off, Capture(name + "_encendida"), minimum);
        }

        private IEnumerator CompareOwn(string name, float minimum)
        {
            yield return Frames(3);
            var off = Capture(name + "_apagada");
            own.ServerUse();
            yield return Frames(5);
            Assert.IsTrue(own.IsOn);
            AssertDifference(name, off, Capture(name + "_encendida"), minimum);
        }

        private IEnumerator SpawnRemote(Vector3 position, float yaw)
        {
            var prefab = session.Network.NetworkConfig.PlayerPrefab;
            var go = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(RemoteClient, destroyWithScene: true);
            remote = go.GetComponent<PlayerFlashlight>();
            Assert.IsFalse(remote.IsOwner, "Debe comportarse como un jugador ajeno");
            remote.ServerSetEquipped(true);
            yield return Frames(3);
        }

        /// <summary>Diferencia media de brillo (0-255) del 5 % de píxeles que más cambian.</summary>
        private static void AssertDifference(string name, Color32[] off, Color32[] on, float minimum)
        {
            var diff = new float[off.Length];
            for (int i = 0; i < diff.Length; i++) diff[i] = Luma(on[i]) - Luma(off[i]);
            System.Array.Sort(diff);
            int top = diff.Length / 20;
            float sum = 0f;
            for (int i = diff.Length - top; i < diff.Length; i++) sum += diff[i];
            float value = sum / top;
            Debug.Log($"[LUZ] {name}: {value:0.0} (mínimo {minimum})");
            Assert.Greater(value, minimum, $"La luz apenas se nota en '{name}'");
        }

        private static float Luma(Color32 c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        private Color32[] Capture(string name)
        {
            view.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            var pixels = tex.GetPixels32();
            Object.Destroy(tex);
            return pixels;
        }
    }
}
