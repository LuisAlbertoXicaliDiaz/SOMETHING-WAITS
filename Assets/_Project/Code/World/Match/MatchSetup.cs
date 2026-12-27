using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    public enum MatchDifficulty : byte
    {
        Facil = 0, Normal = 1, Dificil = 2,
        /// <summary>Todas las criaturas del mapa a la vez, a máxima dificultad. Excepción a D-06 y D-14 aprobada por el usuario (2026-12-15).</summary>
        Pesadilla = 3,
    }

    /// <summary>
    /// Lo que el anfitrión elige al crear la partida: dificultad y, si quiere, qué criaturas (vacío = al azar).
    /// Solo lo lee el host al hacer aparecer las criaturas; los clientes no lo necesitan.
    /// Reglas: D-06 (máximo 2; en solitario o en Fácil, una) y D-14 (Residente + Trepador, nunca juntos).
    /// Pesadilla es la excepción: salen todas, juntas, también en solitario.
    /// </summary>
    public static class MatchSetup
    {
        public const int MaxCreatures = 2; // D-06

        /// <summary>Criaturas que se pueden elegir, con el nombre que ve el anfitrión en el menú (en inglés, a petición del usuario, 2026-12-17).</summary>
        public static readonly (string Id, string Name)[] Creatures =
        {
            ("rastreador", "The Stalker"), ("huesped", "The Guest"), ("observador", "The Watcher"),
            ("trepador", "The Crawler"), ("residente", "The Dweller"), ("cabrio", "The Ram"),
            (ForestOnly, "The Butcher"),
        };

        /// <summary>El Carnicero solo vive en el bosque (usuario, 2026-12-24: «otra criatura para este bosque»). Es siempre la última de la lista.</summary>
        public const string ForestOnly = "carnicero";
        public static bool LivesIn(string id, MatchMap map) => map == MatchMap.Bosque || !Same(id, ForestOnly);
        public static int CountIn(MatchMap map) => map == MatchMap.Bosque ? Creatures.Length : Creatures.Length - 1;

        /// <summary>Dogdi vive en el Bioterio en todas las partidas del laboratorio: ni se elige, ni se sortea, ni cuenta para D-06 (usuario, 2026-12-26).</summary>
        public const string HoundId = "dogdi";
        public const string HoundName = "The Hound";

        public static string CreatureName(string id)
        {
            if (Same(id, HoundId)) return HoundName;
            foreach (var c in Creatures) if (Same(c.Id, id)) return c.Name;
            return id;
        }

        private static readonly List<string> chosen = new();

        public static MatchDifficulty Difficulty { get; set; } = MatchDifficulty.Normal;
        /// <summary>Dónde se juega. Solo lo usa quien crea la partida.</summary>
        public static MatchMap Map
        {
            get => map;
            set
            {
                map = value;
                chosen.RemoveAll(c => !LivesIn(c, value));
            }
        }
        private static MatchMap map = MatchMap.Laboratorio;
        /// <summary>Las elegidas, en el orden en que se eligieron. Vacío = al azar.</summary>
        public static IReadOnlyList<string> Chosen => chosen;
        public static bool IsRandom => chosen.Count == 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            chosen.Clear();
            Difficulty = MatchDifficulty.Normal;
            Map = MatchMap.Laboratorio;
        }

        /// <summary>Cuántas pueden ir a la vez con esta dificultad y este número de jugadores (D-06).</summary>
        public static int MaxFor(MatchDifficulty difficulty, int players) =>
            difficulty == MatchDifficulty.Pesadilla ? Creatures.Length : difficulty == MatchDifficulty.Facil || players <= 1 ? 1 : MaxCreatures;

        public static bool IsNightmare => Difficulty == MatchDifficulty.Pesadilla;

        /// <summary>Número de dificultades, para recorrerlas en el menú.</summary>
        public const int DifficultyCount = 4;

        /// <summary>Al azar: una, salvo en Difícil con compañía, que son dos.</summary>
        public static int RandomCount(MatchDifficulty difficulty, int players) =>
            difficulty is MatchDifficulty.Dificil or MatchDifficulty.Pesadilla ? MaxFor(difficulty, players) : 1;

        /// <summary>D-14: Residente y Trepador no pueden coincidir.</summary>
        public static bool Forbidden(string a, string b) => !IsNightmare && (Same(a, "residente") && Same(b, "trepador") || Same(a, "trepador") && Same(b, "residente"));

        public static bool IsChosen(string id) => chosen.Exists(c => Same(c, id));

        /// <summary>Por qué no se puede añadir esa criatura ahora; null si se puede.</summary>
        public static string WhyNot(string id)
        {
            if (IsChosen(id)) return null;
            foreach (var c in chosen) if (Forbidden(c, id)) return "The Dweller y The Crawler no pueden ir juntos.";
            return null;
        }

        /// <summary>
        /// Marca o desmarca una criatura. En Fácil solo cabe una: la nueva sustituye a la anterior.
        /// Con dos ya elegidas, la nueva sustituye a la más antigua. Devuelve falso si las reglas no lo permiten.
        /// </summary>
        public static bool Toggle(string id)
        {
            int at = chosen.FindIndex(c => Same(c, id));
            if (at >= 0)
            {
                chosen.RemoveAt(at);
                return true;
            }
            if (IsNightmare || !LivesIn(id, Map) || WhyNot(id) != null) return false;
            int room = Difficulty == MatchDifficulty.Facil ? 1 : MaxCreatures;
            while (chosen.Count >= room) chosen.RemoveAt(0);
            chosen.Add(id);
            return true;
        }

        public static void ClearCreatures() => chosen.Clear();

        /// <summary>Al bajar a Fácil sobra la segunda.</summary>
        public static void SetDifficulty(MatchDifficulty difficulty)
        {
            Difficulty = difficulty;
            if (difficulty == MatchDifficulty.Facil) while (chosen.Count > 1) chosen.RemoveAt(chosen.Count - 1);
            // En Pesadilla no se elige: salen todas. Al salir de ella se vuelve a empezar desde «al azar».
            if (difficulty == MatchDifficulty.Pesadilla) chosen.Clear();
        }

        /// <summary>
        /// Las que salen de verdad: las elegidas, recortadas según los jugadores conectados, o vacío si es al azar.
        /// </summary>
        /// <param name="where">Mapa en el que se juega; sin él, el elegido en el menú.</param>
        public static string[] Resolve(int players, MatchMap? where = null)
        {
            var place = where ?? Map;
            int max = MaxFor(Difficulty, players);
            var result = new List<string>();
            if (IsNightmare)
            {
                foreach (var (id, _) in Creatures) if (LivesIn(id, place)) result.Add(id);
                return result.ToArray();
            }
            foreach (var c in chosen)
                if (result.Count < max && LivesIn(c, place) && !result.Exists(r => Forbidden(r, c))) result.Add(c);
            return result.ToArray();
        }

        public static string NameOf(string id) => CreatureName(id);

        public static string NameOf(MatchDifficulty difficulty) => difficulty switch
        {
            MatchDifficulty.Facil => "Fácil",
            MatchDifficulty.Dificil => "Difícil",
            MatchDifficulty.Pesadilla => "Pesadilla",
            _ => "Normal",
        };

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
