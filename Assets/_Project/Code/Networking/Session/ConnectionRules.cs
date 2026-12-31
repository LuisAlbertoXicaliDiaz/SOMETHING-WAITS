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
        /// <param name="returning">Ya estaba en la partida y se cayó hace menos de 60 s (T-21).</param>
        public static ApprovalResult Evaluate(int connectedPlayers, SessionPhase phase, bool isHostSelf, bool sameVersion = true, bool returning = false)
        {
            if (isHostSelf) return new ApprovalResult(true, null);
            if (!sameVersion) return new ApprovalResult(false, ReasonVersion);
            if (phase == SessionPhase.InMatch && !returning) return new ApprovalResult(false, ReasonInMatch);
            if (connectedPlayers >= MaxPlayers) return new ApprovalResult(false, ReasonFull);
            return new ApprovalResult(true, null);
        }

        /// <summary>Lo que dice Netcode cuando el anfitrión cierra la partida.</summary>
        private const string Goodbye = "shutting down";

        /// <summary>Qué error de sala corresponde al motivo que dio la red: uno nuestro, la despedida del anfitrión o, sin ninguno de los dos, un corte.</summary>
        public static RoomError ErrorOf(string reason) => reason switch
        {
            ReasonFull => RoomError.Full,
            ReasonInMatch => RoomError.InMatch,
            ReasonVersion => RoomError.OtherVersion,
            _ => reason != null && reason.Contains(Goodbye) ? RoomError.HostLeft : RoomError.Lost,
        };
    }
}
