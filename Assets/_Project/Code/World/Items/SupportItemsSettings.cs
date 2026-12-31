using System;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cantidades por partida de los objetos de apoyo (bengala, jeringa, cuña y lanzadardos) según la dificultad.
    /// En solitario la jeringa no aparece y en su lugar sale una cuña adicional.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Objetos/Reparto de objetos de apoyo", fileName = "SupportItemsSettings")]
    public sealed class SupportItemsSettings : ScriptableObject
    {
        [Serializable]
        public struct Counts
        {
            [Min(0)] public int Flares;
            [Min(0)] public int Syringes;
            [Min(0)] public int Wedges;
            [Tooltip("Además del que siempre está en Seguridad.")]
            [Min(0)] public int DartGuns;
            [Tooltip("Una por partida: para que haya que buscarla y repartírsela.")]
            [Min(0)] public int Shotguns;
            [Tooltip("Pares de cartuchos: cada uno, una recarga entera.")]
            [Min(0)] public int Shells;

            public Counts(int flares, int syringes, int wedges, int dartGuns, int shotguns, int shells)
            {
                Flares = flares;
                Syringes = syringes;
                Wedges = wedges;
                DartGuns = dartGuns;
                Shotguns = shotguns;
                Shells = shells;
            }
        }

        [Header("Cantidades por dificultad")]
        public Counts Facil = new(2, 2, 2, 4, 1, 2);
        public Counts Normal = new(2, 1, 2, 3, 1, 2);
        public Counts Dificil = new(1, 1, 1, 2, 1, 2);
        public Counts Pesadilla = new(1, 1, 0, 1, 1, 0);

        private static SupportItemsSettings defaults;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefaults() => defaults = null;

        public static SupportItemsSettings Or(SupportItemsSettings s) => s != null ? s : defaults != null ? defaults : defaults = CreateInstance<SupportItemsSettings>();

        /// <summary>Cantidades efectivas para la dificultad y número de jugadores. En solitario la jeringa pasa a cuña.</summary>
        public Counts CountsFor(MatchDifficulty difficulty, int playerCount)
        {
            Counts c = difficulty switch
            {
                MatchDifficulty.Facil => Facil,
                MatchDifficulty.Dificil => Dificil,
                MatchDifficulty.Pesadilla => Pesadilla,
                _ => Normal,
            };
            if (playerCount <= 1 && c.Syringes > 0)
            {
                c.Wedges += c.Syringes;
                c.Syringes = 0;
            }
            return c;
        }
    }
}
