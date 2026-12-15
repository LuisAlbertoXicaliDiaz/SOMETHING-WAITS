using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lo que cambia cada dificultad. Valores de prototipo: se ajustarán jugando.
    /// Encima sigue la adaptación en partida (K-04); esto es solo el punto de partida.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Dificultad de la partida", fileName = "MatchDifficulty")]
    public sealed class MatchDifficultySettings : ScriptableObject
    {
        [System.Serializable]
        public struct Level
        {
            [Tooltip("Segundos desde que se puede andar hasta que aparece la primera criatura.")]
            [Min(0f)] public float FirstDelay;
            [Tooltip("Segundos más tarde aparece la segunda, si la hay.")]
            [Min(0f)] public float SecondDelay;
            [Tooltip("Multiplica la velocidad de las criaturas.")]
            [Range(0.5f, 1.5f)] public float CreatureSpeed;
        }

        public static readonly Level DefaultEasy = new() { FirstDelay = 40f, SecondDelay = 0f, CreatureSpeed = 0.9f };
        public static readonly Level DefaultNormal = new() { FirstDelay = 20f, SecondDelay = 60f, CreatureSpeed = 1f };
        public static readonly Level DefaultHard = new() { FirstDelay = 10f, SecondDelay = 40f, CreatureSpeed = 1.1f };
        /// <summary>Pesadilla: las seis, una cada pocos segundos, a la velocidad más alta.</summary>
        public static readonly Level DefaultNightmare = new() { FirstDelay = 8f, SecondDelay = 10f, CreatureSpeed = 1.2f };

        public Level Easy = DefaultEasy;
        public Level Normal = DefaultNormal;
        public Level Hard = DefaultHard;
        public Level Nightmare = DefaultNightmare;

        public Level For(MatchDifficulty difficulty) => difficulty switch
        {
            MatchDifficulty.Facil => Easy,
            MatchDifficulty.Dificil => Hard,
            MatchDifficulty.Pesadilla => Nightmare,
            _ => Normal,
        };

        /// <summary>Sin archivo asignado, los mismos valores por defecto.</summary>
        public static Level Default(MatchDifficulty difficulty) => difficulty switch
        {
            MatchDifficulty.Facil => DefaultEasy,
            MatchDifficulty.Dificil => DefaultHard,
            MatchDifficulty.Pesadilla => DefaultNightmare,
            _ => DefaultNormal,
        };
    }
}
