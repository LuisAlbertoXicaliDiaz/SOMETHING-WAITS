using System;
using System.Collections.Generic;

namespace SomethingWaits.World
{
    public enum SurpriseKind : byte { None = 0, Truck = 1, Distress = 2, Pressure = 3, Transfer = 4 }

    /// <summary>Viaja por la red y es el índice del modelo en <see cref="PieceSpot"/>: no reordenar.</summary>
    public enum MissionPieceId : byte
    {
        None = 0,
        Battery = 1, Hose = 2, Jerrycan = 3,     // camioneta
        WheelA = 4, WheelB = 5,                  // presión: dos volantes iguales
        Crystal = 6, Tube = 7, Telegraph = 8,    // radio: cristal, lámpara y manipulador
        ClampKeyA = 9, ClampKeyB = 10,           // traslado: las dos llaves del anclaje
    }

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
            SurpriseKind.Distress => "Central: La barrera está bloqueada desde fuera y solo nosotros podemos soltarla. A la radio de transmisión le faltan el cristal, la lámpara y el manipulador. Repárenla y llamen. Y si contesta otra voz... apáguenla.",
            SurpriseKind.Pressure => "Central: La línea de frío de Criogenia está cayendo y así no podemos mandarles el ascensor. A dos válvulas les falta el volante. Encuéntrenlos y estabilicen la presión en cuanto vuelva la luz. Y si oyen que alguien los llama... no contesten.",
            SurpriseKind.Transfer => "Central: No habrá ascensor si no sale con ustedes la cápsula. Está anclada a una pared y hacen falta sus dos llaves. Encuéntrenlas y tráiganla. Si late más deprisa... pásenla a otra persona o déjenla en el suelo.",
            _ => string.Empty,
        };

        public static string NameOf(MissionPieceId piece) => piece switch
        {
            MissionPieceId.Battery => "batería",
            MissionPieceId.Hose => "manguera",
            MissionPieceId.Jerrycan => "bidón",
            MissionPieceId.WheelA or MissionPieceId.WheelB => "volante",
            MissionPieceId.Crystal => "cristal",
            MissionPieceId.Tube => "lámpara",
            MissionPieceId.Telegraph => "manipulador",
            MissionPieceId.ClampKeyA or MissionPieceId.ClampKeyB => "llave de anclaje",
            _ => string.Empty,
        };

        /// <summary>Con su artículo: «la batería», «el cristal».</summary>
        public static string TheNameOf(MissionPieceId piece) => piece switch
        {
            MissionPieceId.None => string.Empty,
            MissionPieceId.Battery or MissionPieceId.Hose or MissionPieceId.Tube or MissionPieceId.ClampKeyA or MissionPieceId.ClampKeyB => "la " + NameOf(piece),
            _ => "el " + NameOf(piece),
        };

        /// <summary>«el cristal», «el cristal y la lámpara», «el cristal, la lámpara y el manipulador».</summary>
        public static string Join(IReadOnlyList<string> items)
        {
            if (items == null || items.Count == 0) return string.Empty;
            string text = items[0];
            for (int i = 1; i < items.Count; i++) text += (i == items.Count - 1 ? " y " : ", ") + items[i];
            return text;
        }

        public static ushort Bit(MissionPieceId piece) => piece == MissionPieceId.None ? (ushort)0 : (ushort)(1 << ((int)piece - 1));

        public static MissionPieceId[] PiecesOf(SurpriseKind kind) => kind switch
        {
            SurpriseKind.Truck => new[] { MissionPieceId.Battery, MissionPieceId.Hose, MissionPieceId.Jerrycan },
            SurpriseKind.Distress => new[] { MissionPieceId.Crystal, MissionPieceId.Tube, MissionPieceId.Telegraph },
            SurpriseKind.Pressure => new[] { MissionPieceId.WheelA, MissionPieceId.WheelB },
            SurpriseKind.Transfer => new[] { MissionPieceId.ClampKeyA, MissionPieceId.ClampKeyB },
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
