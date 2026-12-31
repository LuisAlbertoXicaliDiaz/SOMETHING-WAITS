using System;
using SomethingWaits.Net;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Voz fingida: la prueba dice quién habla.</summary>
    public sealed class FakeVoice : IVoiceLine
    {
        public readonly System.Collections.Generic.Dictionary<string, VoiceBuffer> People = new();
        public VoiceLineState State { get; set; } = VoiceLineState.On;
        public bool Sending { get; set; }
        public bool HearsMe { get; set; }
        public bool MicrophoneFailed { get; set; }
        public string Microphone { get; set; } = string.Empty;
        public System.Collections.Generic.IReadOnlyList<string> Microphones { get; set; } = System.Array.Empty<string>();
        public VoiceBuffer From(string voiceId) => voiceId != null && People.TryGetValue(voiceId, out var b) ? b : null;
        public void Tick(double now) { }
    }

    /// <summary>Salas fingidas sobre la conexión directa: contestan lo que diga la prueba, en el acto o cuando ella quiera.</summary>
    public sealed class FakeRooms : IRooms
    {
        public const string TheCode = "K7RM4X";
        public ushort Port = 7788;
        public RoomError Answer = RoomError.None;
        public bool Silent; // Epic no contesta
        public int Created, Left;
        public string Code { get; private set; }
        public FakeVoice Line = new();
        public IVoiceLine Voice => Line;
        public string VoiceIdOf(NetworkManager network, ulong clientId) => Code != null ? "voz-" + clientId : null;

        /// <summary>Quién es cada conexión, como lo diría Epic; <see cref="Next"/> es quien va a llamar ahora.</summary>
        public readonly System.Collections.Generic.Dictionary<ulong, string> Users = new();
        public string Next;
        public int Returns; // veces que se ha intentado volver
        public string UserOf(NetworkManager network, ulong clientId)
        {
            if (!Users.TryGetValue(clientId, out string user) && Next != null) Users[clientId] = user = Next;
            return user;
        }
        public bool RoomGone { get; set; }
        public string HostId => "anfitrion";
        public void Return(string code, string host, Action<RoomError> done) { Returns++; Join(code, done); }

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
