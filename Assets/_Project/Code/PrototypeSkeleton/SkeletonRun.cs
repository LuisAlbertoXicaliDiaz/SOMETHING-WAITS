using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Inventory;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SomethingWaits.PrototypeSkeleton
{
    /// <summary>
    /// Pruebas con el ejecutable de Builds/Esqueletos (no existe en el juego normal):
    ///   -esq host|client -n 3 -port 7900 -t0 (hora unix de inicio) -out archivo.csv   guion común con procesos reales
    ///   -esq perf -out archivo.txt [-lab]                                            seis jugadores visibles, por turnos
    /// Sin parámetros abre la medición de rendimiento en la escena de prueba y después en el laboratorio.
    /// </summary>
    public sealed class SkeletonRun : MonoBehaviour
    {
        private const float PhaseSeconds = 4f;
        private static string[] args;
        private static string Value(string name, string other = null) { int k = Array.IndexOf(args, name); return k >= 0 && k + 1 < args.Length ? args[k + 1] : other; }

        private string mode, output;
        private int expected;
        private SessionService session;
        private GameObject[] mannequins;
        private Camera cam;

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            args = Environment.GetCommandLineArgs();
            var run = new GameObject("SkeletonRun").AddComponent<SkeletonRun>();
            DontDestroyOnLoad(run.gameObject);
            run.mode = Value("-esq", "perf");
            run.expected = int.Parse(Value("-n", "2"));
            run.output = Value("-out", "rendimiento_esqueletos.txt");
            CreatureSpawner.Enabled = false;
            IntroSequence.Enabled = false;
            TeamLobby.Enabled = false;
            Application.runInBackground = true;
        }
#endif

        private static double Now => (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;

        private IEnumerator Start()
        {
            yield return null;
            mannequins = SkeletonTestConfig.Instance.Mannequins;
            if (mode == "perf")
            {
                bool lab = args.Contains("-lab"), both = !args.Contains("-esq");
                if (!lab) yield return Performance("escena de prueba", null);
                if (lab || both) yield return Performance("laboratorio", "Lab_01");
                Application.Quit(0);
                yield break;
            }
            yield return Script();
        }

        private static void Quiet(SessionService s)
        {
            foreach (var m in s.GetComponents<MonoBehaviour>()) if (m.GetType().Name == "ConnectionMenu") m.enabled = false;
        }

        private void External(Vector3 at, Vector3 look, float fov)
        {
            foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c != cam) c.enabled = false;
            if (cam == null) cam = new GameObject("Externa").AddComponent<Camera>();
            cam.transform.position = at;
            cam.transform.LookAt(look);
            cam.fieldOfView = fov;
            cam.depth = 50;
        }

        // ---------- Varios procesos ----------

        private IEnumerator Script()
        {
            bool host = mode == "host";
            ushort port = ushort.Parse(Value("-port", "7900"));
            double t0 = double.Parse(Value("-t0"), CultureInfo.InvariantCulture);
            session = FindAnyObjectByType<SessionService>();
            Quiet(session);
            if (host) session.StartHost(port);
            else
            {
                yield return new WaitForSecondsRealtime(1f);
                while (session.Network.LocalClient?.PlayerObject == null && Now < t0 + 20)
                {
                    if (!session.Network.IsListening) Debug.Log($"[ESQ] cliente arranca: {session.StartClient("127.0.0.1", port)}, faltan {t0 - Now:0.0} s");
                    yield return new WaitForSecondsRealtime(1f);
                }
            }
            var dressed = new Dictionary<ulong, DressedPlayer>();
            var rows = new List<string>();
            var done = new HashSet<int>();
            double nextTick = 0;
            int errors = 0;
            Application.logMessageReceived += (text, stack, type) => { if (type is LogType.Exception or LogType.Error) { errors++; rows.Add("#error " + text.Replace('\n', ' ')); } };

            while (true)
            {
                yield return null;
                foreach (var a in FindObjectsByType<PlayerAppearance>(FindObjectsInactive.Exclude))
                    if (a.IsSpawned && !dressed.ContainsKey(a.OwnerClientId)) dressed[a.OwnerClientId] = DressedPlayer.Dress(a.gameObject, mannequins[a.OwnerClientId % 2], showToOwner: true);
                double t = Now - t0;
                int phase = t < 0 ? -1 : (int)(t / PhaseSeconds);
                float into = (float)(t - phase * PhaseSeconds);
                var me = session.Network.LocalClient?.PlayerObject;
                if (me == null) { if (t > 60) Application.Quit(2); continue; }
                External(new Vector3(57f, 2.2f, 9f - 16f), new Vector3(57f, 0.9f, 1f), 48f);
                Drive(me, phase, into);
                if (host && phase >= 0 && into > 0.3f && done.Add(phase)) Referee(phase, dressed);
                if (phase >= 0 && Now >= nextTick)
                {
                    double tick = Math.Floor(Now / 0.1) * 0.1;
                    nextTick = tick + 0.1;
                    foreach (var (id, d) in dressed) if (d != null) rows.Add(Row(tick - t0, phase, id, d));
                }
                if (into > 1.4f && phase is 0 or 2 or 4 or 6 or 8 && done.Add(100 + phase) && phase >= 0) ScreenCapture.CaptureScreenshot(Path.ChangeExtension(Path.GetFullPath(output), null) + $"_{phase}.png");
                if (phase >= 10) break;
            }
            rows.Add($"#fin jugadores {dressed.Count} errores {errors}");
            File.WriteAllLines(output, rows);
            yield return new WaitForSecondsRealtime(host ? 2f : 0f);
            Application.Quit(dressed.Count == expected ? 0 : 3);
        }

        private static void Drive(NetworkObject me, int phase, float into)
        {
            var frame = default(PlayerInputFrame);
            float dir = into < PhaseSeconds * 0.5f ? 1f : -1f;
            if (phase is 1 or 2) frame.Move = new Vector2(0f, dir);
            if (phase == 2) frame.SprintHeld = true;
            if (phase == 3) { frame.CrouchHeld = true; frame.Move = new Vector2(0f, dir); }
            me.GetComponent<PlayerInputReader>().Simulated = frame;
            if (phase != 4 || into < 0.9f) return;
            // Cada jugador elige su hueco, como en una partida.
            var bag = me.GetComponent<PlayerInventory>();
            int tool = ToolId(bag);
            if (bag.HeldItemId == tool) return;
            for (int s = 0; s < bag.Capacity; s++) if (bag.GetItem(s) == tool) bag.Select(s);
        }

        /// <summary>Lo que decide el servidor en el juego: objetos, escondites, derribos y reanimación.</summary>
        private static void Referee(int phase, Dictionary<ulong, DressedPlayer> all)
        {
            foreach (var (id, d) in all)
            {
                var bag = d.GetComponent<PlayerInventory>();
                var vitals = d.GetComponent<PlayerVitals>();
                if (phase == 4) bag.ServerTryAdd(ToolId(bag));
                if (phase == 6 || phase == 7)
                {
                    var spot = HidingSpot.All.OrderBy(s => Mathf.Abs(s.transform.position.x - d.transform.position.x)).First();
                    if (phase == 6)
                    {
                        d.GetComponent<ServerMovementGuard>().ServerAcceptTeleport(spot.ExitPosition);
                        d.GetComponent<DressedPlayer>().StartCoroutine(EnterSoon(spot, id));
                    }
                    else spot.ServerTryInteract(id);
                }
                if (phase == 8 && id != NetworkManager.ServerClientId) vitals.ServerHit(Vector3.zero);
            }
            if (phase == 9 && all.Count > 1) all.First(p => p.Key != NetworkManager.ServerClientId).Value.GetComponent<PlayerVitals>().ServerBeginRevive(NetworkManager.ServerClientId);
        }

        private static IEnumerator EnterSoon(HidingSpot spot, ulong id)
        {
            for (int i = 0; i < 20 && spot.ServerTryInteract(id) != InteractionResult.Ok; i++) yield return new WaitForSeconds(0.1f);
        }

        private static int ToolId(PlayerInventory bag) => Enumerable.Range(0, 64).First(i => bag.Catalog.Get(i) != null && bag.Catalog.Get(i).Kind == ItemKind.Tool);

        public static void GiveTool(PlayerInventory bag)
        {
            int tool = ToolId(bag);
            if (bag.ServerTryAdd(tool) < 0) return;
            for (int s = 0; s < bag.Capacity; s++) if (bag.GetItem(s) == tool) bag.ServerSelect(s);
        }

        private static string Row(double t, int phase, ulong id, DressedPlayer d)
        {
            var hiding = d.GetComponent<PlayerHiding>();
            Vector3 p = d.transform.position;
            bool unseen = d.Adapter.GetComponentsInChildren<Renderer>().All(r => r.forceRenderingOff);
            return string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1},{2},{3:0.000},{4:0.000},{5:0.000},{6},{7},{8},{9},{10},{11:0.0000},{12:0.0000}", t, phase, id, p.x, p.y, p.z,
                d.GetComponent<PlayerMotor>().IsCrouching ? 1 : 0, unseen ? 1 : 0, d.GetComponent<HandRig>().ShowsTorch ? 1 : 0,
                d.GetComponent<HandRig>().ItemGrip != null ? 1 : 0, d.GetComponent<PlayerVitals>().IsDowned ? 1 : 0,
                PoseProbe.Joints(d.Adapter, arms: false).error, PoseProbe.Lengths(d.Adapter));
        }

        // ---------- Rendimiento ----------

        private IEnumerator Performance(string title, string scene)
        {
            if (scene != null)
            {
                foreach (var nm in FindObjectsByType<NetworkManager>(FindObjectsInactive.Include)) DestroyImmediate(nm.gameObject);
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
            }
            session = FindAnyObjectByType<SessionService>();
            Quiet(session);
            session.StartHost(7950);
            while (session.Network.LocalClient?.PlayerObject == null) yield return null;
            var me = session.Network.LocalClient.PlayerObject.transform;
            me.GetComponent<PlayerInputReader>().Simulated = default(PlayerInputFrame); // que el ratón del equipo no mueva la linterna
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(3f);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;

            // Hacia donde haya más sitio libre.
            Vector3 eye = me.position + Vector3.up * 1.6f, best = me.forward;
            float room = 0f;
            for (int a = 0; a < 360; a += 15)
            {
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                float free = Physics.SphereCast(eye, 0.4f, dir, out var hit, 15f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 15f;
                if (free > room) { room = free; best = dir; }
            }
            Vector3 side = Vector3.Cross(Vector3.up, best);
            External(eye, eye + best * 4f - Vector3.up * 0.5f, 60f);
            var bodies = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                Vector3 at = me.position + best * (i < 3 ? 2.6f : 4.4f) + side * ((i % 3 - 1) * 1.0f + (i < 3 ? 0f : 0.45f));
                var go = Instantiate(session.Network.NetworkConfig.PlayerPrefab, at, Quaternion.LookRotation(-best + side * (i - 2.5f) * 0.3f));
                go.GetComponent<NetworkObject>().SpawnWithOwnership((ulong)(90 + i), destroyWithScene: true);
                go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
                bodies.Add(go);
            }
            yield return new WaitForSecondsRealtime(1f);

            string[] names = { "sin personajes", "actuales", "maniquí 14k", "maniquí 25k+LOD", "maniquí 25k sin sombra" };
            var samples = names.Select(_ => new List<(double frame, double cpu, double gpu)>()).ToArray();
            var timings = new FrameTiming[1];
            var home = bodies.Select(b => b.transform.position).ToArray();
            for (int round = 0; round < 3; round++)
                for (int m = 0; m < names.Length; m++)
                {
                    int mode = round % 2 == 0 ? m : names.Length - 1 - m; // ida y vuelta, para que el calor no favorezca a nadie
                    var worn = mode < 2 ? null : bodies.Select(b => DressedPlayer.Dress(b, mannequins[mode == 2 ? 0 : 3])).ToArray();
                    foreach (var b in bodies)
                        foreach (var r in b.transform.Find("Character").GetComponentsInChildren<Renderer>(true))
                        {
                            r.forceRenderingOff = mode == 0;
                            if (mode == 4 && r.GetComponentInParent<SkeletonAdapter>() != null) r.shadowCastingMode = ShadowCastingMode.Off;
                        }
                    float from = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup < from + 2.9f)
                    {
                        float at = Time.realtimeSinceStartup - from;
                        for (int i = 0; i < 6; i++) bodies[i].transform.position = home[i] + best * (Mathf.Sin(at * 3f + i) * 0.35f); // andando en el sitio
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        if (at < 0.8f) continue;
                        bool ok = FrameTimingManager.GetLatestTimings(1, timings) > 0;
                        samples[mode].Add((Time.unscaledDeltaTime * 1000.0, ok ? timings[0].cpuMainThreadFrameTime : 0, ok ? timings[0].gpuFrameTime : 0));
                    }
                    if (round == 0)
                    {
                        ScreenCapture.CaptureScreenshot(Path.ChangeExtension(Path.GetFullPath(output), null) + $"_{(scene ?? "prueba")}_{mode}.png");
                        yield return null;
                        yield return null;
                    }
                    if (worn != null) foreach (var w in worn) w.Undress();
                    yield return null;
                }

            var lines = new List<string> { "", $"== {title}: 6 jugadores visibles, {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}, {SystemInfo.processorType}, calidad {QualitySettings.names[QualitySettings.GetQualityLevel()]}",
                $"{"",-26}{"media ms",10}{"FPS",8}{"p99 ms",9}{"CPU ms",9}{"GPU ms",9}{"fotogramas",12}" };
            for (int m = 0; m < names.Length; m++)
            {
                var s = samples[m];
                var sorted = s.Select(x => x.frame).OrderBy(x => x).ToArray();
                double mean = sorted.Average();
                lines.Add(string.Format(CultureInfo.InvariantCulture, "{0,-26}{1,10:0.00}{2,8:0}{3,9:0.00}{4,9:0.00}{5,9:0.00}{6,12}", names[m], mean, 1000 / mean, sorted[(int)(sorted.Length * 0.99)], s.Average(x => x.cpu), s.Average(x => x.gpu), s.Count));
            }
            File.AppendAllLines(output, lines);
            foreach (var b in bodies) b.GetComponent<NetworkObject>().Despawn();
            session.Leave();
            yield return new WaitForSecondsRealtime(1f);
        }
    }
}
