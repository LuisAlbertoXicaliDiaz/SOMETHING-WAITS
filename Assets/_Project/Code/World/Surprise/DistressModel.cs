using System;
using System.Collections.Generic;

namespace SomethingWaits.World
{
    public enum DistressEvent : byte { None, LineDropped, Sent }

    /// <summary>
    /// Pedir auxilio. C# puro: orientar la antena, transmitir y levantar la línea cuando se cae. Lo ya enviado nunca se pierde.
    /// </summary>
    public sealed class DistressModel
    {
        public const int Breakers = 3;
        /// <summary>Recorrido de la antena y cuánto hay que apartarse para no oír nada (grados).</summary>
        public const float Sweep = 180f, Deaf = 70f;
        private const float FirstDrop = 0.15f, LastDrop = 0.88f;

        private readonly List<float> drops = new();
        private readonly List<int> order = new();
        private int dropped;

        public float Target { get; private set; }
        public float Heading { get; private set; }
        public bool IsTransmitting { get; private set; }
        public bool IsSent { get; private set; }
        public float Sent { get; private set; }
        public float Seconds { get; private set; } = 1f;
        /// <summary>Interruptor que ha saltado, o −1.</summary>
        public int Tripped { get; private set; } = -1;
        public int TimesDropped { get; private set; }

        public void Deal(int seed, float seconds, int lineDrops)
        {
            var rng = new Random(seed ^ 0x61D3);
            Seconds = Math.Max(1f, seconds);
            Target = 15f + (float)rng.NextDouble() * (Sweep - 30f);
            // Empieza lejos: siempre hay que buscarla.
            Heading = Target > Sweep * 0.5f ? (float)rng.NextDouble() * (Target - Deaf) * 0.5f : Sweep - (float)rng.NextDouble() * (Sweep - Target - Deaf) * 0.5f;
            Heading = Clamp(Heading);
            drops.Clear();
            order.Clear();
            int last = -1;
            for (int i = 0; i < lineDrops; i++)
            {
                // Una por tramo, para que no caigan dos seguidas.
                float span = (LastDrop - FirstDrop) / lineDrops;
                drops.Add((FirstDrop + span * (i + 0.15f + 0.7f * (float)rng.NextDouble())) * Seconds);
                int next = rng.Next(last < 0 ? Breakers : Breakers - 1);
                if (last >= 0 && next >= last) next++;
                order.Add(last = next);
            }
            Sent = 0f;
            dropped = TimesDropped = 0;
            Tripped = -1;
            IsTransmitting = IsSent = false;
        }

        /// <summary>1 = limpia, 0 = solo ruido.</summary>
        public static float Signal(float heading, float target, float tolerance)
        {
            float off = Math.Max(0f, Math.Abs(heading - target) - tolerance);
            return Math.Max(0f, 1f - off / Deaf);
        }

        public bool IsAligned(float tolerance) => Math.Abs(Heading - Target) <= tolerance;

        /// <summary>Falso si ya no se mueve más o si está transmitiendo.</summary>
        public bool Turn(float degrees)
        {
            if (IsTransmitting || IsSent) return false;
            float to = Clamp(Heading + degrees);
            if (to == Heading) return false;
            Heading = to;
            return true;
        }

        public bool Begin(float tolerance)
        {
            if (IsTransmitting || IsSent || !IsAligned(tolerance)) return false;
            return IsTransmitting = true;
        }

        /// <param name="alone">Un solo jugador en pie: se cae una vez menos.</param>
        public DistressEvent Tick(float dt, bool alone)
        {
            if (!IsTransmitting || IsSent || Tripped >= 0) return DistressEvent.None;
            Sent = Math.Min(Seconds, Sent + dt);
            if (dropped < drops.Count && Sent >= drops[dropped])
            {
                int which = order[dropped++];
                if (TimesDropped < (alone ? drops.Count - 1 : drops.Count))
                {
                    TimesDropped++;
                    Tripped = which;
                    return DistressEvent.LineDropped;
                }
            }
            if (Sent < Seconds) return DistressEvent.None;
            IsSent = true;
            IsTransmitting = false;
            return DistressEvent.Sent;
        }

        /// <summary>Sube el que ha saltado. Falso si no era ese.</summary>
        public bool Reset(int breaker)
        {
            if (Tripped < 0 || breaker != Tripped) return false;
            Tripped = -1;
            return true;
        }

        public void ForceSent()
        {
            Heading = Target;
            Sent = Seconds;
            Tripped = -1;
            IsTransmitting = false;
            IsSent = true;
        }

        private static float Clamp(float h) => Math.Max(0f, Math.Min(Sweep, h));

        public static string Describe(IReadOnlyList<MissionPieceId> missing, IReadOnlyList<MissionPieceId> unmounted, bool aligned, bool transmitting, bool tripped, float share)
        {
            const string what = "Pide auxilio · ";
            if (missing.Count > 0) return what + "Falta encontrar " + Names(missing) + ".";
            if (unmounted.Count > 0) return what + "Falta montar en la radio " + Names(unmounted) + ".";
            if (tripped) return what + "La línea se ha caído: sube el interruptor que ha saltado.";
            if (transmitting) return what + $"Transmitiendo, {(int)Math.Floor(share * 100f)} %.";
            return what + (aligned ? "Señal limpia: transmite." : "Orienta la antena hasta limpiar la señal.");
        }

        private static string Names(IReadOnlyList<MissionPieceId> pieces)
        {
            var names = new List<string>(pieces.Count);
            foreach (var p in pieces) names.Add(SurpriseRules.TheNameOf(p));
            return SurpriseRules.Join(names);
        }
    }
}
