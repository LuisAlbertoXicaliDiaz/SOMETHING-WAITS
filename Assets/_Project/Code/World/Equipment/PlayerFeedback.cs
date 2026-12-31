using System;

namespace SomethingWaits.World
{
    /// <summary>
    /// Mensajes breves para el jugador local (p. ej. "No tienes baterías"). Los módulos los lanzan
    /// en el equipo del jugador afectado tras la respuesta del host; la UI los muestra.
    /// </summary>
    public enum NoticeTopic : byte { General, Ability, Errand, Team }

    public static class PlayerFeedback
    {
        public static event Action<string> LocalMessage;

        /// <summary>Lo mismo para algo útil o neutro, no un rechazo: la pantalla lo pinta en otro color.</summary>
        public static event Action<string, NoticeTopic, int> LocalInfo;

        /// <param name="which">De qué personaje es la habilidad, si va de eso (PlayerLook).</param>
        public static void ShowInfo(string message, NoticeTopic topic = NoticeTopic.General, int which = 0)
        {
            if (!string.IsNullOrEmpty(message)) LocalInfo?.Invoke(message, topic, which);
        }

        public static void ShowLocal(string message)
        {
            if (!string.IsNullOrEmpty(message)) LocalMessage?.Invoke(message);
        }
    }
}
