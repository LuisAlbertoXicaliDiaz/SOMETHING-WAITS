using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Un estímulo de ruido registrado por el host.</summary>
    public readonly struct Stimulus
    {
        /// <summary>Valor de <see cref="SourceClientId"/> cuando no hay jugador responsable.</summary>
        public const ulong NoSource = ulong.MaxValue;

        public readonly int Sequence;
        public readonly StimulusType Type;
        public readonly float Intensity;
        public readonly Vector3 Position;
        public readonly ulong SourceClientId;
        public readonly double Time;

        public Stimulus(int sequence, StimulusType type, float intensity, Vector3 position, ulong sourceClientId, double time)
        {
            Sequence = sequence;
            Type = type;
            Intensity = intensity;
            Position = position;
            SourceClientId = sourceClientId;
            Time = time;
        }

        public bool HasSource => SourceClientId != NoSource;

        public override string ToString() =>
            $"#{Sequence} {Type} {Intensity:0} en {Position} ({(HasSource ? $"cliente {SourceClientId}" : "sin jugador")}) t={Time:0.00}";
    }
}
