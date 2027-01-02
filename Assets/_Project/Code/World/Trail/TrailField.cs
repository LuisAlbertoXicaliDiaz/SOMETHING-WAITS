using System;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Marca de olor en el suelo. <see cref="Scent"/> distingue rastros entre sí; no identifica a nadie.</summary>
    public readonly struct TrailMark
    {
        public readonly ulong Scent;
        public readonly Vector3 Position;
        public readonly double Time;
        public TrailMark(ulong scent, Vector3 position, double time)
        {
            Scent = scent;
            Position = position;
            Time = time;
        }
    }

    /// <summary>Rastros recientes (registro circular). Lógica pura: se desvanecen con el tiempo.</summary>
    public sealed class TrailField
    {
        private readonly TrailMark[] marks;
        private int next;

        public TrailField(int capacity) => marks = new TrailMark[Mathf.Max(1, capacity)];

        public int Count { get; private set; }

        public void Add(ulong scent, Vector3 position, double time)
        {
            marks[next] = new TrailMark(scent, position, time);
            next = (next + 1) % marks.Length;
            Count = Math.Min(Count + 1, marks.Length);
        }

        /// <summary>Borra las marcas a menos de <paramref name="radius"/> en horizontal y en la misma planta: el vapor se lleva el olor.</summary>
        public void Erase(Vector3 centre, float radius)
        {
            for (int i = 0; i < Count; i++)
            {
                Vector3 d = marks[i].Position - centre;
                if (Mathf.Abs(d.y) < 2.2f && d.x * d.x + d.z * d.z <= radius * radius) marks[i] = new TrailMark(marks[i].Scent, marks[i].Position, double.NegativeInfinity);
            }
        }

        public void Clear()
        {
            Count = 0;
            next = 0;
        }

        /// <summary>
        /// La marca más reciente al alcance del olfato. Con <paramref name="newerThan"/> y <paramref name="scent"/>
        /// se sigue un rastro concreto hacia delante: devuelve la siguiente marca más antigua posible, para no atajar.
        /// </summary>
        public bool TryFind(Vector3 nose, float radius, double now, float lifetime, double newerThan, ulong? scent, out TrailMark found)
        {
            found = default;
            bool any = false;
            for (int i = 0; i < Count; i++)
            {
                var m = marks[i];
                if (now - m.Time > lifetime || m.Time <= newerThan) continue;
                if (scent.HasValue && m.Scent != scent.Value) continue;
                Vector3 d = m.Position - nose;
                if (Mathf.Abs(d.y) > 1.5f || d.x * d.x + d.z * d.z > radius * radius) continue;
                if (any && (scent.HasValue ? m.Time >= found.Time : m.Time <= found.Time)) continue;
                found = m;
                any = true;
            }
            return any;
        }
    }
}
