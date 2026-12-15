using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Estado físico de un jugador, sin conocer el módulo Players.</summary>
    public interface IVitals
    {
        /// <summary>Fuera de combate: derribado o muerto. No puede interactuar.</summary>
        bool IsDowned { get; }
        /// <summary>Dormido por un dardo tranquilizante. No puede moverse, usar objetos ni interactuar.</summary>
        bool IsDarted => false;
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
