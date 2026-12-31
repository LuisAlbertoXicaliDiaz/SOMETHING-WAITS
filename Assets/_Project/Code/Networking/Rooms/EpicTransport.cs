using System;
using System.Collections;
using System.Collections.Generic;
using Epic.OnlineServices;
using Epic.OnlineServices.P2P;
using PlayEveryWare.EpicOnlineServices;
using Peer = SomethingWaits.Net.PeerBook<Epic.OnlineServices.ProductUserId>.Peer;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Net
{
    /// <summary>Transporte de Netcode sobre la conexión entre jugadores de Epic. El anfitrión se identifica por su usuario, no por su IP.</summary>
    public sealed class EpicTransport : NetworkTransport
    {
        private const byte Ordered = 0, Hello = 1, Loose = 2;
        private const int GreetingSize = 9;
        private const float CloseDelay = 0.5f; // para que llegue el motivo del rechazo antes de cortar

        /// <summary>Usuario del anfitrión. Hay que ponerlo antes de StartClient.</summary>
        public ProductUserId Host;
        /// <summary>Pasar siempre por los servidores de Epic: nadie ve la IP de los demás, con algo más de retraso.</summary>
        public bool HideAddresses = true;

        private readonly PeerBook<ProductUserId> peers = new PeerBook<ProductUserId>();
        private readonly Queue<(NetworkEvent, ulong)> events = new Queue<(NetworkEvent, ulong)>();
        private readonly List<Peer> closing = new List<Peer>();
        private readonly byte[] packet = new byte[P2PInterface.MAX_PACKET_SIZE];
        private P2PInterface p2p;
        private ProductUserId me;
        private bool server;
        private static int opened; // para que la despedida de una partida no corte la siguiente
        private ulong onRequest, onOpen, onClosed;

        public override ulong ServerClientId => 0;
        /// <summary>Quién está al otro lado de una conexión, o null.</summary>
        public ProductUserId UserOf(ulong transportId) => peers.TryGet(transportId, out var peer) ? peer.User : null;
        public override void Initialize(NetworkManager networkManager = null) { }
        public override ulong GetCurrentRtt(ulong clientId) => 0; // Epic no lo da

        public override bool StartServer() => Open(true);

        public override bool StartClient()
        {
            if (Host == null || !Host.IsValid() || !Open(false)) return false;
            var peer = peers.Add(Host, ServerClientId);
            Accept(peer.User);
            return Push(peer, Hello, PacketReliability.ReliableOrdered, new ArraySegment<byte>(Greeting())); // la conexión empieza con el primer paquete
        }

        private bool Open(bool asServer)
        {
            Close();
            me = EOSManager.Instance.GetProductUserId();
            p2p = EOSManager.Instance.GetEOSP2PInterface();
            if (p2p == null || me == null || !me.IsValid()) { p2p = null; return false; }
            server = asServer;
            opened++;

            var relay = new SetRelayControlOptions { RelayControl = HideAddresses ? RelayControl.ForceRelays : RelayControl.AllowRelays };
            Warn(p2p.SetRelayControl(ref relay), "SetRelayControl");
            var queue = new SetPacketQueueSizeOptions { IncomingPacketQueueMaxSizeBytes = 32 << 20, OutgoingPacketQueueMaxSizeBytes = 32 << 20 };
            Warn(p2p.SetPacketQueueSize(ref queue), "SetPacketQueueSize");

            if (server)
            {
                var request = new AddNotifyPeerConnectionRequestOptions { LocalUserId = me, SocketId = Socket };
                onRequest = p2p.AddNotifyPeerConnectionRequest(ref request, null, (ref OnIncomingConnectionRequestInfo info) => Accept(info.RemoteUserId));
            }
            var open = new AddNotifyPeerConnectionEstablishedOptions { LocalUserId = me, SocketId = Socket };
            onOpen = p2p.AddNotifyPeerConnectionEstablished(ref open, null, (ref OnPeerConnectionEstablishedInfo info) =>
            {
                if (info.ConnectionType != ConnectionEstablishedType.NewConnection) return; // una reconexión sigue siendo el mismo jugador
                if (server) Arrived(peers.Opened(info.RemoteUserId, out var old), old);
                else if (peers.TryGet(info.RemoteUserId, out var peer)) events.Enqueue((NetworkEvent.Connect, peer.Id));
            });
            var closed = new AddNotifyPeerConnectionClosedOptions { LocalUserId = me, SocketId = Socket };
            onClosed = p2p.AddNotifyPeerConnectionClosed(ref closed, null, (ref OnRemoteConnectionClosedInfo info) =>
            {
                Debug.Log($"[Epic] Conexión cerrada: {info.Reason}"); // separa «se fue» de «se cortó»
                if (peers.TryGet(info.RemoteUserId, out var peer)) { Forget(peer); events.Enqueue((NetworkEvent.Disconnect, peer.Id)); }
            });
            return true;
        }

        public override void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery delivery)
        {
            if (p2p == null || !peers.TryGet(clientId, out var peer)) return;
            if (delivery == NetworkDelivery.Unreliable && payload.Count < P2PInterface.MAX_PACKET_SIZE)
            {
                Push(peer, Loose, PacketReliability.UnreliableUnordered, payload);
                return;
            }
            // Lo demás va fiable y en orden: así los trozos no necesitan número.
            foreach (var part in Fragments.Split(payload, P2PInterface.MAX_PACKET_SIZE))
                if (!Push(peer, Ordered, PacketReliability.ReliableOrdered, part))
                {
                    // Un hueco en el canal ordenado estropearía todo lo que venga después.
                    Cut(peer);
                    events.Enqueue((NetworkEvent.Disconnect, peer.Id));
                    return;
                }
        }

        public override NetworkEvent PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime)
        {
            clientId = 0;
            payload = default;
            receiveTime = Time.realtimeSinceStartup;
            if (p2p == null) return NetworkEvent.Nothing;
            for (int i = closing.Count - 1; i >= 0; i--) if (receiveTime >= closing[i].CloseAt) Cut(closing[i]);

            if (events.Count > 0)
            {
                NetworkEvent kind;
                (kind, clientId) = events.Dequeue();
                return kind;
            }
            // Se vacía la cola hasta tener un mensaje entero: un trozo suelto no puede esperar al fotograma siguiente.
            var options = new ReceivePacketOptions { LocalUserId = me, MaxDataSizeBytes = (uint)packet.Length };
            while (true)
            {
                ProductUserId from = null;
                SocketId socket = default;
                if (p2p.ReceivePacket(ref options, ref from, ref socket, out byte channel, new ArraySegment<byte>(packet), out uint size) != Result.Success) return NetworkEvent.Nothing;
                if (channel == Hello)
                {
                    if (server && size == GreetingSize) Arrived(peers.Greeted(from, BitConverter.ToInt64(packet, 1), out var old), old);
                    if (events.Count == 0) continue;
                    NetworkEvent kind;
                    (kind, clientId) = events.Dequeue();
                    return kind;
                }
                if (!peers.TryGet(from, out var peer)) continue;
                clientId = peer.Id;
                if (channel == Loose)
                {
                    var copy = new byte[size];
                    Buffer.BlockCopy(packet, 0, copy, 0, (int)size);
                    payload = new ArraySegment<byte>(copy);
                    return NetworkEvent.Data;
                }
                if (peer.Joiner.Add(packet, (int)size, out payload)) return NetworkEvent.Data;
            }
        }

        public override void DisconnectRemoteClient(ulong clientId)
        {
            if (!peers.TryGet(clientId, out var peer) || closing.Contains(peer)) return;
            peer.CloseAt = Time.realtimeSinceStartup + CloseDelay;
            closing.Add(peer);
        }

        public override void DisconnectLocalClient()
        {
            if (peers.TryGet(ServerClientId, out var peer)) Cut(peer);
        }

        /// <summary>El anfitrión se despide antes de cortar: sin ese aviso, los demás creerían que se les ha ido internet e intentarían volver.</summary>
        public override void Shutdown()
        {
            if (server && p2p != null && closing.Count > 0)
            {
                var manager = FindAnyObjectByType<EOSManager>(); // sigue vivo cuando se recarga la escena
                if (manager != null)
                {
                    var last = new List<Peer>(closing);
                    foreach (var peer in last) Forget(peer);
                    manager.StartCoroutine(CutLater(p2p, me, last, opened));
                }
            }
            Close();
        }

        private static IEnumerator CutLater(P2PInterface wire, ProductUserId user, List<Peer> last, int during)
        {
            yield return new WaitForSecondsRealtime(CloseDelay);
            if (during != opened) yield break; // ya hay otra partida: cortar ahora echaría a quien acaba de entrar
            foreach (var peer in last)
            {
                var options = new CloseConnectionOptions { LocalUserId = user, RemoteUserId = peer.User, SocketId = Socket };
                wire.CloseConnection(ref options);
            }
        }

        private void Close()
        {
            if (p2p != null)
            {
                foreach (var peer in new List<Peer>(peers.All)) Cut(peer);
                if (onRequest != 0) p2p.RemoveNotifyPeerConnectionRequest(onRequest);
                if (onOpen != 0) p2p.RemoveNotifyPeerConnectionEstablished(onOpen);
                if (onClosed != 0) p2p.RemoveNotifyPeerConnectionClosed(onClosed);
            }
            onRequest = onOpen = onClosed = 0;
            p2p = null;
            peers.Clear(); events.Clear(); closing.Clear();
        }

        private static SocketId Socket => new SocketId { SocketName = "SomethingWaits" };

        /// <summary>Un número distinto en cada partida: así el anfitrión nota que alguien vuelve aunque aún no sepa que se había caído.</summary>
        private static byte[] Greeting()
        {
            var hello = new byte[GreetingSize];
            hello[0] = 1;
            Buffer.BlockCopy(Guid.NewGuid().ToByteArray(), 0, hello, 1, 8);
            return hello;
        }

        private void Arrived(Peer fresh, Peer old)
        {
            if (old != null)
            {
                closing.Remove(old);
                events.Enqueue((NetworkEvent.Disconnect, old.Id));
            }
            if (fresh != null) events.Enqueue((NetworkEvent.Connect, fresh.Id));
        }

        private void Forget(Peer peer) { peers.Remove(peer); closing.Remove(peer); }

        private void Cut(Peer peer)
        {
            var options = new CloseConnectionOptions { LocalUserId = me, RemoteUserId = peer.User, SocketId = Socket };
            p2p.CloseConnection(ref options);
            Forget(peer);
        }

        private void Accept(ProductUserId user)
        {
            var options = new AcceptConnectionOptions { LocalUserId = me, RemoteUserId = user, SocketId = Socket };
            Warn(p2p.AcceptConnection(ref options), "AcceptConnection");
        }

        private bool Push(Peer peer, byte channel, PacketReliability reliability, ArraySegment<byte> data)
        {
            var options = new SendPacketOptions { LocalUserId = me, RemoteUserId = peer.User, SocketId = Socket, Channel = channel, Reliability = reliability, AllowDelayedDelivery = true, Data = data };
            return Warn(p2p.SendPacket(ref options), "SendPacket");
        }

        private static bool Warn(Result result, string what)
        {
            if (result == Result.Success) return true;
            Debug.LogWarning($"[Epic] {what}: {result}");
            return false;
        }
    }
}
