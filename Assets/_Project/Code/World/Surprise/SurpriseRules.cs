using System;
using System.Collections.Generic;

namespace SomethingWaits.World
{
    public enum SurpriseKind : byte { None = 0, Truck = 1, Distress = 2, Pressure = 3, Transfer = 4 }

    public enum MissionPieceId : byte { None = 0, Battery = 1, Hose = 2, Jerrycan = 3 }

    /// <summary>
    /// Reglas puras de las misiones sorpresa: qué mapa usa cada una, sus textos públicos, piezas y sorteo.
    /// Ningún texto revela dónde están las piezas (usuario, 2026-12-27).
    /// </summary>
    public static class SurpriseRules
    {
        public static MatchMap MapOf(SurpriseKind kind) => kind switch
        {
            SurpriseKind.Truck or SurpriseKind.Distress => MatchMap.Bosque,
            _ => MatchMap.Laboratorio,
        };

        public static string TitleOf(SurpriseKind kind) => kind switch
        {
            SurpriseKind.Truck => "La camioneta no arranca",
            SurpriseKind.Distress => "Pedir auxilio",
            SurpriseKind.Pressure => "Presión en Criogenia",
            SurpriseKind.Transfer => "El traslado",
            _ => string.Empty,
        };

        public static string RadioOf(SurpriseKind kind) => kind switch
        {
            SurpriseKind.Truck => "Central: La camioneta no va a arrancar: le faltan la batería, una manguera y gasolina. Búsquenlas mientras recogen las muestras. Y si oyen que alguien los llama... no contesten.",
            _ => string.Empty,
        };

        public static string NameOf(MissionPieceId piece) => piece switch
        {
            MissionPieceId.Battery => "batería",
            MissionPieceId.Hose => "manguera",
            MissionPieceId.Jerrycan => "bidón",
            _ => string.Empty,
        };

        public static MissionPieceId[] PiecesOf(SurpriseKind kind) => kind switch
        {
            SurpriseKind.Truck => new[] { MissionPieceId.Battery, MissionPieceId.Hose, MissionPieceId.Jerrycan },
            _ => Array.Empty<MissionPieceId>(),
        };

        /// <summary>
        /// Elige una misión entre las disponibles evitando repetir la última cuando hay al menos dos.
        /// Determinista para la misma semilla.
        /// </summary>
        public static SurpriseKind Pick(IReadOnlyList<SurpriseKind> available, SurpriseKind last, int seed)
        {
            if (available == null || available.Count == 0) return SurpriseKind.None;

            var unique = new List<SurpriseKind>(available.Count);
            for (int i = 0; i < available.Count; i++)
            {
                var k = available[i];
                if (k == SurpriseKind.None || unique.Contains(k)) continue;
                unique.Add(k);
            }
            if (unique.Count == 0) return SurpriseKind.None;
            if (unique.Count == 1) return unique[0];

            var pool = new List<SurpriseKind>(unique.Count);
            for (int i = 0; i < unique.Count; i++)
                if (unique[i] != last) pool.Add(unique[i]);
            if (pool.Count == 0) pool = unique;

            var rng = new Random(seed ^ 0x5A17);
            return pool[rng.Next(pool.Count)];
        }
    }
}
