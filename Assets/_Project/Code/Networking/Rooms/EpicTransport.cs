using System;
using System.Collections.Generic;
using Epic.OnlineServices;
using Epic.OnlineServices.P2P;
using PlayEveryWare.EpicOnlineServices;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Net
{
    /// <summary>Transporte de Netcode sobre la conexión entre jugadores de Epic. El anfitrión se identifica por su usuario, no por su IP.</summary>
    public sealed class EpicTransport : NetworkTransport
    {
        private const byte Ordered = 0, Hello = 1, Loose = 2;
        private const float CloseDelay = 0.5f; // para que llegue el motivo del rechazo antes de cortar

        /// <summary>Usuario del anfitrión. Hay que ponerlo antes de StartClient.</summary>
        public ProductUserId Host;
        /// <summary>Pasar siempre por los servidores de Epic: nadie ve la IP de los demás, con algo más de retraso.</summary>
        public bool HideAddresses = true;

        private sealed class Peer { public ulong Id; public ProductUserId User; public readonly Fragments.Joiner Joiner = new Fragments.Joiner(); public float CloseAt; }

        private readonly Dictionary<ulong, Peer> byId = new Dictionary<ulong, Peer>();
        private readonly Dictionary<ProductUserId, Peer> byUser = new Dictionary<ProductUserId, Peer>();
        private readonly Queue<(NetworkEvent, ulong)> events = new Queue<(NetworkEvent, ulong)>();
        private readonly List<Peer> closing = new List<Peer>();
        private readonly byte[] packet = new byte[P2PInterface.MAX_PACKET_SIZE];
        private P2PInterface p2p;
        private ProductUserId me;
        private bool server;
        private ulong nextId, onRequest, onOpen, onClosed;

        public override ulong ServerClientId => 0;
        /// <summary>Quién está al otro lado de una conexión, o null.</summary>
        public ProductUserId UserOf(ulong transportId) => byId.TryGetValue(transportId, out var peer) ? peer.User : null;
        public override void Initialize(NetworkManager networkManager = null) { }
        public override ulong GetCurrentRtt(ulong clientId) => 0; // Epic no lo da

        public override bool StartServer() => Open(true);

        public override bool StartClient()
        {
            if (Host == null || !Host.IsValid() || !Open(false)) return false;
            var peer = Add(Host, ServerClientId);
            Accept(peer.User);
            return Push(peer, Hello, PacketReliability.ReliableOrdered, new ArraySegment<byte>(new byte[] { 1 })); // la conexión empieza con el primer paquete
        }

        private bool Open(bool asServer)
        {
            Close();
            me = EOSManager.Instance.GetProductUserId();
            p2p = EOSManager.Instance.GetEOSP2PInterface();
            if (p2p == null || me == null || !me.IsValid()) { p2p = null; return false; }
            server = asServer;
            nextId = 1;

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
                if (server && !byUser.ContainsKey(info.RemoteUserId)) Add(info.RemoteUserId, nextId++);
                if (byUser.TryGetValue(info.RemoteUserId, out var peer)) events.Enqueue((NetworkEvent.Connect, peer.Id));
            });
            var closed = new AddNotifyPeerConnectionClosedOptions { LocalUserId = me, SocketId = Socket };
            onClosed = p2p.AddNotifyPeerConnectionClosed(ref closed, null, (ref OnRemoteConnectionClosedInfo info) =>
            {
                if (byUser.TryGetValue(info.RemoteUserId, out var peer)) { Forget(peer); events.Enqueue((NetworkEvent.Disconnect, peer.Id)); }
            });
            return true;
        }

        public override void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery delivery)
        {
            if (p2p == null || !byId.TryGetValue(clientId, out var peer)) return;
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
                if (channel == Hello || !byUser.TryGetValue(from, out var peer)) continue;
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
            if (!byId.TryGetValue(clientId, out var peer) || closing.Contains(peer)) return;
            peer.CloseAt = Time.realtimeSinceStartup + CloseDelay;
            closing.Add(peer);
        }

        public override void DisconnectLocalClient()
        {
            if (byId.TryGetValue(ServerClientId, out var peer)) Cut(peer);
        }

        public override void Shutdown() => Close();

        private void Close()
        {
            if (p2p != null)
            {
                foreach (var peer in new List<Peer>(byId.Values)) Cut(peer);
                if (onRequest != 0) p2p.RemoveNotifyPeerConnectionRequest(onRequest);
                if (onOpen != 0) p2p.RemoveNotifyPeerConnectionEstablished(onOpen);
                if (onClosed != 0) p2p.RemoveNotifyPeerConnectionClosed(onClosed);
            }
            onRequest = onOpen = onClosed = 0;
            p2p = null;
            byId.Clear(); byUser.Clear(); events.Clear(); closing.Clear();
        }

        private static SocketId Socket => new SocketId { SocketName = "SomethingWaits" };

        private Peer Add(ProductUserId user, ulong id)
        {
            var peer = new Peer { Id = id, User = user };
            byId[id] = peer;
            byUser[user] = peer;
            return peer;
        }

        private void Forget(Peer peer) { byId.Remove(peer.Id); byUser.Remove(peer.User); closing.Remove(peer); }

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
