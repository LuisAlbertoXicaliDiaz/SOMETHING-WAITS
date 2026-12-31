using System;

namespace SomethingWaits.Net
{
    /// <summary>Por qué no se ha podido crear una sala o entrar en ella.</summary>
    public enum RoomError { None, NotFound, Full, InMatch, OtherVersion, NoService, NoKeys, NoLibrary, HostLeft, Unknown }

    /// <summary>
    /// El servicio que guarda las salas. En el juego es Epic (<see cref="EpicRooms"/>); en las pruebas, una sala fingida.
    /// Cada petición responde una sola vez, en el hilo principal.
    /// </summary>
    public interface IRooms
    {
        /// <summary>Código de la sala en la que se está, o null.</summary>
        string Code { get; }
        void SignIn(Action<RoomError> done);
        void Create(Action<RoomError> done);
        /// <summary>Entra en la sala. Tras un éxito, <see cref="Connect"/> ya sabe a quién conectarse.</summary>
        void Join(string code, Action<RoomError> done);
        void Leave();
        /// <summary>Pone el transporte de la sala en la red. Se llama justo antes de arrancar como anfitrión o como invitado.</summary>
        bool Connect(Unity.Netcode.NetworkManager network, bool host);
        /// <summary>La voz de la sala, o null si estas salas no tienen.</summary>
        IVoiceLine Voice => null;
        /// <summary>Solo host: con qué nombre conoce la voz a ese jugador, o null.</summary>
        string VoiceIdOf(Unity.Netcode.NetworkManager network, ulong clientId) => null;
    }
}
