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

        public static void ShowLocal(string message)
        {
            if (!string.IsNullOrEmpty(message)) LocalMessage?.Invoke(message);
        }
    }
}
