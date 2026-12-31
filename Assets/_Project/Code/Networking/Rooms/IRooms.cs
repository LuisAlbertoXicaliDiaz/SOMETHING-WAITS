using System;

namespace SomethingWaits.Net
{
    /// <summary>Por qué no se ha podido crear una sala o entrar en ella.</summary>
    public enum RoomError { None, NotFound, Full, InMatch, OtherVersion, NoService, NoKeys, NoLibrary, HostLeft, Unknown, Lost, TooLate }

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
        /// <summary>
        /// Vuelve a una partida de la que se cayó (T-21). Si la sala ya no existe responde igualmente que sí y lo dice en <see cref="RoomGone"/>:
        /// un corte de internet del anfitrión cierra su sala, pero su partida sigue.
        /// </summary>
        void Return(string code, string host, Action<RoomError> done) => Join(code, done);
        bool RoomGone => false;
        /// <summary>Invitado: a quién está conectado, para poder volver a él. Null si no se sabe.</summary>
        string HostId => null;
        /// <summary>Solo host: quién es, comprobado por el servicio, aunque todavía no haya sido aceptado. Null si no se puede asegurar.</summary>
        string UserOf(Unity.Netcode.NetworkManager network, ulong clientId) => null;
        /// <summary>Pone el transporte de la sala en la red. Se llama justo antes de arrancar como anfitrión o como invitado.</summary>
        bool Connect(Unity.Netcode.NetworkManager network, bool host);
        /// <summary>La voz de la sala, o null si estas salas no tienen.</summary>
        IVoiceLine Voice => null;
        /// <summary>Solo host: con qué nombre conoce la voz a ese jugador, o null.</summary>
        string VoiceIdOf(Unity.Netcode.NetworkManager network, ulong clientId) => null;
    }
}
