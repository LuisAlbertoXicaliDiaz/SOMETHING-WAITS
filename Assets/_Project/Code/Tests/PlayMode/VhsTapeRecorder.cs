#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Estudio de rodaje de las cintas VHS del bosque: graba los fotogramas dentro del propio laboratorio, con la corriente dada y sin manchas.
    /// No es una prueba: solo trabaja con SW_CINTAS (1 o 2) y -Graphics. El acabado de vídeo y el sonido los pone Tools/make-vhs-tapes.py.
    /// </summary>
    public sealed partial class VhsTapeRecorder : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private const int Fps = 25, Width = 640, Height = 480;
        private static readonly Vector3 Away = new(0f, -60f, 0f);

        private Camera cam;
        private RenderTexture target;
        private Light aid; // relleno pegado a la cámara: las cámaras de la época veían en gris donde no había luz
        private readonly Dictionary<string, TapeCreature> cast = new();
        private readonly Dictionary<string, TapeActor> staff = new();
        private readonly HashSet<string> done = new(); // lo que pasa una sola vez en cada toma
        private TapeBlood blood;
        private string folder;
        private int frame;

        [UnityTest, Timeout(3600000)]
        public IEnumerator Record()
        {
            string what = Environment.GetEnvironmentVariable("SW_CINTAS");
            if (string.IsNullOrEmpty(what) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Solo se rueda con SW_CINTAS y -Graphics.");
            yield return WaitGrounded();
            yield return RestoreMissionPower();
            yield return new WaitForSeconds(2.5f);
            Prepare();
            OpenWings();
            Time.captureDeltaTime = 1f / Fps;
            try
            {
                // «2,1»: las dos en la misma apertura, para tomas sueltas. La 1 va la última porque limpia el edificio.
                foreach (string tape in what.Split(',')) { frame = 0; yield return Shoot(tape switch { "0" => Casting(), "1" => FirstTape(), "3" => ThirdTape(), "4" => FourthTape(), _ => SecondTape() }, tape); }
            }
            finally { Time.captureDeltaTime = 0f; Time.fixedDeltaTime = 0.02f; }
        }

        // ---------------- Plató ----------------

        private void Prepare()
        {
            player.GetComponent<PlayerCameraRig>().PlayerCamera.enabled = false;
            foreach (var r in player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m != null && m.name.StartsWith("Image_decal")) || r.name == "Contorno") r.enabled = false;
            foreach (var h in Object.FindObjectsByType<Canvas>()) h.enabled = false;
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam = new GameObject("Videocamara").AddComponent<Camera>();
            cam.enabled = false;
            cam.targetTexture = target;
            cam.nearClipPlane = 0.06f;
            cam.farClipPlane = 60f;
            cam.useOcclusionCulling = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            aid = new GameObject("Relleno").AddComponent<Light>();
            aid.type = LightType.Point;
            aid.range = 14f;
            aid.shadows = LightShadows.None;
            RenderSettings.fogDensity = 0.004f;
            blood = new GameObject("Sangre").AddComponent<TapeBlood>();
            blood.Eye = cam.transform;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Time.fixedDeltaTime = 0.01f;
            UnityEngine.Random.InitState(4);
        }

        /// <summary>Alguien del personal de la Instalación (ArtSource/Characters/Personal). Ningún protagonista trabajó allí.</summary>
        private TapeActor Staff(string who)
        {
            if (staff.TryGetValue(who, out var there)) return there;
            var actor = TapeActor.Create(who);
            return staff[who] = actor;
        }

        private TapeCreature Creature(string id)
        {
            if (cast.TryGetValue(id, out var there)) return there;
            var source = Object.FindObjectsByType<EscapePuppet>(FindObjectsInactive.Include).First(p => p.name == "Criatura_Lanzandose_" + id);
            var go = Object.Instantiate(source.gameObject, Away, Quaternion.identity);
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            go.SetActive(true);
            var creature = go.AddComponent<TapeCreature>();
            creature.Setup();
            return cast[id] = creature;
        }

        /// <summary>Lo mueve por un camino a paso constante; devuelve verdadero al llegar. Mira hacia donde va.</summary>
        private static bool Along(Transform t, float walked, params Vector3[] path)
        {
            for (int i = 0; i < path.Length - 1; i++)
            {
                float leg = Vector3.Distance(path[i], path[i + 1]);
                if (walked > leg && i < path.Length - 2) { walked -= leg; continue; }
                Vector3 dir = (path[i + 1] - path[i]).normalized;
                t.SetPositionAndRotation(path[i] + dir * Mathf.Min(walked, leg), Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(dir), 540f / Fps));
                return walked >= leg;
            }
            return true;
        }

        private static void Stand(Transform t, Vector3 at, float yaw) => t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

        private void Eye(Vector3 at, Vector3 look, float fov, float fill, Color? tone = null, float roll = 0f)
        {
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at) * Quaternion.Euler(0f, 0f, roll));
            cam.fieldOfView = fov;
            aid.transform.position = at + Vector3.up * 0.25f;
            aid.intensity = fill;
            aid.color = tone ?? new Color(1f, 0.97f, 0.92f);
        }

        private void Snap(string file)
        {
            cam.Render();
            RenderTexture.active = target;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToJPG(94));
            Object.Destroy(tex);
        }

        private bool Once(string what) => done.Add(what);

        // ---------------- Rodaje ----------------

        private sealed class Take
        {
            public string Name;
            public float Seconds, Lead = 0.6f; // lo que corre antes de grabar, para que nadie arranque en frío
            public Action Set;
            public Action<float> Play;
        }

        private IEnumerator Shoot(IEnumerable<Take> takes, string tape)
        {
            string only = Environment.GetEnvironmentVariable("SW_TOMA");
            folder = "BuildLogs/Cintas/" + tape + (string.IsNullOrEmpty(only) ? "" : "_sueltas"); // las sueltas no pisan la cinta entera
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            var list = new List<string>();
            var bumps = new SortedDictionary<string, string>();
            foreach (var take in takes)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(take.Name)) continue;
                foreach (var c in cast.Values) { c.transform.position = Away; c.Free(); c.State = CreatureState.Roam; }
                foreach (var a in staff.Values) { a.Reset(); a.Stand(Away, 0f); }
                blood.Clear();
                done.Clear();
                take.Set?.Invoke();
                int first = frame, lead = Mathf.RoundToInt(take.Lead * Fps), total = Mathf.RoundToInt(take.Seconds * Fps);
                for (int i = -lead; i < total; i++)
                {
                    float t = (float)i / Fps;
                    take.Play(t);
                    if (i >= 0) Bumps(take.Name, t, bumps);
                    var late = cam.gameObject.AddComponent<RenderAfterPoses>();
                    bool keep = i >= 0;
                    late.Shot = () => { if (keep) Snap($"{folder}/{frame++:00000}.jpg"); };
                    yield return null;
                    Object.Destroy(late);
                }
                list.Add($"{take.Name} {first} {frame - first}");
            }
            File.WriteAllLines(folder + "/tomas.txt", list);
            File.WriteAllLines(folder + "/choques.txt", bumps.Select(b => b.Key + b.Value));
        }

        /// <summary>Quién se mete dentro de un mueble o de una pared, y cuándo: queda en choques.txt.</summary>
        private void Bumps(string take, float t, IDictionary<string, string> found)
        {
            Physics.SyncTransforms();
            foreach (var who in staff.Values.Where(a => !a.Loose).Select(a => a.transform).Concat(cast.Values.Select(c => c.transform)))
            {
                if (who.position.y < -10f) continue;
                foreach (var c in Physics.OverlapCapsule(who.position + Vector3.up * 0.45f, who.position + Vector3.up * 1.4f, 0.15f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    if (!c.transform.IsChildOf(who)) found.TryAdd($"{take} {who.name} > {c.transform.root.name}/{c.name}", $" desde {t:0.0}");
            }
        }

        /// <summary>Hace la foto cuando ya han escrito su postura los animadores.</summary>
        [DefaultExecutionOrder(500)]
        private sealed class RenderAfterPoses : MonoBehaviour
        {
            public Action Shot;
            private void LateUpdate() { Shot?.Invoke(); Shot = null; }
        }

    }
}
#endif
