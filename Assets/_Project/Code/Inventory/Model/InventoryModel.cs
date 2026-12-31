using System;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Inventario por huecos, sin Unity. Cada hueco guarda el id de un objeto (0 = vacío).
    /// La capacidad es configurable: por defecto 4; algunos roles tendrán menos (ROLES.md).
    /// </summary>
    public sealed class InventoryModel
    {
        public const int Empty = 0;
        public const int DefaultCapacity = 4;

        private int[] slots;

        public InventoryModel(int capacity = DefaultCapacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            slots = new int[capacity];
        }

        public int Capacity => slots.Length;
        public int this[int slot] => slots[slot];

        public int Count
        {
            get
            {
                int n = 0;
                foreach (int s in slots) if (s != Empty) n++;
                return n;
            }
        }

        public bool IsFull => Count == slots.Length;

        public bool IsValidSlot(int slot) => slot >= 0 && slot < slots.Length;

        public int IndexOf(int itemId)
        {
            if (itemId == Empty) return -1;
            for (int i = 0; i < slots.Length; i++) if (slots[i] == itemId) return i;
            return -1;
        }

        public bool Contains(int itemId) => IndexOf(itemId) >= 0;

        /// <summary>Coloca el objeto en el primer hueco libre. Devuelve el hueco o -1.</summary>
        public int TryAdd(int itemId)
        {
            if (itemId == Empty) return -1;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != Empty) continue;
                slots[i] = itemId;
                return i;
            }
            return -1;
        }

        /// <summary>Pone el objeto en ese hueco, haya lo que haya. Falso si el hueco no existe.</summary>
        public bool TrySetAt(int slot, int itemId)
        {
            if (!IsValidSlot(slot)) return false;
            slots[slot] = itemId;
            return true;
        }

        /// <summary>Vacía el hueco. Devuelve el objeto que había (0 si estaba vacío o no existe).</summary>
        public int TryRemoveAt(int slot)
        {
            if (!IsValidSlot(slot)) return Empty;
            int item = slots[slot];
            slots[slot] = Empty;
            return item;
        }

        /// <summary>Quita una unidad del objeto indicado. Devuelve true si la había.</summary>
        public bool TryConsume(int itemId)
        {
            int i = IndexOf(itemId);
            if (i < 0) return false;
            slots[i] = Empty;
            return true;
        }

        public void Clear() => Array.Clear(slots, 0, slots.Length);

        /// <summary>Cambia el número de huecos conservando los objetos que ya caben.</summary>
        public void Resize(int newCapacity)
        {
            if (newCapacity < 1) throw new ArgumentOutOfRangeException(nameof(newCapacity));
            if (newCapacity == slots.Length) return;
            var next = new int[newCapacity];
            Array.Copy(slots, next, Math.Min(slots.Length, newCapacity));
            slots = next;
        }
    }
}
