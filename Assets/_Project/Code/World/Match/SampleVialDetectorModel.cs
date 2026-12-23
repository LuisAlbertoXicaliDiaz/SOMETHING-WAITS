using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Nivel de reacción del líquido del vial. Solo se replica este byte (0, 1 o 2), nunca distancias.</summary>
    public enum VialReactionLevel : byte
    {
        Calm = 0,
        Stirring = 1,
        Agitated = 2,
    }

    /// <summary>Estado del escáner de muestras de Dirección.</summary>
    public enum ScannerState : byte
    {
        Waiting = 0,
        Analyzing = 1,
        Completed = 2,
    }

    /// <summary>
    /// Lógica pura del detector del vial de muestra: convierte la distancia en línea recta a la criatura más cercana
    /// en un nivel (0, 1 o 2) con margen de histéresis y retardo de 1–2 s para no parpadear en el límite.
    /// </summary>
    public sealed class SampleVialDetectorModel
    {
        public VialReactionLevel Level { get; private set; }
        public VialReactionLevel PendingLevel { get; private set; }
        public float PendingElapsed { get; private set; }

        public void Reset()
        {
            Level = VialReactionLevel.Calm;
            PendingLevel = VialReactionLevel.Calm;
            PendingElapsed = 0f;
        }

        /// <summary>Nivel objetivo inmediato con histéresis según el nivel actual (sin retardo temporal).</summary>
        public static VialReactionLevel EvaluateRaw(
            float distanceMeters,
            VialReactionLevel currentLevel,
            float mediumDistance,
            float nearDistance,
            float hysteresisMeters)
        {
            if (float.IsNaN(distanceMeters) || float.IsPositiveInfinity(distanceMeters))
                return VialReactionLevel.Calm;

            float d = Mathf.Max(0f, distanceMeters);
            float h = Mathf.Max(0f, hysteresisMeters);
            float near = Mathf.Max(0.1f, nearDistance);
            float medium = Mathf.Max(near + 0.1f, mediumDistance);

            float nearExit = currentLevel == VialReactionLevel.Agitated ? near + h : near;
            if (d <= nearExit) return VialReactionLevel.Agitated;

            float mediumExit = currentLevel >= VialReactionLevel.Stirring ? medium + h : medium;
            if (d <= mediumExit) return VialReactionLevel.Stirring;

            return VialReactionLevel.Calm;
        }

        public VialReactionLevel Tick(float distanceMeters, MatchDifficulty difficulty, float deltaTime, SampleVialSettings settings)
        {
            var cfg = SampleVialSettings.Or(settings);
            return Tick(
                distanceMeters,
                cfg.MediumDistance(difficulty),
                cfg.NearDistance(difficulty),
                cfg.HysteresisMeters,
                cfg.ChangeDelaySeconds,
                deltaTime);
        }

        public VialReactionLevel Tick(
            float distanceMeters,
            float mediumDistance,
            float nearDistance,
            float hysteresisMeters,
            float changeDelaySeconds,
            float deltaTime)
        {
            var raw = EvaluateRaw(distanceMeters, Level, mediumDistance, nearDistance, hysteresisMeters);
            if (raw == Level)
            {
                PendingLevel = Level;
                PendingElapsed = 0f;
                return Level;
            }

            float dt = Mathf.Max(0f, deltaTime);
            if (raw != PendingLevel)
            {
                PendingLevel = raw;
                PendingElapsed = dt;
            }
            else
            {
                PendingElapsed += dt;
            }

            if (PendingElapsed >= Mathf.Max(0f, changeDelaySeconds))
            {
                Level = PendingLevel;
                PendingElapsed = 0f;
            }

            return Level;
        }
    }

    /// <summary>Lógica pura de tiempos y texto de resultado del análisis del escáner de muestras.</summary>
    public static class ScannerAnalysisModel
    {
        public const string ResultTitle = "MUESTRA 07 · ANÁLISIS COMPLETO";

        public static float ComputeProgress(double now, double startedAt, double endsAt)
        {
            double span = endsAt - startedAt;
            if (span <= 0.0001d) return now >= endsAt ? 1f : 0f;
            return Mathf.Clamp01((float)((now - startedAt) / span));
        }

        public static bool IsComplete(double now, double endsAt) => endsAt > 0d && now >= endsAt;

        public static float RemainingSeconds(double now, double endsAt) =>
            endsAt > 0d ? Mathf.Max(0f, (float)(endsAt - now)) : 0f;

        /// <summary>Ruidos repetidos que tocan hasta ahora: uno cada <paramref name="interval"/> segundos, sin pisar el del final.</summary>
        public static int NoisePulses(double now, double startedAt, double endsAt, float interval)
        {
            if (interval <= 0f || endsAt <= startedAt) return 0;
            double last = endsAt - startedAt - 1d;
            return last <= 0d ? 0 : Mathf.Max(0, (int)(System.Math.Min(now - startedAt, last) / interval));
        }

        /// <summary>Coincidencias mostradas en pantalla al terminar: jugadores que siguen en la partida + 1.</summary>
        public static int ComputeBuildingMatches(int playersInMatch) => Mathf.Max(1, playersInMatch) + 1;

        public static string FormatResultBody(int buildingMatches) =>
            $"Tejido: humano.\nEstado: vivo.\nCoincidencias en el edificio: {Mathf.Max(2, buildingMatches)}\nSalida autorizada.";

        public static string FormatResultFull(int buildingMatches) =>
            $"{ResultTitle}\n{FormatResultBody(buildingMatches)}";
    }

    /// <summary>
    /// Registro solo del host con las criaturas activas a partir de <see cref="IncidentSignals.ServerCreatureSampled"/>.
    /// Permite al vial medir distancia 3D en línea recta (a través de paredes, techos y conductos) sin acoplar
    /// Inventory/World con el módulo Creatures. Nunca expone posiciones ni identidades a los clientes.
    /// </summary>
    public static class ServerCreatureProximity
    {
        private struct Entry
        {
            public Vector3 Position;
            public double LastSeen;
        }

        private static readonly Dictionary<ulong, Entry> Entries = new();
        private static readonly List<ulong> StaleIds = new();
        private static bool subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            Entries.Clear();
            StaleIds.Clear();
            subscribed = false; // IncidentSignals también se vacía al arrancar, sin orden fijo: suscribirse aquí podría perderse
        }

        public static void EnsureSubscribed()
        {
            if (subscribed) return;
            subscribed = true;
            IncidentSignals.ServerCreatureSampled += OnSample;
        }

        public static void Clear()
        {
            Entries.Clear();
            StaleIds.Clear();
        }

        private static void OnSample(ulong creatureId, Vector3 position, bool seesAnyone, bool isPresent)
        {
            Entries[creatureId] = new Entry { Position = position, LastSeen = Time.timeAsDouble };
        }

        /// <summary>
        /// Solo host: distancia 3D en línea recta a la criatura más cercana (incluidas paredes, otras plantas y conductos).
        /// </summary>
        public static float NearestDistance(Vector3 from)
        {
            EnsureSubscribed();
            if (Entries.Count == 0) return float.PositiveInfinity;

            var nm = NetworkManager.Singleton;
            var spawned = nm != null ? nm.SpawnManager?.SpawnedObjects : null;
            double now = Time.timeAsDouble;
            float best = float.PositiveInfinity;
            StaleIds.Clear();

            foreach (var kv in Entries)
            {
                Vector3 pos;
                if (spawned != null && spawned.TryGetValue(kv.Key, out var netObj) && netObj != null && netObj.IsSpawned)
                {
                    pos = netObj.transform.position;
                }
                else if (now - kv.Value.LastSeen <= 3.0d)
                {
                    pos = kv.Value.Position;
                }
                else
                {
                    StaleIds.Add(kv.Key);
                    continue;
                }

                float d = Vector3.Distance(from, pos);
                if (d < best) best = d;
            }

            for (int i = 0; i < StaleIds.Count; i++) Entries.Remove(StaleIds[i]);
            return best;
        }
    }
}
