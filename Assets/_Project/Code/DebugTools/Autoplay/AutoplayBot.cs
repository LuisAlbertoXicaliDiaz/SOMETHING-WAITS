#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.DebugTools
{
    /// <summary>
    /// Jugador automático para probar partidas reales con varios procesos. Solo en compilaciones de desarrollo y solo
    /// si se pide por línea de comandos:
    ///   SomethingWaits.exe -autoplay host|client -players N [-port 7777] [-shots carpeta]
    /// Se mueve, abre puertas e interactúa con las mismas solicitudes que un jugador humano: no toca el estado.
    /// Termina con código 0 si la misión se completa, 1 si se agota el tiempo.
    /// </summary>
    public sealed class AutoplayBot : MonoBehaviour
    {
        private static readonly Rect LabArea = new Rect(-21f, -33f, 38f, 63f);

        private bool host;
        private int expectedPlayers = 2;
        private ushort port = SessionService.DefaultPort;
        private string shots;
        private float timeLimit = 240f;

        private SessionService session;
        private GameObject body;
        private PlayerMotor motor;
        private PlayerInputReader input;
        private PlayerInteractor interactor;
        private PlayerInventory inventory;
        private int number;

        private List<(Vector3 point, bool crouch)> path;
        private Vector3 destination;
        private float nextPath, nextUse, nextLog, nextShot, nextJoin, startedAt, stuckSince;
        private Vector3 stuckAt;
        private MissionStage lastStage = (MissionStage)255;
        private readonly Dictionary<ulong, float> othersMoved = new();
        private readonly Dictionary<ulong, Vector3> othersAt = new();
        private readonly HashSet<string> seenLights = new();
        private bool done;
        private float quitAt;
        private int frames;
        private float worstFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-autoplay");
            if (i < 0 || i + 1 >= args.Length) return;
            var bot = new GameObject("AutoplayBot").AddComponent<AutoplayBot>();
            DontDestroyOnLoad(bot.gameObject);
            bot.host = args[i + 1] == "host";
            string Value(string name) { int k = Array.IndexOf(args, name); return k >= 0 && k + 1 < args.Length ? args[k + 1] : null; }
            if (int.TryParse(Value("-players"), out int n)) bot.expectedPlayers = n;
            if (ushort.TryParse(Value("-port"), out ushort p)) bot.port = p;
            bot.shots = Value("-shots");
            Application.runInBackground = true;
        }

        private static void Log(string text) => Debug.Log($"[AUTOPLAY] {text}");

        private void Start() => startedAt = Time.realtimeSinceStartup;

        private void Update()
        {
            frames++;
            if (Time.realtimeSinceStartup - startedAt > 5f) worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
            if (done)
            {
                if (shots != null && Time.realtimeSinceStartup > quitAt - 1.5f)
                {
                    ScreenCapture.CaptureScreenshot($"{shots}/j{number}_final.png");
                    shots = null;
                }
                if (Time.realtimeSinceStartup > quitAt) Application.Quit(0);
                return;
            }
            if (Time.realtimeSinceStartup - startedAt > timeLimit)
            {
                Log($"FALLO tiempo agotado en {LabMission.Instance?.Stage} en {(body != null ? body.transform.position : default)}");
                done = true;
                quitAt = 0f;
                Application.Quit(1);
                return;
            }
            if (!Connect()) return;
            Observe();
            Play();
        }

        private bool Connect()
        {
            if (session == null) session = FindAnyObjectByType<SessionService>();
            if (session == null) return false;
            if (!session.Network.IsListening)
            {
                if (Time.realtimeSinceStartup < nextJoin) return false;
                nextJoin = Time.realtimeSinceStartup + 3f;
                bool ok = host ? session.StartHost(port) : session.StartClient("127.0.0.1", port);
                Log($"{(host ? "host" : "cliente")} arranca: {ok}");
                return false;
            }
            if (body != null) return true;
            var local = session.Network.LocalClient?.PlayerObject;
            if (local == null) return false;
            body = local.gameObject;
            motor = local.GetComponent<PlayerMotor>();
            input = local.GetComponent<PlayerInputReader>();
            interactor = local.GetComponent<PlayerInteractor>();
            inventory = local.GetComponent<PlayerInventory>();
            number = local.GetComponent<PlayerIdentity>().PlayerNumber;
            Log($"conectado como jugador {number}");
            return true;
        }

        private static IEnumerable<PlayerIdentity> Players() => FindObjectsByType<PlayerIdentity>().Where(p => p.IsSpawned);

        /// <summary>Anota lo que este equipo ve de los demás: es la prueba de que la sincronización funciona.</summary>
        private void Observe()
        {
            foreach (var p in Players())
            {
                if (p.IsOwner) continue;
                ulong id = p.OwnerClientId;
                Vector3 at = p.transform.position;
                if (othersAt.TryGetValue(id, out var before)) othersMoved[id] = othersMoved.GetValueOrDefault(id) + Vector3.Distance(at, before);
                othersAt[id] = at;
                if (p.GetComponent<PlayerFlashlight>().IsOn) seenLights.Add(p.DisplayName);
            }
            var mission = LabMission.Instance;
            if (mission != null && mission.Stage != lastStage)
            {
                lastStage = mission.Stage;
                Log($"etapa {lastStage} a los {Time.realtimeSinceStartup - startedAt:0.0} s");
                nextPath = 0f;
                nextShot = Mathf.Min(nextShot, Time.realtimeSinceStartup + 0.5f);
                if (lastStage == MissionStage.Completed) Finish(mission);
            }
            if (shots != null && Time.realtimeSinceStartup > nextShot)
            {
                nextShot = Time.realtimeSinceStartup + 6f;
                System.IO.Directory.CreateDirectory(shots);
                ScreenCapture.CaptureScreenshot($"{shots}/j{number}_{Time.realtimeSinceStartup - startedAt:000}_{lastStage}.png");
            }
        }

        private void Finish(LabMission mission)
        {
            string others = string.Join(", ", othersMoved.Select(o => $"cliente {o.Key}: {o.Value:0} m"));
            float seconds = Time.realtimeSinceStartup - startedAt;
            Log($"COMPLETADA en {mission.ElapsedSeconds:0} s con {mission.PlayersInside}/{mission.PlayersTotal} dentro. Vi moverse a [{others}]. Linternas ajenas vistas: [{string.Join(", ", seenLights)}]. FPS medio {frames / seconds:0}, peor fotograma {worstFrame * 1000f:0} ms");
            done = true;
            quitAt = Time.realtimeSinceStartup + (host ? 8f : 4f);
        }

        private void Play()
        {
            var mission = LabMission.Instance;
            if (mission == null) { Idle(); return; }
            int connected = Players().Count();
            var light = body.GetComponent<PlayerFlashlight>();
            if (!light.IsOn && Time.time > nextUse) { light.RequestToggle(); nextUse = Time.time + 1f; }

            // Reparto: el último busca el fusible; el primero arranca; los demás acompañan.
            bool fetcher = number == Mathf.Min(expectedPlayers, 6);
            bool leader = number == 1;
            Vector3 wait = new Vector3((number - 3.5f) * 0.7f, 0f, 0f);
            switch (mission.Stage)
            {
                case MissionStage.Briefing:
                    if (leader && connected >= expectedPlayers) UseTarget(mission.EntryConsole, new Vector3(2.5f, 0f, -25.7f));
                    else Idle();
                    break;
                case MissionStage.FindFuse:
                    if (fetcher)
                    {
                        var fuse = FindObjectsByType<NetworkPickup>().FirstOrDefault(p => p.IsSpawned && p.Item != null && p.Item.Kind == ItemKind.Objective);
                        if (fuse != null) UseTarget(fuse, fuse.transform.position);
                    }
                    else MoveTo(new Vector3(0f, 0f, 3f) + wait);
                    break;
                case MissionStage.DeliverFuse:
                    if (inventory.CarriesObjective) UseTarget(mission.Generator, new Vector3(10.4f, 0f, 6.6f));
                    else MoveTo(new Vector3(9.5f, 0f, 4.6f) + wait);
                    break;
                case MissionStage.StartGenerator:
                    if (leader && mission.Generator.State == GeneratorState.Off) UseTarget(mission.Generator, new Vector3(10.4f, 0f, 6.6f));
                    else if (!leader) MoveTo(new Vector3(9.5f, 0f, 4.2f) + wait);
                    else Idle();
                    break;
                case MissionStage.ActivateExtraction:
                    if (fetcher) UseTarget(mission.ExtractionConsole, new Vector3(14f, 0f, 24.3f));
                    else MoveTo(new Vector3(11f, 0f, 21f) + wait);
                    break;
                case MissionStage.WaitForElevator:
                    MoveTo(new Vector3(11f, 0f, 21f) + wait);
                    break;
                case MissionStage.Gather:
                    MoveTo(new Vector3(11f, 0f, 27.6f) + new Vector3((number % 3 - 1) * 0.9f, 0f, number > 3 ? 0.4f : -0.4f));
                    break;
            }
        }

        private void Idle() => input.Simulated = default(PlayerInputFrame);

        private void UseTarget(NetworkInteractable target, Vector3 standAt)
        {
            Vector3 aim = target.GetComponentsInChildren<Collider>()[0].bounds.center;
            float distance = target.DistanceFrom(body.transform.position + Vector3.up * NetworkInteractable.PlayerCenterHeight);
            bool near = distance < 1.5f;
            if (!near && !MoveTo(standAt)) return;
            LookAt(aim, 0f, false);
            if (interactor.Target == target && Time.time > nextUse)
            {
                nextUse = Time.time + 1.2f;
                Log($"usa {target.name}: {interactor.Prompt}");
                interactor.TryInteract();
            }
        }

        /// <summary>Avanza hacia el destino. Devuelve true al llegar.</summary>
        private bool MoveTo(Vector3 target)
        {
            Vector3 at = body.transform.position;
            if (Time.time > nextPath || (target - destination).sqrMagnitude > 1f)
            {
                nextPath = Time.time + 2.5f;
                destination = target;
                path = new GridNavigator(LabArea, d => !d.IsLocked).FindPath(at, target, 2.5f);
                if (path == null && Time.time > nextLog)
                {
                    nextLog = Time.time + 5f;
                    Log($"sin camino de {at} a {target}");
                }
            }
            if (path == null) { Idle(); return false; }

            while (path.Count > 1 && Flat(path[0].point - at) < 0.45f) path.RemoveAt(0);
            if (path.Count == 1 && Flat(path[0].point - at) < 0.25f) { Idle(); return true; }

            // Puerta cerrada en el camino: mirar y abrir, como haría un jugador.
            foreach (var door in FindObjectsByType<NetworkDoor>())
            {
                if (door.IsOpen || door.IsLocked || Flat(door.DoorwayCenter - at) > 1.7f) continue;
                if (!path.Take(12).Any(p => Flat(p.point - door.DoorwayCenter) < 0.7f)) continue;
                LookAt(door.DoorwayCenter, 0f, false);
                if (interactor.Target == door && Time.time > nextUse)
                {
                    nextUse = Time.time + 1.2f;
                    Log($"abre {door.name}");
                    interactor.TryInteract();
                }
                return false;
            }

            if (Flat(at - stuckAt) > 0.3f) { stuckAt = at; stuckSince = Time.time; }
            bool stuck = Time.time - stuckSince > 1.5f;
            if (stuck && Time.time - stuckSince > 2.2f) { stuckSince = Time.time; nextPath = 0f; }
            var next = path[0];
            bool crouch = path.Take(4).Any(p => p.crouch);
            LookAt(next.point + Vector3.up * (crouch ? 0.9f : 1.5f), stuck ? -0.6f : 1f, !crouch && path.Count > 12, crouch, stuck ? 0.8f : 0f);
            return false;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private void LookAt(Vector3 point, float forward, bool sprint, bool crouch = false, float strafe = 0f)
        {
            Vector3 eye = body.GetComponent<PlayerCameraRig>().PlayerCamera.transform.position;
            Vector3 to = point - eye;
            float yaw = Mathf.DeltaAngle(body.transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            float pitch = -Mathf.Atan2(to.y, Flat(to)) * Mathf.Rad2Deg - motor.AimPitch;
            float max = 360f * Time.deltaTime, sens = motor.Settings.LookSensitivity;
            input.Simulated = new PlayerInputFrame
            {
                Look = new Vector2(Mathf.Clamp(yaw, -max, max), -Mathf.Clamp(pitch, -max, max)) / sens,
                Move = new Vector2(strafe, Mathf.Abs(yaw) < 50f ? forward : 0f),
                SprintHeld = sprint,
                CrouchHeld = crouch,
            };
        }
    }
}
#endif
