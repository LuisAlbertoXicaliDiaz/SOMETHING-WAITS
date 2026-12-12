using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Tracker;
using UnityEditor;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Rastreador: cuadrúpedo demacrado de brazos muy largos, hombros más altos que la cadera, cuello bajo
    /// y una cara que recuerda demasiado a la de una persona: cuencas vacías, nariz arrancada y la mandíbula descolgada. Esculpido por código, mirando a +Z con los pies en y = 0.
    /// </summary>
    internal static class TrackerFactory
    {
        public const string MeshPath = "Assets/_Project/Art/Models/Tracker.asset";

        // La cabeza se esculpe a tamaño natural y se agranda desde la nuca (declarado antes que Rest, que lo usa al iniciarse).
        private const float HeadScale = 1.34f;
        private static readonly Vector3 HeadPivot = new(0f, 1.15f, 0.86f);

        private static readonly Vector3[] Rest =
        {
            new(0f, 0.84f, -0.56f), new(0f, 0.90f, -0.26f), new(0f, 0.99f, 0.10f), new(0f, 1.07f, 0.40f), new(0f, 1.13f, 0.64f), new(0f, 1.15f, 0.86f), HeadAt(0f, 1.085f, 0.90f),
            new(-0.165f, 1.00f, 0.26f), new(-0.245f, 0.56f, 0.10f), new(-0.235f, 0.14f, 0.34f),
            new(0.165f, 1.00f, 0.26f), new(0.245f, 0.56f, 0.10f), new(0.235f, 0.14f, 0.34f),
            new(-0.125f, 0.81f, -0.58f), new(-0.195f, 0.50f, -0.30f), new(-0.175f, 0.27f, -0.70f),
            new(0.125f, 0.81f, -0.58f), new(0.195f, 0.50f, -0.30f), new(0.175f, 0.27f, -0.70f),
        };

        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 5, 2, 7, 8, 2, 10, 11, 0, 13, 14, 0, 16, 17 };

        private static Vector3 End(int bone) => (TrackerBone)bone switch
        {
            TrackerBone.Head => HeadAt(0f, 1.13f, 1.10f),
            TrackerBone.Jaw => HeadAt(0f, 0.985f, 1.06f),
            TrackerBone.LeftHand => new Vector3(-0.24f, 0.03f, 0.56f),
            TrackerBone.RightHand => new Vector3(0.24f, 0.03f, 0.56f),
            TrackerBone.LeftFoot => new Vector3(-0.18f, 0.03f, -0.52f),
            TrackerBone.RightFoot => new Vector3(0.18f, 0.03f, -0.52f),
            _ => Rest[bone + 1],
        };

        public static GameObject Build(Transform parent, out Transform[] bones, out SkinnedMeshRenderer renderer)
        {
            var container = PrototypeAssetBuilder.MeshContainer(MeshPath);
            var root = new GameObject("Model");
            root.transform.SetParent(parent, false);
            bones = new Transform[Rest.Length];
            for (int i = 0; i < Rest.Length; i++)
            {
                bones[i] = new GameObject(((TrackerBone)i).ToString()).transform;
                bones[i].SetParent(Parent[i] < 0 ? root.transform : bones[Parent[i]], false);
                bones[i].position = root.transform.position + Rest[i];
            }
            var skin = new SculptedSkin(Rest, End);
            Sculpt(skin);
            renderer = skin.CreateRenderer(root, "Body", bones, container);
            renderer.localBounds = new Bounds(new Vector3(0f, 0f, 0.4f), new Vector3(2.6f, 2.8f, 3.6f));
            renderer.quality = SkinQuality.Bone4;
            return root;
        }

        private static Vector3 HeadAt(float x, float y, float z) => HeadPivot + (new Vector3(x, y, z) - HeadPivot) * HeadScale;
        private static Func<Vector3, float> Big(Func<Vector3, float> shape) => p => shape(HeadPivot + (p - HeadPivot) / HeadScale) * HeadScale;
        private static Bounds Big(Bounds b) => new(HeadPivot + (b.center - HeadPivot) * HeadScale, b.size * HeadScale);

        private static Vector3 R(TrackerBone b) => Rest[(int)b];

        private static void Sculpt(SculptedSkin skin)
        {
            // La mandíbula es una pieza aparte: si pesara sobre el cráneo, el hocico se estiraría al abrirla.
            var all = Enumerable.Range(0, Rest.Length).Where(i => i != (int)TrackerBone.Jaw).ToArray();

            // ---- Cuerpo: caja torácica profunda, vientre hundido, pelvis marcada ----
            var parts = new List<Func<Vector3, float>>
            {
                Ellipsoid(new(0f, 0.90f, 0.10f), new(0.165f, 0.205f, 0.30f)),
                Ellipsoid(new(0f, 0.96f, 0.26f), new(0.175f, 0.13f, 0.15f)),
                Limb(new(0f, 0.91f, -0.12f), new(0f, 0.86f, -0.46f), 0.085f, 0.070f),
                Ellipsoid(new(0f, 0.84f, -0.56f), new(0.130f, 0.095f, 0.14f)),
                Limb(R(TrackerBone.Chest), R(TrackerBone.Neck), 0.10f, 0.082f),
                Limb(R(TrackerBone.Neck), R(TrackerBone.Neck2), 0.078f, 0.060f),
                Limb(R(TrackerBone.Neck2), R(TrackerBone.Head), 0.060f, 0.066f),
            };
            foreach (float s in new[] { -1f, 1f })
            {
                // Tendones del cuello y crestas de la pelvis.
                parts.Add(Limb(new(s * 0.052f, 1.02f, 0.34f), new(s * 0.040f, 1.12f, 0.80f), 0.026f, 0.018f));
                parts.Add(Limb(new(s * 0.055f, 0.90f, -0.50f), new(s * 0.115f, 0.89f, -0.60f), 0.032f, 0.026f));
                // Omóplatos, por encima de la espalda.
                parts.Add(Limb(new(s * 0.075f, 1.13f, 0.10f), new(s * 0.165f, 1.00f, 0.26f), 0.036f, 0.066f));
            }
            var torso = Union(0.055f, parts.ToArray());
            // Vértebras.
            var spine = new List<Func<Vector3, float>>();
            for (int i = 0; i < 15; i++)
            {
                float t = i / 14f;
                Vector3 a = Spine(t);
                float h = Mathf.Lerp(0.040f, 0.125f, Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI));
                spine.Add(Limb(a, a + new Vector3(0f, h, -0.35f * h - 0.01f), 0.019f, 0.005f));
            }
            torso = Union(0.022f, torso, Union(0f, spine.ToArray()));

            var limbs = Union(0f, FrontLeg(-1), FrontLeg(1), HindLeg(-1), HindLeg(1));
            var body = Union(0.045f, torso, limbs, Big(Skull()));
            var flesh = Cut(Ribbed(body), Big(Mouth()), 0.012f);
            flesh = Cut(flesh, Big(Nostrils()), 0.010f);
            flesh = Cut(flesh, Big(Sockets()), 0.010f);
            skin.Add(LabMaterials.CreatureSkin, flesh, new Bounds(new(0f, 0.64f, 0.26f), new(0.78f, 1.36f, 2.40f)), 0.0115f, all);

            // ---- Mandíbula descolgada, encías y dientes: demasiados y de longitudes distintas ----
            var jaw = Union(0.018f,
                Limb(new(-0.060f, 1.092f, 0.925f), new(-0.052f, 1.020f, 1.000f), 0.020f, 0.019f),
                Limb(new(0.060f, 1.092f, 0.925f), new(0.052f, 1.020f, 1.000f), 0.020f, 0.019f),
                Limb(new(-0.052f, 1.020f, 1.000f), new(-0.018f, 0.990f, 1.066f), 0.019f, 0.018f),
                Limb(new(0.052f, 1.020f, 1.000f), new(0.018f, 0.990f, 1.066f), 0.019f, 0.018f),
                Ellipsoid(new(0f, 0.988f, 1.068f), new(0.030f, 0.022f, 0.020f)));
            skin.Add(LabMaterials.CreatureSkin, Big(jaw), Big(new Bounds(new(0f, 1.04f, 0.995f), new(0.20f, 0.20f, 0.25f))), 0.006f, (int)TrackerBone.Jaw);
            var palate = Ellipsoid(new(0f, 1.098f, 1.005f), new(0.050f, 0.016f, 0.074f));
            skin.Add(LabMaterials.CreatureMouth, Big(palate), Big(new Bounds(new(0f, 1.098f, 1.005f), new(0.12f, 0.05f, 0.17f))), 0.006f, (int)TrackerBone.Head);
            var floor = Union(0.01f, Ellipsoid(new(0f, 1.006f, 1.020f), new(0.040f, 0.012f, 0.052f)),
                Limb(new(0f, 1.040f, 0.95f), new(0.006f, 1.016f, 1.05f), 0.017f, 0.012f), Limb(new(0.006f, 1.016f, 1.05f), new(0.016f, 0.972f, 1.105f), 0.011f, 0.005f));
            skin.Add(LabMaterials.CreatureMouth, Big(floor), Big(new Bounds(new(0f, 1.01f, 1.02f), new(0.12f, 0.12f, 0.22f))), 0.006f, (int)TrackerBone.Jaw);
            Func<Vector3, float> upper = null, lower = null;
            for (int i = 0; i < 15; i++)
            {
                float a = Mathf.Lerp(-82f, 82f, i / 14f) * Mathf.Deg2Rad;
                float length = 0.022f + 0.034f * Mathf.Repeat(i * 0.618f, 1f);
                Vector3 u = new(Mathf.Sin(a) * 0.046f, 1.100f, 1.000f + Mathf.Cos(a) * 0.070f), l = new(Mathf.Sin(a) * 0.040f, Mathf.Lerp(0.998f, 1.018f, Mathf.Abs(Mathf.Sin(a))), 1.000f + Mathf.Cos(a) * 0.064f);
                var top = Limb(u, u + new Vector3(Mathf.Sin(i * 2.3f) * 0.004f, -length, 0.003f), 0.0062f, 0.0012f);
                var low = Limb(l, l + new Vector3(Mathf.Sin(i * 1.7f) * 0.004f, length * 0.85f, 0.004f), 0.0058f, 0.0012f);
                upper = upper == null ? top : Union(0f, upper, top);
                lower = lower == null ? low : Union(0f, lower, low);
            }
            skin.Add(LabMaterials.CreatureTooth, Big(upper), Big(new Bounds(new(0f, 1.075f, 1.035f), new(0.12f, 0.08f, 0.12f))), 0.0036f, (int)TrackerBone.Head);
            skin.Add(LabMaterials.CreatureTooth, Big(lower), Big(new Bounds(new(0f, 1.025f, 1.035f), new(0.11f, 0.09f, 0.12f))), 0.0036f, (int)TrackerBone.Jaw);

            // Jirones de mejilla que se estiran al abrir la boca: pesan sobre el cráneo y la mandíbula a la vez.
            var strips = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = new(s * (0.066f - i * 0.004f), 1.108f, 0.955f + i * 0.026f), b = new(s * (0.058f - i * 0.008f), 1.024f - i * 0.006f, 0.990f + i * 0.020f);
                    strips.Add(Union(0f, Limb(a, Vector3.Lerp(a, b, 0.5f) + new Vector3(-s * 0.005f, 0f, 0f), 0.0075f, 0.0034f), Limb(Vector3.Lerp(a, b, 0.5f) + new Vector3(-s * 0.005f, 0f, 0f), b, 0.0034f, 0.007f)));
                }
            skin.Add(LabMaterials.CreatureMouth, Big(Union(0f, strips.ToArray())), Big(new Bounds(new(0f, 1.065f, 0.985f), new(0.17f, 0.13f, 0.13f))), 0.0042f, (int)TrackerBone.Head, (int)TrackerBone.Jaw);

            // ---- Ojos: dos puntos que devuelven la luz desde el fondo de las cuencas ----
            var eyes = Union(0f, Ellipsoid(new(-0.037f, 1.168f, 1.010f), Vector3.one * 0.0088f), Ellipsoid(new(0.037f, 1.168f, 1.010f), Vector3.one * 0.0088f));
            skin.Add(LabMaterials.CreatureEye, Big(eyes), Big(new Bounds(new(0f, 1.168f, 1.010f), new(0.11f, 0.04f, 0.04f))), 0.0032f, (int)TrackerBone.Head);

            // ---- Dos brazos encogidos bajo el pecho, de otra persona ----
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 shoulder = new(s * 0.095f, 0.80f, 0.26f), elbow = new(s * 0.135f, 0.645f, 0.17f), wrist = new(s * 0.055f, 0.56f, 0.30f);
                var arm = new List<Func<Vector3, float>> { Limb(shoulder, elbow, 0.030f, 0.020f), Limb(elbow, wrist, 0.021f, 0.013f), Ellipsoid(wrist + new Vector3(-s * 0.004f, -0.028f, 0.012f), new Vector3(0.022f, 0.030f, 0.012f)) };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 k = wrist + new Vector3(s * (0.016f - i * 0.011f), -0.048f, 0.014f);
                    arm.Add(Limb(k, k + new Vector3(0f, -0.034f, 0.016f), 0.0062f, 0.0056f));
                    arm.Add(Limb(k + new Vector3(0f, -0.034f, 0.016f), k + new Vector3(0f, -0.052f, -0.004f), 0.0056f, 0.0035f));
                }
                skin.Add(LabMaterials.CreatureSkin, Union(0.010f, arm.ToArray()), new Bounds(new(s * 0.09f, 0.65f, 0.25f), new(0.20f, 0.42f, 0.30f)), 0.0058f, (int)TrackerBone.Chest);
            }

            // ---- Garras ----
            foreach (float s in new[] { -1f, 1f })
            {
                int hand = (int)(s < 0f ? TrackerBone.LeftHand : TrackerBone.RightHand), foot = (int)(s < 0f ? TrackerBone.LeftFoot : TrackerBone.RightFoot);
                var front = new List<Func<Vector3, float>>();
                var hind = new List<Func<Vector3, float>>();
                for (int i = 0; i < 4; i++)
                {
                    Vector3 tip = Finger(s, i, out Vector3 d);
                    front.Add(Limb(tip - d * 0.01f, tip + d * 0.055f + Vector3.down * 0.012f, 0.0135f, 0.003f));
                }
                for (int i = 0; i < 3; i++)
                {
                    Vector3 tip = Toe(s, i, out Vector3 d);
                    hind.Add(Limb(tip - d * 0.01f, tip + d * 0.042f + Vector3.down * 0.012f, 0.0135f, 0.003f));
                }
                skin.Add(LabMaterials.CreatureClaw, Union(0f, front.ToArray()), new Bounds(new(s * 0.245f, 0.03f, 0.54f), new(0.36f, 0.10f, 0.28f)), 0.0055f, hand);
                skin.Add(LabMaterials.CreatureClaw, Union(0f, hind.ToArray()), new Bounds(new(s * 0.18f, 0.03f, -0.50f), new(0.28f, 0.10f, 0.22f)), 0.0055f, foot);
            }
        }

        private static Vector3 Spine(float t)
        {
            var points = new[] { new Vector3(0f, 0.925f, -0.62f), new Vector3(0f, 0.965f, -0.30f), new Vector3(0f, 1.085f, 0.02f), new Vector3(0f, 1.115f, 0.26f), new Vector3(0f, 1.150f, 0.48f), new Vector3(0f, 1.185f, 0.72f) };
            float f = t * (points.Length - 1);
            int i = Mathf.Min((int)f, points.Length - 2);
            return Vector3.Lerp(points[i], points[i + 1], f - i);
        }

        /// <summary>Costillas bajo la piel del costado y textura irregular en todo el cuerpo.</summary>
        private static Func<Vector3, float> Ribbed(Func<Vector3, float> shape) => p =>
        {
            float d = shape(p);
            if (d > 0.04f) return d;
            float ribs = Mathf.Clamp01(1f - Mathf.Abs(p.z - 0.02f) / 0.24f) * Mathf.Clamp01((1.04f - p.y) / 0.10f) * Mathf.Clamp01((p.y - 0.70f) / 0.08f) * Mathf.Clamp01((0.22f - Mathf.Abs(p.x)) / 0.04f);
            float wave = Mathf.Sin((p.z + (1f - p.y) * 0.45f) * 92f);
            float lumps = Mathf.PerlinNoise(p.x * 14f + 30f, p.y * 14f + p.z * 11f + 30f) - 0.5f;
            return d - wave * 0.0075f * ribs - lumps * 0.008f;
        };

        private static Func<Vector3, float> Skull() => Union(0.020f,
            Ellipsoid(new(0f, 1.185f, 0.925f), new(0.086f, 0.090f, 0.118f)),          // cráneo alargado hacia atrás
            Limb(new(0f, 1.200f, 0.88f), new(0f, 1.225f, 0.76f), 0.066f, 0.030f),
            Limb(new(-0.052f, 1.200f, 1.018f), new(-0.010f, 1.190f, 1.040f), 0.016f, 0.014f), // arcos de las cejas
            Limb(new(0.052f, 1.200f, 1.018f), new(0.010f, 1.190f, 1.040f), 0.016f, 0.014f),
            Limb(new(-0.072f, 1.135f, 0.985f), new(-0.034f, 1.118f, 1.048f), 0.020f, 0.016f), // pómulos
            Limb(new(0.072f, 1.135f, 0.985f), new(0.034f, 1.118f, 1.048f), 0.020f, 0.016f),
            Limb(new(0f, 1.180f, 1.030f), new(0f, 1.140f, 1.058f), 0.012f, 0.010f),
            Ellipsoid(new(0f, 1.112f, 1.020f), new(0.050f, 0.020f, 0.060f)));           // maxilar

        private static Func<Vector3, float> Mouth() => Ellipsoid(new(0f, 1.060f, 1.02f), new(0.052f, 0.040f, 0.090f));
        /// <summary>Donde debería estar la nariz: huele con todo el hueco.</summary>
        private static Func<Vector3, float> Nostrils() => Union(0.004f,
            Limb(new(-0.004f, 1.152f, 1.066f), new(-0.013f, 1.128f, 1.062f), 0.005f, 0.0085f), Limb(new(0.004f, 1.152f, 1.066f), new(0.013f, 1.128f, 1.062f), 0.005f, 0.0085f));
        private static Func<Vector3, float> Sockets() => Union(0f, Socket(-1f), Socket(1f));
        private static Func<Vector3, float> Socket(float s) => Union(0.008f, Ellipsoid(new(s * 0.037f, 1.168f, 1.030f), new(0.023f, 0.021f, 0.030f)), Ellipsoid(new(s * 0.041f, 1.156f, 1.034f), new(0.016f, 0.017f, 0.022f)));

        private static Func<Vector3, float> FrontLeg(float s)
        {
            Vector3 a = R(s < 0f ? TrackerBone.LeftUpperArm : TrackerBone.RightUpperArm), b = R(s < 0f ? TrackerBone.LeftForearm : TrackerBone.RightForearm), c = R(s < 0f ? TrackerBone.LeftHand : TrackerBone.RightHand);
            var parts = new List<Func<Vector3, float>>
            {
                Limb(a, b, 0.064f, 0.036f),
                Ellipsoid(Vector3.Lerp(a, b, 0.36f) + new Vector3(0f, 0f, -0.022f), new Vector3(0.045f, 0.13f, 0.052f)),
                Ellipsoid(b, new Vector3(0.040f, 0.043f, 0.046f)),
                Limb(b, c, 0.038f, 0.026f),
                Ellipsoid(Vector3.Lerp(b, c, 0.26f) + new Vector3(0f, 0.01f, 0.01f), new Vector3(0.036f, 0.10f, 0.048f)),
                Ellipsoid(c + new Vector3(0f, -0.035f, 0.045f), new Vector3(0.046f, 0.030f, 0.060f)),
            };
            for (int i = 0; i < 4; i++)
            {
                Vector3 tip = Finger(s, i, out Vector3 d), knuckle = c + new Vector3(0f, -0.045f, 0.05f) + d * 0.045f, mid = Vector3.Lerp(knuckle, tip, 0.5f) + Vector3.up * 0.024f;
                parts.Add(Union(0.008f, Limb(knuckle, mid, 0.019f, 0.016f), Limb(mid, tip, 0.016f, 0.013f)));
            }
            return Union(0.022f, parts.ToArray());
        }

        private static Vector3 Finger(float s, int i, out Vector3 d)
        {
            d = Quaternion.Euler(0f, s * (-34f + i * 24f), 0f) * Vector3.forward;
            return new Vector3(s * 0.235f, 0.024f, 0.39f) + d * (i == 3 ? 0.11f : i == 1 ? 0.19f : 0.165f);
        }

        private static Func<Vector3, float> HindLeg(float s)
        {
            Vector3 a = R(s < 0f ? TrackerBone.LeftThigh : TrackerBone.RightThigh), b = R(s < 0f ? TrackerBone.LeftShin : TrackerBone.RightShin), c = R(s < 0f ? TrackerBone.LeftFoot : TrackerBone.RightFoot);
            Vector3 ball = new(s * 0.18f, 0.045f, -0.60f);
            var parts = new List<Func<Vector3, float>>
            {
                Limb(a, b, 0.074f, 0.044f),
                Ellipsoid(Vector3.Lerp(a, b, 0.38f) + new Vector3(0f, 0.01f, -0.025f), new Vector3(0.052f, 0.11f, 0.095f)),
                Ellipsoid(b, new Vector3(0.042f, 0.046f, 0.044f)),
                Limb(b, c, 0.042f, 0.022f),
                Limb(Vector3.Lerp(b, c, 0.75f), c + new Vector3(0f, 0.03f, -0.028f), 0.016f, 0.018f),
                Limb(c, ball, 0.027f, 0.028f),
            };
            for (int i = 0; i < 3; i++)
            {
                Vector3 tip = Toe(s, i, out Vector3 d), mid = Vector3.Lerp(ball, tip, 0.5f) + Vector3.up * 0.014f;
                parts.Add(Union(0.008f, Limb(ball, mid, 0.021f, 0.017f), Limb(mid, tip, 0.017f, 0.013f)));
            }
            return Union(0.022f, parts.ToArray());
        }

        private static Vector3 Toe(float s, int i, out Vector3 d)
        {
            d = Quaternion.Euler(0f, s * (-24f + i * 26f), 0f) * Vector3.forward;
            return new Vector3(s * 0.18f, 0.024f, -0.60f) + d * 0.115f;
        }
    }
}
