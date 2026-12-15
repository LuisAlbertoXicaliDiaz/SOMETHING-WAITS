using System.Collections.Generic;

namespace SomethingWaits.World
{
    /// <summary>Votación unánime para omitir: cada jugador pone o quita su voto. Lógica pura; la aplica el host.</summary>
    public sealed class SkipVote
    {
        private readonly HashSet<ulong> votes = new();

        public int Count => votes.Count;
        public bool Has(ulong player) => votes.Contains(player);
        public void Clear() => votes.Clear();

        /// <summary>Pone el voto o lo retira. Devuelve si ha quedado puesto.</summary>
        public bool Toggle(ulong player)
        {
            if (votes.Remove(player)) return false;
            votes.Add(player);
            return true;
        }

        /// <summary>Quien se va no bloquea ni cuenta.</summary>
        public void KeepOnly(IReadOnlyCollection<ulong> connected) => votes.RemoveWhere(v => !Contains(connected, v));

        public bool IsUnanimous(int players) => players > 0 && votes.Count >= players;

        private static bool Contains(IReadOnlyCollection<ulong> all, ulong id)
        {
            foreach (ulong other in all) if (other == id) return true;
            return false;
        }
    }
}
