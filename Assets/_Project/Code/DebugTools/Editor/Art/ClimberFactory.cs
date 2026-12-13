using System;
using System.Collections.Generic;
using SomethingWaits.Creatures.Climber;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// El Trepador, según las láminas del usuario: a cuatro patas, en los huesos, con la cabeza grande de ojos negros y
    /// una boca vertical que se abre hacia los lados. Esculpido por código mirando a +Z con manos y pies en y = 0.
    /// </summary>
    internal static class ClimberFactory
    {
        public const string MeshPath = "Assets/_Project/Art/Models/Climber.asset";

        private static Vector3 V(float x, float y, float z) => new(x, y, z);
        /// <summary>Punto de la cabeza: y desde el cero de la lámina, z desde el eje de las orejas.</summary>
        private static Vector3 H(float x, float y, float z) => new(x, 0.53f + y, 0.66f + z);

        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 4, 2, 7, 8, 2, 10, 11, 0, 13, 14, 0, 16, 17 };
        private static readonly Vector3[] Rest =
        {
            V(0f, 0.66f, -0.34f), V(0f, 0.675f, -0.12f), V(0f, 0.69f, 0.12f), V(0f, 0.685f, 0.38f), H(0f, 0.14f, -0.06f),
            H(-0.078f, 0.150f, -0.015f), H(0.078f, 0.150f, -0.015f),
            V(-0.170f, 0.680f, 0.325f), V(-0.460f, 0.560f, 0.215f), V(-0.500f, 0.060f, 0.470f),
            V(0.170f, 0.680f, 0.325f), V(0.460f, 0.560f, 0.215f), V(0.500f, 0.060f, 0.470f),
            V(-0.115f, 0.650f, -0.365f), V(-0.430f, 0.960f, -0.460f), V(-0.415f, 0.100f, -0.720f),
            V(0.115f, 0.650f, -0.365f), V(0.430f, 0.960f, -0.460f), V(0.415f, 0.100f, -0.720f),
        };

        private static Vector3 End(int bone) => (ClimberBone)bone switch
        {
            ClimberBone.Head => H(0f, 0.36f, 0.02f),
            ClimberBone.CheekLeft => H(-0.02f, 0.08f, 0.12f),
            ClimberBone.CheekRight => H(0.02f, 0.08f, 0.12f),
            ClimberBone.LeftHand => V(-0.50f, 0.02f, 0.68f),
            ClimberBone.RightHand => V(0.50f, 0.02f, 0.68f),
            ClimberBone.LeftFoot => V(-0.415f, 0.02f, -0.50f),
            ClimberBone.RightFoot => V(0.415f, 0.02f, -0.50f),
            _ => Rest[bone + 1],
        };

        public static GameObject Build(Transform parent, out Transform[] bones, out SkinnedMeshRenderer renderer)
        {
            var container = PrototypeAssetBuilder.MeshContainer(MeshPath);
            Picture.Open("climber");
            var root = new GameObject("Model");
            root.transform.SetParent(parent, false);
            bones = new Transform[Rest.Length];
            for (int i = 0; i < Rest.Length; i++)
            {
                bones[i] = new GameObject(((ClimberBone)i).ToString()).transform;
                bones[i].SetParent(Parent[i] < 0 ? root.transform : bones[Parent[i]], false);
                bones[i].position = root.transform.TransformPoint(Rest[i]);
            }
            var skin = new SculptedSkin(Rest, End);
            var body = new SkinAtlas("climber_body", 2048);
            var head = new SkinAtlas("climber_head", 2048);
            Head(skin, head);
            Body(skin, body);
            head.Bake(skin);
            body.Bake(skin);
            renderer = skin.CreateRenderer(root, "Body", bones, container);
            renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 3f);
            renderer.quality = SkinQuality.Bone4;
            return root;
        }

        // ---------------- Piel ----------------

        private static readonly Color Pink = new(1.12f, 0.80f, 0.77f), Grime = new(0.36f, 0.31f, 0.27f);

        private static Surface Skin(Vector3 p, Vector3 n, float ao)
        {
            var dry = Picture.Load("climber_dry").Around(p, n, 0.42f);
            var wet = Picture.Load("climber_wet").Around(p, n, 0.36f);
            float belly = Mathf.Clamp01(Smooth(0.15f, -0.65f, n.y) * 1.1f + Lumps(p, 14f) * 0.18f) * Smooth(0.95f, 0.75f, Mathf.Abs(p.x) * 2.4f);
            var s = Surface.Lerp(new Surface(dry, dry.grayscale * 0.0040f, 0.30f + 0.18f * dry.grayscale), new Surface(wet * 1.12f, wet.grayscale * 0.0028f, 0.66f), belly);
            // Manos, pies y articulaciones: enrojecidos y sucios.
            float limb = Smooth(0.34f, 0.04f, p.y) * Smooth(0.24f, 0.40f, Mathf.Abs(p.x)), joint = 0f;
            foreach (int i in new[] { 8, 11, 14, 17 }) joint = Mathf.Max(joint, Smooth(0.13f, 0.02f, Vector3.Distance(p, Rest[i])));
            s = s.Tinted(Pink, Mathf.Max(limb * 0.75f, joint * 0.45f));
            s = s.Tinted(Grime, Mathf.Clamp01(Smooth(0.07f, 0.0f, p.y) * (0.55f + 0.4f * Lumps(p, 40f))));
            // Pliegues: sangre seca y suciedad.
            s = s.Tinted(new Color(0.50f, 0.36f, 0.34f), Smooth(0.75f, 0.25f, ao) * 0.85f);
            s.Height += Lumps(p, 60f) * 0.0006f;
            return s;
        }

        private static Color Front(Vector3 q) => Picture.Load("climber_head_front").View(-q.x, q.y, 0.4915f, 0.1455f, 0.5048f);

        private static Surface Face(Vector3 p, Vector3 n, float ao)
        {
            Vector3 q = p - H(0f, 0f, 0f);
            var s = Skin(p, n, ao);
            // Sin agujeros de nariz: se tapan con la piel de al lado.
            float nose = Smooth(0.030f, 0.018f, Mathf.Abs(q.x)) * Smooth(0.150f, 0.160f, q.y) * Smooth(0.202f, 0.192f, q.y);
            var front = Color.Lerp(Front(q), Front(V(q.x + (q.x < 0f ? -0.030f : 0.030f), q.y, q.z)), nose);
            var side = Picture.Load("climber_head_side").View(-q.z, q.y, 0.4930f, 0.1455f, 0.5048f);
            float f = Smooth(0.30f, 0.75f, n.z) * front.a, l = Smooth(0.25f, 0.80f, Mathf.Abs(n.x)) * side.a * (1f - f);
            float neck = Smooth(0.02f, 0.06f, q.y - Mathf.Max(0f, -q.z) * 0.9f);
            Draw(side, l * neck);
            Draw(front, f * neck);
            return s.Tinted(new Color(0.42f, 0.28f, 0.27f), Smooth(0.6f, 0.2f, ao) * 0.8f);

            void Draw(Color c, float w) => s = Surface.Lerp(s, new Surface(c * 0.86f, c.grayscale * 0.0045f, 0.40f + 0.25f * Smooth(0.17f, 0.06f, q.y)), w * 0.96f);
        }

        private static Surface Flesh(Vector3 p, Vector3 n, float ao)
        {
            var wet = Picture.Load("climber_wet").Around(p, n, 0.16f);
            float deep = Smooth(0.10f, 0.02f, p.z - 0.66f);
            return new Surface(Color.Lerp(wet * new Color(1.15f, 0.34f, 0.32f), new Color(0.06f, 0.010f, 0.010f), deep * 0.85f), wet.grayscale * 0.0040f + Lumps(p, 90f) * 0.0008f, 0.86f);
        }

        // ---------------- Cabeza ----------------

        private static void Head(SculptedSkin skin, SkinAtlas atlas)
        {
            const int head = (int)ClimberBone.Head;
            Vector3 Eye(float s) => H(s * 0.0575f, 0.228f, 0.094f);
            var parts = new List<Func<Vector3, float>>
            {
                Ellipsoid(H(0f, 0.278f, -0.012f), V(0.119f, 0.122f, 0.139f)),
                Ellipsoid(H(0f, 0.255f, 0.060f), V(0.104f, 0.080f, 0.076f)),
                Limb(H(-0.060f, 0.268f, 0.108f), H(0.060f, 0.268f, 0.108f), 0.022f, 0.022f),
                Limb(H(0f, 0.255f, 0.122f), H(0f, 0.188f, 0.144f), 0.015f, 0.010f),
                Ellipsoid(H(0f, 0.192f, 0.062f), V(0.076f, 0.044f, 0.074f)),
                Ellipsoid(H(0f, 0.160f, -0.050f), V(0.074f, 0.078f, 0.062f)),
                Limb(H(0f, 0.160f, -0.060f), H(0f, 0.155f, -0.180f), 0.058f, 0.046f),
                Ellipsoid(H(-0.062f, 0.146f, 0.006f), V(0.032f, 0.050f, 0.040f)), Ellipsoid(H(0.062f, 0.146f, 0.006f), V(0.032f, 0.050f, 0.040f)),
            };
            var ridges = new List<Func<Vector3, float>>();
            var holes = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
            {
                ridges.Add(Cord(0.019f, 0.013f, H(s * 0.032f, 0.180f, 0.112f), H(s * 0.070f, 0.180f, 0.094f), H(s * 0.100f, 0.200f, 0.048f), H(s * 0.117f, 0.206f, -0.012f)));
                ridges.Add(Turned(Eye(s) + V(0f, 0f, -0.006f), V(0.043f, 0.041f, 0.037f), Quaternion.Euler(0f, s * 12f, 0f)));
                // Oreja
                var lean = Quaternion.Euler(0f, s * -24f, s * -8f);
                ridges.Add(Cut(Turned(H(s * 0.130f, 0.196f, -0.040f), V(0.011f, 0.045f, 0.027f), lean), Turned(H(s * 0.141f, 0.200f, -0.036f), V(0.010f, 0.030f, 0.015f), lean), 0.006f));
                holes.Add(Ellipsoid(Eye(s), Vector3.one * 0.0325f));
                holes.Add(Turned(Eye(s) + V(s * 0.004f, 0f, 0.026f), V(0.0305f, 0.0275f, 0.036f), Quaternion.Euler(0f, s * 12f, 0f)));
                holes.Add(Ellipsoid(H(s * 0.137f, 0.262f, 0.030f), V(0.028f, 0.040f, 0.046f))); // sien hundida
            }
            var skull = Union(0.014f, Union(0.034f, parts.ToArray()), Union(0.006f, ridges.ToArray()));
            skull = Cut(skull, Union(0f, holes.ToArray()), 0.005f);
            var mouth = Ellipsoid(H(0f, 0.100f, 0.060f), V(0.054f, 0.076f, 0.068f));
            float Lip(Vector3 p) => p.y - 0.53f - 0.168f - 0.006f * Mathf.Sin(p.x * 90f); // por debajo, las mejillas
            var upper = Cut(skull, Union(0f, mouth, p => Mathf.Max(Lip(p), 0.695f - p.z)), 0.004f);
            skin.AddPainted(atlas, Face, p => upper(p) - 0.0009f * Lumps(p, 55f), Box(H(-0.16f, 0.02f, -0.22f), H(0.16f, 0.42f, 0.17f)), 0.0038f, head);

            // ---- Dos mejillas que se separan ----
            var cheek = new List<Func<Vector3, float>> { Ellipsoid(H(0f, 0.120f, 0.054f), V(0.080f, 0.088f, 0.088f)), Ellipsoid(H(0f, 0.046f, 0.094f), V(0.032f, 0.022f, 0.032f)) };
            var strings = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
            {
                cheek.Add(Limb(H(s * 0.078f, 0.135f, -0.015f), H(s * 0.020f, 0.042f, 0.094f), 0.021f, 0.016f));
                for (int i = 0; i < 5; i++) // tendones de la mejilla
                    strings.Add(Cord(0.0052f, 0.0040f, H(s * (0.094f - i * 0.012f), 0.176f, 0.030f + i * 0.020f), H(s * (0.080f - i * 0.011f), 0.120f, 0.055f + i * 0.018f), H(s * (0.040f - i * 0.006f), 0.060f, 0.098f + i * 0.005f)));
            }
            var lower = Union(0.007f, Union(0.028f, cheek.ToArray()), Union(0.002f, strings.ToArray()));
            lower = Cut(lower, Union(0f, Ellipsoid(H(-0.094f, 0.116f, 0.040f), V(0.022f, 0.036f, 0.034f)), Ellipsoid(H(0.094f, 0.116f, 0.040f), V(0.022f, 0.036f, 0.034f))), 0.018f);
            float Seam(float y) => 0.0022f * Mathf.Sin(y * 130f) + 0.0012f * Mathf.Sin(y * 310f);
            float Half(Vector3 p, float s)
            {
                float y = p.y - 0.53f, gap = 0.0055f * Smooth(0.035f, 0.07f, y) * Smooth(0.172f, 0.13f, y); // la raja nunca cierra del todo
                return Mathf.Max(Mathf.Max(lower(p), -mouth(p)), Mathf.Max(0.0006f + gap - s * (p.x - Seam(p.y)), Mathf.Max(Lip(p) - 0.0065f, 0.630f - p.z)));
            }
            foreach (int s in new[] { -1, 1 })
            {
                int bone = (int)(s < 0 ? ClimberBone.CheekLeft : ClimberBone.CheekRight);
                skin.AddPainted(atlas, (p, n, ao) =>
                {
                    // Por dentro y en el canto, carne.
                    float inside = Mathf.Max(Smooth(0.010f, 0.003f, Mathf.Abs(p.x)), Smooth(0.016f, 0.006f, Mathf.Abs(mouth(p))) * Smooth(0.05f, 0.35f, Vector3.Dot(n, (H(0f, 0.100f, 0.060f) - p).normalized)));
                    return Surface.Lerp(Face(p, n, ao), Flesh(p, n, ao), inside);
                }, p => Half(p, s), Box(H(s * -0.012f, 0.010f, -0.050f), H(s * 0.115f, 0.185f, 0.160f)), 0.0030f, bone);

                var random = new System.Random(31 + s);
                float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                for (int i = 0; i < 17; i++)
                {
                    float y = Mathf.Lerp(0.044f, 0.163f, (i + (s < 0 ? 0f : 0.5f)) / 17f);
                    Vector3 edge = Hit(lower, H(s * 0.010f, y, 0.22f), Vector3.back);
                    float length = Next(0.010f, 0.016f) * (i % 4 == 2 ? 1.5f : 1f);
                    for (int row = 0; row < 2; row++)
                    {
                        var path = new Vector3[6];
                        for (int k = 0; k < 6; k++) { float t = k / 5f; path[k] = edge + V(s * (0.001f - length * t), Next(-0.0003f, 0.0003f), -0.006f - row * 0.014f - 0.006f * t * t); }
                        skin.Tube(LabMaterials.ClimberTooth, path, 0.0026f, 0.0002f, 7, 1.2f, false, bone);
                    }
                }
            }
            // Babas y fibras: cada extremo sigue a su mejilla.
            var r2 = new System.Random(5);
            for (int i = 0; i < 9; i++)
            {
                float y = 0.055f + 0.112f * i / 8f, z = 0.085f + 0.030f * (float)r2.NextDouble();
                var path = new Vector3[7];
                for (int k = 0; k < 7; k++) path[k] = H(-0.016f + 0.032f * k / 6f, y + 0.010f * (float)r2.NextDouble() * Mathf.Sin(k / 6f * Mathf.PI), z);
                skin.Tube(i % 3 == 0 ? LabMaterials.ClimberDrool : LabMaterials.CreatureMouth, path, i % 3 == 0 ? 0.0007f : 0.0017f, i % 3 == 0 ? 0.0007f : 0.0013f, 6, 1f, true, (int)ClimberBone.CheekLeft, (int)ClimberBone.CheekRight);
            }

            // ---- Garganta ----
            var cup = Cut(Ellipsoid(H(0f, 0.104f, 0.030f), V(0.066f, 0.088f, 0.066f)), Ellipsoid(H(0f, 0.104f, 0.078f), V(0.049f, 0.070f, 0.088f)), 0.006f);
            var folds = new List<Func<Vector3, float>>();
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                folds.Add(Cord(0.0065f, 0.0045f, H(Mathf.Cos(a) * 0.052f, 0.104f + Mathf.Sin(a) * 0.073f, 0.070f), H(Mathf.Cos(a) * 0.036f, 0.104f + Mathf.Sin(a) * 0.050f, 0.018f), H(Mathf.Cos(a) * 0.012f, 0.104f + Mathf.Sin(a) * 0.016f, -0.004f)));
            }
            var tongue = Cord(0.018f, 0.009f, H(0f, 0.052f, 0.015f), H(0f, 0.062f, 0.055f), H(0.004f, 0.058f, 0.092f), H(0.008f, 0.046f, 0.106f));
            var gullet = Union(0.006f, cup, Union(0.002f, folds.ToArray()), tongue);
            // Nada de la garganta asoma por fuera de la cara.
            skin.AddPainted(atlas, Flesh, p => Mathf.Max(gullet(p), Mathf.Min(lower(p), skull(p)) + 0.004f), Box(H(-0.072f, 0.010f, -0.045f), H(0.072f, 0.198f, 0.125f)), 0.0034f, head);
            for (int i = 0; i < 18; i++)
            {
                // Corona de colmillos hacia el centro.
                float a = (i + 0.5f) * Mathf.PI * 2f / 18f, length = 0.018f + (i % 3 == 0 ? 0.012f : 0f);
                Vector3 at = H(Mathf.Cos(a) * 0.050f, 0.104f + Mathf.Sin(a) * 0.071f, 0.074f), inward = V(-Mathf.Cos(a), -Mathf.Sin(a), 0.35f).normalized;
                var path = new Vector3[6];
                for (int k = 0; k < 6; k++) { float t = k / 5f; path[k] = at + inward * (length * t) + V(0f, 0f, -0.010f * t * t); }
                skin.Tube(LabMaterials.ClimberTooth, path, 0.0034f, 0.0002f, 8, 1.2f, false, head);
            }

            // ---- Ojos ----
            foreach (float s in new[] { -1f, 1f }) skin.Add(LabMaterials.ClimberEye, Ellipsoid(Eye(s), Vector3.one * 0.0318f), new Bounds(Eye(s), Vector3.one * 0.075f), 0.0036f, head);

            // ---- Pelo: cuatro mechones mal contados ----
            var rh = new System.Random(19);
            float R() => (float)rh.NextDouble();
            Vector3 center = H(0f, 0.278f, -0.012f), radii = V(0.119f, 0.122f, 0.139f);
            for (int i = 0; i < 120; i++)
            {
                float az = Mathf.Lerp(40f, 320f, R()) * Mathf.Deg2Rad, el = Mathf.Lerp(8f, 88f, Mathf.Sqrt(R())) * Mathf.Deg2Rad;
                var o = V(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
                Vector3 at = center + Vector3.Scale(radii, o) * 0.995f, go = (Vector3.ProjectOnPlane(V(o.x * 0.5f, -0.25f, -0.5f + 0.9f * R()), o).normalized + o * 0.35f) * 0.016f;
                Vector3 wave = V(R() - 0.5f, 0f, R() - 0.5f) * 0.006f;
                var path = new Vector3[rh.Next(8, 22)];
                for (int k = 0; k < path.Length; k++)
                {
                    path[k] = at;
                    at += go;
                    go = Vector3.Lerp(go, V(wave.x * Mathf.Sin(k * 0.9f + i), -0.018f, wave.z * Mathf.Cos(k * 0.7f + i)), 0.30f);
                    Vector3 rel = at - center;
                    var unit = V(rel.x / (radii.x + 0.004f), rel.y / (radii.y + 0.004f), rel.z / (radii.z + 0.004f));
                    if (unit.sqrMagnitude < 1f) at = center + rel / unit.magnitude;
                }
                skin.Tube(LabMaterials.GuestStrand, path, 0.0008f, 0.0002f, 4, 1.5f, false, head);
            }
        }

        // ---------------- Cuerpo ----------------

        private static void Body(SculptedSkin skin, SkinAtlas atlas)
        {
            const int hips = (int)ClimberBone.Hips, spine = (int)ClimberBone.Spine, chest = (int)ClimberBone.Chest, neck = (int)ClimberBone.Neck, head = (int)ClimberBone.Head;
            float Back(float z) => z > 0.30f ? Mathf.Lerp(0.765f, 0.715f, (z - 0.30f) / 0.20f) : z > 0.10f ? Mathf.Lerp(0.772f, 0.765f, (z - 0.10f) / 0.20f) : Mathf.Lerp(0.722f, 0.772f, (z + 0.42f) / 0.52f);
            var mass = new List<Func<Vector3, float>>
            {
                Ellipsoid(V(0f, 0.668f, 0.200f), V(0.138f, 0.104f, 0.205f)), Limb(V(-0.125f, 0.698f, 0.330f), V(0.125f, 0.698f, 0.330f), 0.050f, 0.050f),
                Limb(V(0f, 0.690f, 0.050f), V(0f, 0.680f, -0.220f), 0.074f, 0.054f), Ellipsoid(V(0f, 0.668f, -0.335f), V(0.104f, 0.068f, 0.086f)),
            };
            var ridges = new List<Func<Vector3, float>>();
            for (int i = 0; i < 21; i++)
            {
                float z = Mathf.Lerp(0.46f, -0.41f, i / 20f), y = Back(z);
                ridges.Add(Limb(V(0f, y - 0.022f, z), V(0f, y + 0.013f, z - 0.010f), 0.0165f, 0.0060f));
                ridges.Add(Limb(V(-0.022f, y - 0.018f, z), V(0.022f, y - 0.018f, z), 0.0065f, 0.0065f));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 10; i++)
                {
                    float z0 = 0.375f - i * 0.037f, wide = 0.138f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((z0 - 0.20f) / 0.25f, 2f))) - 0.003f;
                    var arc = new Vector3[9];
                    for (int k = 0; k < 9; k++)
                    {
                        float a = k / 8f * (2.75f - i * 0.06f);
                        arc[k] = V(s * (0.010f + wide * Mathf.Sin(a)), 0.668f + 0.100f * Mathf.Cos(a) * (wide / 0.141f * 0.25f + 0.75f), z0 - 0.055f * Mathf.Sin(a * 0.5f) + 0.02f * k / 8f);
                    }
                    ridges.Add(Cord(0.0078f, 0.0070f, arc));
                }
                mass.Add(Turned(V(s * 0.082f, 0.752f, 0.235f), V(0.042f, 0.012f, 0.080f), Quaternion.Euler(4f, s * -22f, s * -26f)));
                ridges.Add(Cord(0.0085f, 0.0110f, V(s * 0.060f, 0.762f, 0.275f), V(s * 0.110f, 0.754f, 0.308f), V(s * 0.165f, 0.720f, 0.330f)));
                ridges.Add(Cord(0.0110f, 0.0100f, V(s * 0.012f, 0.632f, 0.395f), V(s * 0.085f, 0.655f, 0.392f), V(s * 0.160f, 0.690f, 0.345f)));
                mass.Add(Cord(0.0150f, 0.0200f, V(s * 0.030f, 0.716f, -0.325f), V(s * 0.080f, 0.715f, -0.285f), V(s * 0.108f, 0.680f, -0.275f)));
                ridges.Add(Cord(0.0105f, 0.0090f, V(s * 0.040f, 0.655f, 0.360f), V(s * 0.047f, 0.645f, 0.480f), H(s * 0.052f, 0.150f, -0.060f)));
                mass.Add(Ellipsoid(V(s * 0.168f, 0.684f, 0.325f), V(0.048f, 0.050f, 0.050f)));
                mass.Add(Ellipsoid(V(s * 0.112f, 0.655f, -0.365f), V(0.060f, 0.064f, 0.066f)));
            }
            var torso = Union(0.016f, Union(0.045f, mass.ToArray()), Union(0.005f, ridges.ToArray()));
            torso = Union(0.030f, torso, Limb(V(0f, 0.705f, 0.360f), H(0f, 0.135f, -0.075f), 0.052f, 0.044f));
            // Vientre pegado a la columna.
            torso = Cut(torso, Union(0f, Ellipsoid(V(0f, 0.560f, -0.090f), V(0.100f, 0.066f, 0.150f)), Ellipsoid(V(-0.112f, 0.665f, -0.110f), V(0.046f, 0.060f, 0.105f)), Ellipsoid(V(0.112f, 0.665f, -0.110f), V(0.046f, 0.060f, 0.105f))), 0.030f);

            var limbs = new List<Func<Vector3, float>> { Near(V(-0.24f, 0.52f, -0.48f), V(0.24f, 0.82f, 0.66f), torso) };
            foreach (float s in new[] { -1f, 1f })
            {
                int up = (int)(s < 0f ? ClimberBone.LeftUpperArm : ClimberBone.RightUpperArm), leg = (int)(s < 0f ? ClimberBone.LeftThigh : ClimberBone.RightThigh);
                Vector3 shoulder = Rest[up], elbow = Rest[up + 1], wrist = Rest[up + 2], hip = Rest[leg], knee = Rest[leg + 1], ankle = Rest[leg + 2];
                Vector3 At(Vector3 a, Vector3 b, float t, float x, float y, float z) => Vector3.Lerp(a, b, t) + V(s * x, y, z);

                var arm = Union(0.014f,
                    Muscle(shoulder, elbow, 0.030f, 0.018f, 0.002f), Muscle(At(shoulder, elbow, 0.12f, 0f, 0.004f, 0.016f), At(shoulder, elbow, 0.78f, 0f, 0.002f, 0.010f), 0.014f, 0.009f, 0.015f), Muscle(At(shoulder, elbow, 0.10f, 0f, 0.002f, -0.018f), At(shoulder, elbow, 0.70f, 0f, 0.004f, -0.012f), 0.013f, 0.008f, 0.013f),
                    Limb(elbow + V(s * 0.004f, 0.006f, -0.016f), elbow + V(s * -0.004f, -0.004f, 0.014f), 0.0195f, 0.0200f), Ellipsoid(elbow + V(s * 0.010f, 0.016f, -0.016f), V(0.013f, 0.015f, 0.014f)),
                    Muscle(elbow, wrist, 0.020f, 0.0120f, 0f), Muscle(At(elbow, wrist, 0.02f, 0.012f, 0f, 0.012f), At(elbow, wrist, 0.52f, 0.004f, 0f, 0.008f), 0.014f, 0.006f, 0.014f), Muscle(At(elbow, wrist, 0.04f, -0.012f, 0f, -0.004f), At(elbow, wrist, 0.60f, -0.004f, 0f, -0.004f), 0.012f, 0.006f, 0.010f), Limb(At(elbow, wrist, 0.88f, 0f, 0f, 0f), wrist, 0.0125f, 0.0175f));
                arm = Union(0.004f, arm,
                    Cord(0.0058f, 0.0046f, At(elbow, wrist, 0.25f, -0.012f, 0f, 0.016f), At(elbow, wrist, 0.65f, -0.010f, 0f, 0.013f), wrist + V(s * -0.006f, 0.010f, 0.012f)),
                    Cord(0.0058f, 0.0046f, At(elbow, wrist, 0.30f, 0.014f, 0f, 0.010f), At(elbow, wrist, 0.70f, 0.010f, 0f, 0.012f), wrist + V(s * 0.006f, 0.010f, 0.012f)),
                    Cord(0.0070f, 0.0060f, shoulder + V(0f, 0.018f, -0.024f), At(shoulder, elbow, 0.5f, 0f, 0.012f, -0.022f), elbow + V(s * -0.004f, 0.016f, -0.020f)));
                limbs.Add(Near(V(Mathf.Min(s * 0.11f, s * 0.56f), 0.02f, 0.14f), V(Mathf.Max(s * 0.11f, s * 0.56f), 0.76f, 0.53f), arm));

                var thigh = Union(0.016f,
                    Muscle(hip, knee, 0.050f, 0.022f, 0.004f), Muscle(At(hip, knee, 0.02f, 0.008f, 0.008f, 0.026f), At(hip, knee, 0.82f, 0.002f, 0.006f, 0.014f), 0.024f, 0.011f, 0.017f), Muscle(At(hip, knee, 0.05f, 0.006f, -0.020f, -0.016f), At(hip, knee, 0.75f, 0.002f, -0.010f, -0.010f), 0.024f, 0.009f, 0.013f),
                    Limb(knee + V(0f, 0.004f, 0.012f), knee + V(0f, -0.012f, -0.010f), 0.0265f, 0.0245f), Ellipsoid(knee + V(s * 0.002f, 0.018f, 0.018f), V(0.018f, 0.019f, 0.017f)),
                    Muscle(knee, ankle, 0.022f, 0.0125f, 0f), Muscle(At(knee, ankle, 0.03f, 0.006f, 0f, -0.016f), At(knee, ankle, 0.46f, 0.002f, 0f, -0.012f), 0.016f, 0.007f, 0.018f), Muscle(At(knee, ankle, 0.06f, -0.008f, 0f, -0.012f), At(knee, ankle, 0.40f, -0.002f, 0f, -0.010f), 0.014f, 0.007f, 0.013f), Limb(At(knee, ankle, 0.92f, 0f, 0f, 0f), ankle, 0.0130f, 0.0190f));
                thigh = Union(0.004f, thigh,
                    Cord(0.0075f, 0.0058f, knee + V(0f, -0.030f, 0.022f), At(knee, ankle, 0.5f, 0f, 0f, 0.016f), ankle + V(0f, 0.016f, 0.014f)),
                    Cord(0.0060f, 0.0060f, At(knee, ankle, 0.55f, 0f, 0f, -0.018f), At(knee, ankle, 0.85f, 0f, 0f, -0.020f), ankle + V(0f, -0.030f, -0.030f)),
                    Cord(0.0080f, 0.0065f, hip + V(s * 0.010f, 0.030f, -0.028f), At(hip, knee, 0.55f, 0f, -0.006f, -0.026f), knee + V(0f, -0.004f, -0.024f)));
                limbs.Add(Near(V(Mathf.Min(s * 0.06f, s * 0.50f), 0.06f, -0.79f), V(Mathf.Max(s * 0.06f, s * 0.50f), 1.03f, -0.29f), thigh));
            }
            var all = Union(0.026f, limbs.ToArray());
            skin.Influence = (p, b) =>
            {
                if (b < (int)ClimberBone.LeftUpperArm) return 1f;
                bool right = b >= (int)ClimberBone.RightThigh || (b >= (int)ClimberBone.RightUpperArm && b <= (int)ClimberBone.RightHand);
                return Smooth(0.060f, 0.150f, right ? p.x : -p.x); // el tronco no sigue a las patas
            };
            skin.AddPainted(atlas, Skin, p => all(p) - 0.0016f * Lumps(p, 36f) - 0.0007f * Lumps(p, 90f), Box(V(-0.56f, 0.03f, -0.80f), V(0.56f, 1.04f, 0.64f)), 0.0070f,
                hips, spine, chest, neck, head, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18);
            skin.Influence = null;

            foreach (float s in new[] { -1f, 1f })
            {
                int hand = (int)(s < 0f ? ClimberBone.LeftHand : ClimberBone.RightHand), foot = (int)(s < 0f ? ClimberBone.LeftFoot : ClimberBone.RightFoot);
                Vector3 wrist = Rest[hand], ankle = Rest[foot];
                var shape = new List<Func<Vector3, float>>
                {
                    Limb(wrist + V(0f, 0.030f, -0.014f), wrist, 0.0165f, 0.0190f), Ellipsoid(wrist + V(0f, -0.016f, 0.050f), V(0.039f, 0.0165f, 0.056f)), Ellipsoid(wrist + V(s * -0.024f, -0.020f, 0.032f), V(0.018f, 0.014f, 0.034f)),
                };
                var cords = new List<Func<Vector3, float>>();
                for (int i = 0; i < 5; i++)
                {
                    bool thumb = i == 4;
                    float spread = thumb ? s * -62f : (i - 1.5f) * 15f, k = new[] { 0.86f, 1.02f, 1.00f, 0.84f, 0.74f }[i];
                    Vector3 dir = Quaternion.Euler(0f, spread, 0f) * Vector3.forward;
                    Vector3 a = thumb ? wrist + V(s * -0.030f, -0.016f, 0.022f) : wrist + V((i - 1.5f) * 0.0215f, -0.012f, 0.092f - Mathf.Abs(i - 1.5f) * 0.006f);
                    Vector3 b = a + dir * (0.064f * k) + V(0f, 0.016f, 0f), c = b + dir * (0.052f * k) + V(0f, -0.012f, 0f), e = V(c.x, 0.0115f, c.z) + dir * (0.040f * k);
                    shape.Add(Union(0.004f, Limb(a, b, 0.0115f, 0.0080f), Ellipsoid(b, Vector3.one * 0.0108f), Limb(b, c, 0.0080f, 0.0072f), Ellipsoid(c, Vector3.one * 0.0095f), Limb(c, e, 0.0074f, 0.0100f), Ellipsoid(e, V(0.0110f, 0.0095f, 0.0110f))));
                    if (!thumb) cords.Add(Cord(0.0042f, 0.0040f, wrist + V((i - 1.5f) * 0.007f, 0.008f, 0.004f), a + V(0f, 0.008f, -0.020f), a + V(0f, 0.008f, 0.004f)));
                    Claw(e + V(0f, 0.004f, 0f), dir, 0.030f * k + 0.006f, 0.0056f, hand);
                }
                skin.AddPainted(atlas, Skin, Union(0.004f, Union(0.012f, shape.ToArray()), Union(0f, cords.ToArray())), Box(wrist + V(-0.16f, -0.065f, -0.035f), wrist + V(0.16f, 0.055f, 0.29f)), 0.0036f, hand);

                shape.Clear();
                cords.Clear();
                shape.Add(Limb(ankle + V(0f, 0.030f, 0.006f), ankle, 0.0180f, 0.0215f));
                shape.Add(Limb(ankle + V(0f, -0.005f, -0.006f), ankle + V(0f, -0.072f, -0.026f), 0.0190f, 0.0255f));
                shape.Add(Limb(ankle + V(-0.014f, 0f, 0f), ankle + V(0.014f, 0f, 0f), 0.0115f, 0.0115f));
                shape.Add(Limb(ankle + V(0f, -0.010f, 0.006f), V(ankle.x, 0.030f, ankle.z + 0.118f), 0.0225f, 0.0200f));
                shape.Add(Ellipsoid(V(ankle.x, 0.024f, ankle.z + 0.126f), V(0.041f, 0.020f, 0.034f)));
                for (int i = 0; i < 5; i++)
                {
                    float x = (i - 2f) * 0.0178f * s, k = 1f - 0.11f * i; // el dedo gordo, por dentro
                    Vector3 dir = Quaternion.Euler(0f, (i - 2f) * 9f * s, 0f) * Vector3.forward;
                    Vector3 a = V(ankle.x + x, 0.024f, ankle.z + 0.142f - Mathf.Abs(i - 1f) * 0.006f), b = a + dir * (0.036f * k) + V(0f, 0.010f, 0f), e = V(b.x, 0.0120f, b.z) + dir * (0.032f * k);
                    float r = i == 0 ? 1.25f : 1f;
                    shape.Add(Union(0.004f, Limb(a, b, 0.0112f * r, 0.0090f * r), Ellipsoid(b, Vector3.one * (0.0105f * r)), Limb(b, e, 0.0088f * r, 0.0096f * r)));
                    cords.Add(Cord(0.0042f, 0.0038f, ankle + V(x * 0.3f, 0.002f, 0.022f), Vector3.Lerp(ankle, a, 0.6f) + V(0f, 0.016f, 0f), a + V(0f, 0.010f, 0f)));
                    Claw(e + V(0f, 0.004f, 0f), dir, 0.024f * k + 0.006f, 0.0058f * r, foot);
                }
                skin.AddPainted(atlas, Skin, Union(0.004f, Union(0.014f, shape.ToArray()), Union(0f, cords.ToArray())), Box(ankle + V(-0.085f, -0.105f, -0.075f), ankle + V(0.085f, 0.055f, 0.255f)), 0.0040f, foot);
            }

            void Claw(Vector3 from, Vector3 dir, float length, float thick, int bone)
            {
                var path = new Vector3[8];
                for (int k = 0; k < 8; k++) { float t = k / 7f; path[k] = from + dir * (length * t) + V(0f, 0.004f * Mathf.Sin(t * Mathf.PI) - 0.012f * t * t, 0f); }
                skin.Tube(LabMaterials.ClimberClaw, path, thick, 0.0003f, 8, 1.5f, false, bone);
            }
        }
    }
}
