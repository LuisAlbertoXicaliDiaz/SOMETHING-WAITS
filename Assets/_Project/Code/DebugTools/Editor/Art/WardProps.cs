using System;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Mobiliario del ala oeste (celdas, terapia y archivo médico). Como en <see cref="LabProps"/>: origen en el suelo,
    /// frente hacia -Z y espalda, si va contra una pared, en +Z.
    /// </summary>
    internal static class WardProps
    {
        internal enum Gate { Closed, Open, Torn }

        private static Vector3 V(float x, float y, float z) => new(x, y, z);

        /// <summary>Dibuja con un giro propio dentro de la pieza y deja la matriz como estaba.</summary>
        private static void Local(PropMesh m, Vector3 at, Quaternion turn, Action draw)
        {
            var kept = m.Matrix;
            m.Matrix = kept * Matrix4x4.TRS(at, turn, Vector3.one);
            draw();
            m.Matrix = kept;
        }

        // ---------------- Celdas ----------------

        public const float GateWidth = 1.2f, FrontHeight = 2.45f;

        /// <summary>Frente de barrotes de una celda. La puerta queda centrada en <paramref name="doorX"/>.</summary>
        public static void CellFront(PropMesh m, float width, float doorX, Gate gate)
        {
            float x0 = -width * 0.5f, x1 = width * 0.5f, a = doorX - GateWidth * 0.5f, b = doorX + GateWidth * 0.5f;
            m.Box(M.MetalRust, V(0f, FrontHeight - 0.04f, 0f), V(width, 0.08f, 0.09f), 0.01f);
            foreach (var (from, to) in new[] { (x0, a), (b, x1) })
            {
                Bars(m, from, to, 0.02f, FrontHeight - 0.05f, from < a && gate == Gate.Torn);
                m.GlassCollider(V((from + to) * 0.5f, FrontHeight * 0.5f, 0f), V(to - from, FrontHeight, 0.07f));
            }
            foreach (float x in new[] { a, b }) m.Box(M.MetalDark, V(x, FrontHeight * 0.5f, 0f), V(0.07f, FrontHeight, 0.10f), 0.01f);
            // Cerradura y trampilla de la comida.
            m.Box(M.MetalDark, V(b + 0.13f, 1.05f, -0.03f), V(0.20f, 0.30f, 0.09f), 0.012f);
            m.Cylinder(M.MetalBare, V(b + 0.13f, 1.05f, -0.075f), V(b + 0.13f, 1.05f, -0.095f), 0.035f, 16);
            m.Box(M.Paper, V(b + 0.13f, 1.42f, -0.035f), V(0.16f, 0.22f, 0.006f), 0f);
            m.Box(gate == Gate.Closed ? M.GlowRed : M.MetalDark, V(doorX, FrontHeight - 0.04f, -0.05f), V(0.16f, 0.03f, 0.012f), 0.002f);

            if (gate == Gate.Torn) return; // la hoja está tirada en el pasillo: CellLeaf
            Local(m, V(a, 0f, 0f), Quaternion.Euler(0f, gate == Gate.Open ? 97f : 0f, 0f), () =>
            {
                Leaf(m);
                m.GlassCollider(V(GateWidth * 0.5f, 1.15f, 0f), V(GateWidth - 0.06f, 2.3f, 0.06f));
            });
        }

        /// <summary>Hoja de barrotes con la bisagra en el origen, a lo largo de +X.</summary>
        public static void Leaf(PropMesh m, bool bent = false)
        {
            const float w = GateWidth - 0.08f, h = 2.32f;
            foreach (float y in new[] { 0.06f, 1.02f, h }) m.Box(M.MetalRust, V(0.04f + w * 0.5f, y, 0f), V(w, 0.055f, 0.05f), 0.008f);
            foreach (float x in new[] { 0.06f, 0.02f + w }) m.Box(M.MetalRust, V(x, h * 0.5f, 0f), V(0.05f, h, 0.05f), 0.008f);
            Bars(m, 0.06f, 0.02f + w, 0.05f, h, bent);
            m.Box(M.MetalDark, V(w - 0.06f, 1.08f, 0f), V(0.18f, 0.24f, 0.08f), 0.012f);
        }

        private static void Bars(PropMesh m, float from, float to, float y0, float y1, bool bent)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / 0.125f));
            foreach (float y in new[] { 0.10f, 1.18f }) m.Box(M.MetalRust, V((from + to) * 0.5f, y, 0f), V(to - from, 0.045f, 0.035f), 0.006f);
            for (int i = 0; i < n; i++)
            {
                float x = from + (i + 0.5f) * (to - from) / n;
                if (!bent) { m.Cylinder(M.MetalRust, V(x, y0, 0f), V(x, y1, 0f), 0.016f, 8, 0f); continue; }
                // Empujados desde dentro: se abren hacia fuera, más cuanto más cerca del centro del golpe.
                float push = 0.34f * Mathf.Exp(-Mathf.Pow((x - (from + to) * 0.5f) / 0.42f, 2f)), aside = (x - (from + to) * 0.5f) * 0.45f;
                Vector3 last = V(x, y0, 0f);
                for (int k = 1; k <= 6; k++)
                {
                    float t = k / 6f, s = Mathf.Sin(t * Mathf.PI);
                    var next = V(x + aside * s, Mathf.Lerp(y0, y1, t), -push * s);
                    m.Cylinder(M.MetalRust, last, next, 0.016f, 8, 0f);
                    last = next;
                }
            }
        }

        /// <summary>Retrete de acero de una pieza, con pila encima. Espalda en +Z.</summary>
        public static void Toilet(PropMesh m)
        {
            m.Box(M.MetalBare, V(0f, 0.55f, -0.10f), V(0.42f, 1.10f, 0.20f), 0.03f);
            m.Lathe(M.MetalBare, V(0f, 0f, -0.40f), Vector3.up, new[]
            {
                new Vector2(0.10f, 0f), new Vector2(0.13f, 0.05f), new Vector2(0.12f, 0.20f), new Vector2(0.20f, 0.36f), new Vector2(0.215f, 0.41f),
                new Vector2(0.20f, 0.42f), new Vector2(0.15f, 0.41f), new Vector2(0.10f, 0.30f), new Vector2(0f, 0.28f),
            }, 24, smooth: true);
            m.Cylinder(M.Rubber, V(0f, 0.30f, -0.40f), V(0f, 0.305f, -0.40f), 0.105f, 20, 0f);
            m.Box(M.MetalBare, V(0f, 1.02f, -0.16f), V(0.40f, 0.10f, 0.32f), 0.03f);
            m.Cylinder(M.Rubber, V(0f, 1.066f, -0.19f), V(0f, 1.074f, -0.19f), 0.11f, 20, 0f);
            m.Pipe(M.Chrome, 0.012f, V(0f, 1.07f, -0.04f), V(0f, 1.18f, -0.04f), V(0f, 1.18f, -0.15f));
            m.Collider(V(0f, 0.55f, -0.28f), V(0.44f, 1.10f, 0.60f));
        }

        /// <summary>Camastro atornillado a la pared con colchoneta y cadenas. A lo largo de X, espalda en +Z.</summary>
        public static void Bunk(PropMesh m, int seed)
        {
            m.Box(M.MetalRust, V(0f, 0.44f, -0.40f), V(1.94f, 0.05f, 0.78f), 0.01f);
            m.Box(M.Sheet, V(0.02f, 0.515f, -0.40f), V(1.84f, 0.11f, 0.70f), 0.045f, Quaternion.Euler(0f, seed % 5 - 2f, 0f));
            m.Box(M.Sheet, V(-0.74f, 0.60f, -0.40f), V(0.30f, 0.09f, 0.46f), 0.04f, Quaternion.Euler(0f, seed % 13 * 2f - 8f, 4f));
            foreach (float x in new[] { -0.92f, 0.92f })
            {
                m.Cylinder(M.MetalDark, V(x, 0.46f, -0.76f), V(x, 1.42f, -0.02f), 0.010f, 8, 0f);
                m.Box(M.MetalDark, V(x, 1.42f, -0.02f), V(0.08f, 0.10f, 0.03f), 0.006f);
                m.Box(M.MetalRust, V(x, 0.36f, -0.10f), V(0.05f, 0.16f, 0.18f), 0.006f);
            }
            m.Collider(V(0f, 0.50f, -0.40f), V(1.96f, 0.22f, 0.80f));
        }

        /// <summary>Pared acolchada: almohadillas cosidas, alguna rajada con el relleno fuera. Cuelga de una pared en +Z.</summary>
        public static void Padding(PropMesh m, float width, float height, int seed)
        {
            var rng = new System.Random(seed);
            int nx = Mathf.Max(1, Mathf.RoundToInt(width / 0.52f)), ny = Mathf.Max(1, Mathf.RoundToInt(height / 0.52f));
            float w = width / nx, h = height / ny;
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < ny; k++)
                {
                    float x = -width * 0.5f + (i + 0.5f) * w, y = 0.03f + (k + 0.5f) * h;
                    m.Box(M.Sheet, V(x, y, -0.045f), V(w - 0.006f, h - 0.006f, 0.09f), 0.042f);
                    if (rng.NextDouble() > 0.16) continue;
                    float tilt = (float)rng.NextDouble() * 50f - 25f;
                    m.Box(M.Rubber, V(x, y, -0.091f), V(0.05f, h * 0.72f, 0.004f), 0.001f, Quaternion.Euler(0f, 0f, tilt));
                    m.Box(M.ToyWhite, V(x + 0.02f, y - h * 0.16f, -0.105f), V(0.09f, 0.13f, 0.04f), 0.018f, Quaternion.Euler(0f, 0f, tilt + 20f));
                }
        }

        /// <summary>Dos argollas con cadena y grilletes. Cuelgan de una pared en +Z.</summary>
        public static void Shackles(PropMesh m, float y)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                m.Cylinder(M.MetalDark, V(s * 0.30f, y, 0f), V(s * 0.30f, y, -0.03f), 0.05f, 14);
                Vector3 at = V(s * 0.30f, y - 0.02f, -0.045f);
                for (int i = 0; i < 9; i++)
                {
                    m.Box(M.MetalRust, at + V(s * -0.004f * i, -0.028f - i * 0.046f, 0f), i % 2 == 0 ? V(0.024f, 0.050f, 0.008f) : V(0.008f, 0.050f, 0.024f), 0.003f);
                }
                Vector3 cuff = at + V(s * -0.036f, -0.50f, 0f);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 0.2f, b = a + Mathf.PI * 0.2f;
                    m.Cylinder(M.MetalRust, cuff + V(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.052f, cuff + V(Mathf.Cos(b), Mathf.Sin(b), 0f) * 0.052f, 0.010f, 6, 0f);
                }
            }
        }

        // ---------------- Terapia ----------------

        /// <summary>Bañera de hidroterapia a lo largo de X (cabeza en -X). <paramref name="water"/>: altura del agua, 0 si está vacía.</summary>
        public static void Bathtub(PropMesh m, float water)
        {
            var shell = Cut(RoundBox(V(0f, 0.38f, 0f), V(1.90f, 0.52f, 0.86f), 0.20f), RoundBox(V(0f, 0.56f, 0f), V(1.72f, 0.74f, 0.68f), 0.19f), 0.025f);
            m.Sculpt(M.Ceramic, shell, new Bounds(V(0f, 0.40f, 0f), V(2.06f, 0.66f, 1.02f)), 0.022f);
            foreach (float x in new[] { -0.68f, 0.68f })
                foreach (float z in new[] { -0.28f, 0.28f }) m.Lathe(M.MetalRust, V(x, 0f, z), Vector3.up, new[] { new Vector2(0.05f, 0f), new Vector2(0.055f, 0.03f), new Vector2(0.03f, 0.08f), new Vector2(0.055f, 0.17f) }, 12, smooth: true);
            if (water > 0f) m.Box(M.Water, V(0f, water, 0f), V(1.70f, 0.004f, 0.66f), 0f);
            m.Cylinder(M.Rubber, V(0.62f, 0.196f, 0f), V(0.62f, 0.202f, 0f), 0.035f, 14, 0f);
            // Grifería a la cabecera, con manguera.
            foreach (float z in new[] { -0.10f, 0.10f })
            {
                m.Pipe(M.Copper, 0.016f, V(-0.98f, 0f, z), V(-0.98f, 0.84f, z));
                m.Cylinder(M.Chrome, V(-0.98f, 0.84f, z), V(-0.98f, 0.88f, z), 0.035f, 12);
            }
            m.Pipe(M.Chrome, 0.018f, V(-0.98f, 0.78f, -0.10f), V(-0.98f, 0.78f, 0.10f));
            m.Pipe(M.Chrome, 0.018f, V(-0.98f, 0.78f, 0f), V(-0.90f, 0.86f, 0f), V(-0.74f, 0.82f, 0f), V(-0.74f, 0.72f, 0f));
            m.Collider(V(0f, 0.33f, 0f), V(1.94f, 0.66f, 0.88f));
        }

        /// <summary>Lona de la bañera, con el hueco del cuello y correas. Se deja puesta o tirada al lado.</summary>
        public static void TubCover(PropMesh m, float y)
        {
            var cloth = Cut(RoundBox(V(0f, y, 0f), V(1.92f, 0.030f, 0.92f), 0.012f), Ellipsoid(V(-0.66f, y, 0f), V(0.15f, 0.12f, 0.17f)), 0.01f);
            m.Sculpt(M.Sheet, Wrinkled(cloth, 0.010f, p => 1f), new Bounds(V(0f, y, 0f), V(2.06f, 0.14f, 1.06f)), 0.016f);
            foreach (float x in new[] { -0.34f, 0.14f, 0.62f }) m.Box(M.Rubber, V(x, y + 0.018f, 0f), V(0.05f, 0.008f, 0.94f), 0.003f);
        }

        /// <summary>Sillón de contención reclinado, con correas y el casco de electrodos sobre el cabecero. El asiento queda a 0,42 m.</summary>
        public static void RestraintChair(PropMesh m)
        {
            m.Box(M.MetalDark, V(0f, 0.05f, -0.30f), V(0.86f, 0.10f, 1.10f), 0.02f);
            m.Cylinder(M.MetalBare, V(0f, 0.10f, -0.25f), V(0f, 0.34f, -0.25f), 0.12f, 24);
            m.Box(M.SuitDark, V(0f, 0.37f, -0.28f), V(0.66f, 0.11f, 0.64f), 0.04f);
            m.Box(M.SuitDark, V(0f, 0.36f, -0.92f), V(0.54f, 0.10f, 0.68f), 0.04f);
            m.Box(M.SuitDark, V(0f, 0.86f, 0.10f), V(0.62f, 0.96f, 0.11f), 0.045f, Quaternion.Euler(8f, 0f, 0f));
            m.Box(M.SuitDark, V(0f, 1.44f, 0.16f), V(0.34f, 0.24f, 0.12f), 0.05f, Quaternion.Euler(8f, 0f, 0f));
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.MetalBare, V(s * 0.42f, 0.50f, -0.06f), V(0.04f, 0.30f, 0.05f), 0.008f);
                m.Box(M.SuitDark, V(s * 0.42f, 0.66f, -0.26f), V(0.12f, 0.06f, 0.56f), 0.025f);
                m.Box(M.Rubber, V(s * 0.42f, 0.69f, -0.40f), V(0.15f, 0.02f, 0.06f), 0.006f);
                m.Box(M.MetalBare, V(s * 0.42f, 0.703f, -0.40f), V(0.05f, 0.012f, 0.07f), 0.003f);
            }
            foreach (float y in new[] { 0.66f, 1.02f }) m.Box(M.Rubber, V(0f, y, 0.022f + (y - 0.86f) * 0.14f), V(0.66f, 0.055f, 0.012f), 0.004f, Quaternion.Euler(8f, 0f, 0f));
            // Casco: aro de cobre, dos electrodos y los cables que suben por el respaldo.
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 0.125f, b = a + Mathf.PI * 0.125f;
                m.Cylinder(M.Copper, V(Mathf.Cos(a) * 0.15f, 1.60f, 0.02f + Mathf.Sin(a) * 0.15f), V(Mathf.Cos(b) * 0.15f, 1.60f, 0.02f + Mathf.Sin(b) * 0.15f), 0.010f, 8, 0f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                m.Cylinder(M.Copper, V(s * 0.15f, 1.57f, 0.02f), V(s * 0.11f, 1.55f, 0.02f), 0.032f, 14);
                m.Pipe(M.Rubber, 0.008f, V(s * 0.15f, 1.60f, 0.02f), V(s * 0.10f, 1.80f, 0.12f), V(s * 0.03f, 1.78f, 0.26f), V(s * 0.05f, 1.0f, 0.30f), V(s * 0.05f, 0.04f, 0.34f));
            }
            m.Pipe(M.MetalBare, 0.012f, V(0f, 1.40f, 0.24f), V(0f, 1.82f, 0.24f), V(0f, 1.80f, 0.04f), V(0f, 1.61f, 0.02f));
            m.Collider(V(0f, 0.36f, -0.44f), V(0.90f, 0.72f, 1.62f));
            m.Collider(V(0f, 0.95f, 0.14f), V(0.64f, 1.30f, 0.20f));
        }

        /// <summary>Aparato de electrochoque: mueble con ruedas, dos relojes, mando y pilotos.</summary>
        public static void ShockMachine(PropMesh m)
        {
            m.Box(M.MetalGreen, V(0f, 0.56f, 0f), V(0.64f, 0.88f, 0.46f), 0.03f);
            m.Box(M.MetalGrey, V(0f, 1.10f, 0.04f), V(0.64f, 0.34f, 0.34f), 0.03f, Quaternion.Euler(-16f, 0f, 0f));
            Local(m, V(0f, 1.10f, 0.04f), Quaternion.Euler(-16f, 0f, 0f), () =>
            {
                foreach (float x in new[] { -0.18f, 0.05f })
                {
                    m.Cylinder(M.Chrome, V(x, 0.04f, -0.170f), V(x, 0.04f, -0.190f), 0.088f, 28, 0.006f);
                    m.Cylinder(M.Paper, V(x, 0.04f, -0.188f), V(x, 0.04f, -0.194f), 0.076f, 28, 0f);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(3.6f, -0.45f, i / 8f);
                        m.Box(M.Rubber, V(x + Mathf.Cos(a) * 0.060f, 0.04f + Mathf.Sin(a) * 0.060f, -0.195f), V(0.016f, 0.004f, 0.002f), 0f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg));
                    }
                    m.Box(M.MetalRed, V(x + 0.018f, 0.052f, -0.197f), V(0.062f, 0.005f, 0.002f), 0f, Quaternion.Euler(0f, 0f, 34f)); // la aguja, al fondo de la escala
                }
                m.Cylinder(M.Rubber, V(0.22f, 0.04f, -0.170f), V(0.22f, 0.04f, -0.215f), 0.045f, 18);
                m.Box(M.GlowAmber, V(0.22f, -0.09f, -0.172f), V(0.05f, 0.03f, 0.012f), 0.004f);
                foreach (float x in new[] { -0.20f, -0.10f, 0f }) m.Box(M.Chrome, V(x, -0.10f, -0.185f), V(0.014f, 0.05f, 0.014f), 0.004f, Quaternion.Euler(24f, 0f, 0f));
            });
            for (int i = 0; i < 6; i++) m.Box(M.Rubber, V(0f, 0.34f + i * 0.06f, -0.231f), V(0.42f, 0.018f, 0.004f), 0f);
            m.Box(M.Hazard, V(0f, 0.80f, -0.232f), V(0.50f, 0.05f, 0.004f), 0f);
            foreach (float x in new[] { -0.26f, 0.26f })
                foreach (float z in new[] { -0.17f, 0.17f }) m.Cylinder(M.Rubber, V(x - 0.015f, 0.06f, z), V(x + 0.015f, 0.06f, z), 0.06f, 14);
            m.Collider(V(0f, 0.65f, 0f), V(0.66f, 1.30f, 0.48f));
        }

        /// <summary>Gramófono sobre una mesita: la bocina mira hacia -Z.</summary>
        public static void Gramophone(PropMesh m)
        {
            foreach (float x in new[] { -0.24f, 0.24f })
                foreach (float z in new[] { -0.18f, 0.18f }) m.Box(M.WoodWorn, V(x, 0.33f, z), V(0.04f, 0.66f, 0.04f), 0.006f);
            m.Box(M.WoodWorn, V(0f, 0.68f, 0f), V(0.58f, 0.04f, 0.46f), 0.01f);
            m.Box(M.WoodWorn, V(0f, 0.79f, 0.02f), V(0.40f, 0.18f, 0.36f), 0.014f);
            m.Cylinder(M.Rubber, V(0f, 0.885f, -0.01f), V(0f, 0.900f, -0.01f), 0.150f, 36, 0.003f);
            m.Cylinder(M.MetalRed, V(0f, 0.900f, -0.01f), V(0f, 0.903f, -0.01f), 0.050f, 24, 0f);
            m.Pipe(M.ToyBrass, 0.014f, V(0f, 0.90f, 0.17f), V(0f, 1.06f, 0.20f), V(0f, 1.14f, 0.14f));
            m.Lathe(M.ToyBrass, V(0f, 1.13f, 0.15f), V(0f, 0.55f, -0.84f), new[]
            {
                new Vector2(0.018f, 0f), new Vector2(0.030f, 0.10f), new Vector2(0.055f, 0.20f), new Vector2(0.105f, 0.30f), new Vector2(0.190f, 0.37f), new Vector2(0.250f, 0.39f),
                new Vector2(0.246f, 0.384f), new Vector2(0.182f, 0.362f), new Vector2(0.096f, 0.288f), new Vector2(0.045f, 0.18f), new Vector2(0f, 0.10f),
            }, 32, smooth: true);
            m.Pipe(M.ToyBrass, 0.008f, V(0.20f, 0.80f, 0.02f), V(0.29f, 0.80f, 0.02f), V(0.29f, 0.72f, 0.02f), V(0.33f, 0.72f, 0.02f));
            m.Collider(V(0f, 0.55f, 0f), V(0.60f, 1.10f, 0.48f));
        }

        // ---------------- Archivo ----------------

        public const float CabinetWidth = 0.47f;

        /// <summary>Archivador de cuatro cajones; alguno abierto con las carpetas asomando. Espalda en +Z.</summary>
        public static void FilingCabinet(PropMesh m, int seed, bool solid = true)
        {
            const float w = CabinetWidth - 0.012f, h = 1.34f, d = 0.60f;
            var rng = new System.Random(seed * 131);
            var paint = seed % 5 == 0 ? M.MetalTeal : M.MetalGrey;
            m.Box(paint, V(0f, h * 0.5f, 0.01f), V(w, h, d - 0.02f), 0.008f);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.05f + (i + 0.5f) * 0.32f, pull = rng.NextDouble() < 0.24 ? 0.14f + (float)rng.NextDouble() * 0.24f : 0f, z = -d * 0.5f - 0.008f - pull;
                m.Box(paint, V(0f, y, z), V(w - 0.03f, 0.30f, 0.022f), 0.006f);
                m.Box(M.MetalBare, V(0f, y + 0.02f, z - 0.026f), V(0.14f, 0.018f, 0.02f), 0.005f);
                m.Box(M.Paper, V(0f, y + 0.09f, z - 0.0125f), V(0.12f, 0.05f, 0.003f), 0f);
                if (pull <= 0f) continue;
                m.Box(M.MetalDark, V(0f, y - 0.10f, z + pull * 0.5f), V(w - 0.06f, 0.05f, pull), 0.002f);
                foreach (float s in new[] { -1f, 1f }) m.Box(paint, V(s * (w * 0.5f - 0.03f), y - 0.02f, z + pull * 0.5f), V(0.012f, 0.18f, pull), 0.002f);
                for (int k = 0; k < Mathf.FloorToInt(pull / 0.026f); k++)
                    m.Box(k % 3 == 0 ? M.Paper : M.Cardboard, V((float)rng.NextDouble() * 0.03f, y + 0.02f + (float)rng.NextDouble() * 0.05f, z + 0.03f + k * 0.026f), V(w - 0.10f, 0.22f, 0.012f), 0.002f, Quaternion.Euler((float)rng.NextDouble() * 16f - 8f, 0f, (float)rng.NextDouble() * 6f - 3f));
            }
            // Lo que se dejó encima.
            if (seed % 3 == 0) m.Box(M.Cardboard, V(0.02f, h + 0.12f, 0.02f), V(0.36f, 0.24f, 0.42f), 0.008f, Quaternion.Euler(0f, seed * 7 % 21 - 10f, 0f));
            else if (seed % 3 == 1)
                for (int k = 0; k < 5; k++) m.Box(k % 2 == 0 ? M.Cardboard : M.Paper, V(0f, h + 0.012f + k * 0.022f, -0.04f), V(0.25f, 0.020f, 0.33f), 0.003f, Quaternion.Euler(0f, (float)rng.NextDouble() * 40f - 20f, 0f));
            if (solid) m.Collider(V(0f, h * 0.5f, 0f), V(CabinetWidth, h, d + 0.02f));
        }

        /// <summary>Archivador volcado de espaldas, con todo lo que llevaba por el suelo. A lo largo de X.</summary>
        public static void ToppledCabinet(PropMesh m, int seed)
        {
            Local(m, V(-0.66f, 0.30f, 0f), Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(90f, 0f, 0f), () => FilingCabinet(m, seed, solid: false));
            var rng = new System.Random(seed);
            for (int i = 0; i < 26; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 0.45f + (float)rng.NextDouble() * 0.85f;
                m.Box(i % 4 == 0 ? M.Cardboard : M.Paper, V(0.15f + Mathf.Cos(a) * r, 0.004f + i * 0.0006f, Mathf.Sin(a) * r * 0.9f), V(0.22f, 0.002f, 0.30f), 0f, Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f));
            }
            m.Collider(V(0f, 0.32f, 0f), V(1.40f, 0.66f, 0.50f));
        }

        // ---------------- Pasillo ----------------

        /// <summary>Ventana con reja, cristal lechoso y tablones clavados a medias: por las rendijas entra la luna. Pared en +Z.</summary>
        public static void BoardedWindow(PropMesh m, float width, float height, float sill)
        {
            float y = sill + height * 0.5f;
            m.Box(M.GlowMoon, V(0f, y, -0.012f), V(width, height, 0.02f), 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.MetalRust, V(s * (width * 0.5f + 0.04f), y, -0.05f), V(0.09f, height + 0.17f, 0.10f), 0.012f);
                m.Box(M.MetalRust, V(0f, y + s * (height * 0.5f + 0.04f), -0.05f), V(width + 0.17f, 0.09f, s < 0f ? 0.20f : 0.10f), 0.012f);
            }
            for (int i = 1; i < 8; i++) m.Cylinder(M.MetalRust, V(-width * 0.5f + width * i / 8f, sill, -0.045f), V(-width * 0.5f + width * i / 8f, sill + height, -0.045f), 0.011f, 8, 0f);
            foreach (var (h, tilt, shift) in new[] { (0.16f, -7f, -0.05f), (0.44f, 4f, 0.06f), (0.86f, 11f, -0.02f) })
            {
                var turn = Quaternion.Euler(0f, 0f, tilt);
                m.Box(M.WoodWorn, V(shift, sill + height * h, -0.115f - h * 0.02f), V(width + 0.34f, 0.17f, 0.026f), 0.005f, turn);
                foreach (float s in new[] { -1f, 1f }) m.Cylinder(M.MetalBare, V(shift, sill + height * h, -0.115f - h * 0.02f) + turn * V(s * (width * 0.5f + 0.06f), 0f, -0.012f), V(shift, sill + height * h, -0.115f - h * 0.02f) + turn * V(s * (width * 0.5f + 0.06f), 0f, -0.022f), 0.010f, 8);
            }
            // El cuarto tablón se soltó y quedó en el suelo.
            m.Box(M.WoodWorn, V(0.55f, 0.02f, -0.62f), V(1.50f, 0.026f, 0.17f), 0.005f, Quaternion.Euler(0f, 24f, 0f));
        }

        /// <summary>Marco de madera o de metal alrededor de una lámina de pared (corcho, pizarra). Pared en +Z.</summary>
        public static void Framed(PropMesh m, Material picture, Material frame, float width, float height, float y)
        {
            m.Box(M.MetalDark, V(0f, y, -0.012f), V(width, height, 0.02f), 0f);
            m.Panel(picture, V(0f, y, -0.024f), Vector3.back, new Vector2(width, height));
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(frame, V(s * (width * 0.5f + 0.02f), y, -0.022f), V(0.05f, height + 0.09f, 0.044f), 0.008f);
                m.Box(frame, V(0f, y + s * (height * 0.5f + 0.02f), -0.022f), V(width + 0.09f, 0.05f, 0.044f), 0.008f);
            }
        }
    }
}
