#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Estudio de rodaje del tráiler vertical (1080 × 1920). No es una prueba: solo trabaja con SW_TRAILER (lab o bosque) y ventana.
    /// Lee cada plano de BuildLogs/trailer/cola/*.json, lo rueda en BuildLogs/trailer/tomas y espera el siguiente hasta que aparece «fin»:
    /// así se repite un plano sin recompilar. Rueda con la cámara del jugador, para que niebla, sombras y linternas se comporten como en la partida.
    /// </summary>
    public sealed class TrailerRecorder : HostSceneFixture
    {
        private static string Map => Environment.GetEnvironmentVariable("SW_TRAILER");
        protected override string SceneToLoad => Map == "bosque" ? "Assets/_Project/Scenes/Forest_01.unity" : LabCaptureTests.LabScene;

        private const string Root = "BuildLogs/trailer/";
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly Vector3 Away = new(0f, -80f, 0f);

        // ---------------- Un plano, tal como se escribe en el archivo ----------------

        [Serializable] public sealed class Key { public float t, yaw = 999f, fov = 50f, roll; public float[] pos, look; }
        [Serializable] public sealed class Value { public float t, v; public string name, text; }
        [Serializable] public sealed class Actor { public string who = "Tecnico"; public bool torch = true, crouch, ground; public float pitch, halo = 0.38f; public Key[] keys; }
        [Serializable] public sealed class Beast { public string id; public bool ground, snap; public float[] look; public string lookAt; public Key[] keys; public Value[] states, acts, props; }
        [Serializable] public sealed class Lamp { public string name, type = "spot"; public float[] color, pos, look; public float angle = 70f, range = 16f, tremble; public bool shadows = true, onCamera; public Value[] power; }
        [Serializable] public sealed class Mover { public string path; public bool world; public Key[] keys; }
        [Serializable] public sealed class Doing { public float t; public string what, path, comp, method; public string[] args; }

        [Serializable]
        public sealed class Plan
        {
            public string name;
            public float seconds = 1f, lead = 1f, shake, bob, fog = -1f, truck = -1f, near = 0.05f, scareFov;
            public int fps = 30, every = 1, width = 1080, height = 1920;
            public float[] focus, house, times;
            public bool arm, smooth = true;
            public float[] armAt;
            public Key[] cam;
            public Actor[] actors;
            public Beast[] beasts;
            public Lamp[] lamps;
            public Mover[] movers;
            public Doing[] doing;
        }

        private Camera cam;
        private RenderTexture target;
        private FilmLook film;
        private Transform armRoot;
        private Vector3 armRest, armLeft, armShift;
        private readonly List<GameObject> made = new();
        private readonly List<Action> undo = new();
        private readonly StringBuilder report = new();
        private readonly Dictionary<Light, float> bulbs = new();
        private readonly List<Renderer> tubes = new();
        private MaterialPropertyBlock tubeBlock;
        private Vector3 camAt;
        private Quaternion camTurn;
        private float camFov, camFog;
        private bool scared;

        [UnityTest, Timeout(43200000)]
        public IEnumerator Record()
        {
            if (string.IsNullOrEmpty(Map) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Solo se rueda con SW_TRAILER y ventana.");
            LogAssert.ignoreFailingMessages = true;
            var (scale, shadows, aa, fx, tex) = (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects, GraphicsPreferences.Textures);
            string kept = Root + "ajustes_del_usuario.txt";
            Directory.CreateDirectory(Root + "cola");
            Directory.CreateDirectory(Root + "hecho");
            if (File.Exists(kept)) // la vez anterior no llegó a devolverlos
            {
                var old = File.ReadAllText(kept).Split(' ').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                (scale, shadows, aa, fx, tex) = (old[0], (int)old[1], (int)old[2], (int)old[3], (int)old[4]);
            }
            else File.WriteAllText(kept, string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4}", scale, shadows, aa, fx, tex));
            bool compiling = UnityEditor.ShaderUtil.allowAsyncCompilation;
            try
            {
                GraphicsPreferences.Level = GraphicsLevel.High;
                UnityEditor.ShaderUtil.allowAsyncCompilation = false;
                yield return WaitGrounded();
                yield return new WaitForSeconds(1f);
                Prepare();
                Say("listo " + Map);
                while (!File.Exists(Root + "fin"))
                {
                    string next = Directory.GetFiles(Root + "cola", "*.json").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault();
                    if (next == null) { yield return new WaitForSecondsRealtime(0.15f); continue; }
                    Plan plan = null;
                    try { plan = JsonUtility.FromJson<Plan>(File.ReadAllText(next)); }
                    catch (Exception e) { Say("MAL " + next + " " + e.Message); }
                    string done = Root + "hecho/" + Path.GetFileName(next);
                    if (File.Exists(done)) File.Delete(done);
                    File.Move(next, done);
                    if (plan == null) continue;
                    report.Clear();
                    float from = Time.realtimeSinceStartup;
                    yield return Shoot(plan);
                    Say($"hecho {plan.name} {Time.realtimeSinceStartup - from:0.0}s\n{report}");
                }
                File.Delete(Root + "fin");
            }
            finally
            {
                Time.captureDeltaTime = 0f;
                UnityEditor.ShaderUtil.allowAsyncCompilation = compiling;
                if (cam != null) cam.targetTexture = null;
                (GraphicsPreferences.RenderScale, GraphicsPreferences.Shadows, GraphicsPreferences.Antialiasing, GraphicsPreferences.Effects, GraphicsPreferences.Textures) = (scale, shadows, aa, fx, tex);
                PlayerPrefs.Save();
                File.Delete(kept);
                Say("cerrado");
            }
        }

        private static void Say(string line) => File.AppendAllText(Root + "estado.txt", line.TrimEnd() + "\n");

        // ---------------- Plató ----------------

        private void Prepare()
        {
            cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            foreach (var c in Object.FindObjectsByType<Camera>()) if (c != cam) c.enabled = false;
            motor.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            foreach (var c in Object.FindObjectsByType<Canvas>()) c.enabled = false;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) if (r.name == "Contorno") r.enabled = false; // ayuda de juego
            foreach (var b in Object.FindObjectsByType<MonoBehaviour>())
                if (b.GetType().Name is "ForestDread" or "FalseScares" or "RatRun" or "TensionMusic") b.enabled = false;
            foreach (var c in Object.FindObjectsByType<CapsuleScare>()) typeof(CapsuleScare).GetField("chosen", Any).SetValue(c, -1); // solo cuando se le mande
            film = new FilmLook(new GameObject("Cine").transform, cam);
            film.Off();
            const BindingFlags own = BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var wing in Object.FindObjectsByType<WingVisibility>()) // el Bioterio y la planta alta se apagan sin jugadores cerca
            {
                wing.GetType().GetMethod("Show", own).Invoke(wing, new object[] { true });
                wing.enabled = false;
            }
            cam.gameObject.AddComponent<LastWord>().Say = LastTouch;
        }

        private void Rig(int width, int height)
        {
            if (target != null && target.width == width && target.height == height) return;
            if (target != null) { cam.targetTexture = null; target.Release(); }
            target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.Create();
            cam.targetTexture = target;
        }

        /// <summary>Lo último del fotograma: nadie mueve la cámara después, salvo la cara de un susto.</summary>
        private void LastTouch()
        {
            if (Time.captureDeltaTime <= 0f) return;
            if (!ThreatSense.IsScaring)
            {
                cam.transform.SetPositionAndRotation(camAt, camTurn);
                cam.fieldOfView = camFov;
            }
            if (camFog >= 0f) RenderSettings.fogDensity = camFog;
            if (armRoot == null) return;
            // En vertical la mano queda fuera del encuadre: se acerca al centro lo que diga el plano.
            if (armRoot.localPosition != armLeft) armRest = armRoot.localPosition;
            armRoot.localPosition = armLeft = armRest + armShift;
        }

        [DefaultExecutionOrder(500)]
        private sealed class LastWord : MonoBehaviour
        {
            public Action Say;
            private void LateUpdate() => Say?.Invoke();
        }

        // ---------------- Rodar ----------------

        private IEnumerator Shoot(Plan p)
        {
            string folder = Root + "tomas/" + p.name;
            var bodies = new List<(Actor spec, GameObject go)>();
            var beasts = new List<(Beast spec, GameObject go, IPuppetAnimator puppet, HashSet<Value> done)>();
            var lamps = new List<(Lamp spec, Light light)>();
            var movers = new List<(Mover spec, Transform t)>();
            var did = new HashSet<Doing>();
            bool ok = true;
            float fog = RenderSettings.fogDensity;
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                Directory.CreateDirectory(folder);
                Rig(p.width, p.height);
                cam.nearClipPlane = p.near;
                scared = false;
                UnityEngine.Random.InitState(7);
                foreach (var a in p.actors ?? Array.Empty<Actor>()) bodies.Add((a, Person(a)));
                foreach (var b in p.beasts ?? Array.Empty<Beast>()) { var go = Creature(b); beasts.Add((b, go, go.GetComponentInChildren<IPuppetAnimator>(), new HashSet<Value>())); }
                foreach (var l in p.lamps ?? Array.Empty<Lamp>()) lamps.Add((l, Bulb(l)));
                foreach (var m in p.movers ?? Array.Empty<Mover>())
                {
                    var t = Lookup(m.path);
                    if (t == null) { report.AppendLine("no existe " + m.path); continue; }
                    var (at, turn) = (t.localPosition, t.localRotation);
                    undo.Add(() => { t.localPosition = at; t.localRotation = turn; });
                    movers.Add((m, t));
                }
                if (p.house != null && p.house.Length >= 3) { House(p.house[0], p.house[1], p.house[2]); }
                Arms(p);
                film.Off();
                if (p.focus != null && p.focus.Length > 0) film.Begin();
            }
            catch (Exception e) { report.AppendLine(e.ToString()); ok = false; }

            Time.captureDeltaTime = 1f / p.fps;
            int lead = Mathf.RoundToInt(p.lead * p.fps), total = Mathf.RoundToInt(p.seconds * p.fps), saved = 0;
            bool pending = false;
            string file = null;
            for (int i = -lead; i <= total && ok; i++)
            {
                if (pending) { try { Save(file); } catch (Exception e) { report.AppendLine(e.ToString()); ok = false; } }
                pending = false;
                if (i == total) break;
                float t = (float)i / p.fps;
                try
                {
                    foreach (var d in p.doing ?? Array.Empty<Doing>())
                        if (t >= d.t && did.Add(d)) Act(d, beasts.Select(b => b.go).ToList(), p);
                    CameraAt(p, t);
                    foreach (var (spec, go) in bodies) Place(go.transform, spec.keys, t, spec.ground);
                    foreach (var (spec, go, puppet, done) in beasts) Drive(spec, go, puppet, done, t, bodies);
                    foreach (var (spec, light) in lamps) Shine(spec, light, t);
                    foreach (var (spec, tr) in movers) Move(spec, tr, t);
                    if (p.truck >= 0f) Truck(p.truck + Mathf.Max(0f, t));
                    if (p.focus != null && p.focus.Length >= 2) film.Focus(p.focus.Length >= 4 ? Mathf.Lerp(p.focus[0], p.focus[2], Mathf.SmoothStep(0f, 1f, t / p.seconds)) : p.focus[0], p.focus[1]);
                }
                catch (Exception e) { report.AppendLine($"t={t:0.00} " + e); ok = false; }
                bool keep = i >= 0 && (p.times != null && p.times.Length > 0 ? p.times.Any(x => Mathf.RoundToInt(x * p.fps) == i) : i % p.every == 0);
                if (keep) { file = p.times != null && p.times.Length > 0 || p.every > 1 ? $"{folder}/{t:00.00}.jpg".Replace(',', '.') : $"{folder}/{saved:00000}.jpg"; saved++; pending = true; }
                yield return null;
            }

            Time.captureDeltaTime = 0f;
            try
            {
                foreach (var (_, go) in bodies) if (go != null) go.GetComponent<NetworkObject>().Despawn();
                foreach (var go in made) if (go != null) Object.Destroy(go);
                made.Clear();
                for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
                undo.Clear();
                if (p.truck >= 0f) Truck(-1f);
                film.Off();
                RenderSettings.fogDensity = fog;
                camFog = -1f;
            }
            catch (Exception e) { report.AppendLine(e.ToString()); }
            yield return null;
            yield return null;
        }

        private void Save(string file)
        {
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(file, image.EncodeToJPG(96));
            Object.Destroy(image);
        }

        // ---------------- Cámara ----------------

        private static Vector3 V(float[] a) => a == null || a.Length < 3 ? Vector3.zero : new Vector3(a[0], a[1], a[2]);

        /// <summary>Curva suave por los puntos, sin pasarse de ellos.</summary>
        private static Vector3 Along(Key[] k, float t, Func<Key, Vector3> of, bool easeEnds)
        {
            if (k.Length == 1 || t <= k[0].t) return of(k[0]);
            if (t >= k[^1].t) return of(k[^1]);
            int i = 0;
            while (t > k[i + 1].t) i++;
            float h = k[i + 1].t - k[i].t, u = (t - k[i].t) / h;
            Vector3 Slope(int n)
            {
                if (n == 0) return easeEnds ? Vector3.zero : (of(k[1]) - of(k[0])) / (k[1].t - k[0].t);
                if (n == k.Length - 1) return easeEnds ? Vector3.zero : (of(k[n]) - of(k[n - 1])) / (k[n].t - k[n - 1].t);
                Vector3 a = (of(k[n]) - of(k[n - 1])) / (k[n].t - k[n - 1].t), b = (of(k[n + 1]) - of(k[n])) / (k[n + 1].t - k[n].t);
                return new Vector3(Meet(a.x, b.x), Meet(a.y, b.y), Meet(a.z, b.z));
            }
            static float Meet(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
            Vector3 p0 = of(k[i]), p1 = of(k[i + 1]), m0 = Slope(i) * h, m1 = Slope(i + 1) * h;
            float u2 = u * u, u3 = u2 * u;
            return p0 * (2f * u3 - 3f * u2 + 1f) + m0 * (u3 - 2f * u2 + u) + p1 * (-2f * u3 + 3f * u2) + m1 * (u3 - u2);
        }

        private void CameraAt(Plan p, float t)
        {
            Vector3 at = Along(p.cam, t, k => V(k.pos), p.smooth), look = Along(p.cam, t, k => V(k.look), p.smooth), extra = Along(p.cam, t, k => new Vector3(k.fov, k.roll, 0f), p.smooth);
            var turn = Quaternion.LookRotation(look - at) * Quaternion.Euler(0f, 0f, extra.y);
            if (p.bob > 0f)
            {
                // El vaivén de PlayerMotor, según lo que se ha andado.
                float walked = 0f;
                for (float s = p.cam[0].t; s < t; s += 0.05f) walked += Vector3.Distance(Along(p.cam, s, k => V(k.pos), p.smooth), Along(p.cam, Mathf.Min(t, s + 0.05f), k => V(k.pos), p.smooth));
                float speed = Vector3.Distance(Along(p.cam, t - 0.05f, k => V(k.pos), p.smooth), Along(p.cam, t + 0.05f, k => V(k.pos), p.smooth)) / 0.1f;
                float phase = walked * 2.15f, amount = Mathf.Clamp01(speed / 5.2f) * p.bob;
                at += turn * new Vector3(Mathf.Sin(phase) * 0.022f * amount, -Mathf.Abs(Mathf.Cos(phase)) * 0.034f * amount, 0f);
                turn *= Quaternion.Euler(Mathf.Sin(phase * 2f) * 0.35f * amount, 0f, Mathf.Sin(phase) * 0.6f * amount);
            }
            if (p.shake > 0f)
            {
                float N(float a, float b) => Mathf.PerlinNoise(t * a + 11f, b) - 0.5f;
                at += new Vector3(N(0.7f, 0.3f), N(0.9f, 5.1f), N(0.6f, 9.7f)) * (0.05f * p.shake);
                turn *= Quaternion.Euler(N(1.3f, 2.2f) * 1.6f * p.shake, N(1.1f, 7.4f) * 1.6f * p.shake, N(0.8f, 3.9f) * 1.0f * p.shake);
            }
            (camAt, camTurn, camFov, camFog) = (at, turn, scared && p.scareFov > 0f ? p.scareFov : extra.x, p.fog);
            if (ThreatSense.IsScaring) { cam.transform.SetPositionAndRotation(at, turn); return; }
            // El cuerpo invisible va debajo: quien pregunte dónde está el jugador, acierta.
            player.transform.SetPositionAndRotation(at + Vector3.down * 1.62f, Quaternion.Euler(0f, turn.eulerAngles.y, 0f));
            cam.transform.SetPositionAndRotation(at, turn);
            cam.fieldOfView = camFov;
        }

        private void Arms(Plan p)
        {
            foreach (var r in player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !(p.arm && r.transform.IsChildOf(cam.transform));
            armRoot = cam.transform.Find("HandRig");
            armShift = V(p.armAt);
        }

        // ---------------- Quién sale ----------------

        private GameObject Person(Actor a)
        {
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, V(a.keys[0].pos), Quaternion.identity);
            ulong id = (ulong)(90 + made.Count + Object.FindObjectsByType<PlayerMotor>().Length);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(id, destroyWithScene: true);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            go.GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)Enum.Parse(typeof(PlayerLook), a.who));
            go.GetComponent<CharacterAnimator>().GestureForTests = IdleGesture.None;
            if (a.torch)
            {
                var torch = go.GetComponent<PlayerFlashlight>();
                torch.ServerSetEquipped(true);
                torch.ServerUse();
                // Como en las cinemáticas del juego: de frente, el halo entero taparía a quien la lleva.
                var glow = go.GetComponent<FlashlightVisuals>();
                typeof(FlashlightVisuals).GetField("haloSize", Any).SetValue(glow, (Vector3)typeof(FlashlightVisuals).GetField("haloSize", Any).GetValue(glow) * a.halo);
                typeof(FlashlightVisuals).GetField("haloStrength", Any).SetValue(glow, 0.7f);
            }
            var body = go.GetComponent<PlayerMotor>();
            if (a.pitch != 0f) Net(body, "aimPitch", (short)Mathf.RoundToInt(a.pitch * 100f));
            if (a.crouch)
            {
                Net(body, "crouching", true);
                typeof(PlayerMotor).GetMethod("OnCrouchChanged", Any).Invoke(body, new object[] { false, true });
            }
            return go;
        }

        /// <summary>Lo escribe su dueño, que aquí no existe: se cambia por dentro.</summary>
        private static void Net<T>(object owner, string field, T value) where T : unmanaged
        {
            var variable = owner.GetType().GetField(field, Any).GetValue(owner);
            variable.GetType().GetField("m_InternalValue", Any).SetValue(variable, value);
        }

        private GameObject Creature(Beast b)
        {
            var prefab = session.Network.NetworkConfig.Prefabs.NetworkPrefabsLists.SelectMany(l => l.PrefabList).Select(x => x.Prefab)
                .First(x => x.GetComponentsInChildren<MonoBehaviour>(true).Any(m => m != null && m.GetType().Name == b.id + "Animator"));
            var go = Object.Instantiate(prefab, b.keys != null && b.keys.Length > 0 ? V(b.keys[0].pos) : Away, Quaternion.identity);
            made.Add(go);
            foreach (var c in go.GetComponentsInChildren<Behaviour>(true))
            {
                string n = c.GetType().Name;
                if (c is CreatureAgent or NavMeshAgent or AudioSource || n.EndsWith("Presence") || n.EndsWith("Voice") || n.EndsWith("Smile")) c.enabled = false;
            }
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.updateWhenOffscreen = true;
            return go;
        }

        private void Drive(Beast b, GameObject go, IPuppetAnimator puppet, HashSet<Value> done, float t, List<(Actor spec, GameObject go)> people)
        {
            Place(go.transform, b.keys, t, b.ground);
            string state = "Roam";
            foreach (var s in b.states ?? Array.Empty<Value>()) if (t >= s.t) state = s.name;
            var now = (CreatureState)Enum.Parse(typeof(CreatureState), state);
            Vector3 look = b.lookAt == "cam" ? camAt : !string.IsNullOrEmpty(b.lookAt) && b.lookAt.StartsWith("actor") ? people[int.Parse(b.lookAt[5..])].go.transform.position + Vector3.up * 1.5f
                : b.look != null && b.look.Length == 3 ? V(b.look) : go.transform.position + go.transform.forward * 5f + Vector3.up * 1.2f;
            var animator = (MonoBehaviour)puppet;
            var type = animator.GetType();
            if (type.GetProperty("Shown") is { } shown)
            {
                shown.SetValue(animator, now);
                type.GetProperty("LookAt")?.SetValue(animator, (Vector3?)look);
            }
            else puppet.Puppet(now, look);
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (c != null && c.GetType().Name.EndsWith("Body") && c.GetType().GetProperty("Shown") is { } own && own.CanWrite) own.SetValue(c, now);
            foreach (var v in b.props ?? Array.Empty<Value>())
            {
                if (t < v.t) continue;
                var prop = type.GetProperty(v.name);
                if (prop == null) { if (done.Add(v)) report.AppendLine($"{type.Name} no tiene {v.name}"); continue; }
                prop.SetValue(animator, prop.PropertyType == typeof(bool) ? v.v > 0.5f : prop.PropertyType == typeof(int) ? (object)(int)v.v : v.v);
            }
            foreach (var a in b.acts ?? Array.Empty<Value>())
            {
                if (t < a.t || !done.Add(a)) continue;
                if (a.name == "Slam") { puppet.PuppetSlam(); continue; }
                if (a.name == "Snap") { foreach (var c in go.GetComponentsInChildren<MonoBehaviour>()) c.GetType().GetMethod("Snap", Type.EmptyTypes)?.Invoke(c, null); continue; }
                var action = (CreatureAction)Enum.Parse(typeof(CreatureAction), a.name);
                foreach (var c in go.GetComponentsInChildren<MonoBehaviour>())
                    if (c != null && (c == animator || c.GetType().Name.EndsWith("Body"))) c.GetType().GetMethod("OnActed", Any, null, new[] { typeof(CreatureAction) }, null)?.Invoke(c, new object[] { action });
            }
        }

        private static void Place(Transform who, Key[] k, float t, bool ground)
        {
            if (k == null || k.Length == 0) return;
            Vector3 at = Along(k, t, x => V(x.pos), false), way = Along(k, t + 0.08f, x => V(x.pos), false) - Along(k, t - 0.08f, x => V(x.pos), false);
            way.y = 0f;
            int i = 0;
            while (i < k.Length - 1 && t >= k[i + 1].t) i++;
            float yaw;
            if (k[i].yaw > 900f) yaw = way.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(way).eulerAngles.y : who.eulerAngles.y;
            else yaw = i < k.Length - 1 && k[i + 1].yaw < 900f ? Mathf.LerpAngle(k[i].yaw, k[i + 1].yaw, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k[i].t, k[i + 1].t, t))) : k[i].yaw;
            if (ground)
            {
                float best = float.NegativeInfinity;
                foreach (var h in Physics.RaycastAll(at + Vector3.up * 1.2f, Vector3.down, 4f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    if (!h.collider.transform.IsChildOf(who) && h.collider.GetComponentInParent<PlayerMotor>() == null) best = Mathf.Max(best, h.point.y);
                if (!float.IsInfinity(best)) at.y = best;
            }
            who.SetPositionAndRotation(at, Quaternion.RotateTowards(who.rotation, Quaternion.Euler(0f, yaw, 0f), Time.captureDeltaTime * 720f));
        }

        // ---------------- Luz y decorado ----------------

        private Light Bulb(Lamp l)
        {
            var light = new GameObject("Luz_" + l.name).AddComponent<Light>();
            made.Add(light.gameObject);
            light.type = l.type == "point" ? LightType.Point : LightType.Spot;
            light.shadows = l.shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowNearPlane = 0.1f;
            light.color = l.color == null ? Color.white : new Color(l.color[0], l.color[1], l.color[2]);
            (light.range, light.spotAngle, light.innerSpotAngle) = (l.range, l.angle, l.angle * 0.45f);
            return light;
        }

        private static float Curve(Value[] v, float t)
        {
            if (v == null || v.Length == 0) return 1f;
            if (t <= v[0].t) return v[0].v;
            for (int i = 1; i < v.Length; i++) if (t < v[i].t) return Mathf.Lerp(v[i - 1].v, v[i].v, Mathf.InverseLerp(v[i - 1].t, v[i].t, t));
            return v[^1].v;
        }

        private void Shine(Lamp l, Light light, float t)
        {
            float power = Curve(l.power, t);
            if (l.tremble > 0f && Mathf.PerlinNoise(t * 9f, 4.2f) < 0.34f) power *= 1f - l.tremble;
            light.intensity = power;
            light.enabled = power > 0.001f;
            if (l.onCamera) { light.transform.SetPositionAndRotation(camAt + camTurn * V(l.pos), camTurn * (l.look == null || l.look.Length < 3 ? Quaternion.identity : Quaternion.LookRotation(V(l.look)))); return; }
            light.transform.position = V(l.pos);
            if (l.look != null && l.look.Length == 3) light.transform.rotation = Quaternion.LookRotation(V(l.look) - V(l.pos));
        }

        private static void Move(Mover m, Transform t, float at)
        {
            Vector3 turn = Along(m.keys, at, k => V(k.look), false);
            bool moves = m.keys.Any(k => k.pos != null && k.pos.Length == 3), turns = m.keys.Any(k => k.look != null && k.look.Length == 3);
            Vector3 pos = moves ? Along(m.keys, at, k => V(k.pos), false) : Vector3.zero;
            if (m.world) { if (moves) t.position = pos; if (turns) t.rotation = Quaternion.Euler(turn); }
            else { if (moves) t.localPosition = pos; if (turns) t.localRotation = Quaternion.Euler(turn); }
        }

        /// <summary>Corriente del laboratorio: tubos, ambiente y luces de emergencia (0–1 cada una).</summary>
        private void House(float lampsOn, float air, float red, float fromZ = -999f, float toZ = 999f)
        {
            if (bulbs.Count == 0)
            {
                foreach (var c in Object.FindObjectsByType<MonoBehaviour>()) if (c is PoweredLights or FlickerLight or LampShadows or PoweredAmbient) c.enabled = false;
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                {
                    if (l.type == LightType.Directional || l.GetComponentInParent<PlayerVitals>() != null || l.name.StartsWith("Luz_") || l.name is "Luz principal" or "Luz de relleno" or "Contraluz") continue;
                    bulbs[l] = l.intensity;
                    if (l.name == "Foco" && l.transform.parent != null) foreach (var r in l.transform.parent.GetComponentsInChildren<Renderer>()) if (r.name == "Tubos") tubes.Add(r);
                }
            }
            foreach (var (l, full) in bulbs)
            {
                if (l == null || l.transform.position.z < fromZ || l.transform.position.z > toZ) continue;
                bool foco = l.name == "Foco", alarm = l.name.StartsWith("Emergencia") || l.transform.parent != null && l.transform.parent.name.StartsWith("Emergencia");
                l.enabled = true;
                l.intensity = full * (foco ? lampsOn : alarm ? red : 1f);
                if (foco) l.shadows = lampsOn > 0f && (l.transform.position - camAt).sqrMagnitude < 160f ? LightShadows.Soft : LightShadows.None;
            }
            tubeBlock ??= new MaterialPropertyBlock();
            tubeBlock.SetColor("_BaseColor", lampsOn > 0f ? new Color(2.4f, 2.6f, 2.5f) * Mathf.Min(1f, lampsOn) : new Color(0.03f, 0.03f, 0.03f));
            foreach (var r in tubes) if (r != null && r.transform.position.z >= fromZ && r.transform.position.z <= toZ) r.SetPropertyBlock(tubeBlock);
            if (air < 0f) return;
            RenderSettings.ambientSkyColor = new Color(0.95f, 1f, 0.98f) * air;
            RenderSettings.ambientEquatorColor = new Color(0.82f, 0.88f, 0.86f) * air;
            RenderSettings.ambientGroundColor = new Color(0.55f, 0.58f, 0.57f) * air;
        }

        private IntroHeadlights headlights;

        private void Truck(float t)
        {
            if (headlights == null) headlights = Object.FindObjectsByType<IntroHeadlights>(FindObjectsInactive.Include).FirstOrDefault();
            if (headlights == null) { report.AppendLine("no hay faros"); return; }
            headlights.Set(t, cam);
        }

        // ---------------- Lo que pasa ----------------

        private static Transform Lookup(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string[] parts = path.Split('/');
            var roots = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name == parts[0]);
            foreach (var r in roots)
            {
                var t = parts.Length == 1 ? r : r.Find(string.Join("/", parts.Skip(1)));
                if (t != null) return t;
            }
            return null;
        }

        private void Act(Doing d, List<GameObject> beasts, Plan p)
        {
            float F(int i) => float.Parse(d.args[i], CultureInfo.InvariantCulture);
            switch (d.what)
            {
                case "active":
                {
                    var t = Lookup(d.path);
                    if (t == null) { report.AppendLine("no existe " + d.path); return; }
                    bool was = t.gameObject.activeSelf;
                    undo.Add(() => { if (t != null) t.gameObject.SetActive(was); });
                    t.gameObject.SetActive(d.args[0] == "1");
                    return;
                }
                case "render":
                    foreach (var r in Lookup(d.path).GetComponentsInChildren<Renderer>(true)) { bool was = r.enabled; undo.Add(() => { if (r != null) r.enabled = was; }); r.enabled = d.args[0] == "1"; }
                    return;
                case "house": House(F(0), F(1), F(2), d.args.Length > 3 ? F(3) : -999f, d.args.Length > 4 ? F(4) : 999f); return;
                case "scare":
                    scared = true;
                    if (p.scareFov > 0f) cam.fieldOfView = p.scareFov;
                    beasts[(int)F(0)].GetComponentInChildren<CreatureJumpscare>(true).Play(cam);
                    return;
                case "torch":
                {
                    var torch = player.GetComponent<PlayerFlashlight>();
                    torch.ServerSetCharge(1f);
                    if (torch.IsOn != (d.args[0] == "1")) { typeof(PlayerFlashlight).GetField("lastToggleTime", Any).SetValue(torch, -10f); torch.ServerUse(); }
                    return;
                }
                case "look": player.GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)Enum.Parse(typeof(PlayerLook), d.args[0])); return;
                case "rain": ForestRain.Forced = F(0); return;
                case "call": Call(d); return;
                case "find": // qué hay con ese nombre y dónde
                    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t => t.name.IndexOf(d.path, StringComparison.OrdinalIgnoreCase) >= 0).Take(60))
                        report.AppendLine($"{Full(t)} {t.position} giro {t.eulerAngles} {(t.gameObject.activeInHierarchy ? "" : "(apagado)")}");
                    return;
                case "tree":
                    Tree(Lookup(d.path) ?? player.transform, 0, d.args != null && d.args.Length > 0 ? (int)F(0) : 3);
                    return;
                case "near": // qué cuerpos sólidos y dibujos hay cerca de un punto
                    foreach (var r in Object.FindObjectsByType<Renderer>().Where(r => r.enabled && r.bounds.SqrDistance(new Vector3(F(0), F(1), F(2))) < F(3) * F(3)).OrderBy(r => r.bounds.SqrDistance(new Vector3(F(0), F(1), F(2)))).Take(50))
                        report.AppendLine($"{Full(r.transform)} centro {r.bounds.center} medidas {r.bounds.size}");
                    return;
                default: report.AppendLine("no sé hacer " + d.what); return;
            }
        }

        private static string Full(Transform t) => t.parent == null ? t.name : Full(t.parent) + "/" + t.name;

        private void Tree(Transform t, int depth, int max)
        {
            report.AppendLine(new string(' ', depth * 2) + t.name + (t.gameObject.activeSelf ? "" : " (apagado)") + $" {t.localPosition} [" + string.Join(", ", t.GetComponents<Component>().Skip(1).Select(c => c == null ? "?" : c.GetType().Name)) + "]");
            if (depth < max) foreach (Transform c in t) Tree(c, depth + 1, max);
        }

        /// <summary>Llama a cualquier método de cualquier componente de la escena, con los argumentos escritos.</summary>
        private void Call(Doing d)
        {
            var where = string.IsNullOrEmpty(d.path) ? Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include) : Lookup(d.path).GetComponentsInChildren<MonoBehaviour>(true);
            var who = where.FirstOrDefault(c => c != null && c.GetType().Name == d.comp);
            if (who == null) { report.AppendLine($"no hay {d.comp} en {d.path}"); return; }
            int count = d.args?.Length ?? 0;
            var method = who.GetType().GetMethods(Any | BindingFlags.FlattenHierarchy).FirstOrDefault(m => m.Name == d.method && m.GetParameters().Length == count);
            if (method == null) { report.AppendLine($"{d.comp} no tiene {d.method}({count})"); return; }
            var types = method.GetParameters();
            var values = new object[count];
            for (int i = 0; i < count; i++)
                values[i] = types[i].ParameterType.IsEnum ? Enum.Parse(types[i].ParameterType, d.args[i]) : types[i].ParameterType == typeof(Vector3) ? V(d.args[i].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray()) : Convert.ChangeType(d.args[i], types[i].ParameterType, CultureInfo.InvariantCulture);
            report.AppendLine($"{d.comp}.{d.method} -> {method.Invoke(who, values)}");
        }
    }
}
#endif
