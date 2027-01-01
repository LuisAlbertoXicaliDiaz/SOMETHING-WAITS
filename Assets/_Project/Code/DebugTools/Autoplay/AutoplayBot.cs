#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace SomethingWaits.DebugTools
{
    /// <summary>
    /// Jugador automático para probar partidas reales con varios procesos. Solo en compilaciones de desarrollo y solo
    /// si se pide por línea de comandos:
    ///   SomethingWaits.exe -autoplay host|client -players N [-port 7777] [-shots carpeta] [-seconds s] [-nocreature | -creaturedelay s] [-climb]
    /// Con -room archivo juegan por Epic y no en directo: el host deja ahí el código y los demás lo leen, tras probar antes uno que no existe.
    /// En el mismo PC, a partir de la segunda copia hace falta además -otro.
    /// Se mueve, abre puertas e interactúa con las mismas solicitudes que un jugador humano: no toca el estado.
    /// Termina con código 0 si la misión se completa, 3 si todo el equipo es derribado y 1 si se agota el tiempo.
    /// Con -hands, antes de empezar todos recorren sus huecos y cada equipo anota qué ve en las manos de los demás.
    /// Con -bait nadie busca el fusible ni reanima: van hacia la criatura; perseguidos, el host se queda quieto y los demás huyen.
    /// Con -climb abre la prueba de escalada y anota dónde ve cada equipo el maniquí, para comparar.
    /// </summary>
    public sealed class AutoplayBot : MonoBehaviour
    {
        private static readonly Rect LabArea = new Rect(-21f, -33f, 88f, 96f); // hasta x 67 y z 63: incluye el muelle y el bioterio
        private static readonly Vector3 StairFoot = new Vector3(7.5f, 0f, -22.4f);
        /// <summary>Boca de la escalera del sótano en Bombas, siempre abierta.</summary>
        private static readonly Vector3 BasementStairTop = new Vector3(17.5f, 0f, -8.6f);

        private bool host;
        private int expectedPlayers = 2;
        private ushort port = SessionService.DefaultPort;
        private string shots, room, lastRoom;
        private bool triedWrong;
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
        private bool done, climb, connected, hands, bait, baitFar;
        private float handsFrom, burstUntil, nextBurst;
        private int lastStep = -1;
        private float nextCreatureLog;
        private readonly Dictionary<ulong, string> handSeen = new();
        private CreatureAgent watched;
        private int exitCode, downs, revives;
        private float climbUntil, nextClimbLog;
        private CreatureState lastCreature = (CreatureState)255;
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
            bot.room = Value("-room");
            if (float.TryParse(Value("-seconds"), out float seconds)) bot.timeLimit = seconds;
            bot.climb = args.Contains("-climb");
            bot.hands = args.Contains("-hands");
            bot.bait = args.Contains("-bait");
            if (float.TryParse(Value("-creaturedelay"), out float delay)) CreatureSpawner.DelayOverride = delay;
            CreatureSpawner.ForcedId = Value("-creature");
            CreatureSpawner.Enabled = !args.Contains("-nocreature");
            IntroSequence.Enabled = false;
            TeamLobby.Enabled = false;
            SurpriseMission.Enabled = false;
            Application.runInBackground = true;
        }

        private static void Log(string text) => Debug.Log($"[AUTOPLAY] {text}");

        private void Start()
        {
            startedAt = Time.realtimeSinceStartup;
            if (climb)
            {
                // NetworkManager persiste entre escenas: sin esto habría dos.
                foreach (var nm in FindObjectsByType<Unity.Netcode.NetworkManager>(FindObjectsInactive.Include)) DestroyImmediate(nm.gameObject);
                SceneManager.LoadScene("Prueba_Escalada");
            }
            PlayerVitals.Changed += OnVitals;
        }

        private void OnDestroy() => PlayerVitals.Changed -= OnVitals;

        private void OnVitals(PlayerVitals who, bool down)
        {
            if (down) downs++;
            else revives++;
            Log($"veo a {who.GetComponent<PlayerIdentity>().DisplayName} {(down ? "caer" : "levantarse")} t={Clock} a los {Time.realtimeSinceStartup - startedAt:0.0} s");
            nextShot = Mathf.Min(nextShot, Time.realtimeSinceStartup + 1f);
        }

        private void LateUpdate()
        {
            if (!climb || !connected) return;
            var agent = FindAnyObjectByType<ClimbAgent>();
            if (climbUntil == 0f) climbUntil = Time.realtimeSinceStartup + (host ? 45f : 35f);
            if (Time.realtimeSinceStartup > climbUntil) Application.Quit(0);
            if (agent == null || !agent.IsSpawned || Time.realtimeSinceStartup < nextClimbLog) return;
            nextClimbLog = Time.realtimeSinceStartup + 0.1f;
            Vector3 p = agent.transform.position;
            Debug.Log(FormattableString.Invariant($"[CLIMB] {agent.NetworkManager.ServerTime.Time:0.0000} {p.x:0.0000} {p.y:0.0000} {p.z:0.0000} {agent.SegmentsSent}"));
        }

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
                if (Time.realtimeSinceStartup > quitAt) Application.Quit(exitCode);
                return;
            }
            if (Time.realtimeSinceStartup - startedAt > timeLimit)
            {
                Log($"FALLO tiempo agotado en {LabMission.Instance?.Stage} en {(body != null ? body.transform.position : default)}; vi moverse {string.Join(", ", othersMoved.Select(o => $"cliente {o.Key}: {o.Value:0} m"))}");
                done = true;
                quitAt = 0f;
                Application.Quit(1);
                return;
            }
            if (climb && SceneManager.GetActiveScene().name != "Prueba_Escalada") return;
            if (!Connect()) return;
            connected = true;
            if (climb) { Idle(); return; }
            Observe();
            ObserveHands();
            Burst();
            if (hands && ShowHands()) return;
            Play();
        }

        private bool Connect()
        {
            if (session == null) session = FindAnyObjectByType<SessionService>();
            if (session == null) return false;
            if (room != null)
            {
                string now = $"{session.Rooms.State} {session.Rooms.Error}";
                if (now != lastRoom) Log($"SALA {lastRoom = now} a los {Time.realtimeSinceStartup - startedAt:0.0} s");
            }
            if (!session.Network.IsListening)
            {
                if (room != null) { Room(); return false; }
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
            if (room != null && host) System.IO.File.WriteAllText(room, session.Rooms.Code);
            return true;
        }

        /// <summary>El mismo camino que los botones «Crear sala» y «Entrar».</summary>
        private void Room()
        {
            if (session.Rooms.IsBusy || Time.realtimeSinceStartup < nextJoin) return;
            nextJoin = Time.realtimeSinceStartup + 3f;
            if (host) { session.Rooms.Create(); return; }
            if (!triedWrong) { triedWrong = true; session.Rooms.Join("ZZZZZZ"); return; }
            if (System.IO.File.Exists(room)) session.Rooms.Join(System.IO.File.ReadAllText(room));
        }

        /// <summary>Tiempo común a todos los procesos, para comparar registros.</summary>
        private string Clock => FormattableString.Invariant($"{session.Network.ServerTime.Time:0.000}");

        /// <summary>Lo que se ve en las manos de cada jugador en este equipo, y cuándo avisa y golpea la criatura.</summary>
        private void ObserveHands()
        {
            foreach (var p in Players())
            {
                var bag = p.GetComponent<PlayerInventory>();
                var held = p.GetComponent<HeldItemVisuals>();
                string contents = string.Join(",", Enumerable.Range(0, bag.SlotCount()).Select(i => bag.GetItem(i)));
                string now = $"hueco {bag.SelectedSlot} izquierda {held.ShownId} modelos {held.ActiveModels} linterna {(p.GetComponent<HandRig>().ShowsTorch ? 1 : 0)} lleva [{contents}]";
                if (handSeen.TryGetValue(p.OwnerClientId, out string last) && last == now) continue;
                handSeen[p.OwnerClientId] = now;
                Log($"MANO t={Clock} j{p.PlayerNumber} {(p.IsOwner ? "propia" : "ajena")} {now}");
            }
            var agent = CreatureAgent.All.Count > 0 ? CreatureAgent.All[0] : null;
            if (agent == watched) return;
            watched = agent;
            if (agent != null) agent.Acted += a =>
            {
                if (a is CreatureAction.WindUp or CreatureAction.Strike or CreatureAction.Coil or CreatureAction.Leap) {
                    Log($"GOLPE t={Clock} {a} a {Vector3.Distance(agent.transform.position, body.transform.position):0.00} m");
                    burstUntil = Time.realtimeSinceStartup + 2.5f;
                }
            };
        }

        /// <summary>Cara a cara, cada uno pasa por sus cuatro huecos dos veces. Devuelve true mientras dura.</summary>
        private bool ShowHands()
        {
            if (Players().Count() < expectedPlayers) { Idle(); return true; }
            if (handsFrom == 0f) handsFrom = Time.realtimeSinceStartup + 2f;
            float t = Time.realtimeSinceStartup - handsFrom;
            var other = Players().FirstOrDefault(p => !p.IsOwner);
            if (other != null) LookAt(other.transform.position + Vector3.up * 1.2f, 0f, false);
            if (t < 0f) return true;
            int step = (int)(t / 1.1f);
            if (step >= 8)
            {
                hands = false;
                inventory.Select(0);
                return false;
            }
            inventory.Select((step + number) % inventory.Capacity);
            // A mitad de cada paso, con la mano ya quieta.
            if (shots != null && step != lastStep && t - step * 1.1f > 0.6f)
            {
                lastStep = step;
                System.IO.Directory.CreateDirectory(shots);
                ScreenCapture.CaptureScreenshot($"{shots}/j{number}_manos_{step}.png");
            }
            return true;
        }

        /// <summary>Fotos seguidas desde que la criatura avisa: se ve el golpe en los dos equipos.</summary>
        private void Burst()
        {
            if (shots == null || Time.realtimeSinceStartup > burstUntil || Time.realtimeSinceStartup < nextBurst) return;
            nextBurst = Time.realtimeSinceStartup + 0.2f;
            ScreenCapture.CaptureScreenshot($"{shots}/j{number}_golpe_{Clock}.png");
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
            if (CreatureAgent.All.Count > 0 && CreatureAgent.All[0].State != lastCreature)
            {
                lastCreature = CreatureAgent.All[0].State;
                Log($"criatura: {lastCreature} a {Vector3.Distance(CreatureAgent.All[0].transform.position, body.transform.position):0} m, a los {Time.realtimeSinceStartup - startedAt:0.0} s");
                if (lastCreature is CreatureState.Chase or CreatureState.Alert) nextShot = Mathf.Min(nextShot, Time.realtimeSinceStartup + 0.4f);
            }
            if (host && CreatureAgent.All.Count > 0 && Time.realtimeSinceStartup > nextCreatureLog)
            {
                nextCreatureLog = Time.realtimeSinceStartup + 4f;
                var c = CreatureAgent.All[0];
                var nav = c.GetComponent<NavMeshAgent>();
                Log($"ronda: en {c.transform.position} hacia {c.Brain.Goal}, velocidad {nav.velocity.magnitude:0.0}/{c.Brain.Speed:0.0}, en suelo {nav.isOnNavMesh}, camino {nav.pathStatus}, {c.Brain.Reason}; yo en {body.transform.position}");
            }
            var mission = LabMission.Instance;
            if (mission != null && mission.Stage != lastStage)
            {
                lastStage = mission.Stage;
                Log($"etapa {lastStage} a los {Time.realtimeSinceStartup - startedAt:0.0} s");
                nextPath = 0f;
                nextShot = Mathf.Min(nextShot, Time.realtimeSinceStartup + 0.5f);
                if (MissionModel.IsOver(lastStage)) Finish(mission);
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
            exitCode = mission.Stage == MissionStage.Completed ? 0 : 3;
            Log($"{(exitCode == 0 ? "COMPLETADA" : "DERROTA")} tras {downs} derribos y {revives} reanimaciones, en {mission.ElapsedSeconds:0} s con {mission.PlayersInside}/{mission.PlayersTotal} dentro. Vi moverse a [{others}]. Linternas ajenas vistas: [{string.Join(", ", seenLights)}]. FPS medio {frames / seconds:0}, peor fotograma {worstFrame * 1000f:0} ms");
            done = true;
            quitAt = Time.realtimeSinceStartup + (host ? 8f : 4f);
        }

        private void Play()
        {
            var mission = LabMission.Instance;
            if (mission == null) { Idle(); return; }
            int connected = Players().Count();
            if (body.GetComponent<PlayerVitals>().IsDowned) { Idle(); return; }
            if (!bait && Help()) return;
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
                case MissionStage.FindRedKeycard when room != null: // paseo por la entrada: la prueba es la conexión, no la misión
                    if (MoveTo(new Vector3(baitFar ? 2.4f : -2.4f, 0f, -24f - number))) baitFar = !baitFar;
                    break;
                case MissionStage.FindFuse when bait:
                    var hunter = CreatureAgent.All.Count > 0 ? CreatureAgent.All[0] : null;
                    bool hunted = hunter != null && (hunter.State is CreatureState.Alert or CreatureState.Chase or CreatureState.Attack);
                    if (hunted && leader) Idle();
                    else if (hunter != null && !hunted) MoveTo(hunter.transform.position);
                    else if (MoveTo(new Vector3(0f, 0f, baitFar ? 3f : -9f) + wait)) baitFar = !baitFar;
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
                    if (inventory.CarriesObjective) for (int i = 0; i < inventory.Capacity; i++) if (inventory.Catalog.Get(inventory.GetItem(i))?.Kind == ItemKind.Objective) inventory.Select(i); // como haría una persona: lo lleva en la mano
                    if (inventory.CarriesObjective) UseTarget(mission.Generator, new Vector3(10.4f, 0f, 6.6f));
                    else MoveTo(new Vector3(9.5f, 0f, 4.6f) + wait);
                    break;
                case MissionStage.StartGenerator:
                    if (leader && mission.Generator.State == GeneratorState.Off) UseTarget(mission.Generator, new Vector3(10.4f, 0f, 6.6f));
                    else if (!leader) MoveTo(new Vector3(9.5f, 0f, 4.2f) + wait);
                    else Idle();
                    break;
                case MissionStage.RestoreSystems:
                    // Se reparten los sistemas pendientes por orden de número.
                    var pending = mission.Systems.Where(s => !s.IsActivated).ToArray();
                    if (pending.Length == 0) { Idle(); break; }
                    var system = pending[(number - 1) % pending.Length];
                    UseTarget(system, system.transform.position - system.transform.forward * 1.0f);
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

        /// <summary>Va a por el compañero derribado más cercano y se queda con él hasta levantarlo.</summary>
        private bool Help()
        {
            Vector3 at = body.transform.position;
            var fallen = Players().Select(p => p.GetComponent<PlayerVitals>()).Where(v => !v.IsOwner && v.Life == LifeState.Downed && (!v.IsBeingRevived || v.ReviverId == session.Network.LocalClientId))
                .OrderBy(v => Vector3.Distance(v.transform.position, at)).FirstOrDefault();
            if (fallen == null) return false;
            if (fallen.IsBeingRevived) { Idle(); return true; }
            var revive = fallen.GetComponent<PlayerRevive>();
            Vector3 chest = fallen.transform.position + Vector3.up * 0.3f;
            if (Flat(fallen.transform.position - at) > 1.4f && !MoveTo(fallen.transform.position)) return true;
            LookAt(chest, 0f, false);
            if (interactor.Target == revive && Time.time > nextUse)
            {
                nextUse = Time.time + 1.2f;
                Log(interactor.Prompt);
                interactor.TryInteract();
            }
            return true;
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
                // La cuadrícula es de una sola planta; entre plantas, por las escaleras.
                bool sameFloor = Mathf.Abs(at.y - target.y) < 1.5f;
                GridNavigator Grid() => new GridNavigator(LabArea, d => !d.IsLocked && d.HasPower, at.y > 2f ? 4f : at.y < -2f ? -4f : 0f);
                path = sameFloor ? Grid().FindPath(at, target, 2.5f) : null;
                path ??= WalkablePath(at, target);
                // La esclusa no tiene malla de navegación: primero, al pie de la escalera.
                if (path == null && !sameFloor && at.y is > -2f and < 2f) path = Grid().FindPath(at, target.y < -2f ? BasementStairTop : StairFoot, 1f);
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
                if (door.IsOpen || door.IsLocked || Mathf.Abs(door.transform.position.y - at.y) > 1.5f || Flat(door.DoorwayCenter - at) > 1.7f) continue;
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

        private static List<(Vector3 point, bool crouch)> WalkablePath(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var a, 1.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var b, 2.5f, NavMesh.AllAreas)) return null;
            var found = new NavMeshPath();
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, found) || found.status != NavMeshPathStatus.PathComplete) return null;
            var points = new List<(Vector3, bool)>();
            for (int i = 1; i < found.corners.Length; i++)
            {
                Vector3 s = found.corners[i - 1], e = found.corners[i];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(s, e) / 0.5f));
                for (int k = 1; k <= steps; k++) points.Add((Vector3.Lerp(s, e, k / (float)steps), false));
            }
            return points.Count > 0 ? points : null;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private void LookAt(Vector3 point, float forward, bool sprint, bool crouch = false, float strafe = 0f)
        {
            Vector3 eye = body.GetComponent<PlayerCameraRig>().PlayerCamera.transform.position;
            Vector3 to = point - eye;
            float yaw = Mathf.DeltaAngle(body.transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            float pitch = -Mathf.Atan2(to.y, Flat(to)) * Mathf.Rad2Deg - motor.AimPitch;
            float max = 360f * Time.deltaTime, sens = motor.LookSensitivity;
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
