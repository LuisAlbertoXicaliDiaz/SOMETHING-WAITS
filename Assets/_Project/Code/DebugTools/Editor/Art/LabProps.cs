using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Mobiliario del laboratorio. Cada función añade una pieza a la malla dada usando su transformación actual
    /// (<see cref="PropMesh.At"/>). Frente de cada pieza: -Z. Origen: en el suelo, en el centro.
    /// </summary>
    internal static class LabProps
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ---------------- Laboratorio ----------------

        public static void Bench(PropMesh m, float length, bool sink = false)
        {
            float h = 0.90f, d = 0.75f;
            m.Box(M.Ceramic, V(0f, h, 0f), V(length, 0.045f, d), 0.008f);
            m.Box(M.MetalGrey, V(0f, 0.50f, 0.02f), V(length - 0.08f, 0.74f, d - 0.10f), 0.006f);
            m.Box(M.Rubber, V(0f, 0.06f, 0.04f), V(length - 0.10f, 0.12f, d - 0.18f), 0f);
            int doors = Mathf.Max(1, Mathf.RoundToInt(length / 0.6f));
            float w = (length - 0.10f) / doors;
            for (int i = 0; i < doors; i++)
            {
                float x = -length * 0.5f + 0.05f + w * (i + 0.5f);
                m.Box(M.MetalTeal, V(x, 0.40f, -0.315f), V(w - 0.02f, 0.50f, 0.02f), 0.005f);
                m.Box(M.MetalTeal, V(x, 0.755f, -0.315f), V(w - 0.02f, 0.17f, 0.02f), 0.005f);
                m.Box(M.MetalBare, V(x, 0.775f, -0.335f), V(0.14f, 0.012f, 0.018f), 0.004f);
                m.Box(M.MetalBare, V(x + w * 0.36f, 0.48f, -0.335f), V(0.012f, 0.14f, 0.018f), 0.004f);
            }
            if (sink)
            {
                m.Box(M.MetalBare, V(length * 0.28f, h + 0.005f, 0f), V(0.50f, 0.046f, 0.42f), 0.01f);
                m.Box(M.Rubber, V(length * 0.28f, h + 0.0125f, 0f), V(0.42f, 0.034f, 0.34f), 0.01f);
                m.Pipe(M.MetalBare, 0.014f, V(length * 0.28f, h, 0.26f), V(length * 0.28f, h + 0.32f, 0.26f), V(length * 0.28f, h + 0.32f, 0.08f), V(length * 0.28f, h + 0.26f, 0.08f));
            }
            m.Collider(V(0f, h * 0.5f, 0f), V(length, h + 0.04f, d));
        }

        public static void Stool(PropMesh m)
        {
            m.Cylinder(M.Rubber, V(0f, 0.60f, 0f), V(0f, 0.66f, 0f), 0.18f, 24, 0.02f);
            m.Cylinder(M.MetalBare, V(0f, 0.08f, 0f), V(0f, 0.60f, 0f), 0.025f, 14);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var end = V(Mathf.Cos(a) * 0.25f, 0.05f, Mathf.Sin(a) * 0.25f);
                m.Cylinder(M.MetalBare, V(0f, 0.09f, 0f), end, 0.014f, 10);
                m.Sphere(M.Rubber, end - Vector3.up * 0.02f, 0.028f, 10);
            }
            m.Collider(V(0f, 0.33f, 0f), V(0.34f, 0.66f, 0.34f));
        }

        public static void Microscope(PropMesh m, float y)
        {
            m.Box(M.MetalWhite, V(0f, y + 0.02f, 0f), V(0.18f, 0.04f, 0.24f), 0.01f);
            m.Box(M.MetalWhite, V(0f, y + 0.18f, 0.085f), V(0.06f, 0.30f, 0.06f), 0.012f);
            m.Box(M.MetalWhite, V(0f, y + 0.31f, 0.03f), V(0.065f, 0.06f, 0.17f), 0.012f);
            m.Box(M.MetalDark, V(0f, y + 0.135f, -0.01f), V(0.13f, 0.014f, 0.13f), 0.003f);
            m.Cylinder(M.MetalDark, V(0f, y + 0.17f, -0.03f), V(0f, y + 0.29f, -0.03f), 0.020f, 14);
            m.Cylinder(M.MetalDark, V(0f, y + 0.33f, -0.02f), V(0f, y + 0.45f, -0.10f), 0.019f, 14);
            m.Cylinder(M.MetalBare, V(-0.05f, y + 0.12f, 0.085f), V(0.05f, y + 0.12f, 0.085f), 0.022f, 14);
        }

        public static void Glassware(PropMesh m, float y, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.32f + i * 0.13f + (float)rng.NextDouble() * 0.04f, z = -0.10f + (float)rng.NextDouble() * 0.20f;
                float r = 0.025f + (float)rng.NextDouble() * 0.018f, h = 0.09f + (float)rng.NextDouble() * 0.10f;
                if (i % 3 == 1)
                {
                    // Matraz
                    m.Lathe(M.Glass, V(x, y, z), Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(0.055f, 0f), new Vector2(0.058f, 0.01f), new Vector2(0.018f, 0.11f), new Vector2(0.018f, 0.16f), new Vector2(0.023f, 0.165f) }, 20);
                    m.Lathe(M.GlassGreen, V(x, y + 0.004f, z), Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(0.052f, 0f), new Vector2(0.036f, 0.045f), new Vector2(0f, 0.045f) }, 20);
                }
                else
                {
                    m.Lathe(M.Glass, V(x, y, z), Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(r, 0f), new Vector2(r, h), new Vector2(r + 0.004f, h + 0.004f) }, 18);
                    if (i % 2 == 0) m.Cylinder(M.Ceramic, V(x, y + h, z), V(x, y + h + 0.02f, z), r + 0.003f, 18, 0.004f);
                }
            }
        }

        public static void TubeRack(PropMesh m, float y)
        {
            m.Box(M.MetalBare, V(0f, y + 0.10f, 0f), V(0.30f, 0.01f, 0.10f), 0.002f);
            m.Box(M.MetalBare, V(0f, y + 0.01f, 0f), V(0.30f, 0.02f, 0.10f), 0.003f);
            m.Box(M.MetalBare, V(-0.145f, y + 0.06f, 0f), V(0.01f, 0.11f, 0.10f), 0.002f);
            m.Box(M.MetalBare, V(0.145f, y + 0.06f, 0f), V(0.01f, 0.11f, 0.10f), 0.002f);
            for (int i = 0; i < 12; i++)
            {
                var p = V(-0.115f + i % 6 * 0.046f, y + 0.02f, i < 6 ? -0.022f : 0.022f);
                m.Cylinder(i % 4 == 1 ? M.GlassGreen : M.Glass, p, p + Vector3.up * 0.13f, 0.010f, 10, 0f);
                m.Cylinder(i % 3 == 0 ? M.MetalRed : M.Rubber, p + Vector3.up * 0.13f, p + Vector3.up * 0.145f, 0.011f, 10, 0.002f);
            }
        }

        public static void Monitor(PropMesh m, float y, string screen)
        {
            m.Box(M.Plastic, V(0f, y + 0.01f, 0.06f), V(0.24f, 0.02f, 0.17f), 0.006f);
            m.Box(M.Plastic, V(0f, y + 0.10f, 0.08f), V(0.05f, 0.18f, 0.035f), 0.006f);
            m.Box(M.Plastic, V(0f, y + 0.34f, 0.045f), V(0.58f, 0.37f, 0.045f), 0.012f);
            m.Panel(M.Image(screen, 1.5f), V(0f, y + 0.345f, 0.0215f), Vector3.back, new Vector2(0.53f, 0.32f));
            m.Box(M.Plastic, V(0f, y + 0.012f, -0.17f), V(0.42f, 0.022f, 0.14f), 0.005f);
            for (int r = 0; r < 4; r++) m.Box(M.Rubber, V(0f, y + 0.026f, -0.222f + r * 0.034f), V(0.39f, 0.008f, 0.026f), 0.003f);
        }

        public static void Papers(PropMesh m, float y, int seed, float spread = 0.25f)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < 5; i++)
                m.Box(M.Paper, V(((float)rng.NextDouble() - 0.5f) * 2f * spread, y + 0.002f + i * 0.0015f, ((float)rng.NextDouble() - 0.5f) * 1.2f * spread),
                    V(0.21f, 0.001f, 0.297f), 0f, Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f));
        }

        public static void FumeHood(PropMesh m)
        {
            Bench(m, 1.6f);
            m.Box(M.MetalWhite, V(-0.77f, 1.65f, 0.02f), V(0.06f, 1.46f, 0.72f), 0.01f);
            m.Box(M.MetalWhite, V(0.77f, 1.65f, 0.02f), V(0.06f, 1.46f, 0.72f), 0.01f);
            m.Box(M.MetalWhite, V(0f, 1.65f, 0.36f), V(1.5f, 1.46f, 0.03f), 0.005f);
            m.Box(M.MetalWhite, V(0f, 2.26f, 0f), V(1.6f, 0.26f, 0.76f), 0.015f);
            m.Box(M.Glass, V(0f, 1.78f, -0.31f), V(1.46f, 0.66f, 0.012f), 0f);
            m.Box(M.MetalBare, V(0f, 1.44f, -0.31f), V(1.48f, 0.04f, 0.03f), 0.006f);
            m.Cylinder(M.MetalGrey, V(0f, 2.38f, 0.05f), V(0f, 3.2f, 0.05f), 0.16f, 22);
            m.Collider(V(0f, 1.65f, 0.02f), V(1.6f, 1.5f, 0.74f));
        }

        /// <summary>Cilindro de cristal con un espécimen en suspensión.</summary>
        /// <param name="figure">Falso: la silueta va aparte, para poder moverla.</param>
        public static void SpecimenTank(PropMesh m, bool broken, bool figure = true, bool hair = false)
        {
            m.Cylinder(M.MetalDark, V(0f, 0f, 0f), V(0f, 0.42f, 0f), 0.48f, 30, 0.03f);
            m.Cylinder(M.Hazard, V(0f, 0.28f, 0f), V(0f, 0.34f, 0f), 0.485f, 30, 0.004f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                m.Cylinder(M.MetalBare, V(Mathf.Cos(a) * 0.43f, 0.40f, Mathf.Sin(a) * 0.43f), V(Mathf.Cos(a) * 0.43f, 2.30f, Mathf.Sin(a) * 0.43f), 0.02f, 10);
            }
            m.Cylinder(M.MetalDark, V(0f, 2.28f, 0f), V(0f, 2.62f, 0f), 0.48f, 30, 0.03f);
            m.Pipe(M.MetalGrey, 0.05f, V(0f, 2.6f, 0f), V(0f, 3.2f, 0f));
            if (broken)
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.7f, h = 0.10f + i * 37 % 5 * 0.06f;
                    m.Box(M.Glass, V(Mathf.Cos(a) * 0.40f, 0.42f + h * 0.5f, Mathf.Sin(a) * 0.40f), V(0.22f, h, 0.01f), 0f, Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, i % 3 * 9f));
                    m.Box(M.Glass, V(Mathf.Cos(a * 1.7f) * (0.6f + i * 0.05f), 0.008f, Mathf.Sin(a * 1.7f) * (0.6f + i * 0.05f)), V(0.12f, 0.008f, 0.07f), 0f, Quaternion.Euler(0f, i * 50f, 0f));
                }
            }
            else
            {
                m.Cylinder(M.GlassGreen, V(0f, 0.42f, 0f), V(0f, 2.28f, 0f), 0.40f, 30, 0f);
                if (figure) HorrorProps.Subject(m, awake: false, hair);
            }
            m.Collider(V(0f, 1.31f, 0f), V(0.86f, 2.62f, 0.86f));
        }

        // ---------------- Almacén y servicio ----------------

        public static void Shelf(PropMesh m, float length, int seed)
        {
            const float h = 2.2f, d = 0.55f;
            foreach (float x in new[] { -length * 0.5f, length * 0.5f })
                foreach (float z in new[] { -d * 0.5f, d * 0.5f })
                    m.Box(M.MetalTeal, V(x, h * 0.5f, z), V(0.045f, h, 0.045f), 0.004f);
            var rng = new System.Random(seed);
            for (int s = 0; s < 4; s++)
            {
                float y = 0.18f + s * 0.62f;
                m.Box(M.MetalGrey, V(0f, y, 0f), V(length, 0.035f, d), 0.005f);
                float x = -length * 0.5f + 0.12f;
                while (x < length * 0.5f - 0.30f && s < 3)
                {
                    float w = 0.22f + (float)rng.NextDouble() * 0.28f, bh = 0.16f + (float)rng.NextDouble() * 0.26f;
                    if (x + w > length * 0.5f - 0.05f) break;
                    int kind = rng.Next(5);
                    if (kind < 3)
                    {
                        var mat = kind == 0 ? M.Cardboard : kind == 1 ? M.MetalGrey : M.Cardboard;
                        m.Box(mat, V(x + w * 0.5f, y + 0.018f + bh * 0.5f, 0f), V(w, bh, 0.38f), 0.008f, Quaternion.Euler(0f, (float)rng.NextDouble() * 10f - 5f, 0f));
                        if (kind != 1) m.Box(M.Paper, V(x + w * 0.5f, y + 0.02f + bh * 0.5f, -0.205f), V(0.10f, 0.07f, 0.004f), 0f);
                    }
                    else if (kind == 3)
                        m.Cylinder(M.MetalBare, V(x + 0.11f, y + 0.018f, 0f), V(x + 0.11f, y + 0.018f + bh, 0f), 0.10f, 20);
                    x += w + 0.06f + (float)rng.NextDouble() * 0.12f;
                }
            }
            m.Collider(V(0f, h * 0.5f, 0f), V(length + 0.05f, h, d + 0.04f));
        }

        public static void Crate(PropMesh m, float size, float y = 0f)
        {
            float s = size;
            m.Box(M.CratePanel, V(0f, y + s * 0.5f, 0f), V(s - 0.04f, s - 0.04f, s - 0.04f), 0.01f);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    m.Box(M.MetalYellow, V(x * (s * 0.5f - 0.03f), y + s * 0.5f, z * (s * 0.5f - 0.03f)), V(0.07f, s, 0.07f), 0.01f);
            foreach (float k in new[] { 0.035f, s - 0.035f })
            {
                foreach (float x in new[] { -1f, 1f }) m.Box(M.MetalYellow, V(x * (s * 0.5f - 0.03f), y + k, 0f), V(0.07f, 0.07f, s - 0.12f), 0.01f);
                foreach (float z in new[] { -1f, 1f }) m.Box(M.MetalYellow, V(0f, y + k, z * (s * 0.5f - 0.03f)), V(s - 0.12f, 0.07f, 0.07f), 0.01f);
            }
            // Refuerzos centrales oscuros y etiqueta de carga en dos caras.
            foreach (float z in new[] { -1f, 1f })
                m.Box(M.MetalDark, V(0f, y + s * 0.5f, z * (s * 0.5f - 0.018f)), V(s - 0.14f, 0.055f, 0.016f), 0.004f);
            foreach (float x in new[] { -1f, 1f })
                m.Box(M.MetalDark, V(x * (s * 0.5f - 0.018f), y + s * 0.5f, 0f), V(0.016f, 0.055f, s - 0.14f), 0.004f);
            float lw = Mathf.Clamp(s * 0.24f, 0.12f, 0.24f), lh = lw * 0.65f;
            m.Box(M.Paper, V(s * 0.16f, y + s * 0.72f, -s * 0.5f + 0.016f), V(lw, lh, 0.006f), 0f);
            m.Box(M.Paper, V(-s * 0.5f + 0.016f, y + s * 0.72f, s * 0.16f), V(0.006f, lh, lw), 0f);
            m.Collider(V(0f, y + s * 0.5f, 0f), V(s, s, s));
        }

        public static void Barrel(PropMesh m, Material mat)
        {
            m.Lathe(mat, V(0f, 0f, 0f), Vector3.up, new[]
            {
                new Vector2(0f, 0.02f), new Vector2(0.27f, 0.02f), new Vector2(0.285f, 0f), new Vector2(0.29f, 0.02f), new Vector2(0.28f, 0.04f),
                new Vector2(0.28f, 0.28f), new Vector2(0.293f, 0.295f), new Vector2(0.28f, 0.31f), new Vector2(0.28f, 0.57f), new Vector2(0.293f, 0.585f), new Vector2(0.28f, 0.60f),
                new Vector2(0.28f, 0.84f), new Vector2(0.29f, 0.86f), new Vector2(0.285f, 0.88f), new Vector2(0.265f, 0.86f), new Vector2(0f, 0.86f),
            }, 30);
            m.Cylinder(M.MetalBare, V(0.14f, 0.86f, 0f), V(0.14f, 0.885f, 0f), 0.035f, 14);
            m.Collider(V(0f, 0.44f, 0f), V(0.50f, 0.88f, 0.50f));
        }

        public static void Locker(PropMesh m, int count)
        {
            const float w = 0.40f, h = 1.95f, d = 0.5f;
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * 0.5f) * w;
                m.Box(M.MetalTeal, V(x, h * 0.5f + 0.05f, 0f), V(w - 0.006f, h, d), 0.008f);
                bool ajar = i == count / 2 && count > 2;
                if (ajar)
                {
                    m.Box(M.Rubber, V(x, h * 0.5f + 0.05f, -d * 0.5f), V(w - 0.06f, h - 0.1f, 0.01f), 0f);
                    m.Box(M.MetalTeal, V(x + w * 0.30f, h * 0.5f + 0.05f, -d * 0.5f - 0.15f), V(w - 0.05f, h - 0.08f, 0.02f), 0.004f, Quaternion.Euler(0f, 62f, 0f));
                }
                else
                {
                    m.Box(M.MetalTeal, V(x, h * 0.5f + 0.05f, -d * 0.5f - 0.006f), V(w - 0.05f, h - 0.08f, 0.02f), 0.005f);
                    for (int k = 0; k < 5; k++) m.Box(M.Rubber, V(x, 1.74f - k * 0.035f, -d * 0.5f - 0.016f), V(0.18f, 0.010f, 0.004f), 0f);
                    m.Box(M.MetalBare, V(x + 0.12f, 1.02f, -d * 0.5f - 0.025f), V(0.025f, 0.10f, 0.02f), 0.005f);
                }
            }
            m.Box(M.Rubber, V(0f, 0.03f, 0.02f), V(w * count - 0.02f, 0.06f, d - 0.06f), 0f);
            m.Collider(V(0f, 1f, 0f), V(w * count, 2f, d));
        }

        /// <summary>Taquilla grande en la que cabe una persona. Franja y tirador ámbar: se distingue de las cerradas.</summary>
        public static void HideLocker(PropMesh m, bool wood = false)
        {
            Material shell = wood ? M.BoardsDark : M.MetalGrey;
            Material floor = wood ? M.WoodWorn : M.MetalDark;
            const float w = 0.80f, h = 2.05f, d = 0.66f, t = 0.025f;
            foreach (float s in new[] { -1f, 1f }) m.Box(shell, V(s * (w - t) * 0.5f, h * 0.5f + 0.04f, 0.01f), V(t, h, d - 0.02f), 0.006f);
            m.Box(shell, V(0f, h * 0.5f + 0.04f, d * 0.5f - t * 0.5f), V(w, h, t), 0.006f);
            m.Box(shell, V(0f, h + 0.04f - t * 0.5f, 0.01f), V(w, t, d - 0.02f), 0.006f);
            m.Box(floor, V(0f, 0.055f, 0.01f), V(w, 0.03f, d - 0.02f), 0.006f);
            // Por dentro: barra, una percha torcida y arañazos.
            m.Cylinder(M.MetalBare, V(-w * 0.5f + t, 1.86f, 0.10f), V(w * 0.5f - t, 1.86f, 0.10f), 0.012f, 10);
            m.Pipe(M.MetalBare, 0.004f, V(0.12f, 1.87f, 0.10f), V(0.12f, 1.80f, 0.10f), V(0.26f, 1.73f, 0.13f), V(-0.02f, 1.73f, 0.08f), V(0.12f, 1.80f, 0.10f));
            m.Box(M.Rubber, V(0f, 0.02f, 0.02f), V(w - 0.06f, 0.04f, d - 0.08f), 0f);
            m.Collider(V(0f, 1.05f, 0f), V(w, 2.1f, d + 0.04f));
        }

        /// <summary>Puerta de la taquilla. El origen está en la bisagra (lado izquierdo de frente a ella).</summary>
        public static void HideLockerDoor(PropMesh m, bool wood = false)
        {
            Material leaf = wood ? M.Boards : M.MetalTeal;
            Material band = wood ? M.WoodWorn : M.MetalYellow;
            const float w = 0.80f, h = 2.05f;
            float c = w * 0.5f;
            // Rendijas de verdad a la altura de la cara: por ellas se ve si hay alguien dentro.
            const float low = 0.06f, high = 2.07f, from = 1.44f, to = 1.84f, open = 0.46f;
            void Panel(float x, float y0, float y1, float wide) => m.Box(leaf, V(x, (y0 + y1) * 0.5f, 0f), V(wide, y1 - y0, 0.026f), 0.004f);
            Panel(c, low, from, w - 0.02f);
            Panel(c, to, high, w - 0.02f);
            float jamb = (w - 0.02f - open) * 0.5f;
            foreach (float s in new[] { -1f, 1f }) Panel(c + s * (open + jamb) * 0.5f, from, to, jamb);
            for (int k = 0; k < 7; k++) m.Box(leaf, V(c, 1.812f - k * 0.0575f, -0.004f), V(open + 0.01f, 0.006f, 0.034f), 0.002f, Quaternion.Euler(30f, 0f, 0f));
            for (int k = 0; k < 4; k++) m.Box(M.Rubber, V(c, 0.42f - k * 0.05f, -0.014f), V(0.34f, 0.016f, 0.006f), 0f);
            m.Box(band, V(c, 1.27f, -0.015f), V(w - 0.07f, 0.07f, 0.006f), 0f);
            m.Box(band, V(c + 0.27f, 1.05f, -0.037f), V(0.035f, 0.20f, 0.035f), 0.008f);
            foreach (float y in new[] { 0.35f, 1.75f }) m.Cylinder(M.MetalBare, V(0.02f, y - 0.06f, -0.006f), V(0.02f, y + 0.06f, -0.006f), 0.016f, 10);
        }

        /// <summary>Contenedor industrial con la tapa entreabierta: cabe alguien agachado.</summary>
        public static void HideBin(PropMesh m, bool wood = false)
        {
            Material side = wood ? M.WoodWorn : M.MetalYellow;
            Material trim = wood ? M.BoardsDark : M.MetalDark;
            Material strip = wood ? M.BoardsDark : M.Hazard;
            const float w = 1.30f, d = 0.74f, t = 0.03f;
            foreach (float s in new[] { -1f, 1f }) m.Box(side, V(s * (w - t) * 0.5f, 0.50f, 0.02f), V(t, 0.78f, d), 0.01f);
            foreach (float s in new[] { -1f, 1f }) m.Box(side, V(0f, 0.50f, 0.02f + s * (d - t) * 0.5f), V(w, 0.78f, t), 0.01f);
            m.Box(trim, V(0f, 0.125f, 0.02f), V(w - 0.02f, 0.03f, d - 0.02f), 0f);
            // Reborde y restos en el fondo.
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(trim, V(s * 0.66f, 0.905f, 0.02f), V(0.05f, 0.05f, 0.80f), 0.012f);
                m.Box(trim, V(0f, 0.905f, 0.02f + s * 0.38f), V(1.36f, 0.05f, 0.05f), 0.012f);
            }
            m.Box(M.Cardboard, V(-0.25f, 0.19f, 0.06f), V(0.5f, 0.08f, 0.4f), 0.01f, Quaternion.Euler(4f, 20f, 3f));
            m.Box(M.SuitDark, V(0.28f, 0.18f, -0.02f), V(0.55f, 0.07f, 0.45f), 0.03f, Quaternion.Euler(-3f, -14f, 0f));
            foreach (float x in new[] { -0.42f, 0f, 0.42f }) m.Box(trim, V(x, 0.50f, -0.355f), V(0.07f, 0.74f, 0.04f), 0.01f);
            m.Box(strip, V(0f, 0.78f, -0.378f), V(1.20f, 0.09f, 0.006f), 0f);
            foreach (float x in new[] { -0.5f, 0.5f })
                foreach (float z in new[] { -0.24f, 0.26f }) m.Cylinder(M.Rubber, V(x - 0.03f, 0.06f, z), V(x + 0.03f, 0.06f, z), 0.06f, 16);
            m.Collider(V(0f, 0.58f, 0.01f), V(1.36f, 1.16f, 0.84f));
        }

        /// <summary>Tapa del contenedor, entreabierta. El origen está en la bisagra trasera.</summary>
        public static void HideBinLid(PropMesh m, bool wood = false)
        {
            Material top = wood ? M.BoardsDark : M.MetalYellow;
            m.Box(top, V(0f, 0.02f, -0.40f), V(1.36f, 0.045f, 0.82f), 0.014f);
            m.Box(M.MetalDark, V(0f, -0.005f, -0.40f), V(1.26f, 0.01f, 0.72f), 0f);
            m.Cylinder(M.MetalBare, V(-0.35f, 0f, -0.83f), V(0.35f, 0f, -0.83f), 0.014f, 10);
            foreach (float x in new[] { -0.45f, 0.45f }) m.Cylinder(M.MetalDark, V(x - 0.06f, 0f, 0f), V(x + 0.06f, 0f, 0f), 0.022f, 12);
        }

        /// <summary>Catre con hueco debajo. La manta cuelga un poco por el lado abierto.</summary>
        public static void Cot(PropMesh m, int seed)
        {
            foreach (float x in new[] { -0.96f, 0.96f })
                foreach (float z in new[] { -0.42f, 0.42f }) m.Box(M.MetalDark, V(x, 0.46f, z), V(0.05f, 0.92f, 0.05f), 0.008f);
            foreach (float x in new[] { -0.96f, 0.96f })
                foreach (float y in new[] { 0.66f, 0.88f }) m.Box(M.MetalDark, V(x, y, 0f), V(0.035f, 0.035f, 0.84f), 0.006f);
            m.Box(M.MetalGrey, V(0f, 0.50f, 0f), V(1.92f, 0.05f, 0.88f), 0.01f);
            m.Box(M.Paper, V(0f, 0.585f, 0f), V(1.84f, 0.13f, 0.82f), 0.04f);
            m.Box(M.Paper, V(-0.72f, 0.69f, 0f), V(0.34f, 0.10f, 0.52f), 0.045f);
            float tilt = (seed * 37 % 9) - 4f;
            m.Box(M.SuitDark, V(0.22f, 0.662f, 0f), V(1.34f, 0.035f, 0.86f), 0.012f, Quaternion.Euler(0f, tilt * 0.5f, 0f));
            m.Box(M.SuitDark, V(0.34f, 0.555f, -0.437f), V(0.98f, 0.20f, 0.018f), 0.006f, Quaternion.Euler(-3f, 0f, tilt * 0.4f));
            m.Collider(V(0f, 0.60f, 0f), V(1.97f, 0.26f, 0.90f));
            foreach (float x in new[] { -0.96f, 0.96f }) m.Collider(V(x, 0.46f, 0f), V(0.06f, 0.92f, 0.90f));
        }

        /// <summary>Jardinera con vegetación orgánica de laboratorio (tallos curvos, hojas con nervaduras y helechos) bajo lámpara UV.</summary>
        public static void Planter(PropMesh m, float length, int seed, bool dry)
        {
            // Base metálica con reborde superior y sustrato de tierra orgánica.
            m.Box(M.MetalGrey, V(0f, 0.30f, 0f), V(1.10f, 0.60f, length), 0.02f);
            m.Box(dry ? M.SoilDry : M.Soil, V(0f, 0.605f, 0f), V(0.98f, 0.04f, length - 0.12f), 0.01f);
            m.Box(M.MetalBare, V(0f, 0.625f, length * 0.5f - 0.03f), V(1.12f, 0.06f, 0.06f), 0.01f);
            m.Box(M.MetalBare, V(0f, 0.625f, -length * 0.5f + 0.03f), V(1.12f, 0.06f, 0.06f), 0.01f);
            foreach (float sx in new[] { -0.535f, 0.535f })
                m.Box(M.MetalDark, V(sx, 0.628f, 0f), V(0.045f, 0.045f, length - 0.08f), 0.008f);

            // Líneas finas de riego por goteo sobre la tierra (detalle de laboratorio botánico).
            foreach (float dx in new[] { -0.14f, 0.14f })
                m.Cylinder(M.Rubber, V(dx, 0.630f, -length * 0.5f + 0.12f), V(dx, 0.630f, length * 0.5f - 0.12f), 0.007f, 8, 0f);

            var rng = new System.Random(seed);
            float R01() => (float)rng.NextDouble();
            float Range(float min, float max) => min + (max - min) * R01();

            // 1. Plantas tropicales altas de tallo curvo y hojas anchas con nervaduras.
            for (float z = -length * 0.5f + 0.36f; z < length * 0.5f - 0.24f; z += 0.44f)
            {
                foreach (float sideX in new[] { -0.25f, 0.25f })
                {
                    if (R01() < 0.16f) continue;
                    bool dead = dry ? R01() < 0.88f : R01() < 0.12f;
                    var stemMat = dead ? M.StemDry : M.Stem;
                    var leafMat = dead ? M.LeafDry : M.Leaf;

                    Vector3 foot = V(sideX + Range(-0.08f, 0.08f), 0.618f, z + Range(-0.09f, 0.09f));
                    float h = dead ? Range(0.42f, 0.78f) : Range(0.62f, 1.18f);
                    float bendAngle = Range(0f, 360f) * Mathf.Deg2Rad;
                    float bendAmt = dead ? Range(0.14f, 0.28f) : Range(0.06f, 0.16f);
                    Vector3 bendDir = new Vector3(Mathf.Cos(bendAngle), 0f, Mathf.Sin(bendAngle));

                    // Tallo principal orgánico en curva suave (Loft cónico con 6 segmentos).
                    Vector3[] spine = BuildCurvedStem(m, stemMat, foot, h, bendDir, bendAmt,
                        baseRadius: Range(0.012f, 0.017f), tipRadius: 0.0045f, droopTop: dead ? 0.14f : 0.02f);

                    // Ramita lateral opcional en ejemplares más altos para romper la simetría.
                    if (h > 0.78f && R01() < 0.65f)
                    {
                        Vector3 branchBase = SampleSpine(spine, Range(0.32f, 0.55f));
                        float bAng = bendAngle + Range(1.4f, 4.5f);
                        Vector3 bDir = new Vector3(Mathf.Cos(bAng), 0f, Mathf.Sin(bAng));
                        Vector3[] branch = BuildCurvedStem(m, stemMat, branchBase, h * Range(0.38f, 0.52f), bDir, Range(0.14f, 0.22f),
                            baseRadius: 0.0085f, tipRadius: 0.0035f, droopTop: dead ? 0.08f : 0.01f);
                        AddStemLeaves(m, branch, leafMat, M.LeafDry, dead, rng, count: 4 + rng.Next(3), maxLen: 0.30f, startT: 0.28f);
                    }

                    // Corona de hojas curvadas en espiral áurea a lo largo del tallo principal.
                    int leafCount = dead ? 6 + rng.Next(4) : 10 + rng.Next(5);
                    AddStemLeaves(m, spine, leafMat, M.LeafDry, dead, rng, count: leafCount, maxLen: Range(0.34f, 0.48f), startT: 0.16f);
                }
            }

            // 2. Matas de helechos frondosos en la base y bordes (dan volumen vivo y cuelgan sobre la jardinera).
            for (float z = -length * 0.5f + 0.28f; z < length * 0.5f - 0.22f; z += 0.36f)
            {
                if (R01() < 0.20f) continue;
                bool deadFern = dry ? R01() < 0.90f : R01() < 0.10f;
                var fernMat = deadFern ? M.FernDry : M.Fern;
                float cx = Range(-0.34f, 0.34f);
                Vector3 crown = V(cx, 0.625f, z + Range(-0.08f, 0.08f));

                int fronds = deadFern ? 6 + rng.Next(4) : 9 + rng.Next(5);
                float baseSpin = Range(0f, 360f);
                for (int i = 0; i < fronds; i++)
                {
                    float ring = (float)i / fronds;
                    float yaw = baseSpin + i * 137.5f + Range(-14f, 14f);
                    // Las frondas exteriores salen más abiertas y cuelgan por el borde; las interiores más erguidas.
                    float pitch = deadFern
                        ? Range(14f, 36f)
                        : Mathf.Lerp(-46f, -12f, ring) + Range(-8f, 8f);
                    float len = (deadFern ? Range(0.28f, 0.44f) : Range(0.38f, 0.64f)) * Mathf.Lerp(0.75f, 1.08f, ring);
                    float wid = len * Range(0.32f, 0.42f);
                    var rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(pitch, 0f, Range(-10f, 10f));
                    m.LeafBlade(fernMat, crown + V(0f, Range(0f, 0.025f), 0f), rot, len, wid,
                        arch: deadFern ? 0.06f : Range(0.16f, 0.24f),
                        droop: deadFern ? Range(0.42f, 0.62f) : Range(0.28f, 0.46f),
                        fold: Range(0.12f, 0.22f),
                        twist: Range(-14f, 14f),
                        lengthSegs: 6);
                }
            }

            // 3. Hojas caídas sueltas sobre la tierra húmeda (toque orgánico de laboratorio descuidado).
            int fallen = dry ? 14 : 8;
            for (int i = 0; i < fallen; i++)
            {
                Vector3 at = V(Range(-0.40f, 0.40f), 0.628f, Range(-length * 0.44f, length * 0.44f));
                var rot = Quaternion.Euler(Range(-5f, 5f), Range(0f, 360f), Range(-8f, 8f));
                m.LeafBlade(R01() < 0.75f ? M.LeafDry : M.Leaf, at, rot, Range(0.16f, 0.26f), Range(0.09f, 0.15f),
                    arch: 0.04f, droop: 0.03f, fold: 0.14f, twist: Range(-18f, 18f), lengthSegs: 3);
            }

            // Lámpara de cultivo UV.
            foreach (float z in new[] { -length * 0.4f, length * 0.4f }) m.Cylinder(M.MetalDark, V(0f, 2.36f, z), V(0f, 3.2f, z), 0.008f, 6, 0f);
            m.Box(M.MetalDark, V(0f, 2.34f, 0f), V(0.34f, 0.07f, length * 0.86f), 0.012f);
            m.Box(M.GlowViolet, V(0f, 2.300f, 0f), V(0.12f, 0.012f, length * 0.80f), 0f);
            m.Collider(V(0f, 0.45f, 0f), V(1.12f, 0.90f, length));
        }

        private static Vector3[] BuildCurvedStem(PropMesh m, Material mat, Vector3 foot, float height, Vector3 bendDir,
            float bendAmount, float baseRadius, float tipRadius, float droopTop)
        {
            const int segs = 6;
            const int sides = 6;
            var spine = new Vector3[segs + 1];
            var rings = new Vector3[segs + 1][];
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float curve = Mathf.Sin(t * Mathf.PI * 0.75f) * bendAmount + t * t * bendAmount * 0.45f;
                float y = t * height - t * t * t * droopTop;
                spine[i] = foot + Vector3.up * y + bendDir * curve;
            }

            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float r = Mathf.Lerp(baseRadius, tipRadius, Mathf.Pow(t, 0.85f));
                Vector3 tan = i == 0 ? (spine[1] - spine[0]) : i == segs ? (spine[segs] - spine[segs - 1]) : (spine[i + 1] - spine[i - 1]);
                tan = tan.sqrMagnitude > 1e-8f ? tan.normalized : Vector3.up;
                Vector3 right = Vector3.Cross(tan, Mathf.Abs(tan.z) > 0.9f ? Vector3.right : Vector3.forward).normalized;
                Vector3 fwd = Vector3.Cross(right, tan).normalized;
                rings[i] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = (float)s / sides * Mathf.PI * 2f;
                    rings[i][s] = spine[i] + (right * Mathf.Cos(a) + fwd * Mathf.Sin(a)) * r;
                }
            }
            m.Loft(mat, rings, capStart: false, capEnd: true, smooth: true);
            return spine;
        }

        private static Vector3 SampleSpine(Vector3[] spine, float t)
        {
            float scaled = Mathf.Clamp01(t) * (spine.Length - 1);
            int i = Mathf.Min(spine.Length - 2, Mathf.FloorToInt(scaled));
            return Vector3.Lerp(spine[i], spine[i + 1], scaled - i);
        }

        private static void AddStemLeaves(PropMesh m, Vector3[] spine, Material mainMat, Material dryMat, bool dead,
            System.Random rng, int count, float maxLen, float startT)
        {
            float R01() => (float)rng.NextDouble();
            float spin = R01() * 360f;
            for (int i = 0; i < count; i++)
            {
                float frac = count > 1 ? (float)i / (count - 1) : 0.5f;
                float t = Mathf.Lerp(startT, 0.98f, frac);
                Vector3 node = SampleSpine(spine, t);
                // Hojas inferiores más grandes y caídas; hojas jóvenes arriba más pequeñas y erguidas hacia la luz UV.
                float len = maxLen * Mathf.Lerp(1.05f, 0.48f, frac) * (0.82f + 0.36f * R01());
                float wid = len * (0.50f + 0.16f * R01());
                float yaw = spin + i * 137.5f + (R01() - 0.5f) * 26f;
                float pitch = dead
                    ? 24f + R01() * 34f
                    : Mathf.Lerp(-8f, -44f, frac) + (R01() - 0.5f) * 16f;
                var mat = (!dead && frac < 0.25f && R01() < 0.22f) ? dryMat : mainMat;
                var rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(pitch, 0f, (R01() - 0.5f) * 24f);
                m.LeafBlade(mat, node, rot, len, wid,
                    arch: dead ? 0.05f : 0.12f + 0.08f * R01(),
                    droop: dead ? 0.44f + 0.20f * R01() : Mathf.Lerp(0.32f, 0.14f, frac) + 0.08f * R01(),
                    fold: 0.16f + 0.12f * R01(),
                    twist: (R01() - 0.5f) * 28f,
                    lengthSegs: 5);
            }
        }

        /// <summary>Bomba de agua con motor y volante.</summary>
        public static void Pump(PropMesh m)
        {
            m.Box(M.MetalDark, V(0f, 0.09f, 0f), V(2.1f, 0.18f, 1.1f), 0.02f);
            m.Cylinder(M.MetalTeal, V(-0.95f, 0.66f, 0f), V(0.15f, 0.66f, 0f), 0.40f, 34, 0.06f);
            for (int i = 0; i < 7; i++) m.Cylinder(M.MetalDark, V(-0.80f + i * 0.13f, 0.66f, 0f), V(-0.76f + i * 0.13f, 0.66f, 0f), 0.43f, 30, 0.008f);
            m.Cylinder(M.MetalBare, V(0.15f, 0.66f, 0f), V(0.40f, 0.66f, 0f), 0.09f, 18);
            m.Cylinder(M.MetalRed, V(0.40f, 0.66f, 0f), V(0.82f, 0.66f, 0f), 0.46f, 34, 0.08f);
            m.Pipe(M.MetalGrey, 0.15f, V(0.61f, 1.0f, 0f), V(0.61f, 3.2f, 0f));
            m.Cylinder(M.MetalBare, V(0.61f, 1.55f, 0f), V(0.61f, 1.62f, 0f), 0.22f, 22);
            m.Cylinder(M.MetalYellow, V(0.61f, 1.85f, -0.34f), V(0.61f, 1.85f, -0.31f), 0.17f, 24);
            m.Cylinder(M.MetalBare, V(0.61f, 1.85f, -0.33f), V(0.61f, 1.85f, 0f), 0.022f, 10);
            m.Collider(V(0f, 0.6f, 0f), V(2.1f, 1.2f, 1.1f));
            m.Collider(V(0.61f, 2.1f, 0f), V(0.36f, 2.2f, 0.36f));
        }

        /// <summary>Armario de servidores con testigos.</summary>
        public static void Rack(PropMesh m, int seed)
        {
            m.Box(M.MetalDark, V(0f, 1.05f, 0f), V(0.70f, 2.10f, 0.80f), 0.015f);
            m.Box(M.Plastic, V(0f, 1.05f, -0.402f), V(0.62f, 2.0f, 0.01f), 0.002f);
            var rng = new System.Random(seed);
            for (int i = 0; i < 12; i++)
            {
                float y = 0.16f + i * 0.155f;
                m.Box(M.MetalGrey, V(0f, y, -0.409f), V(0.58f, 0.125f, 0.012f), 0.003f);
                for (int k = 0; k < 5; k++)
                    if (rng.Next(3) == 0) m.Box(rng.Next(4) == 0 ? M.GlowAmber : M.GlowGreen, V(-0.24f + k * 0.035f, y + 0.03f, -0.417f), V(0.012f, 0.010f, 0.004f), 0f);
            }
            m.Collider(V(0f, 1.05f, 0f), V(0.72f, 2.10f, 0.84f));
        }

        public static void Gurney(PropMesh m)
        {
            m.Box(M.MetalBare, V(0f, 0.72f, 0f), V(1.95f, 0.04f, 0.66f), 0.01f);
            m.Box(M.SuitDark, V(0f, 0.79f, 0f), V(1.86f, 0.10f, 0.60f), 0.03f);
            m.Box(M.Paper, V(-0.72f, 0.87f, 0f), V(0.36f, 0.08f, 0.44f), 0.035f);
            foreach (float x in new[] { -0.45f, 0.35f }) m.Box(M.Rubber, V(x, 0.845f, 0f), V(0.06f, 0.012f, 0.64f), 0.004f);
            foreach (float x in new[] { -0.85f, 0.85f })
                foreach (float z in new[] { -0.27f, 0.27f })
                {
                    m.Cylinder(M.MetalBare, V(x, 0.10f, z), V(x, 0.71f, z), 0.018f, 12);
                    m.Cylinder(M.Rubber, V(x, 0.07f, z - 0.018f), V(x, 0.07f, z + 0.018f), 0.07f, 18);
                }
            foreach (float z in new[] { -0.32f, 0.32f }) m.Cylinder(M.MetalBare, V(-0.6f, 0.97f, z), V(0.6f, 0.97f, z), 0.014f, 10);
            foreach (float z in new[] { -0.32f, 0.32f })
                foreach (float x in new[] { -0.6f, 0f, 0.6f }) m.Cylinder(M.MetalBare, V(x, 0.72f, z), V(x, 0.97f, z), 0.010f, 8);
            m.Collider(V(0f, 0.48f, 0f), V(1.95f, 0.96f, 0.68f));
        }

        public static void Desk(PropMesh m, float length)
        {
            m.Box(M.MetalDark, V(0f, 1.05f, -0.30f), V(length, 0.05f, 0.35f), 0.01f);
            m.Box(M.MetalGrey, V(0f, 0.52f, -0.36f), V(length, 1.02f, 0.06f), 0.01f);
            m.Box(M.MetalTeal, V(0f, 0.62f, -0.395f), V(length - 0.12f, 0.60f, 0.015f), 0.005f);
            m.Box(M.MetalGrey, V(0f, 0.74f, 0.08f), V(length, 0.045f, 0.80f), 0.01f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.MetalGrey, V(s * (length * 0.5f - 0.03f), 0.5f, 0f), V(0.06f, 1.0f, 0.90f), 0.01f);
            m.Collider(V(0f, 0.53f, 0f), V(length, 1.06f, 0.96f));
        }

        public static void Chair(PropMesh m)
        {
            m.Box(M.SuitDark, V(0f, 0.46f, 0f), V(0.46f, 0.08f, 0.46f), 0.03f);
            m.Box(M.SuitDark, V(0f, 0.82f, 0.23f), V(0.42f, 0.52f, 0.06f), 0.025f, Quaternion.Euler(8f, 0f, 0f));
            m.Cylinder(M.MetalDark, V(0f, 0.06f, 0f), V(0f, 0.43f, 0f), 0.03f, 12);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                m.Cylinder(M.Plastic, V(0f, 0.08f, 0f), V(Mathf.Cos(a) * 0.28f, 0.04f, Mathf.Sin(a) * 0.28f), 0.02f, 10);
            }
            m.Collider(V(0f, 0.5f, 0.05f), V(0.46f, 1f, 0.5f));
        }

        /// <summary>Cuadro eléctrico de pared. Origen en el centro de la pared.</summary>
        public static void ElectricalPanel(PropMesh m, float y)
        {
            m.Box(M.MetalGrey, V(0f, y, -0.10f), V(0.8f, 1.1f, 0.2f), 0.012f);
            m.Box(M.MetalGrey, V(0f, y, -0.205f), V(0.74f, 1.04f, 0.02f), 0.006f);
            m.Box(M.MetalBare, V(0.30f, y, -0.225f), V(0.02f, 0.14f, 0.02f), 0.005f);
            for (int i = 0; i < 4; i++) m.Cylinder(i == 0 ? M.GlowRed : M.Rubber, V(-0.22f + i * 0.09f, y + 0.36f, -0.215f), V(-0.22f + i * 0.09f, y + 0.36f, -0.23f), 0.018f, 12);
            m.Panel(M.Image("poster_tension"), V(0f, y - 0.10f, -0.2175f), Vector3.back, new Vector2(0.28f, 0.35f));
            foreach (float x in new[] { -0.25f, 0f, 0.25f }) m.Cylinder(M.MetalDark, V(x, y + 0.55f, -0.09f), V(x, 3.2f, -0.09f), 0.028f, 12);
            m.Collider(V(0f, y, -0.11f), V(0.8f, 1.1f, 0.22f));
        }

        public static void Extinguisher(PropMesh m)
        {
            m.Cylinder(M.MetalRed, V(0f, 0.80f, -0.10f), V(0f, 1.22f, -0.10f), 0.075f, 20, 0.03f);
            m.Cylinder(M.MetalDark, V(0f, 1.22f, -0.10f), V(0f, 1.30f, -0.10f), 0.025f, 12);
            m.Box(M.MetalDark, V(0f, 1.31f, -0.13f), V(0.03f, 0.02f, 0.14f), 0.004f);
            m.Pipe(M.Rubber, 0.011f, V(0f, 1.27f, -0.13f), V(0.09f, 1.20f, -0.13f), V(0.09f, 0.92f, -0.12f));
            m.Box(M.MetalBare, V(0f, 1.05f, -0.015f), V(0.18f, 0.06f, 0.03f), 0.004f);
        }

        /// <summary>Celda de contención: tres lados de cristal reforzado contra la pared del fondo (+Z).</summary>
        public static void Cell(PropMesh m, float width, float depth, bool open)
        {
            const float h = 2.7f;
            float x0 = -width * 0.5f, x1 = width * 0.5f, z0 = -depth * 0.5f, z1 = depth * 0.5f;
            m.Box(M.Grate, V(0f, 0.04f, 0f), V(width, 0.08f, depth), 0.01f);
            m.Box(M.MetalDark, V(0f, h + 0.10f, 0f), V(width + 0.16f, 0.20f, depth + 0.08f), 0.02f);
            m.Box(M.GlowRed, V(0f, h + 0.10f, z0 - 0.045f), V(width * 0.5f, 0.03f, 0.01f), 0f);
            foreach (float x in new[] { x0, x1 })
                foreach (float z in new[] { z0, z1 })
                    m.Solid(M.MetalDark, V(x, h * 0.5f, z), V(0.12f, h, 0.12f), 0.015f);
            foreach (float x in new[] { x0, x1 })
            {
                m.Box(M.Glass, V(x, h * 0.5f, 0f), V(0.03f, h, depth - 0.12f), 0f);
                m.Box(M.MetalBare, V(x, 1.1f, 0f), V(0.05f, 0.05f, depth - 0.1f), 0.008f);
                m.Collider(V(x, h * 0.5f, 0f), V(0.06f, h, depth));
            }
            float door = 1.1f, side = (width - door) * 0.5f - 0.06f;
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.Glass, V(s * (door * 0.5f + side * 0.5f), h * 0.5f, z0), V(side, h, 0.03f), 0f);
                m.Collider(V(s * (door * 0.5f + side * 0.5f), h * 0.5f, z0), V(side, h, 0.06f));
                m.Solid(M.MetalDark, V(s * door * 0.5f, h * 0.5f, z0), V(0.08f, h, 0.09f), 0.01f);
            }
            if (!open)
            {
                m.Box(M.Glass, V(0f, h * 0.5f, z0), V(door, h, 0.03f), 0f);
                m.Box(M.Hazard, V(0f, 1.1f, z0), V(door, 0.10f, 0.05f), 0.006f);
                m.Collider(V(0f, h * 0.5f, z0), V(door, h, 0.06f));
            }
            // Camastro.
            m.Box(M.MetalBare, V(0f, 0.42f, z1 - 0.42f), V(width - 0.6f, 0.05f, 0.7f), 0.01f);
            m.Box(M.SuitDark, V(0f, 0.48f, z1 - 0.42f), V(width - 0.66f, 0.09f, 0.64f), 0.03f);
            m.Collider(V(0f, 0.27f, z1 - 0.42f), V(width - 0.6f, 0.54f, 0.7f));
        }

        // ---------------- Instalaciones ----------------

        public static void CableTray(PropMesh m, Vector3 from, Vector3 to)
        {
            Vector3 dir = (to - from).normalized, side = Vector3.Cross(Vector3.up, dir);
            float len = Vector3.Distance(from, to);
            var rot = Quaternion.LookRotation(dir);
            foreach (float s in new[] { -0.16f, 0.16f }) m.Box(M.MetalBare, (from + to) * 0.5f + side * s, V(0.015f, 0.07f, len), 0f, rot);
            for (float d = 0.2f; d < len; d += 0.4f) m.Box(M.MetalBare, from + dir * d - Vector3.up * 0.03f, V(0.32f, 0.012f, 0.03f), 0f, rot);
            for (int i = 0; i < 4; i++)
            {
                Vector3 o = side * (-0.11f + i * 0.07f);
                m.Cylinder(i == 1 ? M.MetalRed : M.Rubber, from + o, to + o, 0.018f + i % 2 * 0.006f, 8, 0f);
            }
        }

        public static void Duct(PropMesh m, Vector3 from, Vector3 to, float w = 0.5f, float h = 0.36f)
        {
            Vector3 dir = (to - from).normalized;
            float len = Vector3.Distance(from, to);
            var rot = Quaternion.LookRotation(dir);
            m.Box(M.MetalBare, (from + to) * 0.5f, V(w, h, len), 0.01f, rot);
            for (float d = 0.02f; d < len; d += 1.5f) m.Box(M.MetalGrey, from + dir * d, V(w + 0.05f, h + 0.05f, 0.05f), 0.006f, rot);
        }

        public static void Vent(PropMesh m, Vector3 center, Vector3 normal, float w, float h)
        {
            var rot = Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up);
            m.Box(M.MetalDark, center, V(w, h, 0.03f), 0.006f, rot);
            int n = Mathf.RoundToInt(h / 0.06f);
            for (int i = 0; i < n; i++) m.Box(M.MetalBare, center + rot * V(0f, -h * 0.5f + (i + 0.5f) * h / n, -0.018f), V(w - 0.06f, 0.02f, 0.02f), 0.002f, rot * Quaternion.Euler(25f, 0f, 0f));
        }

        /// <summary>Cuerpo del generador: motor, radiador, escape, cuadro de mandos y zócalo del fusible (frente -Z).</summary>
        public static void Generator(PropMesh m)
        {
            m.Box(M.MetalDark, V(0f, 0.10f, 0f), V(3.0f, 0.20f, 1.3f), 0.02f);
            m.Box(M.Hazard, V(0f, 0.10f, -0.655f), V(2.9f, 0.12f, 0.01f), 0f);
            m.Box(M.MetalTeal, V(-0.35f, 0.75f, 0.05f), V(1.5f, 1.1f, 0.95f), 0.05f);
            for (int i = 0; i < 6; i++) m.Box(M.MetalDark, V(-0.95f + i * 0.24f, 1.34f, 0.05f), V(0.14f, 0.14f, 0.80f), 0.02f);
            m.Cylinder(M.MetalGrey, V(0.40f, 0.78f, 0.05f), V(1.15f, 0.78f, 0.05f), 0.44f, 34, 0.04f);
            for (int i = 0; i < 5; i++) m.Cylinder(M.MetalDark, V(0.50f + i * 0.13f, 0.78f, 0.05f), V(0.545f + i * 0.13f, 0.78f, 0.05f), 0.46f, 34, 0.008f);
            m.Box(M.MetalGrey, V(1.30f, 0.75f, 0.05f), V(0.28f, 1.1f, 0.9f), 0.02f);
            m.Box(M.MetalDark, V(-1.24f, 0.75f, 0.05f), V(0.26f, 1.15f, 1.05f), 0.02f);
            for (int i = 0; i < 12; i++) m.Box(M.MetalBare, V(-1.375f, 0.27f + i * 0.088f, 0.05f), V(0.02f, 0.03f, 0.95f), 0.004f);
            m.Pipe(M.MetalBare, 0.075f, V(-0.75f, 1.35f, 0.30f), V(-0.75f, 2.35f, 0.30f), V(-0.75f, 2.35f, 0.60f), V(-0.75f, 3.2f, 0.60f));
            m.Pipe(M.Copper, 0.025f, V(0.10f, 1.25f, -0.30f), V(0.10f, 1.45f, -0.30f), V(0.90f, 1.45f, -0.30f), V(0.90f, 1.15f, -0.30f));
            // Cuadro de mandos y zócalo del fusible.
            m.Box(M.MetalGrey, V(0.15f, 1.05f, -0.56f), V(0.95f, 0.80f, 0.22f), 0.02f);
            m.Box(M.Rubber, V(-0.10f, 1.06f, -0.672f), V(0.30f, 0.50f, 0.02f), 0.006f);
            m.Box(M.Copper, V(-0.10f, 0.865f, -0.71f), V(0.14f, 0.03f, 0.10f), 0.005f);
            m.Box(M.Copper, V(-0.10f, 1.245f, -0.71f), V(0.14f, 0.03f, 0.10f), 0.005f);
            for (int i = 0; i < 2; i++)
            {
                m.Cylinder(M.MetalBare, V(0.28f + i * 0.2f, 1.27f, -0.66f), V(0.28f + i * 0.2f, 1.27f, -0.69f), 0.075f, 22);
                m.Cylinder(M.Paper, V(0.28f + i * 0.2f, 1.27f, -0.685f), V(0.28f + i * 0.2f, 1.27f, -0.694f), 0.062f, 22, 0f);
                m.Box(M.MetalRed, V(0.28f + i * 0.2f, 1.29f, -0.697f), V(0.008f, 0.06f, 0.004f), 0f, Quaternion.Euler(0f, 0f, 40f - i * 70f));
            }
            m.Cylinder(M.MetalRed, V(0.38f, 1.00f, -0.66f), V(0.38f, 1.00f, -0.72f), 0.055f, 22, 0.015f);
            m.Panel(M.Image("poster_tension"), V(-0.80f, 0.80f, -0.428f), Vector3.back, new Vector2(0.30f, 0.375f));
            m.Collider(V(0f, 0.78f, 0f), V(3.0f, 1.56f, 1.35f));
        }

        /// <summary>Consola de pie con pantalla inclinada (frente -Z).</summary>
        public static void Console(PropMesh m, string screen)
        {
            m.Box(M.MetalDark, V(0f, 0.05f, 0f), V(0.70f, 0.10f, 0.55f), 0.015f);
            m.Box(M.MetalGrey, V(0f, 0.52f, 0.05f), V(0.52f, 0.90f, 0.34f), 0.02f);
            var tilt = Quaternion.Euler(35f, 0f, 0f);
            m.Box(M.MetalDark, V(0f, 1.12f, 0f), V(0.74f, 0.50f, 0.09f), 0.02f, tilt);
            Vector3 n = tilt * Vector3.back;
            m.Panel(M.Image(screen, 1.6f), V(0f, 1.12f, 0f) + n * 0.0465f + tilt * V(0f, 0.04f, 0f), n, new Vector2(0.60f, 0.34f));
            for (int i = 0; i < 6; i++) m.Box(i == 2 ? M.GlowAmber : M.Rubber, V(0f, 1.12f, 0f) + n * 0.048f + tilt * V(-0.25f + i * 0.1f, -0.185f, 0f), V(0.055f, 0.03f, 0.02f), 0.004f, tilt);
            m.Box(M.Hazard, V(0f, 0.25f, -0.122f), V(0.50f, 0.10f, 0.006f), 0f);
            m.Collider(V(0f, 0.66f, 0f), V(0.74f, 1.32f, 0.5f));
        }
    }
}
