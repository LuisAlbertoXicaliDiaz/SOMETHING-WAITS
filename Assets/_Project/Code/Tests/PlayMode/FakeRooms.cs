using System;
using SomethingWaits.Net;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Salas fingidas sobre la conexión directa: contestan lo que diga la prueba, en el acto o cuando ella quiera.</summary>
    public sealed class FakeRooms : IRooms
    {
        public const string TheCode = "K7RM4X";
        public ushort Port = 7788;
        public RoomError Answer = RoomError.None;
        public bool Silent; // Epic no contesta
        public int Created, Left;
        public string Code { get; private set; }

        public void SignIn(Action<RoomError> done) { if (!Silent) done(RoomError.None); }
        public void Create(Action<RoomError> done)
        {
            if (Answer == RoomError.None) { Code = TheCode; Created++; }
            done(Answer);
        }
        public void Join(string code, Action<RoomError> done)
        {
            if (Answer == RoomError.None) Code = code;
            done(Answer);
        }
        public void Leave() { if (Code != null) Left++; Code = null; }
        public bool Connect(NetworkManager network, bool host)
        {
            var wire = network.GetComponent<UnityTransport>();
            wire.SetConnectionData("127.0.0.1", Port, "127.0.0.1");
            network.NetworkConfig.NetworkTransport = wire;
            return true;
        }
    }
}
