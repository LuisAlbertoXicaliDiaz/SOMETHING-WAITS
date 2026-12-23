using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Fotos de los seis personajes juntos en cada postura, y su brazo en primera persona (BuildLogs/Captures/seis_*.png). Solo con -Graphics.</summary>
    public class CharacterLineupCaptureTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static readonly Vector3 Stage = new Vector3(0f, 60f, 0f);
        private readonly GameObject[] all = new GameObject[PlayerAppearance.Count];
        private Camera cam;
        private RenderTexture target;

        [UnityTest]
        public IEnumerator CaptureTheSixInEveryPosture()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            target = new RenderTexture(1920, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam = new GameObject("Externa").AddComponent<Camera>();
            cam.targetTexture = target;
            cam.fieldOfView = 24f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.17f, 0.18f);
            foreach (var (yaw, power) in new[] { (150f, 1.7f), (-130f, 0.7f), (10f, 0.8f) })
            {
                var sun = new GameObject("Luz").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = power;
                sun.shadows = yaw > 100f ? LightShadows.Soft : LightShadows.None;
                sun.transform.rotation = Quaternion.Euler(35f, yaw, 0f);
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Stage + Vector3.down * 0.05f;
            floor.transform.localScale = new Vector3(20f, 0.1f, 20f);
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, Spot(i), Quaternion.identity);
                all[i].GetComponent<NetworkObject>().SpawnWithOwnership((ulong)(90 + i), destroyWithScene: true);
                all[i].GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
                all[i].GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)i);
            }
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                yield return Pose("frente", 0f, 0f, 50);
                yield return Pose("espalda", 180f, 0f, 30);
                foreach (var g in all) g.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
                yield return Pose("linterna", 30f, 0f, 60);
                yield return Pose("andar", 90f, 3.2f, 45);
                yield return Pose("correr", 40f, 5.2f, 44);
                for (int i = 0; i < all.Length; i++) yield return Close(i);
                foreach (var g in all) g.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
                yield return Pose("caido", 90f, 0f, 90);
            }
            finally
            {
                Time.captureDeltaTime = 0f;
            }
            foreach (var g in all) g.GetComponent<NetworkObject>().Despawn();

            // El propio jugador: agachado visto desde fuera y sus brazos en primera persona.
            var look = player.GetComponent<PlayerAppearance>();
            var input = player.GetComponent<PlayerInputReader>();
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            for (int i = 0; i < all.Length; i++)
            {
                look.ServerSetLook((PlayerLook)i);
                input.Simulated = new PlayerInputFrame { CrouchHeld = false };
                yield return new WaitForSeconds(0.4f);
                own.targetTexture = target;
                Shot(own, "seis_mano_" + (PlayerLook)i);
                own.targetTexture = null;
                input.Simulated = new PlayerInputFrame { CrouchHeld = true };
                yield return new WaitForSeconds(0.6f);
                var skins = player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var r in skins) r.enabled = true;
                var arms = own.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
                foreach (var r in arms) r.enabled = false;
                cam.transform.position = player.transform.position + player.transform.forward * 3.4f + player.transform.right * 1.5f + Vector3.up * 0.9f;
                cam.transform.LookAt(player.transform.position + Vector3.up * 0.55f);
                Shot(cam, "seis_agachado_" + (PlayerLook)i);
                foreach (var r in skins) r.enabled = false;
                foreach (var r in arms) r.enabled = true;
            }
            input.Simulated = null;
        }

        private static Vector3 Spot(int i) => Stage + new Vector3(3.0f - 1.2f * i, 0.02f, 0f);

        private IEnumerator Pose(string name, float yaw, float speed, int frames)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            for (int f = 0; f < frames; f++)
            {
                for (int i = 0; i < all.Length; i++) all[i].transform.SetPositionAndRotation(Spot(i) - rotation * Vector3.forward * ((frames - 1 - f) / 60f * speed), rotation);
                yield return null;
            }
            cam.fieldOfView = 24f;
            cam.transform.position = Stage + new Vector3(0f, 1.15f, 8.2f);
            cam.transform.LookAt(Stage + Vector3.up * 0.9f);
            Shot(cam, "seis_" + name);
        }

        private IEnumerator Close(int i)
        {
            yield return null;
            var head = all[i].GetComponent<CharacterAnimator>().Bone(CharacterBone.Head).position;
            cam.transform.position = head + all[i].transform.forward * 1.5f + all[i].transform.right * 0.5f;
            cam.transform.LookAt(head + Vector3.down * 0.15f);
            Shot(cam, "seis_cerca_" + (PlayerLook)i);
        }

        private void Shot(Camera from, string name)
        {
            from.Render();
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = before;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Assert.Greater(tex.GetPixels32().Max(c => c.g), 40, "Imagen negra en " + name);
            Object.Destroy(tex);
        }
    }
}
