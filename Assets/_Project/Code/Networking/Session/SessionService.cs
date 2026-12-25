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
        private readonly PlayerSlotAllocator slots = new PlayerSlotAllocator();

        public SessionPhase Phase { get; private set; } = SessionPhase.Lobby;
        public string LastDisconnectReason { get; private set; }
        public NetworkManager Network => network;

        /// <summary>Se dispara en el cliente cuando la sesión termina (host perdido, rechazo o salida).</summary>
        public event Action<string> SessionEnded;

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
        }

        private void OnDestroy()
        {
            if (network == null) return;
            network.ConnectionApprovalCallback = null;
            network.OnClientDisconnectCallback -= OnClientDisconnect;
            network.OnClientStopped -= OnClientStopped;
        }

        public bool StartHost(ushort port = DefaultPort)
        {
            LastDisconnectReason = null;
            slots.Clear();
            Phase = SessionPhase.Lobby;
            Transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            return network.StartHost();
        }

        public bool StartClient(string address, ushort port = DefaultPort)
        {
            LastDisconnectReason = null;
            Transport.SetConnectionData(address, port);
            return network.StartClient();
        }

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

        public bool TryGetSlot(ulong clientId, out int slot) => slots.TryGetSlot(clientId, out slot);

        private UnityTransport Transport => (UnityTransport)network.NetworkConfig.NetworkTransport;

        private void OnApproval(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool isHostSelf = request.ClientNetworkId == NetworkManager.ServerClientId;
            var result = ConnectionRules.Evaluate(slots.Count, Phase, isHostSelf);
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
                LastDisconnectReason = string.IsNullOrEmpty(network.DisconnectReason)
                    ? "Se perdió la conexión con el host. La partida ha terminado."
                    : network.DisconnectReason;
            }
        }

        private void OnClientStopped(bool wasHost)
        {
            slots.Clear();
            Phase = SessionPhase.Lobby;
            SessionEnded?.Invoke(LastDisconnectReason);
        }
    }
}
