using System;
using System.Collections.Generic;
using SomethingWaits.Creatures.Observer;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// El Observador: un cuerpo negro, seco y larguísimo. Sin boca ni nariz; la cara es un óvalo cubierto de ojos, cosido
    /// de arriba abajo con dientes. Cuando ataca, las dos mitades se abren como postigos y dentro hay un solo ojo.
    /// Diseño propio, esculpido por código mirando a +Z con los pies en y = 0.
    /// </summary>
    internal static class ObserverFactory
    {
        public const string MeshPath = "Assets/_Project/Art/Models/Observer.asset";
        private const float Tall = 0.94f;

        private static Vector3 V(float x, float y, float z) => new(x, y, z);
        private static Vector3 B(float x, float y, float z) => new(x, y * Tall, z);

        // ---- Cara ----
        private static readonly Vector3 Skull = V(0f, 2.045f, 0.012f), Shell = V(0.098f, 0.158f, 0.112f);

        /// <summary>Ojos de la cara: azimut y elevación en grados, radio.</summary>
        private static readonly (float az, float el, float r)[] EyeSpots =
        {
            (-27f, 13f, 0.0215f), (-54f, 25f, 0.0130f), (-24f, 42f, 0.0150f), (-62f, -3f, 0.0165f), (-29f, -17f, 0.0135f), (-57f, -30f, 0.0115f), (-25f, -45f, 0.0165f), (-74f, 46f, 0.0105f), (-82f, 14f, 0.0105f),
            (31f, 5f, 0.0165f), (25f, 28f, 0.0120f), (57f, 14f, 0.0195f), (47f, 47f, 0.0140f), (25f, -27f, 0.0200f), (60f, -19f, 0.0120f), (52f, -46f, 0.0140f), (80f, 37f, 0.0100f), (22f, 57f, 0.0095f),
        };

        private static Vector3 Out(float az, float el)
        {
            float a = az * Mathf.Deg2Rad, e = el * Mathf.Deg2Rad;
            return V(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        }

        private static Vector3 OnShell(float az, float el) => Skull + Vector3.Scale(Shell, Out(az, el));
        private static Vector3 Normal(float az, float el) { var o = Out(az, el); return V(o.x / Shell.x, o.y / Shell.y, o.z / Shell.z).normalized; }

        private static readonly int Fixed = (int)ObserverBone.RightFoot + 1;
        private static readonly int[] FixedParent = { -1, 0, 1, 2, 3, 4, 4, 2, 7, 8, 9, 2, 11, 12, 13, 0, 15, 16, 0, 18, 19 };
        private static readonly Vector3[] FixedRest =
        {
            B(0f, 1.18f, 0f), B(0f, 1.37f, -0.01f), B(0f, 1.62f, -0.015f), B(0f, 1.86f, -0.025f), V(0f, 1.885f, 0.0f),
            V(-0.086f, 2.045f, -0.004f), V(0.086f, 2.045f, -0.004f), // bisagras de la cara
            B(-0.165f, 1.80f, -0.02f), B(-0.205f, 1.33f, -0.04f), B(-0.205f, 0.85f, 0.015f), B(-0.205f, 0.745f, 0.02f),
            B(0.165f, 1.80f, -0.02f), B(0.205f, 1.33f, -0.04f), B(0.205f, 0.85f, 0.015f), B(0.205f, 0.745f, 0.02f),
            B(-0.080f, 1.13f, 0f), B(-0.088f, 0.60f, 0.03f), B(-0.088f, 0.095f, -0.03f),
            B(0.080f, 1.13f, 0f), B(0.088f, 0.60f, 0.03f), B(0.088f, 0.095f, -0.03f),
        };

        private static Vector3 End(int bone)
        {
            if (bone >= Fixed) return Vector3.up * 2f;
            return (ObserverBone)bone switch
            {
                ObserverBone.Head => V(0f, 2.18f, 0.01f),
                ObserverBone.FaceLeft => V(-0.03f, 2.045f, 0.10f),
                ObserverBone.FaceRight => V(0.03f, 2.045f, 0.10f),
                ObserverBone.LeftFingers => B(-0.205f, 0.45f, 0.03f),
                ObserverBone.RightFingers => B(0.205f, 0.45f, 0.03f),
                ObserverBone.LeftFoot => V(-0.095f, 0.02f, 0.16f),
                ObserverBone.RightFoot => V(0.095f, 0.02f, 0.16f),
                _ => FixedRest[bone + 1],
            };
        }

        public static GameObject Build(Transform parent, out Transform[] bones, out SkinnedMeshRenderer renderer)
        {
            var container = PrototypeAssetBuilder.MeshContainer(MeshPath);
            var root = new GameObject("Model");
            root.transform.SetParent(parent, false);
            int total = Fixed + EyeSpots.Length + 1;
            var rest = new Vector3[total];
            var turn = new Quaternion[total];
            bones = new Transform[total];
            for (int i = 0; i < total; i++)
            {
                turn[i] = Quaternion.identity;
                Transform holder;
                string name;
                if (i < Fixed)
                {
                    rest[i] = FixedRest[i];
                    holder = FixedParent[i] < 0 ? root.transform : bones[FixedParent[i]];
                    name = ((ObserverBone)i).ToString();
                }
                else if (i < total - 1)
                {
                    var (az, el, r) = EyeSpots[i - Fixed];
                    rest[i] = OnShell(az, el) - Normal(az, el) * (r * 0.30f);
                    turn[i] = Quaternion.LookRotation(Vector3.Lerp(Normal(az, el), Vector3.forward, 0.35f));
                    holder = bones[(int)(az < 0f ? ObserverBone.FaceLeft : ObserverBone.FaceRight)];
                    name = $"Eye_{i - Fixed + 1}";
                }
                else
                {
                    rest[i] = Skull + V(0f, -0.004f, 0.036f); // el de dentro
                    holder = bones[(int)ObserverBone.Head];
                    name = "Eye_Inner";
                }
                bones[i] = new GameObject(name).transform;
                bones[i].SetParent(holder, false);
                bones[i].SetPositionAndRotation(root.transform.position + rest[i], root.transform.rotation * turn[i]);
            }
            var skin = new SculptedSkin(rest, End);
            Head(skin, rest, turn);
            Body(skin);
            renderer = skin.CreateRenderer(root, "Body", bones, container);
            renderer.localBounds = new Bounds(Vector3.zero, new Vector3(2.8f, 3.4f, 2.8f));
            renderer.quality = SkinQuality.Bone4;
            return root;
        }

        private static Bounds Box(Vector3 min, Vector3 max) { var b = new Bounds(); b.SetMinMax(min, max); return b; }
        private static float Lumps(Vector3 p, float scale) =>
            Mathf.PerlinNoise(p.x * scale + 31f, p.y * scale + p.z * scale * 0.7f + 17f) + Mathf.PerlinNoise(p.z * scale + 71f, p.y * scale * 1.3f + 53f) - 1f;

        private static void Head(SculptedSkin skin, Vector3[] rest, Quaternion[] turn)
        {
            const int head = (int)ObserverBone.Head;
            // ---- Cáscara con párpados abultados y cuencas ----
            var lids = new List<Func<Vector3, float>> { Ellipsoid(Skull, Shell), Ellipsoid(Skull + V(0f, 0.058f, -0.034f), V(0.088f, 0.112f, 0.100f)) };
            var sockets = new List<Func<Vector3, float>>();
            for (int i = 0; i < EyeSpots.Length; i++)
            {
                var (az, el, r) = EyeSpots[i];
                Vector3 c = rest[Fixed + i], n = Normal(az, el);
                lids.Add(Ellipsoid(c + n * (r * 0.12f), Vector3.one * (r * 1.34f)));
                // Abertura almendrada: estirada en horizontal y con cada ojo a su inclinación.
                var frame = Quaternion.Inverse(Quaternion.LookRotation(n) * Quaternion.Euler(0f, 0f, 37f * Mathf.Sin(i * 2.4f)));
                Vector3 radii = V(r * 1.02f, r * 0.74f, r * 1.9f);
                var almond = Ellipsoid(Vector3.zero, radii);
                sockets.Add(p => almond(frame * (p - c - n * (r * 0.9f))));
                sockets.Add(Ellipsoid(c, Vector3.one * (r * 1.03f)));
            }
            // Venas que van de un ojo a otro.
            var veins = new List<Func<Vector3, float>>();
            foreach (var (a, b) in new[] { (0, 2), (0, 4), (2, 7), (1, 8), (3, 5), (4, 6), (9, 13), (10, 12), (11, 14), (13, 15), (12, 16), (9, 10) })
                for (int k = 0; k < 4; k++)
                {
                    Vector3 At(float t)
                    {
                        float az = Mathf.Lerp(EyeSpots[a].az, EyeSpots[b].az, t) + 5f * Mathf.Sin(t * 9f + a), el = Mathf.Lerp(EyeSpots[a].el, EyeSpots[b].el, t);
                        return OnShell(az, el);
                    }
                    veins.Add(Limb(At(k / 4f), At((k + 1) / 4f), 0.0026f, 0.0026f));
                }
            var solid = Union(0.008f, Union(0.010f, lids.ToArray()), Union(0.002f, veins.ToArray()));
            var hollow = Ellipsoid(Skull + V(0f, 0f, 0.004f), Shell - Vector3.one * 0.0150f);
            var sunk = Union(0f, sockets.ToArray());
            float Shelled(Vector3 p) => Mathf.Max(Mathf.Max(solid(p) - 0.0014f * Lumps(p, 60f), -hollow(p)), -sunk(p));
            float Seam(float y) => 0.0030f * Mathf.Sin(y * 74f) + 0.0016f * Mathf.Sin(y * 190f);

            foreach (int s in new[] { -1, 1 })
            {
                int half = (int)(s < 0 ? ObserverBone.FaceLeft : ObserverBone.FaceRight);
                var front = Box(V(s < 0 ? -0.135f : -0.012f, 1.865f, -0.012f), V(s < 0 ? 0.012f : 0.135f, 2.235f, 0.160f));
                skin.Add(LabMaterials.ObserverSkin, p => Mathf.Max(Shelled(p), Mathf.Max(0.0012f - s * (p.x - Seam(p.y)), 0.002f - p.z)), front, 0.0030f, half);
                // Por dentro, carne.
                var inner = Ellipsoid(Skull + V(0f, 0f, 0.004f), Shell - Vector3.one * 0.0140f);
                var core = Ellipsoid(Skull + V(0f, 0f, 0.004f), Shell - Vector3.one * 0.0230f);
                skin.Add(LabMaterials.ObserverFlesh, p => Mathf.Max(Mathf.Max(inner(p) - 0.0012f * Lumps(p, 130f), -core(p)), Mathf.Max(0.0016f - s * (p.x - Seam(p.y)), 0.004f - p.z)), front, 0.0038f, half);

                // ---- Dientes: salen de un borde y se clavan en el otro, como puntadas ----
                var random = new System.Random(77 + s);
                float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                for (int i = 0; i < 17; i++)
                {
                    float el = Mathf.Lerp(-63f, 66f, (i + (s < 0 ? 0f : 0.5f)) / 17f) + Next(-1.2f, 1.2f), length = Next(0.017f, 0.030f) * (i % 4 == 1 ? 1.35f : 1f);
                    Vector3 p0 = OnShell(0f, el), n = Normal(0f, el), up = Vector3.Cross(n, Vector3.right).normalized;
                    var path = new Vector3[7];
                    for (int k = 0; k < 7; k++)
                    {
                        float t = k / 6f;
                        path[k] = p0 + V(s * 0.0090f - s * length * t + Seam(p0.y), 0f, 0f) + n * (-0.0045f + 0.0085f * Mathf.Sin(t * Mathf.PI * 0.85f)) + up * (Next(-0.0006f, 0.0006f) + 0.003f * t * t * (i % 2 == 0 ? 1f : -1f));
                    }
                    skin.Tube(LabMaterials.ObserverTooth, path, Next(0.0028f, 0.0040f), 0.0002f, 8, 1.1f, false, half);
                    // Segunda fila, por dentro: solo se ve al abrirse.
                    for (int k = 0; k < 7; k++) { float t = k / 6f; path[k] = p0 + V(s * 0.012f - s * length * 0.5f * t + Seam(p0.y), 0f, 0f) - n * (0.015f + 0.020f * t); }
                    skin.Tube(LabMaterials.ObserverTooth, path, 0.0032f, 0.0002f, 7, 1.1f, false, half);
                }
            }
            // ---- Nuca ----
            skin.Add(LabMaterials.ObserverSkin, p => Mathf.Max(Shelled(p), p.z - 0.006f), Box(V(-0.125f, 1.865f, -0.165f), V(0.125f, 2.260f, 0.014f)), 0.0046f, head);

            // ---- Dentro: carne y un ojo enorme entre tendones ----
            Vector3 big = rest[rest.Length - 1];
            var pit = Union(0.012f, Ellipsoid(Skull + V(0f, 0f, -0.012f), V(0.074f, 0.130f, 0.052f)), Ellipsoid(big + V(0f, 0f, -0.010f), V(0.055f, 0.055f, 0.040f)));
            for (int i = 0; i < 11; i++)
            {
                float a = i * Mathf.PI * 2f / 11f + 0.2f;
                Vector3 rim = big + V(Mathf.Cos(a) * 0.043f, Mathf.Sin(a) * 0.043f, 0.016f), far = Skull + V(Mathf.Cos(a) * 0.066f, Mathf.Sin(a) * 0.118f, 0.006f);
                pit = Union(0.008f, pit, Limb(rim, far, 0.0060f, 0.0085f));
            }
            pit = Cut(pit, Ellipsoid(big, Vector3.one * 0.0395f), 0.003f);
            skin.Add(LabMaterials.ObserverFlesh, p => pit(p) - 0.0016f * Lumps(p, 110f), Box(Skull + V(-0.085f, -0.145f, -0.07f), Skull + V(0.085f, 0.145f, 0.085f)), 0.0042f, head);

            // ---- Ojos ----
            for (int i = Fixed; i < rest.Length; i++)
            {
                float r = i < rest.Length - 1 ? EyeSpots[i - Fixed].r : 0.0385f;
                Vector3 c = rest[i];
                var back = Quaternion.Inverse(turn[i]);
                skin.AddMapped(LabMaterials.ObserverEye, Ellipsoid(c, Vector3.one * r), new Bounds(c, Vector3.one * (r * 2.3f)), r * 0.14f, p => { Vector3 q = back * (p - c) / (r * 2.04f); return new Vector2(q.x + 0.5f, q.y + 0.5f); }, false, i);
            }
        }

        private static void Body(SculptedSkin skin)
        {
            int hips = (int)ObserverBone.Hips, spine = (int)ObserverBone.Spine, chest = (int)ObserverBone.Chest, neck = (int)ObserverBone.Neck, head = (int)ObserverBone.Head;
            // ---- Tronco: un costillar estrecho sobre una cintura que es casi solo columna ----
            var torso = new List<Func<Vector3, float>>
            {
                Ellipsoid(B(0f, 1.655f, -0.005f), V(0.122f, 0.190f, 0.088f)), Ellipsoid(B(0f, 1.790f, -0.030f), V(0.145f, 0.060f, 0.062f)),
                Limb(B(0f, 1.50f, -0.010f), B(0f, 1.23f, -0.005f), 0.068f, 0.056f), Ellipsoid(B(0f, 1.175f, -0.005f), V(0.112f, 0.078f, 0.072f)),
                Limb(B(0f, 1.80f, -0.025f), V(0f, 1.905f, -0.018f), 0.046f, 0.038f), Limb(V(0f, 1.880f, -0.020f), V(0f, 1.980f, -0.028f), 0.038f, 0.052f),
            };
            var ridges = new List<Func<Vector3, float>>();
            for (int i = 0; i < 17; i++)
            {
                float y = Mathf.Lerp(1.16f, 1.96f, i / 16f);
                ridges.Add(Limb(B(0f, y, -0.066f - 0.030f * Mathf.Exp(-Mathf.Pow((y - 1.66f) / 0.16f, 2f))), B(0f, y - 0.012f, -0.092f - 0.034f * Mathf.Exp(-Mathf.Pow((y - 1.66f) / 0.16f, 2f))), 0.0125f, 0.0045f));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 8; i++)
                {
                    // Costillas: salen de la columna, rodean y caen hacia el esternón.
                    float y = 1.775f - i * 0.037f, wide = 0.128f - 0.0025f * i * i * 0.5f;
                    Vector3 last = B(s * 0.012f, y + 0.012f, -0.084f);
                    for (int k = 1; k <= 6; k++)
                    {
                        float a = k / 6f * 2.75f;
                        Vector3 next = B(s * (0.010f + wide * Mathf.Sin(a)), y + 0.012f - 0.050f * k / 6f, -0.006f - 0.084f * Mathf.Cos(a));
                        ridges.Add(Limb(last, next, 0.0075f, 0.0072f));
                        last = next;
                    }
                }
                ridges.Add(Limb(B(s * 0.018f, 1.790f, 0.042f), B(s * 0.160f, 1.812f, -0.022f), 0.0105f, 0.0130f));
                ridges.Add(Limb(B(s * 0.035f, 1.185f, 0.052f), B(s * 0.110f, 1.240f, 0.010f), 0.0135f, 0.0150f));
                ridges.Add(Limb(B(s * 0.015f, 1.800f, 0.030f), V(s * 0.034f, 1.955f, -0.010f), 0.0075f, 0.0085f));
            }
            var body = Union(0.014f, Union(0.045f, torso.ToArray()), Union(0.004f, ridges.ToArray()));
            // Vientre vacío.
            body = Cut(body, Union(0f, Ellipsoid(B(0f, 1.40f, 0.100f), V(0.080f, 0.110f, 0.058f)), Ellipsoid(B(-0.105f, 1.38f, 0f), V(0.040f, 0.090f, 0.060f)), Ellipsoid(B(0.105f, 1.38f, 0f), V(0.040f, 0.090f, 0.060f))), 0.030f);
            skin.Add(LabMaterials.ObserverSkin, p => body(p) - 0.0022f * Lumps(p, 34f) - 0.0010f * Lumps(p, 95f), Box(V(-0.21f, 1.00f, -0.17f), V(0.21f, 1.99f, 0.13f)), 0.0070f, hips, spine, chest, neck, head);

            foreach (float s in new[] { -1f, 1f })
            {
                int up = (int)(s < 0f ? ObserverBone.LeftUpperArm : ObserverBone.RightUpperArm), leg = (int)(s < 0f ? ObserverBone.LeftThigh : ObserverBone.RightThigh);
                Vector3 shoulder = FixedRest[up], elbow = FixedRest[up + 1], wrist = FixedRest[up + 2], hip = FixedRest[leg], knee = FixedRest[leg + 1], ankle = FixedRest[leg + 2];

                // ---- Brazo: hueso, tendón y nudos ----
                var arm = Union(0.016f,
                    Ellipsoid(shoulder, V(0.036f, 0.044f, 0.038f)), Limb(shoulder, Vector3.Lerp(shoulder, elbow, 0.45f), 0.031f, 0.026f), Limb(Vector3.Lerp(shoulder, elbow, 0.45f), elbow, 0.026f, 0.019f),
                    Ellipsoid(elbow + V(0f, 0f, -0.006f), V(0.026f, 0.032f, 0.030f)), Limb(elbow, Vector3.Lerp(elbow, wrist, 0.4f), 0.024f, 0.023f), Limb(Vector3.Lerp(elbow, wrist, 0.4f), wrist, 0.023f, 0.0145f));
                arm = Union(0.006f, arm, Limb(elbow + V(s * 0.016f, -0.02f, 0.012f), wrist + V(s * 0.008f, 0.02f, 0.008f), 0.0065f, 0.0050f), Limb(shoulder + V(0f, -0.04f, 0.026f), elbow + V(0f, 0.03f, 0.016f), 0.0080f, 0.0060f));
                skin.Add(LabMaterials.ObserverSkin, p => arm(p) - 0.0018f * Lumps(p, 42f), Box(V(Mathf.Min(s * 0.11f, s * 0.26f), wrist.y - 0.02f, -0.10f), V(Mathf.Max(s * 0.11f, s * 0.26f), shoulder.y + 0.07f, 0.07f)), 0.0060f, up, up + 1, chest);

                // ---- Mano: cuatro dedos como patas ----
                var hand = new List<Func<Vector3, float>> { Limb(wrist + V(0f, 0.03f, 0f), wrist + V(0f, -0.03f, 0.002f), 0.0150f, 0.0180f), Ellipsoid(wrist + V(0f, -0.065f, 0.004f), V(0.0130f, 0.046f, 0.032f)) };
                void Finger(Vector3 a, Vector3 b, Vector3 c, Vector3 e, float thick)
                {
                    hand.Add(Union(0.004f, Limb(a, b, 0.0085f * thick, 0.0058f * thick), Ellipsoid(b, Vector3.one * (0.0095f * thick)), Limb(b, c, 0.0058f * thick, 0.0046f * thick), Ellipsoid(c, Vector3.one * (0.0078f * thick)), Limb(c, e, 0.0048f * thick, 0.0034f * thick)));
                    Vector3 dir = (e - c).normalized;
                    var claw = new Vector3[8];
                    for (int k = 0; k < 8; k++) { float t = k / 7f; claw[k] = e - dir * 0.012f + dir * (0.075f * t * thick) + V(-s, 0f, 0f) * (0.024f * t * t); }
                    skin.Tube(LabMaterials.ObserverNail, claw, 0.0048f * thick, 0.0002f, 8, 1.3f, false, up + 3);
                }
                for (int i = 0; i < 4; i++)
                {
                    float z = 0.034f - i * 0.0215f, spread = (1.5f - i) * 0.016f, length = new[] { 0.26f, 0.31f, 0.30f, 0.23f }[i];
                    Vector3 a = wrist + V(0f, -0.092f, z), b = a + V(s * 0.016f, -length * 0.38f, spread), c = b + V(-s * 0.010f, -length * 0.33f, spread * 0.6f), e = c + V(-s * 0.022f, -length * 0.24f, 0f);
                    Finger(a, b, c, e, 1f);
                }
                Finger(wrist + V(0f, -0.035f, 0.024f), wrist + V(-s * 0.010f, -0.090f, 0.066f), wrist + V(-s * 0.020f, -0.150f, 0.082f), wrist + V(-s * 0.032f, -0.205f, 0.080f), 0.95f);
                var palm = Union(0.010f, hand.ToArray());
                skin.Add(LabMaterials.ObserverSkin, palm, Box(wrist + V(-0.06f, -0.415f, -0.095f), wrist + V(0.06f, 0.05f, 0.115f)), 0.0040f, up + 2, up + 3);

                // ---- Pierna ----
                var limb = Union(0.018f,
                    Ellipsoid(hip, V(0.050f, 0.060f, 0.052f)), Limb(hip, Vector3.Lerp(hip, knee, 0.4f), 0.046f, 0.038f), Limb(Vector3.Lerp(hip, knee, 0.4f), knee, 0.038f, 0.024f),
                    Ellipsoid(knee + V(0f, 0f, 0.008f), V(0.030f, 0.038f, 0.034f)), Limb(knee, Vector3.Lerp(knee, ankle, 0.35f) + V(0f, 0f, -0.014f), 0.026f, 0.030f), Limb(Vector3.Lerp(knee, ankle, 0.35f) + V(0f, 0f, -0.014f), ankle, 0.030f, 0.0165f));
                limb = Union(0.006f, limb, Limb(knee + V(0f, 0.02f, 0.032f), ankle + V(0f, 0.03f, 0.016f), 0.0080f, 0.0070f), Limb(hip + V(0f, -0.06f, 0.040f), knee + V(0f, 0.05f, 0.026f), 0.0095f, 0.0075f));
                skin.Add(LabMaterials.ObserverSkin, p => limb(p) - 0.0022f * Lumps(p, 38f), Box(V(Mathf.Min(s * 0.015f, s * 0.155f), ankle.y - 0.02f, -0.09f), V(Mathf.Max(s * 0.015f, s * 0.155f), hip.y + 0.08f, 0.09f)), 0.0068f, leg, leg + 1, hips);

                var foot = new List<Func<Vector3, float>> { Ellipsoid(ankle, V(0.022f, 0.026f, 0.028f)), Limb(ankle + V(0f, -0.02f, -0.020f), ankle + V(0f, -0.066f, -0.034f), 0.017f, 0.019f), Limb(ankle + V(0f, -0.018f, 0.014f), V(ankle.x, 0.026f, 0.075f), 0.020f, 0.021f) };
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * 0.018f;
                    Vector3 a = V(ankle.x + x * 0.6f, 0.026f, 0.075f), b = V(ankle.x + x * 1.4f, 0.030f, 0.125f), e = V(ankle.x + x * 1.9f, 0.013f, 0.175f);
                    foot.Add(Limb(a, b, 0.0110f, 0.0080f));
                    foot.Add(Limb(b, e, 0.0085f, 0.0060f));
                    skin.Tube(LabMaterials.ObserverNail, new[] { e, e + V(x * 0.1f, 0.002f, 0.014f), e + V(x * 0.2f, -0.006f, 0.030f) }, 0.0055f, 0.0003f, 7, 1.2f, false, leg + 2);
                }
                skin.Add(LabMaterials.ObserverSkin, Union(0.012f, foot.ToArray()), Box(V(ankle.x - 0.065f, 0f, -0.085f), V(ankle.x + 0.065f, ankle.y + 0.04f, 0.19f)), 0.0052f, leg + 2, leg + 1);
            }
        }
    }
}
