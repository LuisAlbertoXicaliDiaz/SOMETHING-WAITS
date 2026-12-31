using System.Collections.Generic;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Asigna a cada cliente la plaza libre más baja (0..MaxPlayers-1). Lógica pura.
    /// La plaza determina el punto de aparición y el número de jugador visible.
    /// </summary>
    public sealed class PlayerSlotAllocator
    {
        private readonly int capacity;
        private readonly Dictionary<ulong, int> slotsByClient = new Dictionary<ulong, int>();
        private readonly bool[] used;

        public PlayerSlotAllocator(int capacity = ConnectionRules.MaxPlayers)
        {
            this.capacity = capacity;
            used = new bool[capacity];
        }

        public int Count => slotsByClient.Count;

        /// <param name="wanted">La que tenía quien vuelve; si está cogida, la más baja.</param>
        /// <returns>Plaza asignada, o -1 si no hay plazas.</returns>
        public int Allocate(ulong clientId, int wanted = -1)
        {
            if (slotsByClient.TryGetValue(clientId, out int existing)) return existing;
            if (wanted >= 0 && wanted < capacity && !used[wanted])
            {
                used[wanted] = true;
                slotsByClient[clientId] = wanted;
                return wanted;
            }
            for (int i = 0; i < capacity; i++)
            {
                if (used[i]) continue;
                used[i] = true;
                slotsByClient[clientId] = i;
                return i;
            }
            return -1;
        }

        public bool TryGetSlot(ulong clientId, out int slot) => slotsByClient.TryGetValue(clientId, out slot);

        public void Release(ulong clientId)
        {
            if (!slotsByClient.TryGetValue(clientId, out int slot)) return;
            used[slot] = false;
            slotsByClient.Remove(clientId);
        }

        public void Clear()
        {
            slotsByClient.Clear();
            for (int i = 0; i < capacity; i++) used[i] = false;
        }
    }
}
