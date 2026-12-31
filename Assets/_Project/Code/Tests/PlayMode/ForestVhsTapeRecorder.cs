#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Swine;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Estudio de rodaje en el mapa del bosque (Forest_01.unity) para las cintas VHS 5 y 6:
    /// - Cinta 5: «Verano en la 02 · Cuaderno de campo» (vida del campamento, Vanesa con su abuelo Andrés y presagio del cocinero).
    /// - Cinta 6: «Expediente 08 · Los ensayos de la 02» (experimentos y comportamiento de El Carnicero / The Butcher).
    /// No es una prueba: solo trabaja con SW_CINTAS (5, 6 o 5,6) y -Graphics.
    /// </summary>
    public sealed partial class ForestVhsTapeRecorder : HostSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override bool ScatterEnabled => false;
        protected override bool RolesEnabled => false;

        private const int Fps = 25, Width = 640, Height = 480;
        private static readonly Vector3 Away = new(0f, -80f, 0f);

        private Camera cam;
        private RenderTexture target;
        private Light aid, rim, moon;
        private Material skyCopy;
        private readonly Dictionary<string, TapeActor> staff = new();
        private readonly Dictionary<Light, float> forestLights = new();
        private readonly HashSet<string> done = new();
        private ForestHeroActor andres, vanesa;
        private SwineAnimator butcher;
        private TapeBlood blood;
        private GameObject crateProp;
        private string folder;
        private int frame;

        [UnityTest, Timeout(3600000)]
        public IEnumerator Record()
        {
            string what = Environment.GetEnvironmentVariable("SW_CINTAS");
            if (string.IsNullOrEmpty(what) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Solo se rueda con SW_CINTAS y -Graphics.");
            yield return WaitGrounded();
            yield return new WaitForSeconds(2.0f);
            Prepare();
            Time.captureDeltaTime = 1f / Fps;
            try
            {
                foreach (string tape in what.Split(','))
                {
                    frame = 0;
                    yield return Shoot(tape.Trim() == "6" ? SixthTape() : FifthTape(), tape.Trim());
                }
            }
            finally
            {
                ForestRain.Forced = -1f;
                Time.captureDeltaTime = 0f;
                Time.fixedDeltaTime = 0.02f;
                if (andres != null) Object.Destroy(andres.gameObject);
                if (vanesa != null) Object.Destroy(vanesa.gameObject);
                if (butcher != null) Object.Destroy(butcher.gameObject);
            }
        }

        // ---------------- Plató del bosque ----------------

        private void Prepare()
        {
            player.GetComponent<PlayerCameraRig>().PlayerCamera.enabled = false;
            foreach (var r in player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            foreach (var h in Object.FindObjectsByType<Canvas>()) h.enabled = false;
            foreach (var p in Object.FindObjectsByType<NetworkPickup>(FindObjectsInactive.Include)) p.gameObject.SetActive(false);

            // Desactivamos controladores dinámicos de niebla/culling/sustos aleatorios para controlar la atmósfera por toma.
            foreach (var fb in Object.FindObjectsByType<FogBanks>(FindObjectsInactive.Include)) fb.enabled = false;
            foreach (var fs in Object.FindObjectsByType<ForestSight>(FindObjectsInactive.Include)) fs.enabled = false;
            foreach (var fd in Object.FindObjectsByType<ForestDread>(FindObjectsInactive.Include)) fd.enabled = false;
            foreach (var ls in Object.FindObjectsByType<LampShadows>(FindObjectsInactive.Include)) ls.enabled = false;
            foreach (var fl in Object.FindObjectsByType<FlickerLight>(FindObjectsInactive.Include)) fl.enabled = false;
            foreach (var pl in Object.FindObjectsByType<PoweredLights>(FindObjectsInactive.Include)) pl.enabled = false;
            PoweredAmbient.Reaching = 1f;

            // Encendemos la energía lógica de la estación para que no haya cortes accidentales.
            var mission = LabMission.Instance;
            if (mission != null)
            {
                if (mission.Generator != null)
                    for (int f = 0; f < 4 && !mission.Generator.HasFuse; f++) mission.Generator.ServerInstallFuse();
                foreach (var g in mission.GeneratorCandidates.Where(g => g != null && g.IsCandidateActive)) g.ServerForcePowered();
            }

            // Guardamos intensidades base de las luces fijas del mapa.
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.type == LightType.Directional || l.GetComponentInParent<PlayerVitals>() != null) continue;
                forestLights[l] = l.intensity;
            }
            var moonGo = GameObject.Find("Luna");
            if (moonGo != null) moon = moonGo.GetComponent<Light>();

            var skyGo = GameObject.Find("Cielo");
            if (skyGo != null && skyGo.TryGetComponent(out MeshRenderer skyRenderer))
            {
                skyCopy = new Material(skyRenderer.sharedMaterial);
                skyRenderer.sharedMaterial = skyCopy;
            }

            // Abrimos puertas para encuadres limpios entre cocina, comedor, cámara fría, búnker y cabaña 8.
            foreach (var d in Object.FindObjectsByType<NetworkDoor>(FindObjectsInactive.Include))
            {
                if (d.name.Contains("Camara") || d.name.Contains("Comedor") || d.name.Contains("Cocina") || d.name.Contains("Bunker") || d.name.Contains("Cabana8"))
                {
                    d.ServerSetLocked(false);
                    d.enabled = false;
                }
            }

            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam = new GameObject("Videocamara_Bosque").AddComponent<Camera>();
            cam.enabled = false;
            cam.targetTexture = target;
            cam.nearClipPlane = 0.06f;
            cam.farClipPlane = 160f;
            cam.useOcclusionCulling = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            aid = new GameObject("Relleno_Camara").AddComponent<Light>();
            aid.type = LightType.Point;
            aid.range = 16f;
            aid.shadows = LightShadows.None;

            rim = new GameObject("Contraluz_Bosque").AddComponent<Light>();
            rim.type = LightType.Point;
            rim.range = 11f;
            rim.shadows = LightShadows.None;
            rim.intensity = 0f;

            blood = new GameObject("Sangre_Bosque").AddComponent<TapeBlood>();
            blood.Eye = cam.transform;

            andres = ForestHeroActor.Create("Look_Guardabosques", new Color(0.28f, 0.36f, 0.24f), "Actor_Andres");
            vanesa = ForestHeroActor.Create("Look_Vigia", new Color(0.68f, 0.32f, 0.16f), "Actor_Vanesa");
            andres.Stand(Away, 0f);
            vanesa.Stand(Away, 0f);

            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Time.fixedDeltaTime = 0.01f;
            UnityEngine.Random.InitState(8);
        }

        private TapeActor Staff(string who)
        {
            if (staff.TryGetValue(who, out var there)) return there;
            var actor = TapeActor.Create(who);
            actor.Stand(Away, 0f);
            return staff[who] = actor;
        }

        private SwineAnimator Butcher()
        {
            if (butcher != null) return butcher;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Creatures/Swine.prefab");
            if (prefab == null) throw new InvalidOperationException("No existe Swine.prefab");
            var go = Object.Instantiate(prefab, Away, Quaternion.identity);
            go.name = "Carnicero_Cintas";
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c is SwineAnimator) continue;
                c.enabled = false;
            }
            if (go.TryGetComponent(out NavMeshAgent nav)) nav.enabled = false;
            foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            butcher = go.GetComponentInChildren<SwineAnimator>(true);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
            butcher.Shown = CreatureState.Roam;
            return butcher;
        }

        private void HideDecalGroups(bool hide)
        {
            foreach (string name in new[] { "Estacion_Manchas", "Comedor_Manchas", "Cabanas_Manchas", "Colonia_Manchas", "Norte_Manchas", "Este_Manchas", "Bunker_Manchas" })
            {
                var go = GameObject.Find(name);
                if (go != null) go.SetActive(!hide);
            }
            var matadero = GameObject.Find("Tenebroso");
            // El matadero y los muñecos existen en la Cinta 6 (y al fondo de la 5); no se tocan salvo si se pide.
            if (matadero != null && !matadero.activeSelf) matadero.SetActive(true);
        }

        private void SetMood(Color skyHorizon, Color skyZenith, Color moonCol, float moonInt, Vector3 moonFrom, Color ambSky, Color ambEq, Color ambGr, Color fogCol, float fogDensity, float indoorScale, float rain)
        {
            if (skyCopy != null)
            {
                skyCopy.SetColor("_Horizon", skyHorizon);
                skyCopy.SetColor("_Zenith", skyZenith);
                skyCopy.SetColor("_Moon", moonCol);
                skyCopy.SetVector("_MoonDir", new Vector4(moonFrom.x, moonFrom.y, moonFrom.z, 0f).normalized);
                skyCopy.SetFloat("_Haze", Mathf.Clamp01(fogDensity * 18f));
            }
            if (moon != null)
            {
                moon.color = moonCol;
                moon.intensity = moonInt;
                moon.transform.rotation = Quaternion.LookRotation(-moonFrom.normalized);
                moon.shadows = moonInt > 0.2f ? LightShadows.Soft : LightShadows.None;
            }
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEq;
            RenderSettings.ambientGroundColor = ambGr;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = fogDensity;
            ForestRain.Forced = rain;
            foreach (var (l, baseInt) in forestLights)
            {
                if (l == null || l == aid || l == rim) continue;
                bool isFire = l.name.Contains("Hoguera") || l.name.Contains("Vela") || l.name.Contains("Estufa");
                bool isEmerg = l.name.StartsWith("Emergencia");
                l.enabled = true;
                l.intensity = baseInt * (isFire ? 1.15f : isEmerg ? 0.35f : indoorScale);
            }
        }

        private void DuskWarm(float fog = 0.0085f, float indoor = 1.35f, float rain = 0f) =>
            SetMood(
                new Color(0.58f, 0.34f, 0.22f), new Color(0.14f, 0.19f, 0.30f),
                new Color(1.0f, 0.72f, 0.44f), 2.8f, new Vector3(-0.72f, 0.28f, -0.62f),
                new Color(0.52f, 0.44f, 0.40f), new Color(0.42f, 0.33f, 0.28f), new Color(0.20f, 0.16f, 0.13f),
                new Color(0.32f, 0.23f, 0.20f), fog, indoor, rain);

        private void TwilightWarm(float fog = 0.012f, float indoor = 1.25f, float rain = 0f) =>
            SetMood(
                new Color(0.26f, 0.21f, 0.28f), new Color(0.05f, 0.07f, 0.14f),
                new Color(0.76f, 0.72f, 0.86f), 1.85f, new Vector3(-0.55f, 0.40f, -0.72f),
                new Color(0.30f, 0.29f, 0.36f), new Color(0.22f, 0.20f, 0.25f), new Color(0.11f, 0.10f, 0.12f),
                new Color(0.16f, 0.14f, 0.19f), fog, indoor, rain);

        private void NightStorm(float fog = 0.025f, float indoor = 1.1f, float rain = 0.65f, float moonInt = 2.4f) =>
            SetMood(
                new Color(0.08f, 0.11f, 0.15f), new Color(0.015f, 0.022f, 0.038f),
                new Color(0.58f, 0.72f, 1.0f), moonInt, new Vector3(0.42f, 0.56f, 0.68f),
                new Color(0.26f, 0.32f, 0.42f), new Color(0.18f, 0.22f, 0.28f), new Color(0.08f, 0.09f, 0.11f),
                new Color(0.09f, 0.12f, 0.16f), fog, indoor, rain);

        private void OvercastCold(float fog = 0.016f, float indoor = 1.15f) =>
            SetMood(
                new Color(0.28f, 0.32f, 0.36f), new Color(0.12f, 0.16f, 0.21f),
                new Color(0.78f, 0.84f, 0.90f), 2.1f, new Vector3(0.35f, 0.55f, 0.70f),
                new Color(0.36f, 0.40f, 0.44f), new Color(0.26f, 0.29f, 0.32f), new Color(0.12f, 0.14f, 0.15f),
                new Color(0.22f, 0.26f, 0.30f), fog, indoor, 0f);

        private void CrateFor(TapeActor who)
        {
            if (crateProp == null)
            {
                crateProp = new GameObject("Caja_Rodaje");
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(box.GetComponent<Collider>());
                box.transform.SetParent(crateProp.transform, false);
                box.transform.localScale = new Vector3(0.42f, 0.28f, 0.32f);
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.46f, 0.34f, 0.20f) };
                m.SetFloat("_Smoothness", 0.12f);
                box.GetComponent<Renderer>().sharedMaterial = m;
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(strip.GetComponent<Collider>());
                strip.transform.SetParent(crateProp.transform, false);
                strip.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                strip.transform.localScale = new Vector3(0.43f, 0.04f, 0.33f);
                var ms = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.26f, 0.24f, 0.20f) };
                strip.GetComponent<Renderer>().sharedMaterial = ms;
                crateProp.AddComponent<CarryBox>();
            }
            crateProp.GetComponent<CarryBox>().Holder = who;
        }

        private void NoCrate()
        {
            if (crateProp == null) return;
            crateProp.GetComponent<CarryBox>().Holder = null;
            crateProp.transform.position = Away;
        }

        [DefaultExecutionOrder(300)]
        private sealed class CarryBox : MonoBehaviour
        {
            public TapeActor Holder;
            private void LateUpdate()
            {
                if (Holder == null) return;
                Vector3 hands = (Holder.At(CharacterBone.LeftHand) + Holder.At(CharacterBone.RightHand)) * 0.5f;
                transform.SetPositionAndRotation(hands + Holder.transform.forward * 0.12f + Vector3.up * 0.04f, Holder.transform.rotation);
            }
        }

        // ---------------- Helpers de espacio y cámara ----------------

        private static Vector3 V(float x, float y, float z) => new(x, y, z);
        private static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

        private static float Ground(float x, float z)
        {
            int mask = ~(1 << 2);
            foreach (var hit in Physics.RaycastAll(V(x, 6f, z), Vector3.down, 14f, mask, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                string n = hit.collider.name;
                if (n.StartsWith("Actor_") || n.StartsWith("Carnicero") || n.StartsWith("Fisica_") || n.StartsWith("Gota")) continue;
                if (hit.normal.y > 0.5f) return hit.point.y;
            }
            return 0f;
        }

        private static Vector3 GroundAt(float x, float z) => V(x, Ground(x, z), z);

        private static void Stand(Transform t, Vector3 at, float yaw) => t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

        private static void AlongGround(Transform t, float walked, params Vector3[] path)
        {
            for (int i = 0; i < path.Length - 1; i++)
            {
                float leg = Vector3.Distance(path[i], path[i + 1]);
                if (walked > leg && i < path.Length - 2) { walked -= leg; continue; }
                Vector3 dir = (path[i + 1] - path[i]).normalized;
                Vector3 pos = path[i] + dir * Mathf.Min(walked, leg);
                pos.y = Ground(pos.x, pos.z);
                Vector3 flat = new(dir.x, 0f, dir.z);
                Quaternion rot = flat.sqrMagnitude > 1e-5f ? Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(flat), 420f / Fps) : t.rotation;
                t.SetPositionAndRotation(pos, rot);
                return;
            }
        }

        private static Vector3 PathPt(float x, float z) => GroundAt(x, z);

        private static void SetDoorAngle(string namePart, float angle)
        {
            foreach (var d in Object.FindObjectsByType<NetworkDoor>(FindObjectsInactive.Include))
            {
                if (!d.name.Contains(namePart)) continue;
                var hinge = d.Hinge != null ? d.Hinge : d.transform.Find("Hinge");
                if (hinge != null) hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
            }
        }

        private void Eye(Vector3 at, Vector3 look, float fov, float fill, Color? tone = null, float roll = 0f)
        {
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at) * Quaternion.Euler(0f, 0f, roll));
            cam.fieldOfView = fov;
            aid.transform.position = at + Vector3.up * 0.25f;
            aid.intensity = fill;
            aid.color = tone ?? new Color(1f, 0.96f, 0.90f);
        }

        private void HandheldEye(Vector3 at, Vector3 look, float fov, float fill, Color tone, float t, float bob = 0.006f, float seed = 0f)
        {
            float sx = (Mathf.PerlinNoise(t * 0.85f + seed, 1.3f) - 0.5f) * 0.030f;
            float sy = (Mathf.PerlinNoise(t * 0.95f + seed, 4.7f) - 0.5f) * 0.024f + Mathf.Sin(t * 6.4f) * bob;
            float roll = (Mathf.PerlinNoise(t * 0.65f + seed, 9.1f) - 0.5f) * 1.4f + Mathf.Cos(t * 3.2f) * bob * 26f;
            Vector3 targetLook = look + new Vector3(
                (Mathf.PerlinNoise(t * 0.60f + seed, 12.4f) - 0.5f) * 0.06f,
                (Mathf.PerlinNoise(t * 0.60f + seed, 18.9f) - 0.5f) * 0.05f, 0f);
            Eye(at + new Vector3(sx, sy, 0f), targetLook, fov, fill, tone, roll);
        }

        private bool Once(string what) => done.Add(what);

        private void ResetActors()
        {
            NoCrate();
            rim.intensity = 0f;
            andres.ResetPose();
            andres.Stand(Away, 0f);
            vanesa.ResetPose();
            vanesa.Stand(Away, 0f);
            foreach (var a in staff.Values) { a.Reset(); a.Stand(Away, 0f); }
            if (butcher != null)
            {
                butcher.transform.position = Away;
                butcher.Shown = CreatureState.Roam;
                butcher.LookAt = null;
            }
            blood.Clear();
            done.Clear();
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

        private sealed class Take
        {
            public string Name;
            public float Seconds, Lead = 0.8f;
            public Action Set;
            public Action<float> Play;
        }

        private IEnumerator Shoot(IEnumerable<Take> takes, string tape)
        {
            string only = Environment.GetEnvironmentVariable("SW_TOMA");
            folder = "BuildLogs/Cintas/" + tape + (string.IsNullOrEmpty(only) ? "" : "_sueltas");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            var list = new List<string>();
            var bumps = new SortedDictionary<string, string>();
            foreach (var take in takes)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(take.Name)) continue;
                ResetActors();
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

        private void Bumps(string take, float t, IDictionary<string, string> found)
        {
            Physics.SyncTransforms();
            var bodies = new List<Transform>();
            if (andres != null && andres.transform.position.y > -20f) bodies.Add(andres.transform);
            if (vanesa != null && vanesa.transform.position.y > -20f) bodies.Add(vanesa.transform);
            foreach (var a in staff.Values) if (!a.Loose && a.transform.position.y > -20f) bodies.Add(a.transform);
            if (butcher != null && butcher.transform.position.y > -20f) bodies.Add(butcher.transform);

            foreach (var who in bodies)
            {
                foreach (var c in Physics.OverlapCapsule(who.position + Vector3.up * 0.50f, who.position + Vector3.up * 1.45f, 0.14f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                {
                    if (c.transform.IsChildOf(who)) continue;
                    string root = c.transform.root.name;
                    if (root == "Bosque" || c.name.Contains("Suelo") || c.name.Contains("Terrain")) continue;
                    found.TryAdd($"{take} {who.name} > {root}/{c.name}", $" desde {t:0.0}");
                }
            }
        }

        [DefaultExecutionOrder(500)]
        private sealed class RenderAfterPoses : MonoBehaviour
        {
            public Action Shot;
            private void LateUpdate() { Shot?.Invoke(); Shot = null; }
        }
    }
}
#endif
