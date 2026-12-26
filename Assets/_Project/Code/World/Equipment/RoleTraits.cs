using System;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lo que cambia un rol en los sistemas comunes, como multiplicadores (1 = igual que cualquiera).
    /// Correr, reanimar o arrancar un generador leen esto sin conocer los roles.
    /// </summary>
    [Serializable]
    public struct RoleTraits
    {
        [Tooltip("Velocidad al moverse. Por encima de 1 solo cuando el host valida un impulso de habilidad.")]
        [Range(0.5f, 1.5f)] public float Speed;
        [Tooltip("Cuánto cansa correr.")]
        [Min(0.1f)] public float StaminaDrain;
        [Tooltip("Con qué rapidez recupera el aliento.")]
        [Min(0.1f)] public float StaminaRecovery;
        [Tooltip("Ruido de sus pasos para las criaturas.")]
        [Min(0f)] public float StepNoise;
        [Tooltip("Tiempo que tarda en reanimar.")]
        [Min(0.1f)] public float ReviveTime;
        [Tooltip("Tiempo que tardan en arrancar los generadores que enciende.")]
        [Min(0f)] public float GeneratorTime;
        [Tooltip("Ruido del arranque para las criaturas.")]
        [Min(0f)] public float GeneratorNoise;

        public static RoleTraits Neutral => new()
        {
            Speed = 1f, StaminaDrain = 1f, StaminaRecovery = 1f, StepNoise = 1f, ReviveTime = 1f, GeneratorTime = 1f, GeneratorNoise = 1f,
        };

        /// <summary>Las pruebas de otros sistemas los apagan para medir los valores comunes.</summary>
        public static bool Enabled { get; set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Enabled = true;

        /// <summary>Los de este jugador, o los comunes si no tiene rol.</summary>
        public static RoleTraits Of(Component player) =>
            Enabled && player != null && player.TryGetComponent(out IRoleTraits role) ? role.Traits : Neutral;
    }

    /// <summary>Jugador con rol. Igual en todos los equipos: sale de datos replicados.</summary>
    public interface IRoleTraits
    {
        RoleTraits Traits { get; }
    }

    /// <summary>Solo host: qué criatura es, para quien reúna las pruebas (D-17). Nunca viaja a los clientes sin identificarla.</summary>
    public interface ICreatureIdentity
    {
        string CreatureId { get; }
    }
}
