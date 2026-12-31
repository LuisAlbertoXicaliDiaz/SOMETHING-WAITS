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
    /// La reconexión de 60 s (T-21) aún no está implementada.
    /// </summary>
    [RequireComponent(typeof(NetworkManager)), DefaultExecutionOrder(-1000)]
    public sealed class SessionService : MonoBehaviour
    {
        public const ushort DefaultPort = 7777;

        [SerializeField] private SpawnPointProvider spawnPoints;

        private NetworkManager network;
        private IRooms rooms;
        private readonly PlayerSlotAllocator slots = new PlayerSlotAllocator();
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
            if (network.IsConnectedClient && !network.IsServer) Rooms.Entered();
            Rooms.Tick();
            if (Rooms.State == RoomState.Failed && network.IsListening && !network.ShutdownInProgress) network.Shutdown(); // nadie respondió a tiempo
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
            slots.Clear();
            Phase = SessionPhase.Lobby;
            network.NetworkConfig.ConnectionData = Version;
            // Si queda otro gestor parado de una partida anterior, el juego seguiría mirándolo a él: no saldrían las criaturas.
            if (NetworkManager.Singleton != network) network.SetSingleton();
            return host ? network.StartHost() : network.StartClient();
        }

        private static byte[] Version => System.Text.Encoding.UTF8.GetBytes(Application.version);

        public void Leave()
        {
            if (network.IsListening) network.Shutdown();
        }

        /// <summary>Solo el host cambia la fase. A partir de InMatch se rechazan jugadores nuevos.</summary>
        public void SetPhase(SessionPhase phase)
        {
            if (!network.IsServer) return;
            Phase = phase;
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
            bool isHostSelf = request.ClientNetworkId == NetworkManager.ServerClientId;
            var result = ConnectionRules.Evaluate(slots.Count, Phase, isHostSelf, request.Payload != null && Version.AsSpan().SequenceEqual(request.Payload));
            if (!result.Approved)
            {
                response.Approved = false;
                response.Reason = result.Reason;
                return;
            }

            int slot = slots.Allocate(request.ClientNetworkId);
            if (slot < 0)
            {
                response.Approved = false;
                response.Reason = ConnectionRules.ReasonFull;
                return;
            }

            response.Approved = true;
            response.CreatePlayerObject = true;
            if (spawnPoints != null && spawnPoints.TryGetSpawnPose(slot, out var pos, out var rot))
            {
                response.Position = pos;
                response.Rotation = rot;
            }
        }

        private void OnClientDisconnect(ulong clientId)
        {
            if (network.IsServer)
            {
                slots.Release(clientId);
                return;
            }

            // Cliente: perdimos la conexión con el host o fuimos rechazados.
            if (clientId == network.LocalClientId)
            {
                lost = ConnectionRules.ErrorOf(network.DisconnectReason);
                LastDisconnectReason = RoomFlow.Explain(lost).What;
            }
        }

        private void OnClientStopped(bool wasHost)
        {
            slots.Clear();
            Phase = SessionPhase.Lobby;
            Rooms.Stopped(lost);
            lost = RoomError.None;
            SessionEnded?.Invoke(LastDisconnectReason);
        }
    }
}
