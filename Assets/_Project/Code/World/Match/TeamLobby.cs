using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sala previa: antes de pisar el laboratorio, el equipo se reparte los personajes. Aquí solo está si sigue abierta;
    /// lo decide el host y lo replica LabMission.
    /// </summary>
    public static class TeamLobby
    {
        /// <summary>Las pruebas y los jugadores automáticos la desactivan para entrar directamente.</summary>
        public static bool Enabled { get; set; } = true;
        public static bool IsOpen { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Enabled = true;
            IsOpen = false;
        }

        /// <summary>El primero libre desde <paramref name="wanted"/>, dando la vuelta. <paramref name="taken"/>: un bit por personaje cogido.</summary>
        public static int FirstFree(int wanted, int taken, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int candidate = ((wanted + i) % count + count) % count;
                if ((taken & (1 << candidate)) == 0) return candidate;
            }
            return wanted;
        }
    }
}
