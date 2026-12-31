using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El Huésped cazando en el laboratorio real. Las capturas necesitan -Graphics.</summary>
    public class GuestTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        protected override string CreatureId => "huesped";

        private CreatureAgent Spawn(Vector3 at, float yaw)
        {
            var agent = Object.FindAnyObjectByType<CreatureSpawner>().ServerSpawn(at, 11);
            agent.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return agent;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!condition() && Time.time < end) yield return null;
            Assert.IsTrue(condition(), what);
        }

        [UnityTest]
        public IEnumerator HearsStopsListensAndComes()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, -24f));
            var agent = Spawn(new Vector3(0f, 0f, -6f), 0f);
            Assert.IsInstanceOf<GuestDefinition>(agent.Definition);
            yield return Frames(5);
            var noise = new Vector3(0f, 0f, 6f);
            StimulusService.TryEmit(StimulusType.StructureHit, noise, LocalClientId);
            yield return Until(() => agent.State == CreatureState.Listen, 1f, "Se para a escuchar");
            Vector3 where = agent.transform.position;
            yield return new WaitForSeconds(0.8f);
            Assert.Less(Vector3.Distance(where, agent.transform.position), 0.3f, "Escucha quieto");
            yield return Until(() => Vector3.Distance(agent.transform.position, noise) < 2f, 10f, "Va hasta el ruido. " + agent.Brain.Reason);
            yield return Until(() => agent.State is CreatureState.Search or CreatureState.Inspect, 3f, "Y registra la zona");
            Assert.IsFalse(player.GetComponent<PlayerVitals>().IsDowned);
        }

        [UnityTest]
        public IEnumerator SeesStaresChasesAndDowns()
        {
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(0f, 0.05f, 0f));
            var agent = Spawn(new Vector3(0f, 0f, -8f), 0f);
            yield return Until(() => agent.State is CreatureState.Stalk or CreatureState.Alert, 5f, "Debe verlo. " + agent.Brain.Reason);
            float seen = Time.time;
            yield return Until(() => agent.State == CreatureState.Chase, 5f, "Viene");
            yield return Until(() => player.GetComponent<PlayerVitals>().IsDowned, 10f, "Lo alcanza si no se mueve");
            Assert.Greater(Time.time - seen, 2.5f, "Con margen para reaccionar");
            yield return Until(() => Vector3.Distance(agent.transform.position, player.transform.position) > 4f, 6f, "Y se va");
        }

        [UnityTest]
        public IEnumerator CapturePoses()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31f));
            var stage = new CreatureStage();
            var agent = Spawn(new Vector3(0f, 0f, -29.4f), 0f);
            yield return Frames(3);
            agent.enabled = false;
            agent.GetComponent<GuestPresence>().enabled = false;
            agent.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            var guest = agent.GetComponent<GuestAnimator>();
            IEnumerator Take(string name, float yaw, float speed, float reach, float listen, float tilt, float smile, CreatureState state = CreatureState.Roam, CreatureAction action = CreatureAction.None, float wait = 0f)
            {
                guest.State = state;
                guest.ReachTarget = reach;
                guest.ListenTarget = listen;
                guest.TiltTarget = tilt;
                guest.SmileTarget = smile;
                yield return stage.Walk(agent.transform, yaw, speed, 70, () => guest.LookAt = null);
                if (action != CreatureAction.None)
                {
                    guest.OnActed(action);
                    yield return new WaitForSeconds(wait);
                }
                stage.Shoot("huesped_" + name);
            }
            yield return Take("1_quieto", 20f, 0f, 0f, 0f, 0f, 0f);
            yield return Take("2_escucha", 35f, 0f, 0f, 1f, 0f, 0f, CreatureState.Listen);
            yield return Take("3_anda", 70f, 1.2f, 0f, 0f, 0f, 0f);
            yield return Take("4_persigue", 60f, 4.6f, 0.22f, 0f, 0f, 0.5f, CreatureState.Chase);
            yield return Take("5_persigue_frente", 8f, 4.6f, 0.22f, 0f, 0f, 0.5f, CreatureState.Chase);
            yield return Take("6_agarra", 30f, 0f, 1f, 0f, 0f, 1f, CreatureState.Attack, CreatureAction.WindUp, 0.55f);
            Assert.AreEqual("Agarra", guest.Playing);
            yield return Take("7_mira", 15f, 0f, 0f, 0f, 1f, 0f, CreatureState.Stalk);
            yield return Take("8_elige", 25f, 0f, 0f, 0f, 0f, 1f, CreatureState.Alert, CreatureAction.Screech, 0.45f);
            Assert.AreEqual("Elige", guest.Playing);
            yield return Take("9_registra", 40f, 0f, 0f, 0f, 0f, 0f, CreatureState.Inspect);
            Assert.AreEqual("Registra", guest.Playing);
            agent.GetComponent<GuestPresence>().enabled = true;
            yield return stage.Scare(agent.GetComponent<GuestJumpscare>(), player, "huesped");
            stage.Release();
        }
    }

    /// <summary>Plató para fotografiar criaturas: dos focos y una cámara externa.</summary>
    public sealed class CreatureStage
    {
        private static readonly Vector3 Center = new(0f, 0f, -29.4f);
        private readonly RenderTexture target = new(1100, 1100, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        private Camera cam;

        public Camera Camera => cam;

        public CreatureStage()
        {
            cam = new GameObject("Externa").AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = target;
            cam.fieldOfView = 38f;
            cam.transform.position = Center + new Vector3(0f, 1.45f, 3.9f);
            cam.transform.LookAt(Center + Vector3.up * 1.05f);
            foreach (var (at, intensity, color) in new[] { (new Vector3(1.6f, 2.3f, -26.8f), 5f, new Color(1f, 0.95f, 0.86f)), (new Vector3(-2.4f, 1.5f, -28.2f), 2.4f, new Color(0.6f, 0.8f, 1f)) })
            {
                var l = new GameObject("Foco").AddComponent<Light>();
                l.transform.position = at;
                l.range = 8f;
                l.intensity = intensity;
                l.color = color;
                l.shadows = LightShadows.Soft;
            }
        }

        /// <summary>Anda hacia el centro del plató y termina en él.</summary>
        public IEnumerator Walk(Transform body, float yaw, float speed, int frames, System.Action each = null)
        {
            Time.captureDeltaTime = 1f / 60f;
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < frames; i++)
            {
                body.SetPositionAndRotation(Center - rotation * Vector3.forward * ((frames - 1 - i) / 60f * speed), rotation);
                each?.Invoke();
                yield return null;
            }
            Time.captureDeltaTime = 0f;
        }

        public IEnumerator Scare(CreatureJumpscare scare, Unity.Netcode.NetworkObject player, string name)
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            yield return null;
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var mine = cam;
            own.targetTexture = target;
            cam = own;
            Time.captureDeltaTime = 1f / 60f;
            scare.Play(own);
            for (int i = 0; i < 170 && scare.IsPlaying; i++)
            {
                yield return null;
                if (i is 32 or 38 or 48 or 64 or 88 or 118) Shoot($"{name}_susto_{i:00}", false);
            }
            Time.captureDeltaTime = 0f;
            own.targetTexture = null;
            cam = mine;
        }

        /// <param name="render">false: guarda lo que la cámara ya ha dibujado. Al repetirlo a mitad de fotograma, la linterna vuelve a estar encendida.</param>
        public void Shoot(string name, bool render = true)
        {
            if (render) cam.Render();
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        public void Release() => target.Release();
    }
}
