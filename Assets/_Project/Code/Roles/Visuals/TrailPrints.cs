using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Roles
{
    /// <summary>
    /// La huella de cada criatura: su dibujo, su tamaño y cómo pisa. Dibujadas por código, en el orden de <see cref="MatchSetup.Creatures"/>.
    /// Son una pista más: el nombre solo lo dan dos pruebas de sitios distintos (D-17).
    /// </summary>
    public static class TrailPrints
    {
        public const byte Unknown = 255;
        public const int Kinds = 7;
        private const int Cell = 128;

        public readonly struct Gait
        {
            /// <summary>Lado del dibujo y cuánto se separa cada pie del centro, en metros.</summary>
            public readonly float Size, Side;
            /// <summary>Huellas por cada paso registrado.</summary>
            public readonly int PerStep;
            public Gait(float size, float side, int perStep) { Size = size; Side = side; PerStep = perStep; }
        }

        private static readonly Gait[] gaits =
        {
            new(0.38f, 0.17f, 3), // The Stalker: a cuatro patas, garras
            new(0.46f, 0.13f, 3), // The Guest: pie descalzo, demasiado largo
            new(0.44f, 0.12f, 2), // The Watcher: zancada larga, tres dedos finos
            new(0.40f, 0.24f, 3), // The Crawler: manos
            new(0.95f, 0.05f, 2), // The Dweller: arañazos arrastrados
            new(0.27f, 0.13f, 4), // The Ram: pezuña partida
            new(0.42f, 0.22f, 3), // The Butcher: media mano y media pezuña, muy abiertas
        };

        private static Texture2D atlas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => atlas = null;

        public static byte KindOf(string creatureId)
        {
            for (int i = 0; i < MatchSetup.Creatures.Length && i < Kinds; i++)
                if (string.Equals(MatchSetup.Creatures[i].Id, creatureId, System.StringComparison.OrdinalIgnoreCase)) return (byte)i;
            return Unknown;
        }

        /// <summary>Lo que no se sabe qué es deja la huella más corriente.</summary>
        private static int Index(byte kind) => kind < Kinds ? kind : 0;
        public static Gait Of(byte kind) => gaits[Index(kind)];
        public static Rect Uv(byte kind) => new(Index(kind) / (float)Kinds, 0f, 1f / Kinds, 1f);

        public static Texture2D Atlas
        {
            get
            {
                if (atlas != null) return atlas;
                var pixels = new Color32[Cell * Kinds * Cell];
                for (int k = 0; k < Kinds; k++) Draw(k, pixels);
                atlas = new Texture2D(Cell * Kinds, Cell, TextureFormat.RGBA32, mipChain: true, linear: true)
                    { name = "Huellas", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, anisoLevel = 8, ignoreMipmapLimit = true };
                atlas.SetPixels32(pixels);
                atlas.Apply(true);
                return atlas;
            }
        }

        /// <summary>Un trazo de un punto a otro que cambia de grosor; con los dos puntos iguales, un disco.</summary>
        private readonly struct Stroke
        {
            public readonly Vector2 A, B;
            public readonly float From, To;
            public Stroke(float ax, float ay, float bx, float by, float from, float to) { A = new Vector2(ax, ay); B = new Vector2(bx, by); From = from; To = to; }
        }

        /// <summary>Formas de −1 a 1, con +Y hacia donde camina.</summary>
        private static List<Stroke> Shape(int kind)
        {
            var s = new List<Stroke>();
            void Add(float ax, float ay, float bx, float by, float from, float to) => s.Add(new Stroke(ax, ay, bx, by, from, to));
            switch (kind)
            {
                case 0:
                    Add(-0.16f, -0.38f, 0.16f, -0.38f, 0.24f, 0.24f);
                    Add(0f, -0.22f, 0f, -0.22f, 0.24f, 0.24f);
                    foreach (var (x, y, tx, ty) in new[] { (-0.52f, 0.02f, -0.70f, 0.42f), (-0.20f, 0.26f, -0.27f, 0.76f), (0.20f, 0.26f, 0.27f, 0.76f), (0.52f, 0.02f, 0.70f, 0.42f) })
                    {
                        Add(x, y, x * 1.04f, y + 0.08f, 0.13f, 0.12f);
                        Add(Mathf.Lerp(x, tx, 0.55f), Mathf.Lerp(y, ty, 0.55f), tx, ty, 0.05f, 0.012f);
                    }
                    break;
                case 1:
                    Add(0.02f, -0.74f, 0.02f, -0.62f, 0.15f, 0.17f);
                    Add(0.05f, -0.60f, 0.10f, -0.05f, 0.10f, 0.10f);
                    Add(-0.02f, 0.10f, 0.10f, 0.18f, 0.20f, 0.18f);
                    for (int i = 0; i < 6; i++) // seis dedos
                    {
                        float x = -0.25f + i * 0.105f, top = 0.86f - i * 0.075f;
                        Add(x, 0.40f - i * 0.012f, x * 1.25f, top, 0.045f, 0.040f);
                    }
                    break;
                case 2:
                    Add(0f, -0.62f, 0f, -0.52f, 0.10f, 0.12f);
                    Add(0f, -0.42f, 0f, 0.86f, 0.05f, 0.018f);
                    Add(-0.05f, -0.34f, -0.52f, 0.56f, 0.05f, 0.016f);
                    Add(0.05f, -0.34f, 0.52f, 0.56f, 0.05f, 0.016f);
                    break;
                case 3:
                    Add(-0.12f, -0.44f, 0.12f, -0.44f, 0.20f, 0.20f);
                    Add(-0.10f, -0.22f, 0.14f, -0.20f, 0.18f, 0.18f);
                    Add(-0.24f, 0.06f, -0.42f, 0.66f, 0.065f, 0.050f);
                    Add(-0.06f, 0.12f, -0.12f, 0.88f, 0.065f, 0.050f);
                    Add(0.12f, 0.12f, 0.18f, 0.84f, 0.065f, 0.050f);
                    Add(0.28f, 0.02f, 0.46f, 0.58f, 0.060f, 0.045f);
                    Add(-0.34f, -0.36f, -0.74f, 0.02f, 0.075f, 0.055f);
                    break;
                case 4:
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -0.27f + i * 0.18f, bend = Mathf.Sin(i * 2.1f) * 0.06f, end = 0.88f - Mathf.Abs(i - 1.4f) * 0.16f;
                        Add(x, -0.80f + i * 0.07f, x + bend, -0.05f, 0.012f, 0.040f);
                        Add(x + bend, -0.05f, x * 0.85f, end, 0.040f, 0.010f);
                    }
                    break;
                case 6:
                    foreach (float m in new[] { -1f, 1f })
                    {
                        Add(m * 0.20f, -0.10f, m * 0.34f, 0.44f, 0.17f, 0.13f); // dos dedos romos y separados
                        Add(m * 0.60f, -0.52f, m * 0.66f, -0.40f, 0.09f, 0.06f); // los dos de atrás, marcados fuera
                    }
                    Add(-0.12f, -0.62f, 0.12f, -0.62f, 0.13f, 0.13f);
                    for (int i = 0; i < 4; i++) Add(-0.42f + i * 0.28f, 0.70f, -0.46f + i * 0.31f, 0.86f, 0.030f, 0.016f); // uñas
                    break;
                default:
                    foreach (float m in new[] { -1f, 1f })
                    {
                        Add(m * 0.27f, -0.36f, m * 0.27f, 0.05f, 0.20f, 0.17f);
                        Add(m * 0.27f, 0.05f, m * 0.13f, 0.72f, 0.17f, 0.04f);
                        Add(m * 0.27f, -0.82f, m * 0.27f, -0.80f, 0.07f, 0.07f);
                    }
                    break;
            }
            return s;
        }

        private static void Draw(int kind, Color32[] pixels)
        {
            var shape = Shape(kind);
            const float soft = 2.2f / Cell;
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    var p = new Vector2((x + 0.5f) / Cell * 2f - 1f, (y + 0.5f) / Cell * 2f - 1f);
                    float ink = 0f;
                    foreach (var s in shape)
                    {
                        Vector2 along = s.B - s.A;
                        float t = along.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - s.A, along) / along.sqrMagnitude);
                        float gap = Vector2.Distance(p, s.A + along * t) - Mathf.Lerp(s.From, s.To, t);
                        // Marca llena con un halo corto alrededor.
                        ink = Mathf.Max(ink, Mathf.Max(1f - Mathf.SmoothStep(0f, 1f, (gap + soft) / (2f * soft)), 0.28f * Mathf.Exp(-Mathf.Max(0f, gap) * 14f)));
                    }
                    // Desgaste: no es un sello, es una mancha que ha reaccionado.
                    float worn = Mathf.PerlinNoise(x * 0.11f + kind * 17f, y * 0.11f), grain = Mathf.PerlinNoise(x * 0.42f, y * 0.42f + kind * 9f);
                    ink *= Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, worn * 1.5f)) * Mathf.Lerp(0.75f, 1f, grain);
                    float rim = 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - 0.88f) / 0.10f);
                    byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(ink * rim) * 255f);
                    pixels[y * Cell * Kinds + kind * Cell + x] = new Color32(v, v, v, 255);
                }
        }
    }
}
