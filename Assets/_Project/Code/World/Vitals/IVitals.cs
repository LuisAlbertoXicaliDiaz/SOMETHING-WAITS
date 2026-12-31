using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Nombre visible de un jugador sin acoplar World/Missions con Players.</summary>
    public interface IPlayerDisplayName
    {
        string DisplayName { get; }
    }

    /// <summary>Estado físico de un jugador, sin conocer el módulo Players.</summary>
    public interface IVitals
    {
        /// <summary>Fuera de combate: derribado o muerto. No puede interactuar.</summary>
        bool IsDowned { get; }
        /// <summary>Dormido por un dardo tranquilizante. No puede moverse, usar objetos ni interactuar.</summary>
        bool IsDarted => false;
        /// <summary>Tirado al suelo por un escopetazo.</summary>
        bool IsKnocked => false;
        /// <summary>Muerte definitiva: nadie puede reanimarlo y deja de contar para la misión (D-09).</summary>
        bool IsDead { get; }
        /// <summary>Derribado, pero ya se está levantando por su cuenta (segunda oportunidad en solitario).</summary>
        bool WillRecover { get; }
        /// <summary>Solo host: acaba de ser derribado.</summary>
        event Action ServerDowned;
        /// <summary>Solo host: ha muerto.</summary>
        event Action ServerDied;
    }

    /// <summary>
    /// Lo que los sentidos de una criatura pueden captar de un jugador. No expone inventario, nombre, objetivos
    /// ni voz: solo su cuerpo. Los sensores filtran además por distancia, ángulo y obstáculos.
    /// </summary>
    public interface IPrey
    {
        ulong PreyId { get; }
        Transform Root { get; }
        Vector3 Feet { get; }
        Vector3 Eyes { get; }
        /// <summary>Hacia dónde mira, igual en todos los equipos.</summary>
        Vector3 Gaze { get; }
        /// <summary>Falso si está muerto: ya no mira nada.</summary>
        bool CanWatch { get; }
        /// <summary>Cuánto destaca: más con la linterna encendida, menos agachado. 1 = normal.</summary>
        float Visibility { get; }
        /// <summary>
        /// Metido en un escondite: no se le ve. <see cref="Feet"/> es entonces el sitio delante del escondite,
        /// donde se plantaría quien lo haya visto entrar.
        /// </summary>
        bool IsHidden { get; }
        /// <summary>Su linterna encendida: foco y dirección. Falso si va a oscuras.</summary>
        bool TryGetBeam(out Vector3 origin, out Vector3 direction, out float halfAngle);
        /// <summary>Falso si está derribado o recién reanimado.</summary>
        bool CanBeHunted { get; }
        /// <summary>Solo host: recibe el golpe. Devuelve true si lo derriba.</summary>
        bool ServerHit(Vector3 from);
    }

    /// <summary>Cuerpos presentes en el mundo. Solo lo consultan los sensores, nunca las decisiones.</summary>
    public static class PreyRegistry
    {
        private static readonly List<IPrey> Bodies = new();
        public static IReadOnlyList<IPrey> All => Bodies;
        public static void Add(IPrey prey) { if (!Bodies.Contains(prey)) Bodies.Add(prey); }
        public static void Remove(IPrey prey) => Bodies.Remove(prey);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Bodies.Clear();
    }

    /// <summary>
    /// Transforms de criaturas presentes en el equipo local (host y clientes), solo para efectos ambientales
    /// locales (p. ej. ondas en el agua del sótano) sin acoplar World con Creatures.Core ni usar FindObjectsByType.
    /// </summary>
    public static class CreaturePresenceRegistry
    {
        private static readonly List<Transform> Agents = new();
        public static IReadOnlyList<Transform> All => Agents;
        public static void Add(Transform agent) { if (agent != null && !Agents.Contains(agent)) Agents.Add(agent); }
        public static void Remove(Transform agent) { if (agent != null) Agents.Remove(agent); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Agents.Clear();
    }

    /// <summary>Un cuerpo que impide cerrar una puerta sobre él.</summary>
    public interface IBlocksDoors { }

    /// <summary>
    /// Cercanía del peligro para el jugador local (0–1), solo presentación: latido y viñeta.
    /// La escribe cada equipo con lo que ya se replica; no decide nada.
    /// </summary>
    public static class ThreatSense
    {
        private static float level, writtenAt = -1f;
        private static int writtenFrame = -1;
        public static float Level => Time.unscaledTime - writtenAt > 0.5f ? 0f : level;
        /// <summary>Durante un susto la pantalla es suya: el HUD se aparta.</summary>
        public static bool IsScaring { get; set; }
        /// <summary>Pantalla en negro durante la captura, 0–1.</summary>
        public static float Blackout { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            IsScaring = false;
            Blackout = 0f;
            level = 0f;
            writtenAt = -1f;
            writtenFrame = -1;
            nearest = float.MaxValue;
            nearestAt = -10f;
            silence = 0f;
            silenceAt = 0f;
            nearestFrame = -1;
        }

        private const float HushDistance = 7f;
        private static float nearest = float.MaxValue, nearestAt = -10f, silence, silenceAt;
        private static int nearestFrame = -1;

        /// <summary>A cuántos metros está la criatura más cercana del jugador local en este fotograma.</summary>
        public static void ReportDistance(float meters)
        {
            nearest = nearestFrame == Time.frameCount ? Mathf.Min(nearest, meters) : meters;
            nearestFrame = Time.frameCount;
            nearestAt = Time.unscaledTime;
        }

        /// <summary>
        /// 0–1: cuánto calla el edificio. Con algo a menos de 7 m, el zumbido, los goteos y el ambiente
        /// se cortan de golpe (en un cuarto de segundo) y vuelven despacio cuando se va. El silencio es la pista.
        /// </summary>
        public static float Silence
        {
            get
            {
                float dt = Time.unscaledTime - silenceAt;
                silenceAt = Time.unscaledTime;
                bool near = Time.unscaledTime - nearestAt < 0.5f && nearest < HushDistance;
                silence = Mathf.MoveTowards(silence, near ? 1f : 0f, dt * (near ? 4f : 0.3f));
                return silence;
            }
        }

        public static void Report(float value)
        {
            // Con dos criaturas, manda la más cercana en este fotograma.
            value = Mathf.Clamp01(value);
            level = writtenFrame == Time.frameCount ? Mathf.Max(level, value) : value;
            writtenFrame = Time.frameCount;
            writtenAt = Time.unscaledTime;
        }
    }
}
