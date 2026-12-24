using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Roles
{
    /// <summary>Huella de una criatura: por dónde pasó y cuándo.</summary>
    public readonly struct CreatureTrack
    {
        public readonly ulong Creature;
        public readonly Vector3 Position, Heading;
        public readonly double Time;
        public CreatureTrack(ulong creature, Vector3 position, Vector3 heading, double time)
        {
            Creature = creature;
            Position = position;
            Heading = heading;
            Time = time;
        }
    }

    /// <summary>Por dónde han pasado las criaturas hace poco. Lógica pura; solo lo guarda el host y nunca se envía entero.</summary>
    public sealed class CreatureTracks
    {
        private const float FloorHeight = 2.2f;
        private readonly CreatureTrack[] tracks;
        private readonly Dictionary<ulong, Vector3> last = new();
        private int next, count;

        public CreatureTracks(int capacity = 512) => tracks = new CreatureTrack[Mathf.Max(1, capacity)];

        public int Count => count;

        public void Clear()
        {
            next = count = 0;
            last.Clear();
        }

        /// <summary>Deja una huella si se ha movido lo bastante desde la anterior.</summary>
        public void Step(ulong creature, Vector3 position, double time, float spacing)
        {
            if (!last.TryGetValue(creature, out var before)) { last[creature] = position; return; }
            Vector3 moved = position - before;
            if (moved.sqrMagnitude < spacing * spacing) return;
            last[creature] = position;
            if (moved.sqrMagnitude > spacing * spacing * 16f) return; // un salto por un conducto o al aparecer no deja huella
            moved.y = 0f;
            tracks[next] = new CreatureTrack(creature, before, moved.normalized, time);
            next = (next + 1) % tracks.Length;
            count = Mathf.Min(count + 1, tracks.Length);
        }

        /// <summary>La más reciente al alcance, en la misma planta.</summary>
        public bool TryFind(Vector3 feet, float radius, double now, float lifetime, out CreatureTrack found)
        {
            found = default;
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                var t = tracks[i];
                if (now - t.Time > lifetime || (any && t.Time <= found.Time)) continue;
                Vector3 d = t.Position - feet;
                if (Mathf.Abs(d.y) > FloorHeight || d.x * d.x + d.z * d.z > radius * radius) continue;
                found = t;
                any = true;
            }
            return any;
        }

        /// <summary>Las más recientes al alcance, en la misma planta, de la más vieja a la más nueva.</summary>
        public void Collect(Vector3 feet, float radius, double now, float lifetime, int max, List<CreatureTrack> into)
        {
            into.Clear();
            for (int i = 0; i < count; i++)
            {
                var t = tracks[i];
                Vector3 d = t.Position - feet;
                if (now - t.Time > lifetime || Mathf.Abs(d.y) > FloorHeight || d.x * d.x + d.z * d.z > radius * radius) continue;
                into.Add(t);
            }
            into.Sort((a, b) => a.Creature != b.Creature ? a.Creature.CompareTo(b.Creature) : a.Time.CompareTo(b.Time));
            if (into.Count <= max) return;
            var newest = new List<CreatureTrack>(into);
            newest.Sort((a, b) => b.Time.CompareTo(a.Time));
            double oldest = newest[max - 1].Time;
            into.RemoveAll(t => t.Time < oldest);
            if (into.Count > max) into.RemoveRange(0, into.Count - max);
        }

        /// <summary>Hacia dónde iba, dicho desde donde mira el jugador.</summary>
        public static string Direction(Vector3 heading, Vector3 gaze)
        {
            gaze.y = 0f;
            float angle = Vector3.SignedAngle(gaze, heading, Vector3.up);
            return Mathf.Abs(angle) <= 45f ? "hacia delante" : Mathf.Abs(angle) >= 135f ? "hacia tu espalda" : angle > 0f ? "hacia tu derecha" : "hacia tu izquierda";
        }
    }

    /// <summary>Pruebas reunidas de cada criatura: hacen falta dos de sitios distintos para saber cuál es (D-17).</summary>
    public sealed class EvidenceLog
    {
        public enum Result { First, SamePlace, Identified, AlreadyKnown }

        private readonly Dictionary<ulong, Vector3> first = new();
        private readonly HashSet<ulong> known = new();

        public Result Add(ulong creature, Vector3 position, float separation)
        {
            if (known.Contains(creature)) return Result.AlreadyKnown;
            if (!first.TryGetValue(creature, out var where)) { first[creature] = position; return Result.First; }
            if ((position - where).sqrMagnitude < separation * separation) return Result.SamePlace;
            known.Add(creature);
            return Result.Identified;
        }
    }
}
