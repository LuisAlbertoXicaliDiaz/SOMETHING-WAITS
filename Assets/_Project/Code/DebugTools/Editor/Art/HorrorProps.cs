using System;
using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Lo que cuenta qué pasó aquí: cuerpos, capullos, nido, depósito, quirófano y manchas. Esculpido por código.
    /// Los cuerpos del suelo no tienen colisión: no estorban al huir ni a la navegación.
    /// </summary>
    internal static class HorrorProps
    {
        private static readonly List<ReservedFootprint> reservedBodies = new();

        public static IReadOnlyList<ReservedFootprint> ReservedBodies => reservedBodies;

        public static void ClearReservedBodies() => reservedBodies.Clear();

        private static void RecordBody(Matrix4x4 matrix, Vector3 localCenter, Vector2 halfSize, string kind)
        {
            Vector3 worldCenter = matrix.MultiplyPoint3x4(localCenter);
            float yaw = matrix.rotation.eulerAngles.y;
            reservedBodies.Add(new ReservedFootprint(worldCenter, halfSize, yaw, kind));
        }
        private static Vector3 V(float x, float y, float z) => new(x, y, z);

        // ---------------- Manchas ----------------

        /// <summary>Mancha en el suelo. yaw gira el dibujo.</summary>
        public static void Floor(PropMesh m, Material decal, Vector3 at, float yaw, float w, float d)
        {
            m.At(at + Vector3.up * 0.006f, yaw);
            m.Panel(decal, Vector3.zero, Vector3.up, new Vector2(w, d));
            m.At(Vector3.zero);
        }

        public static void Wall(PropMesh m, Material decal, Vector3 at, Vector3 normal, float w, float h)
        {
            m.At(Vector3.zero);
            m.Panel(decal, at + normal * 0.006f, normal, new Vector2(w, h));
        }

        // ---------------- Cuerpos ----------------

        /// <summary>Cuerpo articulado a mano. Orden: pelvis, pecho, cabeza, codos, manos, rodillas y pies (izq., der.).</summary>
        private static void Body(PropMesh m, Material cloth, params Vector3[] j)
        {
            Vector3 pelvis = j[0], chest = j[1], head = j[2], neck = Vector3.Lerp(chest, head, 0.45f), up = (chest - pelvis).normalized;
            Vector3 side = Vector3.Cross(up, Vector3.Cross(j[8] - j[7], up)).normalized * ((j[8] - j[7]).sqrMagnitude > 0.0001f ? 1f : 0f);
            if (side.sqrMagnitude < 0.5f) side = Vector3.right;
            Vector3 sl = chest + up * 0.10f - side * 0.17f, sr = chest + up * 0.10f + side * 0.17f, hl = pelvis - side * 0.095f, hr = pelvis + side * 0.095f;
            var box = new Bounds(pelvis, Vector3.one * 0.2f);
            foreach (var p in j) box.Encapsulate(new Bounds(p, Vector3.one * 0.36f));

            var torso = Wrinkled(Union(0.09f, Ellipsoid(pelvis, V(0.155f, 0.13f, 0.14f)), Ellipsoid(Vector3.Lerp(pelvis, chest, 0.5f), V(0.135f, 0.14f, 0.12f)), Ellipsoid(chest, V(0.165f, 0.17f, 0.135f)),
                Limb(sl, Vector3.Lerp(sl, j[3], 0.55f), 0.062f, 0.056f), Limb(sr, Vector3.Lerp(sr, j[4], 0.55f), 0.062f, 0.056f),
                Limb(hl, Vector3.Lerp(hl, j[7], 0.86f), 0.092f, 0.072f), Limb(hr, Vector3.Lerp(hr, j[8], 0.86f), 0.092f, 0.072f)), 0.005f, p => 1f);
            m.Sculpt(cloth, torso, box, 0.0145f);

            Vector3 face = Vector3.Cross(side, head - neck).normalized;
            if (face.sqrMagnitude < 0.5f) face = Vector3.up;
            var skull = Union(0.025f, Ellipsoid(head + (head - neck).normalized * 0.035f, V(0.082f, 0.092f, 0.088f)), Ellipsoid(head + face * 0.030f - (head - neck).normalized * 0.030f, V(0.056f, 0.056f, 0.054f)),
                Limb(neck - (head - chest).normalized * 0.05f, head, 0.044f, 0.042f), Ellipsoid(head + face * 0.094f - (head - neck).normalized * 0.005f, V(0.012f, 0.014f, 0.012f)));
            Vector3 eyes = head + face * 0.088f + (head - neck).normalized * 0.022f;
            skull = Cut(skull, Union(0f, Ellipsoid(eyes - side * 0.031f, Vector3.one * 0.019f), Ellipsoid(eyes + side * 0.031f, Vector3.one * 0.019f), Ellipsoid(head + face * 0.085f - (head - neck).normalized * 0.052f, V(0.024f, 0.021f, 0.022f))), 0.006f);
            m.Sculpt(M.CorpseSkin, skull, new Bounds(Vector3.Lerp(head, neck, 0.3f), Vector3.one * 0.42f), 0.0085f);

            for (int s = 0; s < 2; s++)
            {
                Vector3 shoulder = s == 0 ? sl : sr, elbow = j[3 + s], hand = j[5 + s], knee = j[7 + s], foot = j[9 + s];
                Vector3 along = (hand - elbow).normalized, across = Vector3.Cross(along, Vector3.up).normalized;
                if (across.sqrMagnitude < 0.5f) across = Vector3.right;
                var arm = new List<Func<Vector3, float>> { Limb(Vector3.Lerp(shoulder, elbow, 0.45f), elbow, 0.040f, 0.033f), Limb(elbow, hand, 0.034f, 0.022f), Ellipsoid(hand + along * 0.045f, V(0.036f, 0.028f, 0.036f)) };
                for (int f = 0; f < 4; f++)
                {
                    Vector3 k = hand + along * 0.07f + across * (f - 1.5f) * 0.018f;
                    arm.Add(Limb(k, k + along * 0.05f + Vector3.up * 0.012f, 0.0095f, 0.0085f));
                    arm.Add(Limb(k + along * 0.05f + Vector3.up * 0.012f, k + along * 0.078f - Vector3.up * 0.006f, 0.0085f, 0.0065f));
                }
                var ab = new Bounds(elbow, Vector3.one * 0.14f);
                ab.Encapsulate(new Bounds(Vector3.Lerp(shoulder, elbow, 0.45f), Vector3.one * 0.14f));
                ab.Encapsulate(new Bounds(hand + along * 0.09f, Vector3.one * 0.16f));
                m.Sculpt(M.CorpseSkin, Union(0.014f, arm.ToArray()), ab, 0.0085f);
                Vector3 toe = Vector3.Cross(side, foot - knee).normalized;
                if (Vector3.Dot(toe, face) < 0f) toe = -toe;
                var leg = Union(0.02f, Limb(Vector3.Lerp(hl * (1 - s) + hr * s, knee, 0.75f), knee, 0.060f, 0.048f), Limb(knee, foot, 0.048f, 0.030f), Limb(foot, foot + toe * 0.16f, 0.034f, 0.026f));
                var lb = new Bounds(knee, Vector3.one * 0.2f);
                lb.Encapsulate(new Bounds(foot + toe * 0.1f, Vector3.one * 0.22f));
                m.Sculpt(M.CorpseSkin, leg, lb, 0.0105f);
            }
        }

        /// <summary>Sentado contra una pared en +Z, con la cabeza caída.</summary>
        public static void Seated(PropMesh m, Material cloth)
        {
            RecordBody(m.Matrix, V(0f, 0f, -0.56f), new Vector2(0.44f, 0.62f), "Seated");
            Body(m, cloth,
                V(0f, 0.12f, -0.16f), V(0.03f, 0.52f, -0.10f), V(0.09f, 0.76f, -0.22f), V(-0.30f, 0.34f, -0.16f), V(0.34f, 0.36f, -0.22f), V(-0.34f, 0.05f, -0.36f), V(0.30f, 0.08f, -0.50f),
                V(-0.15f, 0.22f, -0.58f), V(0.17f, 0.36f, -0.54f), V(-0.24f, 0.05f, -0.98f), V(0.22f, 0.05f, -0.82f));
        }

        /// <summary>Boca arriba, a lo largo de X, con un brazo estirado hacia donde quería llegar.</summary>
        public static void Sprawled(PropMesh m, Material cloth)
        {
            RecordBody(m.Matrix, V(0.06f, 0f, 0.03f), new Vector2(1.06f, 0.58f), "Sprawled");
            Body(m, cloth,
                V(0f, 0.11f, 0f), V(0.42f, 0.13f, 0.03f), V(0.74f, 0.12f, 0.10f), V(0.66f, 0.07f, -0.34f), V(0.72f, 0.09f, 0.40f), V(0.98f, 0.05f, -0.46f), V(0.46f, 0.05f, 0.52f),
                V(-0.40f, 0.15f, -0.16f), V(-0.36f, 0.22f, 0.22f), V(-0.82f, 0.06f, -0.22f), V(-0.66f, 0.06f, 0.42f));
        }

        /// <summary>
        /// Sujeto de una cápsula, flotando de cara a -Z y sin salirse de 0.36 m de radio. Dormido, encogido y con la cabeza caída;
        /// despierto, con las manos en el cristal y la boca abierta. <paramref name="side"/> (-1 o 1) cambia de lado la deformidad.
        /// </summary>
        public static void Subject(PropMesh m, bool awake, float side)
        {
            var skin = M.CorpseSkin;
            Vector3 hip = V(0f, 1.02f, 0.10f), chest = awake ? V(0f, 1.42f, 0.04f) : V(0f, 1.38f, 0.06f), neck = awake ? V(0f, 1.60f, 0.00f) : V(0f, 1.55f, 0.00f);
            Vector3 head = awake ? V(0.01f * side, 1.74f, -0.09f) : V(0.02f * side, 1.62f, -0.11f);
            var parts = new System.Collections.Generic.List<Func<Vector3, float>>
            {
                Ellipsoid(chest, V(0.135f, 0.155f, 0.095f)), Ellipsoid(Vector3.Lerp(hip, chest, 0.42f), V(0.082f, 0.13f, 0.066f)), Ellipsoid(hip, V(0.115f, 0.085f, 0.085f)),
                Limb(chest + V(0f, 0.10f, 0f), neck + V(0f, 0.03f, -0.02f), 0.060f, 0.046f), Ellipsoid(chest + V(0.12f * side, 0.12f, 0.03f), V(0.085f, 0.075f, 0.075f)), // bulto del hombro
            };
            for (int i = 0; i < 7; i++) parts.Add(Ellipsoid(Vector3.Lerp(hip, chest + V(0f, 0.12f, 0f), i / 6f) + V(0f, 0f, 0.088f), V(0.014f, 0.020f, 0.022f))); // espinazo
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 knee = awake ? V(s * 0.10f, 0.76f, -0.04f) : V(s * 0.09f, 1.06f, -0.24f), ankle = awake ? V(s * 0.08f, 0.50f, 0.10f) : V(s * 0.07f, 0.72f, -0.10f);
                parts.Add(Limb(hip + V(s * 0.065f, -0.02f, 0f), knee, 0.056f, 0.036f));
                parts.Add(Limb(knee, ankle, 0.036f, 0.022f));
                parts.Add(Limb(ankle, ankle + V(0f, -0.06f, -0.09f), 0.022f, 0.016f));
            }
            Func<Vector3, float> body = Union(0.028f, parts.ToArray());
            for (int i = 0; i < 5; i++) // costillas marcadas
                foreach (float s in new[] { -1f, 1f })
                    body = Cut(body, Limb(chest + V(s * 0.030f, 0.055f - i * 0.038f, -0.104f), chest + V(s * 0.135f, 0.035f - i * 0.038f, -0.030f), 0.008f, 0.006f), 0.012f);
            m.Sculpt(skin, body, new Bounds(V(0f, 1.05f, 0f), V(0.74f, 1.40f, 0.74f)), 0.0120f);

            // Brazos: el del lado deforme es más largo y tiene dedos de más.
            foreach (float s in new[] { -1f, 1f })
            {
                bool bad = Mathf.Approximately(s, side);
                Vector3 shoulder = chest + V(s * 0.140f, 0.095f, 0f);
                Vector3 elbow = awake ? V(s * 0.265f, bad ? 1.46f : 1.36f, -0.08f) : V(s * 0.215f, 1.22f, -0.02f);
                Vector3 wrist = awake ? V(s * 0.140f, bad ? 1.80f : 1.52f, -0.285f) : V(-s * 0.035f, bad ? 1.28f : 1.36f, -0.185f);
                Vector3 up = awake ? Vector3.up : V(-s * 0.9f, 0.4f, 0f).normalized, across = awake ? Vector3.right : V(0f, 0.6f, -0.3f).normalized;
                var arm = new System.Collections.Generic.List<Func<Vector3, float>> { Limb(shoulder, elbow, 0.040f, 0.025f), Limb(elbow, wrist, 0.026f, 0.017f), Limb(wrist, wrist + up * 0.055f, 0.020f, 0.026f) };
                int fingers = bad ? 6 : 4;
                for (int i = 0; i < fingers; i++)
                {
                    float f = i / (fingers - 1f) - 0.5f;
                    Vector3 root = wrist + up * 0.065f + across * (f * 0.055f), tip = root + (up + across * (f * 1.1f)).normalized * ((bad ? 0.105f : 0.075f) * (1f - Mathf.Abs(f) * 0.35f)) + V(0f, 0f, awake ? -0.006f : 0f);
                    arm.Add(Limb(root, tip, 0.0095f, 0.0055f));
                }
                m.Sculpt(skin, Union(0.012f, arm.ToArray()), new Bounds(V(s * 0.12f, 1.50f, -0.10f), V(0.62f, 1.00f, 0.66f)), 0.0085f);
            }

            // Cabeza: cráneo grande y vencido hacia un lado, cuencas hundidas y mandíbula caída.
            float drop = awake ? 0.085f : 0.020f;
            Quaternion tilt = awake ? Quaternion.Euler(-8f, 0f, side * 11f) : Quaternion.Euler(42f, 0f, side * 9f);
            Vector3 H(float x, float y, float z) => head + tilt * V(x, y, z);
            static Func<Vector3, float> Ball(Vector3 c, float r) => q => (q - c).magnitude - r;
            Func<Vector3, float> skull = Union(0.030f, Ball(H(0f, 0.035f, 0.010f), 0.104f), Ball(H(0.048f * side, 0.075f, 0.015f), 0.074f), Limb(H(0f, -0.020f, -0.035f), H(0f, -0.070f - drop, -0.040f), 0.066f, 0.040f), Limb(H(0f, -0.03f, 0.04f), neck, 0.052f, 0.048f));
            foreach (float s in new[] { -1f, 1f }) skull = Cut(skull, Ball(H(s * 0.040f, 0.010f, -0.098f), Mathf.Approximately(s, side) ? 0.029f : 0.022f), 0.014f);
            skull = Cut(skull, Limb(H(0f, -0.052f, -0.104f), H(0f, -0.056f - drop, -0.092f), 0.017f, awake ? 0.030f : 0.010f), 0.010f);
            m.Sculpt(skin, skull, new Bounds(head, Vector3.one * 0.50f), 0.0075f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Sphere(M.Visor, H(s * 0.040f, 0.010f, -0.076f), 0.019f, 14);
                if (awake) m.Sphere(M.GuestEye, H(s * 0.040f, 0.010f, -0.088f), 0.0085f, 12);
            }
            m.Sphere(M.Flesh, H(0f, -0.054f - drop * 0.5f, -0.068f), awake ? 0.030f : 0.012f, 14);
            // Tubo que lo mantiene vivo.
            m.Pipe(M.Rubber, 0.012f, V(0f, 2.28f, 0.04f), V(0.05f * side, 2.02f, 0.10f), H(0f, 0.02f, 0.10f));
        }

        /// <summary>Alguien bajo una sábana, sobre una superficie a la altura y. Cabeza en -X.</summary>
        public static void Sheeted(PropMesh m, float y)
        {
            Func<Vector3, float> body = Union(0.09f, Ellipsoid(V(-0.70f, y + 0.07f, 0f), V(0.11f, 0.115f, 0.10f)), Ellipsoid(V(-0.36f, y + 0.06f, 0f), V(0.24f, 0.13f, 0.19f)), Ellipsoid(V(0.02f, y + 0.05f, 0f), V(0.22f, 0.10f, 0.17f)),
                Limb(V(0.05f, y + 0.05f, -0.07f), V(0.76f, y + 0.03f, -0.08f), 0.075f, 0.045f), Limb(V(0.05f, y + 0.05f, 0.07f), V(0.76f, y + 0.03f, 0.08f), 0.075f, 0.045f), Ellipsoid(V(0.80f, y + 0.07f, 0f), V(0.05f, 0.085f, 0.11f)),
                RoundBox(V(0f, y + 0.004f, 0f), V(1.86f, 0.024f, 0.66f), 0.010f), RoundBox(V(-0.05f, y - 0.10f, -0.335f), V(1.5f, 0.22f, 0.016f), 0.006f));
            m.Sculpt(M.Sheet, Wrinkled(body, 0.006f, p => 1f), new Bounds(V(0f, y, 0f), V(2.0f, 0.60f, 0.86f)), 0.014f);
        }

        /// <summary>Bolsa para cadáveres, a lo largo de X. Con colisión solo si se pide.</summary>
        public static void BodyBag(PropMesh m, float y, bool open = false)
        {
            var bag = Wrinkled(Union(0.10f, Ellipsoid(V(-0.72f, y + 0.12f, 0f), V(0.18f, 0.12f, 0.17f)), Ellipsoid(V(-0.30f, y + 0.14f, 0f), V(0.36f, 0.15f, 0.26f)), Ellipsoid(V(0.30f, y + 0.12f, 0f), V(0.42f, 0.12f, 0.21f)), Ellipsoid(V(0.80f, y + 0.12f, 0f), V(0.18f, 0.13f, 0.15f)),
                RoundBox(V(0f, y + 0.05f, 0f), V(2.0f, 0.09f, 0.54f), 0.04f)), 0.007f, p => 1f);
            m.Sculpt(M.BodyBag, bag, new Bounds(V(0f, y + 0.14f, 0f), V(2.2f, 0.42f, 0.76f)), 0.0145f);
            for (int i = 0; i < 26; i++)
            {
                float x = -0.86f + i * 0.068f, h = Mathf.Max(0.10f, 0.285f - 0.10f * Mathf.Abs(x + 0.3f) * Mathf.Abs(x + 0.3f) - 0.03f * Mathf.Clamp01(x));
                if (Mathf.Abs(x) < 0.75f) m.Box(M.MetalBare, V(x, y + h, 0.012f * Mathf.Sin(i)), V(0.05f, 0.008f, 0.014f), 0.002f);
            }
            m.Box(M.Paper, V(0.88f, y + 0.20f, -0.14f), V(0.10f, 0.004f, 0.06f), 0f, Quaternion.Euler(24f, 14f, 8f));
        }

        // ---------------- Nido ----------------

        /// <summary>Capullo colgado del techo con alguien dentro: se adivina la cara y asoma una mano.</summary>
        public static void Cocoon(PropMesh m, float ceiling, float drop, int seed)
        {
            float top = ceiling - drop, mid = top - 0.75f;
            var parts = new List<Func<Vector3, float>> { Ellipsoid(V(0f, mid + 0.36f, 0f), V(0.21f, 0.34f, 0.19f)), Ellipsoid(V(0.02f, mid - 0.18f, 0.01f), V(0.23f, 0.46f, 0.20f)), Limb(V(0f, mid + 0.6f, 0f), V(0f, top + 0.05f, 0f), 0.11f, 0.045f), Ellipsoid(V(0f, mid - 0.60f, 0f), V(0.10f, 0.16f, 0.10f)) };
            for (int i = 0; i < 5; i++)
            {
                float a = seed + i * 1.26f;
                parts.Add(Limb(V(0f, top, 0f), V(Mathf.Cos(a) * (0.2f + 0.08f * i), ceiling, Mathf.Sin(a) * (0.2f + 0.07f * i)), 0.028f, 0.045f));
            }
            var rng = new System.Random(seed);
            for (int i = 0; i < 9; i++)
            {
                // Vueltas de fibra que lo aprietan.
                float y0 = mid + 0.52f - i * 0.125f, a = (float)rng.NextDouble() * 6.28f, r = 0.205f - 0.03f * Mathf.Abs(i - 4f) / 4f;
                for (int k = 0; k < 6; k++)
                {
                    float b = a + k * 0.75f, c = b + 0.75f;
                    parts.Add(Limb(V(Mathf.Cos(b) * r, y0 - k * 0.012f, Mathf.Sin(b) * r), V(Mathf.Cos(c) * r, y0 - (k + 1) * 0.012f, Mathf.Sin(c) * r), 0.017f, 0.015f));
                }
            }
            m.Sculpt(M.Flesh, Cut(Union(0.030f, parts.ToArray()), Ellipsoid(V(0f, mid + 0.44f, -0.20f), V(0.085f, 0.115f, 0.08f)), 0.02f), new Bounds(V(0f, (ceiling + mid - 0.8f) * 0.5f, 0f), V(1.3f, ceiling - mid + 0.8f, 1.3f)), 0.0165f);
            // La cara al fondo del hueco y un brazo que consiguió sacar.
            var face = Cut(Union(0.02f, Ellipsoid(V(0f, mid + 0.44f, -0.085f), V(0.080f, 0.105f, 0.075f)), Ellipsoid(V(0f, mid + 0.43f, -0.163f), V(0.012f, 0.018f, 0.012f))),
                Union(0f, Ellipsoid(V(-0.030f, mid + 0.465f, -0.160f), Vector3.one * 0.018f), Ellipsoid(V(0.030f, mid + 0.465f, -0.160f), Vector3.one * 0.018f), Ellipsoid(V(0f, mid + 0.375f, -0.150f), V(0.024f, 0.034f, 0.03f))), 0.006f);
            m.Sculpt(M.CorpseSkin, face, new Bounds(V(0f, mid + 0.44f, -0.09f), V(0.2f, 0.26f, 0.22f)), 0.0075f);
            var arm = new List<Func<Vector3, float>> { Limb(V(0.16f, mid - 0.05f, -0.10f), V(0.27f, mid - 0.34f, -0.17f), 0.034f, 0.026f), Limb(V(0.27f, mid - 0.34f, -0.17f), V(0.27f, mid - 0.58f, -0.15f), 0.026f, 0.020f), Ellipsoid(V(0.27f, mid - 0.63f, -0.15f), V(0.022f, 0.045f, 0.034f)) };
            for (int f = 0; f < 4; f++) arm.Add(Limb(V(0.27f, mid - 0.66f, -0.175f + f * 0.017f), V(0.265f, mid - 0.74f - 0.01f * (f % 2), -0.18f + f * 0.02f), 0.0095f, 0.0065f));
            m.Sculpt(M.CorpseSkin, Union(0.012f, arm.ToArray()), new Bounds(V(0.22f, mid - 0.40f, -0.14f), V(0.28f, 0.84f, 0.24f)), 0.0085f);
        }

        /// <summary>Masa de carne con raíces que se extienden por el suelo y trepan a la pared en +Z.</summary>
        public static void Growth(PropMesh m, float radius, int seed, bool eggs)
        {
            var rng = new System.Random(seed);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            var parts = new List<Func<Vector3, float>> { Ellipsoid(V(0f, 0.02f, -0.15f), V(radius * 0.42f, radius * 0.20f, radius * 0.34f)), Ellipsoid(V(radius * 0.22f, 0.02f, -0.05f), V(radius * 0.26f, radius * 0.28f, radius * 0.22f)) };
            for (int i = 0; i < 15; i++)
            {
                bool wall = i % 3 == 0;
                float a = wall ? Next(0.25f, 2.9f) : Next(3.0f, 6.4f);
                Vector3 dir = wall ? V(Mathf.Cos(a), Mathf.Sin(a), 0f) : V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 p = wall ? V(dir.x * 0.2f, 0.1f, 0f) : V(dir.x * 0.25f, 0.02f, -0.1f + dir.z * 0.2f);
                float r = Next(0.045f, 0.085f), bend = Next(-0.5f, 0.5f);
                for (int k = 0; k < 5; k++)
                {
                    dir = Quaternion.AngleAxis(bend * 30f + Next(-22f, 22f), wall ? Vector3.forward : Vector3.up) * dir;
                    Vector3 q = p + dir * radius * Next(0.16f, 0.27f);
                    q.y = Mathf.Max(0.005f, q.y);
                    if (q.z > 0f) q.z = 0f;
                    parts.Add(Limb(p, q, r, r * 0.74f));
                    p = q;
                    r *= 0.74f;
                }
            }
            var bounds = new Bounds();
            bounds.SetMinMax(V(-radius * 1.7f, -0.02f, -radius * 1.7f), V(radius * 1.7f, radius * 1.7f, 0.05f));
            m.Sculpt(M.Flesh, Union(0.055f, parts.ToArray()), bounds, 0.026f);
            if (!eggs) return;
            for (int i = 0; i < 7; i++)
            {
                float a = 3.3f + i * 0.46f, r = radius * Next(0.45f, 0.75f), s = Next(0.08f, 0.15f);
                Vector3 c = V(Mathf.Cos(a) * r, s * 0.95f, -0.12f + Mathf.Sin(a) * r * 0.8f);
                m.Sculpt(M.CreatureMouth, Union(0.03f, Ellipsoid(c, V(s, s * 1.35f, s)), Limb(c, V(c.x, 0f, c.z), s * 0.8f, s * 1.1f)), new Bounds(c, Vector3.one * s * 3.2f), 0.014f);
            }
        }

        // ---------------- Depósito y quirófano ----------------

        /// <summary>Nichos refrigerados: cinco columnas por tres filas. Espalda en +Z. Uno queda abierto con alguien dentro.</summary>
        public static void MorgueDrawers(PropMesh m, int openColumn)
        {
            const float w = 0.84f, h = 0.66f, d = 0.72f;
            float x0 = -2.5f * w;
            m.Box(M.MetalGrey, V(0f, 1.10f, d * 0.5f - 0.02f), V(5f * w + 0.08f, 2.20f, 0.04f), 0.006f);
            m.Box(M.MetalGrey, V(0f, 2.17f, 0f), V(5f * w + 0.08f, 0.08f, d), 0.01f);
            m.Box(M.MetalDark, V(0f, 0.05f, 0f), V(5f * w + 0.08f, 0.10f, d), 0.01f);
            for (int c = 0; c <= 5; c++) m.Box(M.MetalGrey, V(x0 + c * w, 1.10f, 0f), V(0.05f, 2.10f, d), 0.006f);
            for (int r = 1; r < 3; r++) m.Box(M.MetalGrey, V(0f, 0.10f + r * h + 0.02f, 0f), V(5f * w, 0.05f, d), 0.006f);
            for (int c = 0; c < 5; c++)
                for (int r = 0; r < 3; r++)
                {
                    Vector3 center = V(x0 + (c + 0.5f) * w, 0.12f + (r + 0.5f) * h, -d * 0.5f);
                    bool open = c == openColumn && r == 1;
                    if (open)
                    {
                        // Puerta abatida a un lado y bandeja fuera.
                        m.Box(M.MetalBare, center + V(-w * 0.5f, 0f, -0.36f), V(0.05f, h - 0.07f, w - 0.08f), 0.01f);
                        m.Box(M.MetalBare, center + V(0.03f, -0.22f, -0.62f), V(0.62f, 0.03f, 1.60f), 0.008f);
                        continue;
                    }
                    m.Box(M.MetalBare, center, V(w - 0.07f, h - 0.06f, 0.05f), 0.012f);
                    m.Box(M.MetalDark, center + V(0.26f, 0f, -0.045f), V(0.04f, 0.20f, 0.05f), 0.01f);
                    m.Box(M.Paper, center + V(-0.18f, 0.12f, -0.027f), V(0.14f, 0.09f, 0.004f), 0f);
                }
            m.Collider(V(0f, 1.1f, 0f), V(5f * w + 0.08f, 2.2f, d));
            if (openColumn >= 0) // sin cajón abierto, este bloque quedaba invisible junto al mueble
                m.Collider(V(x0 + (openColumn + 0.5f) * w, 0.95f, -d * 0.5f - 0.65f), V(0.86f, 0.75f, 1.45f));
        }

        public static void OperatingTable(PropMesh m)
        {
            m.Box(M.MetalDark, V(0f, 0.06f, 0f), V(0.9f, 0.12f, 0.5f), 0.02f);
            m.Cylinder(M.MetalBare, V(0f, 0.1f, 0f), V(0f, 0.80f, 0f), 0.11f, 24, 0.01f);
            m.Box(M.MetalBare, V(0f, 0.82f, 0f), V(1.95f, 0.06f, 0.62f), 0.015f);
            m.Box(M.SuitDark, V(0f, 0.88f, 0f), V(1.90f, 0.07f, 0.56f), 0.025f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.SuitDark, V(-0.42f, 0.88f, s * 0.52f), V(0.15f, 0.05f, 0.50f), 0.02f, Quaternion.Euler(0f, s * 14f, 0f));
            foreach (float x in new[] { -0.42f, 0.10f, 0.62f }) m.Box(M.Rubber, V(x, 0.922f, 0f), V(0.07f, 0.012f, 0.60f), 0.004f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.Rubber, V(-0.40f, 0.912f, s * 0.66f), V(0.17f, 0.014f, 0.06f), 0.004f);
            m.Collider(V(0f, 0.46f, 0f), V(1.95f, 0.92f, 0.64f));
        }

        /// <summary>Lámpara de quirófano colgada del techo. La luz la pone quien la coloca.</summary>
        public static void SurgicalLamp(PropMesh m, float ceiling)
        {
            m.Cylinder(M.MetalWhite, V(0f, ceiling - 0.06f, 0f), V(0f, ceiling, 0f), 0.16f, 28);
            m.Pipe(M.MetalWhite, 0.028f, V(0f, ceiling, 0f), V(0f, ceiling - 0.55f, 0f), V(0.45f, ceiling - 0.70f, 0f), V(0.45f, ceiling - 0.98f, 0f));
            m.At(m.Matrix.MultiplyPoint3x4(V(0.45f, ceiling - 1.06f, 0f)));
            m.Cylinder(M.MetalWhite, V(0f, 0f, 0f), V(0f, 0.10f, 0f), 0.36f, 36, 0.04f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                m.Cylinder(M.TubeOn, V(Mathf.Cos(a) * 0.21f, -0.006f, Mathf.Sin(a) * 0.21f), V(Mathf.Cos(a) * 0.21f, 0.004f, Mathf.Sin(a) * 0.21f), 0.07f, 18, 0f);
            }
        }

        public static void InstrumentTray(PropMesh m, int seed)
        {
            m.Box(M.MetalBare, V(0f, 0.88f, 0f), V(0.62f, 0.02f, 0.42f), 0.004f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.MetalBare, V(0f, 0.90f, s * 0.21f), V(0.62f, 0.035f, 0.012f), 0.003f);
            foreach (float s in new[] { -1f, 1f }) m.Box(M.MetalBare, V(s * 0.31f, 0.90f, 0f), V(0.012f, 0.035f, 0.42f), 0.003f);
            foreach (float x in new[] { -0.26f, 0.26f })
                foreach (float z in new[] { -0.17f, 0.17f }) m.Cylinder(M.MetalBare, V(x, 0.03f, z), V(x, 0.87f, z), 0.012f, 10);
            var rng = new System.Random(seed);
            for (int i = 0; i < 8; i++)
            {
                float x = -0.24f + i * 0.068f, yaw = (float)rng.NextDouble() * 24f - 12f, l = 0.14f + (float)rng.NextDouble() * 0.10f;
                m.Box(M.MetalBare, V(x, 0.897f, 0f), V(0.010f, 0.006f, l), 0.002f, Quaternion.Euler(0f, yaw, 0f));
                if (i % 2 == 0) m.Box(M.MetalBare, V(x, 0.897f, l * 0.45f), V(0.022f, 0.004f, 0.05f), 0.001f, Quaternion.Euler(0f, yaw + 20f, 0f));
            }
            m.Box(M.Sheet, V(0.14f, 0.902f, 0.08f), V(0.20f, 0.012f, 0.16f), 0.004f, Quaternion.Euler(0f, 17f, 0f));
            m.Collider(V(0f, 0.45f, 0f), V(0.62f, 0.90f, 0.42f));
        }

        public static void IvStand(PropMesh m)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                m.Cylinder(M.MetalBare, V(0f, 0.08f, 0f), V(Mathf.Cos(a) * 0.26f, 0.04f, Mathf.Sin(a) * 0.26f), 0.012f, 8);
            }
            m.Cylinder(M.MetalBare, V(0f, 0.06f, 0f), V(0f, 1.95f, 0f), 0.013f, 12);
            m.Cylinder(M.MetalBare, V(-0.16f, 1.95f, 0f), V(0.16f, 1.95f, 0f), 0.008f, 8);
            m.Box(M.GlassGreen, V(0.14f, 1.78f, 0f), V(0.11f, 0.22f, 0.03f), 0.012f);
            m.Pipe(M.Rubber, 0.004f, V(0.14f, 1.67f, 0f), V(0.13f, 1.30f, 0.03f), V(0.20f, 0.92f, 0.10f), V(0.34f, 0.60f, 0.12f), V(0.36f, 0.02f, 0.18f));
        }

        public static void Wheelchair(PropMesh m)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * 0.29f;
                for (int i = 0; i < 18; i++)
                {
                    float a = i * Mathf.PI * 2f / 18f, b = (i + 1) * Mathf.PI * 2f / 18f;
                    m.Cylinder(M.Rubber, V(x, 0.31f + Mathf.Sin(a) * 0.30f, 0.12f + Mathf.Cos(a) * 0.30f), V(x, 0.31f + Mathf.Sin(b) * 0.30f, 0.12f + Mathf.Cos(b) * 0.30f), 0.014f, 8);
                    if (i % 3 == 0) m.Cylinder(M.MetalBare, V(x, 0.31f, 0.12f), V(x, 0.31f + Mathf.Sin(a) * 0.29f, 0.12f + Mathf.Cos(a) * 0.29f), 0.004f, 6);
                }
                m.Pipe(M.MetalBare, 0.013f, V(x * 0.86f, 0.10f, -0.36f), V(x * 0.86f, 0.50f, -0.26f), V(x * 0.86f, 0.50f, 0.22f), V(x * 0.86f, 0.95f, 0.28f), V(x * 0.86f, 0.97f, 0.42f));
                m.Cylinder(M.MetalBare, V(x * 0.86f, 0.70f, -0.20f), V(x * 0.86f, 0.70f, 0.24f), 0.013f, 10);
                m.Box(M.Rubber, V(x * 0.86f, 0.725f, -0.02f), V(0.05f, 0.03f, 0.34f), 0.01f);
                m.Cylinder(M.Rubber, V(x * 0.8f - 0.012f, 0.07f, -0.34f), V(x * 0.8f + 0.012f, 0.07f, -0.34f), 0.07f, 16);
                m.Box(M.MetalDark, V(x * 0.5f, 0.10f, -0.46f), V(0.16f, 0.012f, 0.20f), 0.003f, Quaternion.Euler(-14f, 0f, 0f));
            }
            m.Box(M.SuitDark, V(0f, 0.50f, 0f), V(0.48f, 0.035f, 0.46f), 0.012f);
            m.Box(M.SuitDark, V(0f, 0.75f, 0.255f), V(0.48f, 0.42f, 0.03f), 0.012f, Quaternion.Euler(7f, 0f, 0f));
            m.Box(M.Rubber, V(0f, 0.66f, 0.10f), V(0.52f, 0.05f, 0.012f), 0.003f);
            m.Collider(V(0f, 0.45f, 0f), V(0.64f, 0.9f, 0.8f));
        }

        /// <summary>Bata colgada de una percha: de lejos, alguien de pie.</summary>
        public static void HangingGown(PropMesh m, float top, int seed)
        {
            m.Cylinder(M.MetalBare, V(0f, top, 0f), V(0f, top + 0.30f, 0f), 0.004f, 6);
            float Width(float y) => Mathf.Lerp(0.23f, 0.16f, Mathf.InverseLerp(top - 1.15f, top - 0.25f, y));
            Func<Vector3, float> cloth = p =>
            {
                float a = Mathf.Atan2(p.x, p.z), r = Width(p.y) + 0.016f * Mathf.Sin(a * 8f + seed + p.y * 2f);
                return Mathf.Max((Mathf.Sqrt(p.x * p.x / (r * r) + p.z * p.z / (r * r * 0.22f)) - 1f) * r * 0.45f, Mathf.Max(top - 1.18f + 0.03f * Mathf.Sin(a * 5f) - p.y, p.y - top + 0.06f));
            };
            var gown = Union(0.03f, cloth, Limb(V(-0.12f, top - 0.06f, 0f), V(-0.27f, top - 0.38f, 0f), 0.05f, 0.06f), Limb(V(0.12f, top - 0.06f, 0f), V(0.27f, top - 0.38f, 0f), 0.05f, 0.06f), Limb(V(-0.17f, top - 0.04f, 0f), V(0.17f, top - 0.04f, 0f), 0.04f, 0.04f));
            m.Sculpt(M.GuestGown, gown, new Bounds(V(0f, top - 0.6f, 0f), V(0.80f, 1.34f, 0.40f)), 0.013f);
        }

        /// <summary>Biombo hospitalario: bastidor y tela rasgada.</summary>
        public static void Screen(PropMesh m, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < 3; i++)
            {
                float x = -0.78f + i * 0.78f, yaw = (i % 2 == 0 ? 12f : -12f);
                var rot = Quaternion.Euler(0f, yaw, 0f);
                foreach (float s in new[] { -0.37f, 0.37f }) m.Box(M.MetalBare, V(x, 0.95f, 0f) + rot * V(s, 0f, 0f), V(0.025f, 1.86f, 0.025f), 0.006f, rot);
                foreach (float y in new[] { 0.22f, 1.86f }) m.Box(M.MetalBare, V(x, y, 0f), V(0.74f, 0.022f, 0.022f), 0.005f, rot);
                float torn = (float)rng.NextDouble() * 0.5f;
                m.Box(M.Sheet, V(x, 1.05f + torn * 0.5f, 0f), V(0.71f, 1.60f - torn, 0.010f), 0.003f, rot);
            }
            m.Collider(V(0f, 0.95f, 0f), V(2.3f, 1.9f, 0.16f));
        }
    }
}
