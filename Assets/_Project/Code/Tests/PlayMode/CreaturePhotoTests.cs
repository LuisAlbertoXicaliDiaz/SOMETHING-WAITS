using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Climber;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Observer;
using SomethingWaits.Creatures.Resident;
using SomethingWaits.Creatures.Swine;
using SomethingWaits.Creatures.Tracker;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Las fotos del expediente de criaturas (BuildLogs/Captures/foto_*.png), hechas en el laboratorio con luz de flash.
    /// Tools/generate-creature-photos.py las pasa a papel fotográfico. Necesita el editor con ventana.
    /// </summary>
    public class CreaturePhotoTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;
        private static readonly Vector3 Center = new(0f, 0f, -29.4f);

        [UnityTest, Timeout(300000)]
        public IEnumerator PhotographTheSix()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica.");
            yield return WaitGrounded();
            yield return TeleportLocal(new Vector3(3f, 0.05f, -31.5f));
            var target = new RenderTexture(800, 1000, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var cam = new GameObject("Camara_Flash").AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.enabled = false;
            var flash = new GameObject("Flash").AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.spotAngle = 80f;
            flash.innerSpotAngle = 20f;
            flash.range = 9f;
            flash.shadows = LightShadows.Soft;
            var rim = new GameObject("Contra").AddComponent<Light>();
            rim.range = 2.4f;
            rim.intensity = 2.2f;

            GameObject Make<T>() where T : Component
            {
                var prefab = session.Network.NetworkConfig.Prefabs.NetworkPrefabsLists.SelectMany(l => l.PrefabList).Select(p => p.Prefab).First(p => p.GetComponent<T>() != null);
                var go = Object.Instantiate(prefab, Center, Quaternion.identity);
                foreach (var b in go.GetComponents<Behaviour>())
                    if (b is CreatureAgent or GuestPresence or ObserverPresence or ClimberPresence or ResidentPresence or ResidentWallBody or GoatPresence or SwinePresence or UnityEngine.AI.NavMeshAgent) b.enabled = false;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.gameObject.SetActive(true); r.enabled = true; } // el Residente empieza oculto en la pared
                return go;
            }

            // from: metros desde la cabeza, en los ejes del plató; lower: cuánto cuerpo entra por debajo.
            IEnumerator Photo(string id, GameObject go, float yaw, int frames, System.Action pose, System.Action late, int lateFrames, Vector3 from, float lower, float fov, float light)
            {
                pose();
                Time.captureDeltaTime = 1f / 60f;
                for (int i = 0; i < frames; i++)
                {
                    if (late != null && i == frames - lateFrames) late();
                    go.transform.SetPositionAndRotation(Center, Quaternion.Euler(0f, yaw, 0f));
                    yield return null;
                }
                var head = go.GetComponentsInChildren<Transform>().First(t => t.name == "Head").position;
                cam.transform.position = head + from;
                cam.transform.LookAt(head + Vector3.down * lower);
                cam.fieldOfView = fov;
                flash.transform.SetPositionAndRotation(cam.transform.position + new Vector3(-0.18f, 0.22f, 0f), cam.transform.rotation);
                flash.intensity = light;
                flash.range = from.magnitude + 1.7f; // la pared del fondo se queda en penumbra
                rim.transform.position = head + new Vector3(0.9f, 0.7f, -1.1f);
                yield return null;
                cam.targetTexture = target;
                cam.Render();
                RenderTexture.active = target;
                var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                RenderTexture.active = null;
                Directory.CreateDirectory("BuildLogs/Captures");
                File.WriteAllBytes($"BuildLogs/Captures/foto_{id}.png", image.EncodeToPNG());
                Object.Destroy(image);
                Time.captureDeltaTime = 0f;
                Object.Destroy(go);
                yield return null;
            }

            var tracker = Make<TrackerAnimator>();
            var ta = tracker.GetComponent<TrackerAnimator>();
            yield return Photo("rastreador", tracker, 28f, 60, () => ta.ShowState(CreatureState.Alert), () => ta.OnActed(CreatureAction.Screech), 24, new Vector3(0.2f, 0.10f, 1.75f), 0.18f, 34f, 18f);

            var guest = Make<GuestAnimator>();
            var ga = guest.GetComponent<GuestAnimator>();
            yield return Photo("huesped", guest, 12f, 70, () => { ga.SmileTarget = 0.8f; ga.TiltTarget = 0.6f; }, null, 0, new Vector3(0.1f, 0.0f, 1.95f), -0.02f, 36f, 16f);

            var observer = Make<ObserverAnimator>();
            var oa = observer.GetComponent<ObserverAnimator>();
            yield return Photo("observador", observer, 14f, 60, () => oa.Show(CreatureState.Stalk, 1f, 3), null, 0, new Vector3(0.1f, -0.10f, 1.9f), 0.22f, 34f, 18f);

            var climber = Make<ClimberAnimator>();
            var cb = climber.GetComponent<ClimberBody>();
            var ca = climber.GetComponent<ClimberAnimator>();
            yield return Photo("trepador", climber, 20f, 60, () => { cb.Shown = CreatureState.Recover; ca.LookAt = Center + new Vector3(0.5f, 0.9f, 2f); }, null, 0, new Vector3(0.5f, 0.40f, 1.7f), 0.0f, 36f, 16f);

            var resident = Make<ResidentAnimator>();
            var ra = resident.GetComponent<ResidentAnimator>();
            yield return Photo("residente", resident, 10f, 80, () => ra.Shown = CreatureState.Alert, () => ra.OnActed(CreatureAction.Screech), 40, new Vector3(0.1f, 0.05f, 2.0f), 0.24f, 36f, 22f);

            var goat = Make<GoatAnimator>();
            var gb = goat.GetComponent<GoatAnimator>();
            yield return Photo("cabrio", goat, 24f, 80, () => gb.Shown = CreatureState.Roam, null, 0, new Vector3(0.1f, 0f, 2.1f), 0.12f, 38f, 22f);
            var swine = Make<SwineAnimator>();
            var sw = swine.GetComponent<SwineAnimator>();
            yield return Photo("carnicero", swine, 14f, 130, () => sw.Shown = CreatureState.Alert, null, 0, new Vector3(0.1f, 0f, 1.75f), 0.05f, 36f, 18f);
            target.Release();
        }
    }
}
