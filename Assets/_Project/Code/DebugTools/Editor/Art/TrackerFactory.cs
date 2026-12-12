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
    /// y cráneo en cuña con grandes fosas olfativas. Esculpido por código, mirando a +Z con los pies en y = 0.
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
            TrackerBone.Head => HeadAt(0f, 1.09f, 1.24f),
            TrackerBone.Jaw => HeadAt(0f, 1.02f, 1.16f),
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
                float h = Mathf.Lerp(0.030f, 0.052f, Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI));
                spine.Add(Limb(a, a + new Vector3(0f, h, -0.020f), 0.019f, 0.008f));
            }
            torso = Union(0.022f, torso, Union(0f, spine.ToArray()));

            var limbs = Union(0f, FrontLeg(-1), FrontLeg(1), HindLeg(-1), HindLeg(1));
            var body = Union(0.045f, torso, limbs, Big(Skull()));
            var flesh = Cut(Ribbed(body), Big(Mouth()), 0.012f);
            flesh = Cut(flesh, Big(Nostrils()), 0.010f);
            flesh = Cut(flesh, Big(Sockets()), 0.010f);
            skin.Add(LabMaterials.CreatureSkin, flesh, new Bounds(new(0f, 0.64f, 0.26f), new(0.78f, 1.36f, 2.40f)), 0.0115f, all);

            // ---- Mandíbula, encías y dientes ----
            var jaw = Union(0.02f,
                Limb(new(-0.052f, 1.072f, 0.90f), new(-0.030f, 1.030f, 1.14f), 0.036f, 0.026f),
                Limb(new(0.052f, 1.072f, 0.90f), new(0.030f, 1.030f, 1.14f), 0.036f, 0.026f),
                Ellipsoid(new(0f, 1.030f, 1.135f), new(0.050f, 0.028f, 0.036f)),
                Ellipsoid(new(0f, 1.048f, 1.00f), new(0.046f, 0.013f, 0.13f)));
            skin.Add(LabMaterials.CreatureSkin, Big(jaw), Big(new Bounds(new(0f, 1.05f, 1.02f), new(0.24f, 0.16f, 0.40f))), 0.007f, (int)TrackerBone.Jaw);
            var gums = Ellipsoid(new(0f, 1.080f, 1.05f), new(0.056f, 0.024f, 0.160f));
            skin.Add(LabMaterials.CreatureMouth, Big(gums), Big(new Bounds(new(0f, 1.08f, 1.04f), new(0.15f, 0.08f, 0.38f))), 0.007f, (int)TrackerBone.Head);
            var tongue = Limb(new(0f, 1.060f, 0.94f), new(0f, 1.048f, 1.10f), 0.017f, 0.012f);
            skin.Add(LabMaterials.CreatureMouth, Big(tongue), Big(new Bounds(new(0f, 1.055f, 1.02f), new(0.06f, 0.06f, 0.24f))), 0.006f, (int)TrackerBone.Jaw);

            Func<Vector3, float> upper = null, lower = null;
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                foreach (float s in new[] { -1f, 1f })
                {
                    float length = 0.034f + 0.022f * ((i * 5 + (s > 0f ? 2 : 0)) % 4) / 3f;
                    Vector3 u = new(s * Mathf.Lerp(0.046f, 0.020f, t * t), 1.078f, Mathf.Lerp(0.95f, 1.205f, t));
                    Vector3 l = new(s * Mathf.Lerp(0.044f, 0.016f, t * t), 1.052f, Mathf.Lerp(0.96f, 1.150f, t));
                    var a = Limb(u, u + new Vector3(0f, -length, 0.004f), 0.0085f, 0.0015f);
                    var b = Limb(l, l + new Vector3(0f, length * 0.8f, 0.002f), 0.0080f, 0.0015f);
                    upper = upper == null ? a : Union(0f, upper, a);
                    lower = lower == null ? b : Union(0f, lower, b);
                }
            }
            skin.Add(LabMaterials.CreatureClaw, Big(upper), Big(new Bounds(new(0f, 1.06f, 1.08f), new(0.13f, 0.08f, 0.31f))), 0.0046f, (int)TrackerBone.Head);
            skin.Add(LabMaterials.CreatureClaw, Big(lower), Big(new Bounds(new(0f, 1.055f, 1.06f), new(0.13f, 0.08f, 0.27f))), 0.0046f, (int)TrackerBone.Jaw);

            // ---- Ojos: cuatro, pequeños y hundidos ----
            var eyes = Union(0f, Eye(-1, 0), Eye(1, 0), Eye(-1, 1), Eye(1, 1));
            skin.Add(LabMaterials.CreatureEye, Big(eyes), Big(new Bounds(new(0f, 1.165f, 0.985f), new(0.24f, 0.10f, 0.16f))), 0.0045f, (int)TrackerBone.Head);

            // ---- Filamentos olfativos bajo el hocico ----
            var feelers = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 2; i++)
                {
                    Vector3 a = new(s * (0.036f + i * 0.012f), 1.090f, 1.205f - i * 0.065f);
                    Vector3 b = a + new Vector3(s * 0.035f, -0.055f, 0.045f), c = b + new Vector3(s * 0.012f, -0.075f, 0.012f);
                    feelers.Add(Union(0.004f, Limb(a, b, 0.0058f, 0.0036f), Limb(b, c, 0.0036f, 0.0016f)));
                }
            skin.Add(LabMaterials.CreatureSkin, Big(Union(0f, feelers.ToArray())), Big(new Bounds(new(0f, 1.02f, 1.17f), new(0.26f, 0.20f, 0.24f))), 0.0040f, (int)TrackerBone.Head);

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

        private static Func<Vector3, float> Skull() => Union(0.030f,
            Ellipsoid(new(0f, 1.155f, 0.90f), new(0.098f, 0.076f, 0.120f)),
            Limb(new(0f, 1.135f, 0.96f), new(0f, 1.108f, 1.19f), 0.070f, 0.052f),
            Ellipsoid(new(0f, 1.118f, 1.20f), new(0.058f, 0.044f, 0.048f)),
            Limb(new(-0.078f, 1.190f, 0.925f), new(-0.048f, 1.168f, 1.06f), 0.026f, 0.017f),
            Limb(new(0.078f, 1.190f, 0.925f), new(0.048f, 1.168f, 1.06f), 0.026f, 0.017f),
            // Cresta que prolonga el cráneo hacia atrás.
            Limb(new(0f, 1.19f, 0.88f), new(0f, 1.235f, 0.74f), 0.036f, 0.012f));

        private static Func<Vector3, float> Mouth() => Ellipsoid(new(0f, 1.040f, 1.08f), new(0.075f, 0.040f, 0.21f));

        private static Func<Vector3, float> Nostrils() => Union(0f, Nostril(-1), Nostril(1), Pit(-1, 0), Pit(1, 0), Pit(-1, 1), Pit(1, 1));
        private static Func<Vector3, float> Nostril(float s) => Limb(new(s * 0.020f, 1.145f, 1.225f), new(s * 0.044f, 1.098f, 1.235f), 0.015f, 0.010f);
        /// <summary>Fosas laterales: huele con todo el hocico.</summary>
        private static Func<Vector3, float> Pit(float s, int i) => Limb(new(s * 0.066f, 1.130f, 1.14f - i * 0.045f), new(s * 0.072f, 1.098f, 1.13f - i * 0.045f), 0.010f, 0.007f);

        private static Vector3 EyeAt(float s, int i) => i == 0 ? new(s * 0.074f, 1.158f, 1.005f) : new(s * 0.093f, 1.150f, 0.950f);
        private static Func<Vector3, float> Sockets() => Union(0f, Ellipsoid(EyeAt(-1, 0), Vector3.one * 0.019f), Ellipsoid(EyeAt(1, 0), Vector3.one * 0.019f), Ellipsoid(EyeAt(-1, 1), Vector3.one * 0.014f), Ellipsoid(EyeAt(1, 1), Vector3.one * 0.014f));
        private static Func<Vector3, float> Eye(float s, int i) => Ellipsoid(EyeAt(s, i) - new Vector3(s * 0.010f, 0f, 0f), Vector3.one * (i == 0 ? 0.0095f : 0.0065f));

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
