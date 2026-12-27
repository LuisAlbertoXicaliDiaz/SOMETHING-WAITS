namespace SomethingWaits.Net
{
    public enum SessionPhase
    {
        /// <summary>Lobby: se aceptan jugadores nuevos.</summary>
        Lobby,
        /// <summary>Partida en curso: no se aceptan jugadores nuevos (ADR-0005, T-17).</summary>
        InMatch,
    }

    public readonly struct ApprovalResult
    {
        public readonly bool Approved;
        public readonly string Reason;

        public ApprovalResult(bool approved, string reason)
        {
            Approved = approved;
            Reason = reason;
        }
    }

    /// <summary>Reglas puras de aprobación de conexión.</summary>
    public static class ConnectionRules
    {
        /// <summary>Máximo de jugadores por partida (visión del juego: 1–6).</summary>
        public const int MaxPlayers = 6;

        public const string ReasonFull = "La partida está llena (máximo 6 jugadores).";
        public const string ReasonInMatch = "La partida ya ha comenzado. Solo se puede entrar desde el lobby.";
        public const string ReasonVersion = "Versiones distintas del juego.";

        /// <param name="connectedPlayers">Jugadores ya conectados (sin contar al solicitante).</param>
        /// <param name="isHostSelf">La conexión es la del propio host.</param>
        /// <param name="sameVersion">Lleva la misma versión del juego que el anfitrión.</param>
        public static ApprovalResult Evaluate(int connectedPlayers, SessionPhase phase, bool isHostSelf, bool sameVersion = true)
        {
            if (isHostSelf) return new ApprovalResult(true, null);
            if (!sameVersion) return new ApprovalResult(false, ReasonVersion);
            if (phase == SessionPhase.InMatch) return new ApprovalResult(false, ReasonInMatch);
            if (connectedPlayers >= MaxPlayers) return new ApprovalResult(false, ReasonFull);
            return new ApprovalResult(true, null);
        }

        /// <summary>Qué error de sala corresponde al motivo que dio la red. Lo que no sea nuestro (Netcode habla en inglés) es que el anfitrión ya no está.</summary>
        public static RoomError ErrorOf(string reason) => reason switch
        {
            ReasonFull => RoomError.Full,
            ReasonInMatch => RoomError.InMatch,
            ReasonVersion => RoomError.OtherVersion,
            _ => RoomError.HostLeft,
        };
    }
}
