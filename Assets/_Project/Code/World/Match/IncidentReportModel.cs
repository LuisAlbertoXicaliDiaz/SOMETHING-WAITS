using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Reglas puras para el conteo del informe de incidente.
    /// </summary>
    public readonly struct IncidentReportRules
    {
        public readonly float LoudNoiseThreshold;
        public readonly float LoudNoiseGroupWindowSeconds;
        public readonly float CloseEncounterRadius;
        public readonly float CloseEncounterExitRadius;
        public readonly float CloseEncounterCooldownSeconds;

        public IncidentReportRules(
            float loudNoiseThreshold,
            float loudNoiseGroupWindowSeconds,
            float closeEncounterRadius,
            float closeEncounterExitRadius,
            float closeEncounterCooldownSeconds)
        {
            LoudNoiseThreshold = Mathf.Max(0f, loudNoiseThreshold);
            LoudNoiseGroupWindowSeconds = Mathf.Max(0f, loudNoiseGroupWindowSeconds);
            CloseEncounterRadius = Mathf.Max(0.1f, closeEncounterRadius);
            CloseEncounterExitRadius = Mathf.Max(CloseEncounterRadius + 0.1f, closeEncounterExitRadius);
            CloseEncounterCooldownSeconds = Mathf.Max(0f, closeEncounterCooldownSeconds);
        }

        public static IncidentReportRules Default => new(20f, 4f, 3f, 4.2f, 4f);
    }

    /// <summary>
    /// Resumen final de la partida. Solo se envía a los clientes al terminar (D-07, D-16).
    /// </summary>
    public struct IncidentReportData : INetworkSerializable, IEquatable<IncidentReportData>
    {
        public float DurationSeconds;
        public int LoudNoises;
        public int Downs;
        public int Revives;
        public int UnseenCloseEncounters;
        public string SampleAnalyzedBy;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            if (serializer.IsWriter && SampleAnalyzedBy == null) SampleAnalyzedBy = string.Empty;
            serializer.SerializeValue(ref DurationSeconds);
            serializer.SerializeValue(ref LoudNoises);
            serializer.SerializeValue(ref Downs);
            serializer.SerializeValue(ref Revives);
            serializer.SerializeValue(ref UnseenCloseEncounters);
            serializer.SerializeValue(ref SampleAnalyzedBy);
        }

        public bool Equals(IncidentReportData other) =>
            Mathf.Approximately(DurationSeconds, other.DurationSeconds)
            && LoudNoises == other.LoudNoises
            && Downs == other.Downs
            && Revives == other.Revives
            && UnseenCloseEncounters == other.UnseenCloseEncounters
            && string.Equals(SampleAnalyzedBy ?? string.Empty, other.SampleAnalyzedBy ?? string.Empty, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is IncidentReportData other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(DurationSeconds, LoudNoises, Downs, Revives, UnseenCloseEncounters, SampleAnalyzedBy ?? string.Empty);
    }

    /// <summary>
    /// Lógica pura que acumula el informe de incidente en el host.
    /// Cada encuentro cercano (&lt; 3 m sin ver a nadie) cuenta una sola vez por episodio, nunca por fotograma.
    /// </summary>
    public sealed class IncidentReportTracker
    {
        private readonly struct PairKey : IEquatable<PairKey>
        {
            public readonly ulong CreatureId;
            public readonly ulong PreyId;

            public PairKey(ulong creatureId, ulong preyId)
            {
                CreatureId = creatureId;
                PreyId = preyId;
            }

            public bool Equals(PairKey other) => CreatureId == other.CreatureId && PreyId == other.PreyId;
            public override bool Equals(object obj) => obj is PairKey other && Equals(other);
            public override int GetHashCode() => HashCode.Combine(CreatureId, PreyId);
        }

        private readonly struct NoiseGroupKey : IEquatable<NoiseGroupKey>
        {
            public readonly StimulusType Type;
            public readonly ulong SourceClientId;

            public NoiseGroupKey(StimulusType type, ulong sourceClientId)
            {
                Type = type;
                SourceClientId = sourceClientId;
            }

            public bool Equals(NoiseGroupKey other) => Type == other.Type && SourceClientId == other.SourceClientId;
            public override bool Equals(object obj) => obj is NoiseGroupKey other && Equals(other);
            public override int GetHashCode() => HashCode.Combine((int)Type, SourceClientId);
        }

        private struct PairState
        {
            public bool Inside;
            public bool SeenThisVisit;
            public bool CountedThisVisit;
            public double CooldownUntil;
        }

        private readonly Dictionary<PairKey, PairState> encounters = new();
        private readonly Dictionary<NoiseGroupKey, double> lastLoudNoiseAt = new();
        private IncidentReportRules rules;

        public float DurationSeconds { get; private set; }
        public int LoudNoises { get; private set; }
        public int Downs { get; private set; }
        public int Revives { get; private set; }
        public int UnseenCloseEncounters { get; private set; }
        public string SampleAnalyzedBy { get; private set; } = string.Empty;

        public IncidentReportTracker(IncidentReportRules? rules = null)
        {
            this.rules = rules ?? IncidentReportRules.Default;
        }

        public void SetRules(IncidentReportRules newRules) => rules = newRules;

        public void Reset()
        {
            DurationSeconds = 0f;
            LoudNoises = 0;
            Downs = 0;
            Revives = 0;
            UnseenCloseEncounters = 0;
            SampleAnalyzedBy = string.Empty;
            encounters.Clear();
            lastLoudNoiseAt.Clear();
        }

        public void TickDuration(float deltaTime)
        {
            if (deltaTime > 0f) DurationSeconds += deltaTime;
        }

        /// <summary>
        /// Cuenta ruidos fuertes provocados por el equipo, excluyendo pasos (Walk, Crouch, Run)
        /// y agrupando repeticiones del mismo tipo y jugador mientras no pasen
        /// <see cref="IncidentReportRules.LoudNoiseGroupWindowSeconds"/> segundos sin repetirse.
        /// </summary>
        public bool RecordStimulus(in Stimulus stimulus)
        {
            if (stimulus.SourceClientId == Stimulus.NoSource) return false;
            if (stimulus.Type is StimulusType.Walk or StimulusType.Crouch or StimulusType.Run) return false;
            if (stimulus.Intensity < rules.LoudNoiseThreshold) return false;

            var key = new NoiseGroupKey(stimulus.Type, stimulus.SourceClientId);
            if (lastLoudNoiseAt.TryGetValue(key, out double lastAt) &&
                stimulus.Time - lastAt < rules.LoudNoiseGroupWindowSeconds)
            {
                lastLoudNoiseAt[key] = stimulus.Time;
                return false;
            }

            lastLoudNoiseAt[key] = stimulus.Time;
            LoudNoises++;
            return true;
        }

        public void RecordDown() => Downs++;
        public void RecordRevive() => Revives++;
        public void RecordSampleAnalyzed(string playerName) => SampleAnalyzedBy = playerName ?? string.Empty;

        /// <summary>
        /// Evalúa si una criatura y un jugador acaban de tener un encuentro cercano sin que la criatura vea a nadie.
        /// Usa histéresis de salida y enfriamiento para contar exactamente una vez por episodio.
        /// Si la criatura vio a alguien en cualquier momento de esa visita, esa visita no puede contar como «sin ser visto».
        /// </summary>
        public bool EvaluateCloseEncounter(
            ulong creatureId,
            ulong preyId,
            float distanceMeters,
            bool creatureSeesAnyone,
            bool preyActive,
            double now)
        {
            var key = new PairKey(creatureId, preyId);
            encounters.TryGetValue(key, out var state);

            if (!preyActive || distanceMeters >= rules.CloseEncounterExitRadius)
            {
                if (state.Inside)
                {
                    state.Inside = false;
                    if (state.CountedThisVisit)
                        state.CooldownUntil = now + rules.CloseEncounterCooldownSeconds;
                    state.SeenThisVisit = false;
                    state.CountedThisVisit = false;
                    encounters[key] = state;
                }
                return false;
            }

            if (distanceMeters < rules.CloseEncounterRadius)
            {
                state.Inside = true;
                if (creatureSeesAnyone)
                {
                    state.SeenThisVisit = true;
                    encounters[key] = state;
                    return false;
                }

                if (!state.SeenThisVisit && !state.CountedThisVisit && now >= state.CooldownUntil)
                {
                    state.CountedThisVisit = true;
                    encounters[key] = state;
                    UnseenCloseEncounters++;
                    return true;
                }

                encounters[key] = state;
            }
            else if (state.Inside && creatureSeesAnyone)
            {
                state.SeenThisVisit = true;
                encounters[key] = state;
            }

            return false;
        }

        public IncidentReportData BuildSnapshot() => new()
        {
            DurationSeconds = DurationSeconds,
            LoudNoises = LoudNoises,
            Downs = Downs,
            Revives = Revives,
            UnseenCloseEncounters = UnseenCloseEncounters,
            SampleAnalyzedBy = SampleAnalyzedBy ?? string.Empty,
        };
    }

    /// <summary>
    /// Señales solo del host para alimentar el informe de incidente sin acoplar World/Missions con Players o Creatures.
    /// Ningún cliente lee ni recibe estas señales durante la partida.
    /// </summary>
    public static class IncidentSignals
    {
        public static event Action ServerDowned;
        public static event Action ServerRevived;
        public static event Action<ulong, Vector3, bool, bool> ServerCreatureSampled;
        public static event Action<string> ServerSampleAnalyzed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            ServerDowned = null;
            ServerRevived = null;
            ServerCreatureSampled = null;
            ServerSampleAnalyzed = null;
        }

        public static void NotifyServerDowned() => ServerDowned?.Invoke();
        public static void NotifyServerRevived() => ServerRevived?.Invoke();
        public static void NotifyServerSampleAnalyzed(string playerName) => ServerSampleAnalyzed?.Invoke(playerName);

        /// <param name="creatureId">Identificador de red (<c>NetworkObjectId</c>) de la criatura en el host.</param>
        /// <param name="position">Posición en mundo.</param>
        /// <param name="seesAnyone">Si los sentidos de la criatura ven actualmente a algún jugador.</param>
        /// <param name="isPresent">Falso si la criatura está dentro de un conducto fuera del espacio jugable.</param>
        public static void NotifyServerCreatureSample(ulong creatureId, Vector3 position, bool seesAnyone, bool isPresent) =>
            ServerCreatureSampled?.Invoke(creatureId, position, seesAnyone, isPresent);
    }
}
