using System;

namespace SomethingWaits.World
{
    /// <summary>
    /// Mensajes breves para el jugador local (p. ej. "No tienes baterías"). Los módulos los lanzan
    /// en el equipo del jugador afectado tras la respuesta del host; la UI los muestra.
    /// </summary>
    public static class PlayerFeedback
    {
        public static event Action<string> LocalMessage;

        /// <summary>Lo mismo para algo útil o neutro, no un rechazo: la pantalla lo pinta en otro color.</summary>
        public static event Action<string> LocalInfo;

        public static void ShowInfo(string message)
        {
            if (!string.IsNullOrEmpty(message)) LocalInfo?.Invoke(message);
        }

        public static void ShowLocal(string message)
        {
            if (!string.IsNullOrEmpty(message)) LocalMessage?.Invoke(message);
        }
    }
}
