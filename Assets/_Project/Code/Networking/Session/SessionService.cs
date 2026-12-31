using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Arranque y cierre de la sesión de red con host autoritativo (ADR-0003).
    /// - Aprobación de conexión: máximo 6 jugadores, sin incorporación tardía (ADR-0005).
    /// - Asigna plaza y punto de aparición a cada jugador.
    /// - Si el host se pierde, el cliente se cierra y vuelve al menú (ADR-0004).
    /// - Reconexión de 60 s (T-21): el host guarda lo que llevaba quien se cae (<see cref="ReturnBook"/>) y el invitado
    ///   reintenta solo (<see cref="ReturnPlan"/>), también después de recargar la escena.
    /// </summary>
    [RequireComponent(typeof(NetworkManager)), DefaultExecutionOrder(-1000)]
    public sealed class SessionService : MonoBehaviour
    {
        public const ushort DefaultPort = 7777;

        [SerializeField] private SpawnPointProvider spawnPoints;

        private NetworkManager network;
        private IRooms rooms;
        private readonly PlayerSlotAllocator slots = new PlayerSlotAllocator();
        private readonly ReturnBook returns = new ReturnBook();
        private readonly System.Collections.Generic.Dictionary<ulong, PlayerRecord> arriving = new System.Collections.Generic.Dictionary<ulong, PlayerRecord>();
        private static ReturnPlan plan; // sobrevive a la recarga de la escena
        /// <summary>Pruebas: adelantar el reloj de los 60 s.</summary>
        internal static Func<double> Clock = () => Time.unscaledTimeAsDouble;
        private bool accepted, leaving, matchOver;
        private RoomError lost; // por qué se cortó, hasta que la red termine de pararse

        public SessionPhase Phase { get; private set; } = SessionPhase.Lobby;
        public string LastDisconnectReason { get; private set; }
        public NetworkManager Network => network;
        /// <summary>Salas con código: crear, buscar y salir (ADR-0010).</summary>
        public RoomFlow Rooms { get; private set; }

        /// <summary>Pruebas: salas fingidas en lugar de las de Epic.</summary>
        internal static System.Func<IRooms> RoomsFactory = () => new EpicRooms();

        /// <summary>Se dispara en el cliente cuando la sesión termina (host perdido, rechazo o salida).</summary>
        public event Action<string> SessionEnded;
        /// <summary>Hay sala y la red ha arrancado: true, como anfitrión.</summary>
        public event Action<bool> RoomStarted;

        /// <summary>Invitado: se ha caído y está intentando volver.</summary>
        public bool IsReturning => plan != null;
        /// <summary>El anfitrión ya lo ha aceptado: solo queda cargar la partida.</summary>
        public bool WasAccepted => accepted;
        /// <summary>Segundos que quedan para volver.</summary>
        public int ReturnSecondsLeft => plan?.SecondsLeft(Clock()) ?? 0;
        /// <summary>Quien dibuja va a recargar la escena: los intentos los hará la sesión nueva.</summary>
        public bool AwaitsReload { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => plan = null;

        private void Awake()
        {
            // Al unirse a una partida en otro mapa, la red carga esa escena, que trae su propia sesión: manda la que ya está conectada.
            var running = NetworkManager.Singleton;
            if (running != null && running.gameObject != gameObject && running.IsListening)
            {
                gameObject.SetActive(false); // antes de que despierten el resto de sus componentes
                Destroy(gameObject);
                return;
            }
            network = GetComponent<NetworkManager>();
            network.NetworkConfig.ConnectionApproval = true;
            network.ConnectionApprovalCallback = OnApproval;
            network.OnClientDisconnectCallback += OnClientDisconnect;
            network.OnClientStopped += OnClientStopped;
            rooms = RoomsFactory();
            Rooms = new RoomFlow(rooms, StartRoom, () => Time.unscaledTimeAsDouble);
        }

        private bool StartRoom(bool host)
        {
            if (!rooms.Connect(network, host) || !Begin(host)) return false;
            RoomStarted?.Invoke(host);
            return true;
        }

        private void Update()
        {
            if (network.IsListening && !network.IsServer && (network.IsApproved || network.IsConnectedClient))
            {
                accepted = true; // cargar el mapa puede tardar más que la paciencia de la sala
                Rooms.Entered();
            }
            Rooms.Tick();
            if (Rooms.State == RoomState.Failed && network.IsListening && !network.ShutdownInProgress) network.Shutdown(); // nadie respondió a tiempo
        }

        private void LateUpdate() => TickReturn(Clock());

        private void TickReturn(double now)
        {
            if (plan == null || AwaitsReload || network.IsServer) return;
            if (network.IsConnectedClient) { plan = null; return; }
            if (accepted) return; // dentro, cargando: el tiempo ya no cuenta
            bool stopped = !network.IsListening && !network.ShutdownInProgress;
            if (plan.Trying && Rooms.State == RoomState.Failed && stopped)
            {
                var end = plan.Failed(Rooms.Error, rooms.RoomGone, now);
                if (end != RoomError.None) { EndReturn(RoomFlow.Explain(end).What); return; }
            }
            if (plan.IsOver(now)) { EndReturn(RoomFlow.Explain(RoomError.TooLate).What); return; }
            if (plan.IsDue(now) && stopped && Rooms.Return(plan.Code, plan.Host, ReturnPlan.Patience)) plan.Tried();
        }

        private void EndReturn(string why)
        {
            plan = null;
            leaving = true;
            LastDisconnectReason = why;
            Rooms.Cancel();
            if (network.IsListening) network.Shutdown(); // avisará al pararse
            else if (!AwaitsReload) SessionEnded?.Invoke(why);
        }

        private void OnDestroy()
        {
            if (network == null) return;
            network.ConnectionApprovalCallback = null;
            network.OnClientDisconnectCallback -= OnClientDisconnect;
            network.OnClientStopped -= OnClientStopped;
            Rooms?.Cancel();
        }

        public bool StartHost(ushort port = DefaultPort)
        {
            UseDirect().SetConnectionData("127.0.0.1", port, "0.0.0.0");
            return Begin(host: true);
        }

        public bool StartClient(string address, ushort port = DefaultPort)
        {
            UseDirect().SetConnectionData(address, port);
            return Begin(host: false);
        }

        /// <summary>Sin sala: nadie de fuera puede entrar.</summary>
        public bool StartAlone()
        {
            UseDirect().SetConnectionData("127.0.0.1", 0, "127.0.0.1");
            return Begin(host: true);
        }

        private bool Begin(bool host)
        {
            LastDisconnectReason = null;
            if (host) plan = null;
            slots.Clear();
            returns.Clear();
            arriving.Clear();
            accepted = leaving = matchOver = false;
            lost = RoomError.None;
            Phase = SessionPhase.Lobby;
            network.NetworkConfig.ConnectionData = Version;
            // Si queda otro gestor parado de una partida anterior, el juego seguiría mirándolo a él: no saldrían las criaturas.
            if (NetworkManager.Singleton != network) network.SetSingleton();
            return host ? network.StartHost() : network.StartClient();
        }

        private static byte[] Version => System.Text.Encoding.UTF8.GetBytes(Application.version);

        /// <summary>Sale de la partida, o deja de intentar volver a ella.</summary>
        public void Leave()
        {
            if (plan != null) { EndReturn("Has dejado de intentar volver."); return; }
            leaving = true;
            if (network.IsListening) network.Shutdown();
        }

        /// <summary>Solo el host cambia la fase. A partir de InMatch se rechazan jugadores nuevos.</summary>
        public void SetPhase(SessionPhase phase)
        {
            if (!network.IsServer) return;
            Phase = phase;
        }

        /// <summary>En todos los equipos: la partida ha terminado. Quien se caiga desde ahora no tiene adónde volver.</summary>
        public void EndMatch()
        {
            matchOver = true;
            returns.Close();
        }

        /// <summary>Solo host: el personaje va a desaparecer. Guarda lo que llevaba por si su dueño vuelve.</summary>
        public void ServerRemember(ulong clientId, GameObject body)
        {
            if (!network.IsServer || network.ShutdownInProgress || clientId == NetworkManager.ServerClientId) return;
            var record = new PlayerRecord();
            foreach (var part in body.GetComponents<IRemembered>()) part.ServerRemember(record);
            returns.Remember(clientId, record);
        }

        /// <summary>Solo host: si es alguien que vuelve, le devuelve lo que llevaba. Dice si lo era.</summary>
        public bool ServerRestore(ulong clientId, GameObject body)
        {
            if (!network.IsServer || !arriving.TryGetValue(clientId, out var record)) return false;
            arriving.Remove(clientId);
            foreach (var part in body.GetComponents<IRemembered>()) part.ServerRestore(record);
            return true;
        }

        /// <summary>Solo host: identidad de voz de un jugador; null sin sala o sin voz.</summary>
        public string VoiceIdOf(ulong clientId) => network.IsServer ? rooms.VoiceIdOf(network, clientId) : null; // a las salas, no a Rooms: el anfitrión aparece antes de que la suya conste abierta

        public bool TryGetSlot(ulong clientId, out int slot) => slots.TryGetSlot(clientId, out slot);

        /// <summary>Conexión directa, sin sala: jugar solo, pruebas y jugadores virtuales.</summary>
        private UnityTransport UseDirect()
        {
            Rooms.Cancel(); // una sala que falló antes no debe apagar esta partida
            var wire = GetComponent<UnityTransport>();
            network.NetworkConfig.NetworkTransport = wire;
            return wire;
        }

        private void OnApproval(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            ulong id = request.ClientNetworkId;
            bool isHostSelf = id == NetworkManager.ServerClientId;
            bool sameVersion = request.Payload != null && Version.AsSpan().SequenceEqual(request.Payload);
            string user = isHostSelf ? null : rooms.UserOf(network, id);
            // Vuelve antes de que notemos que se había caído: la conexión vieja se corta ahora, y con ella se guarda lo que llevaba.
            if (sameVersion && returns.TryFindPresent(user, out ulong old) && old != id) network.DisconnectClient(old, null); // sin motivo: con él, Netcode lo deja para más tarde
            bool returning = returns.TryFindAbsent(user, Clock(), out var record);

            var result = ConnectionRules.Evaluate(slots.Count, Phase, isHostSelf, sameVersion, returning);
            if (!result.Approved)
            {
                response.Approved = false;
                response.Reason = result.Reason;
                return;
            }

            int slot = slots.Allocate(id, returning ? record.Slot : -1);
            if (slot < 0)
            {
                response.Approved = false;
                response.Reason = ConnectionRules.ReasonFull;
                return;
            }
            returns.Enter(id, user);
            if (returning) arriving[id] = record;

            response.Approved = true;
            response.CreatePlayerObject = true;
            if (returning && record.HasPlace)
            {
                response.Position = record.Position;
                response.Rotation = record.Rotation;
            }
            else if (spawnPoints != null && spawnPoints.TryGetSpawnPose(slot, out var pos, out var rot))
            {
                response.Position = pos;
                response.Rotation = rot;
            }
        }

        private void OnClientDisconnect(ulong clientId)
        {
            if (network.IsServer)
            {
                returns.Leave(clientId, slots.TryGetSlot(clientId, out int slot) ? slot : -1, Clock());
                arriving.Remove(clientId);
                slots.Release(clientId);
                return;
            }

            // Cliente: perdimos la conexión con el host o fuimos rechazados.
            if (clientId == network.LocalClientId && !leaving)
            {
                lost = ConnectionRules.ErrorOf(network.DisconnectReason);
                LastDisconnectReason = RoomFlow.Explain(lost).What;
            }
        }

        private void OnClientStopped(bool wasHost)
        {
            slots.Clear();
            returns.Clear();
            Phase = SessionPhase.Lobby;
            bool cut = accepted && !leaving && !matchOver && lost == RoomError.Lost && Rooms.Code != null;
            if (cut) plan = new ReturnPlan(Rooms.Code, rooms.HostId, Clock()); // antes de dejar la sala, que olvida el código
            else if (accepted) plan = null; // nos ha echado o ha cerrado estando ya dentro
            Rooms.Stopped(lost);
            lost = RoomError.None;
            if (plan != null && !cut) return; // un intento que no ha salido: el plan dirá si queda otro
            SessionEnded?.Invoke(LastDisconnectReason);
            accepted = false;
        }
    }
}
