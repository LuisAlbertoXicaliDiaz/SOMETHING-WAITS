using System;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Solo host: registra qué criaturas han aparecido en la partida y cuál persiguió a alguien por última vez,
    /// para que la cinemática final muestre siempre la criatura real de esa partida (sin acoplar World con Creatures).
    /// </summary>
    public static class EscapeCreatureTracker
    {
        private static string firstSpawned;
        private static string lastChased;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            firstSpawned = null;
            lastChased = null;
        }

        public static void ReportSpawned(string creatureId)
        {
            if (string.IsNullOrEmpty(creatureId) || !TryIndexOf(creatureId, out _)) return; // Dogdi no tiene plano en la cinemática
            if (string.IsNullOrEmpty(firstSpawned)) firstSpawned = creatureId;
        }

        public static void ReportChased(string creatureId)
        {
            if (string.IsNullOrEmpty(creatureId) || !TryIndexOf(creatureId, out _)) return;
            lastChased = creatureId;
            if (string.IsNullOrEmpty(firstSpawned)) firstSpawned = creatureId;
        }

        /// <summary>Última que persiguió a alguien; si no hay dato, la primera que salió; si tampoco, Rastreador (0).</summary>
        public static byte PickCreatureIndex()
        {
            if (!string.IsNullOrEmpty(lastChased) && TryIndexOf(lastChased, out byte chased)) return chased;
            if (!string.IsNullOrEmpty(firstSpawned) && TryIndexOf(firstSpawned, out byte first)) return first;
            return 0;
        }

        public static bool TryIndexOf(string creatureId, out byte index)
        {
            for (int i = 0; i < MatchSetup.Creatures.Length; i++)
            {
                if (string.Equals(MatchSetup.Creatures[i].Id, creatureId, StringComparison.OrdinalIgnoreCase))
                {
                    index = (byte)i;
                    return true;
                }
            }
            index = 0;
            return false;
        }

        public static string IdOf(byte index) =>
            index < MatchSetup.Creatures.Length ? MatchSetup.Creatures[index].Id : MatchSetup.Creatures[0].Id;
    }
}
