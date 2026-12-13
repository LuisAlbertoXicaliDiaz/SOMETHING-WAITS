using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Capturas del Rastreador y del derribado para revisarlas a ojo (BuildLogs/Captures). Necesita -Graphics.</summary>
    public class CreatureCaptureTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private RenderTexture target;
        private Camera cam;

        [UnitySetUp]
        public IEnumerator SetUpView()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam = new GameObject("Externa").AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = target;
        }

        [TearDown]
        public void Release()
        {
            Time.captureDeltaTime = 0f;
            if (target != null) target.Release();
        }

        private Light Lamp(Vector3 at, float intensity, Color color)
        {
            var l = new GameObject("Foco").AddComponent<Light>();
            l.transform.position = at;
            l.type = LightType.Point;
            l.range = 9f;
            l.intensity = intensity;
            l.color = color;
            return l;
        }

        [UnityTest]
        public IEnumerator CaptureTrackerPoses()
        {
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            Lamp(new Vector3(1.6f, 2.4f, -27.2f), 5f, new Color(1f, 0.95f, 0.85f));
            Lamp(new Vector3(-2.4f, 1.6f, -30.6f), 2.5f, new Color(0.6f, 0.8f, 1f));
            var prefab = Object.FindAnyObjectByType<CreatureSpawner>();
            var go = Object.Instantiate(AssetPrefab(), new Vector3(0f, 0f, -29f), Quaternion.identity);
            var a = go.GetComponent<TrackerAnimator>();
            yield return Pose(a, "bicho_01_quieto_perfil", CreatureState.Roam, 90f, 0f, 60);
            yield return Pose(a, "bicho_02_quieto_frente", CreatureState.Roam, 15f, 0f, 60);
            yield return Pose(a, "bicho_03_quieto_detras", CreatureState.Roam, 205f, 0f, 60);
            yield return Pose(a, "bicho_04_rondar", CreatureState.Roam, 90f, 1.5f, 75);
            yield return Pose(a, "bicho_05_rastrear", CreatureState.Track, 70f, 3f, 70);
            yield return Pose(a, "bicho_06_alerta", CreatureState.Alert, 40f, 0f, 60, CreatureAction.Screech, 24);
            yield return Pose(a, "bicho_07_perseguir_a", CreatureState.Chase, 90f, 4.6f, 70);
            yield return Pose(a, "bicho_08_perseguir_b", CreatureState.Chase, 90f, 4.6f, 78);
            yield return Pose(a, "bicho_09_perseguir_c", CreatureState.Chase, 30f, 4.6f, 74);
            yield return Pose(a, "bicho_10_preparar", CreatureState.Attack, 50f, 0f, 60, CreatureAction.WindUp, 26);
            yield return Pose(a, "bicho_11_golpe", CreatureState.Recover, 50f, 0f, 60, CreatureAction.Strike, 9);
            yield return Pose(a, "bicho_11b_acecho", CreatureState.Stalk, 60f, 1.9f, 80);
            yield return Pose(a, "bicho_11c_encogido", CreatureState.Pounce, 60f, 0f, 45, CreatureAction.Coil, 40);
            yield return Pose(a, "bicho_11d_salto", CreatureState.Pounce, 75f, 6f, 60, CreatureAction.Leap, 20);
            yield return Pose(a, "bicho_11e_registrar", CreatureState.Inspect, 60f, 0f, 120);
            cam.fieldOfView = 17f;
            yield return Pose(a, "bicho_12_cabeza", CreatureState.Investigate, 35f, 0f, 60);
            yield return Pose(a, "bicho_13_cabeza_grito", CreatureState.Alert, 60f, 0f, 60, CreatureAction.Screech, 24);
        }

        private GameObject AssetPrefab()
        {
            foreach (var list in session.Network.NetworkConfig.Prefabs.NetworkPrefabsLists)
                foreach (var p in list.PrefabList) if (p.Prefab.GetComponent<TrackerAnimator>() != null) return p.Prefab;
            Assert.Fail("La criatura no está en la lista de prefabs de red");
            return null;
        }

        private IEnumerator Pose(TrackerAnimator a, string name, CreatureState state, float yaw, float speed, int frames, CreatureAction action = CreatureAction.None, int actionFrames = 0)
        {
            a.ShowState(state);
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 center = new(0f, 0f, -29f), forward = rotation * Vector3.forward;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 1.2f, -25.2f), Quaternion.Euler(8f, 180f, 0f));
            if (cam.fieldOfView < 30f) cam.transform.LookAt(center + forward * 0.95f + Vector3.up * (state == CreatureState.Alert ? 1.45f : 1.1f));
            Time.captureDeltaTime = 1f / 60f;
            for (int i = 0; i < frames; i++)
            {
                if (action != CreatureAction.None && i == frames - actionFrames) a.OnActed(action);
                a.transform.SetPositionAndRotation(center - forward * ((frames - 1 - i) / 60f * speed), rotation);
                yield return null;
            }
            Save(name);
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        public IEnumerator CaptureEncounterInTheDark()
        {
            // Lo que ve un jugador con la linterna: la criatura en el pasillo, persiguiendo.
            Object.Destroy(cam.gameObject);
            cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            player.GetComponent<PlayerFlashlight>().ServerUse();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -2f));
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -11.5f), 4);
            agent.transform.rotation = Quaternion.identity;
            float start = Time.time;
            for (int shot = 0; shot < 40 && !player.GetComponent<PlayerVitals>().IsDowned; shot++)
            {
                Save($"encuentro_{shot:00}_{agent.State}");
                yield return new WaitForSeconds(agent.State is CreatureState.Chase or CreatureState.Attack ? 0.12f : 0.55f);
            }
            Save("encuentro_90_golpe");
            yield return new WaitForSeconds(0.15f);
            Save("encuentro_91_golpe");
            yield return new WaitForSeconds(1.2f);
            Save("encuentro_99_derribado");
            Assert.IsTrue(player.GetComponent<PlayerVitals>().IsDowned);
        }

        [UnityTest]
        public IEnumerator CaptureJumpscare()
        {
            cam.gameObject.SetActive(false);
            cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            cam.targetTexture = target;
            yield return TeleportLocal(new Vector3(0f, 0.05f, 2f));
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(new Vector3(0f, 0f, -1f), 11);
            yield return Frames(5);
            var scare = agent.GetComponent<TrackerJumpscare>();
            Time.captureDeltaTime = 1f / 60f;
            scare.Play(cam);
            for (int i = 0; i < 170 && scare.IsPlaying; i++)
            {
                yield return null;
                if (i is 2 or 8 or 44 or 50 or 60 or 76 or 100 or 130) Save($"susto_{i:00}");
            }
            cam.targetTexture = null;
        }

        [UnityTest]
        public IEnumerator CaptureDownedTeammate()
        {
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            Lamp(new Vector3(1.4f, 2.4f, -27.4f), 4f, Color.white);
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.02f, -29f), Quaternion.Euler(0f, 90f, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            yield return Frames(5);
            go.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 1.4f, -25.6f), Quaternion.Euler(16f, 180f, 0f));
            yield return new WaitForSeconds(0.2f);
            Save("derribado_0_cayendo");
            yield return new WaitForSeconds(1.2f);
            Save("derribado_1_perfil");
            go.transform.rotation = Quaternion.Euler(0f, 20f, 0f);
            yield return Frames(5);
            Save("derribado_2_frente");
            Time.captureDeltaTime = 1f / 60f;
            for (int i = 0; i < 80; i++)
            {
                go.transform.SetPositionAndRotation(new Vector3(-0.6f + i * 0.0105f, 0.02f, -29f), Quaternion.Euler(0f, 90f, 0f));
                yield return null;
            }
            Save("derribado_3_arrastrandose");
        }

        private void Save(string name)
        {
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
