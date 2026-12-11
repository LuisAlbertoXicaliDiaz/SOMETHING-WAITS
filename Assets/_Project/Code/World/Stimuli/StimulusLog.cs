using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Registro circular de estímulos (sin Unity salvo Vector3). Conserva los últimos N en orden.
    /// Base para depuración, para reproducir partidas y para las criaturas en fases posteriores.
    /// </summary>
    public sealed class StimulusLog
    {
        private readonly Stimulus[] buffer;
        private int start;
        private int nextSequence = 1;

        public StimulusLog(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            buffer = new Stimulus[capacity];
        }

        public int Capacity => buffer.Length;
        public int Count { get; private set; }
        /// <summary>Total registrado desde el inicio (incluidos los que ya no caben).</summary>
        public int TotalRecorded => nextSequence - 1;

        public Stimulus Add(StimulusType type, float intensity, Vector3 position, ulong source, double time)
        {
            var s = new Stimulus(nextSequence++, type, intensity, position, source, time);
            if (Count < buffer.Length)
            {
                buffer[(start + Count) % buffer.Length] = s;
                Count++;
            }
            else
            {
                buffer[start] = s;
                start = (start + 1) % buffer.Length;
            }
            return s;
        }

        /// <summary>Estímulo i-ésimo del más antiguo (0) al más reciente (Count-1).</summary>
        public Stimulus this[int index]
        {
            get
            {
                if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
                return buffer[(start + index) % buffer.Length];
            }
        }

        public bool TryGetLatest(out Stimulus latest)
        {
            latest = default;
            if (Count == 0) return false;
            latest = this[Count - 1];
            return true;
        }

        /// <summary>Los últimos <paramref name="max"/> estímulos, del más reciente al más antiguo.</summary>
        public List<Stimulus> Latest(int max, List<Stimulus> into = null)
        {
            into ??= new List<Stimulus>();
            into.Clear();
            for (int i = Count - 1; i >= 0 && into.Count < max; i--) into.Add(this[i]);
            return into;
        }

        /// <summary>Estímulos dentro de un radio desde un momento dado (base para reglas de percepción).</summary>
        public List<Stimulus> Query(Vector3 center, float radius, double sinceTime, List<Stimulus> into = null)
        {
            into ??= new List<Stimulus>();
            into.Clear();
            float r2 = radius * radius;
            for (int i = 0; i < Count; i++)
            {
                var s = this[i];
                if (s.Time >= sinceTime && (s.Position - center).sqrMagnitude <= r2) into.Add(s);
            }
            return into;
        }

        public int CountOf(StimulusType type)
        {
            int n = 0;
            for (int i = 0; i < Count; i++) if (this[i].Type == type) n++;
            return n;
        }

        public void Clear()
        {
            start = 0;
            Count = 0;
        }
    }
}
