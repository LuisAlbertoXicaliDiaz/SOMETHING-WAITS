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
            [Tooltip("Probabilidad de que den con alguien escondido al revisar con una pista (verlo entrar o ver su luz es seguro).")]
            [Range(0f, 1f)] public float HideoutFindChance;
            [Tooltip("Se suma si ya les ha visto usar ese escondite.")]
            [Range(0f, 1f)] public float HideoutRepeatBonus;
            [Tooltip("Escondites que registra el Rastreador en cada búsqueda.")]
            [Min(0)] public int HideoutsPerSearch;
        }

        public static readonly Level DefaultEasy = new() { FirstDelay = 40f, SecondDelay = 0f, CreatureSpeed = 0.9f, HideoutFindChance = 0.15f, HideoutRepeatBonus = 0.1f, HideoutsPerSearch = 1 };
        public static readonly Level DefaultNormal = new() { FirstDelay = 20f, SecondDelay = 60f, CreatureSpeed = 1f, HideoutFindChance = 0.25f, HideoutRepeatBonus = 0.1f, HideoutsPerSearch = 1 };
        public static readonly Level DefaultHard = new() { FirstDelay = 10f, SecondDelay = 40f, CreatureSpeed = 1.1f, HideoutFindChance = 0.35f, HideoutRepeatBonus = 0.1f, HideoutsPerSearch = 2 };
        /// <summary>Pesadilla: las seis, una cada pocos segundos, a la velocidad más alta.</summary>
        public static readonly Level DefaultNightmare = new() { FirstDelay = 8f, SecondDelay = 10f, CreatureSpeed = 1.2f, HideoutFindChance = 0.5f, HideoutRepeatBonus = 0.1f, HideoutsPerSearch = 2 };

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
