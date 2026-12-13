using System;
using System.Collections.Generic;
using SomethingWaits.Creatures.Goat;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// El Cabrío, según las láminas del usuario: torso humano consumido, cabeza de macho cabrío con un cuerno roto, patas de
    /// cabra con pelo y manos larguísimas llenas de sangre. Mira a +Z; su derecha es +X.
    /// </summary>
    internal static class GoatFactory
    {
        public const string MeshPath = "Assets/_Project/Art/Models/Goat.asset";
        private const float K = 1.75f;
        private static readonly Vector3 HeadAt = new(0f, 1.97f, 0.34f);

        private static Vector3 V(float x, float y, float z) => new(x, y, z);
        /// <summary>Punto de la cabeza en las medidas de la lámina (m).</summary>
        private static Vector3 H(float x, float y, float z) => new(x * K, HeadAt.y + (y - 0.21f) * K, HeadAt.z + (z + 0.02f) * K);
        private static Vector3 H(Vector3 q) => H(q.x, q.y, q.z);
        private static Vector3 Sheet(Vector3 p) => new(p.x / K, (p.y - HeadAt.y) / K + 0.21f, (p.z - HeadAt.z) / K - 0.02f);

        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 2, 6, 7, 2, 9, 10, 0, 12, 13, 0, 15, 16 };
        private static readonly Vector3[] Rest =
        {
            V(0f, 1.08f, -0.06f), V(0f, 1.28f, -0.07f), V(0f, 1.52f, -0.03f), V(0f, 1.76f, 0.04f), H(0f, 0.21f, -0.02f), H(0f, 0.180f, 0.004f),
            V(-0.215f, 1.655f, -0.02f), V(-0.385f, 1.275f, -0.07f), V(-0.480f, 0.920f, 0.04f),
            V(0.215f, 1.655f, -0.02f), V(0.385f, 1.275f, -0.07f), V(0.480f, 0.920f, 0.04f),
            V(-0.095f, 1.05f, -0.05f), V(-0.165f, 0.66f, 0.19f), V(-0.195f, 0.36f, -0.10f),
            V(0.095f, 1.05f, -0.05f), V(0.165f, 0.66f, 0.19f), V(0.195f, 0.36f, -0.10f),
        };

        private static Vector3 End(int bone) => (GoatBone)bone switch
        {
            GoatBone.Head => H(0f, 0.32f, 0.03f),
            GoatBone.Jaw => H(0f, 0.115f, 0.120f),
            GoatBone.LeftHand => V(-0.505f, 0.70f, 0.10f),
            GoatBone.RightHand => V(0.505f, 0.70f, 0.10f),
            GoatBone.LeftFoot => V(-0.205f, 0.03f, 0.07f),
            GoatBone.RightFoot => V(0.205f, 0.03f, 0.07f),
            _ => Rest[bone + 1],
        };

        public static GameObject Build(Transform parent, out Transform[] bones, out SkinnedMeshRenderer renderer)
        {
            var container = PrototypeAssetBuilder.MeshContainer(MeshPath);
            Picture.Open("goat");
            var root = new GameObject("Model");
            root.transform.SetParent(parent, false);
            bones = new Transform[Rest.Length];
            for (int i = 0; i < Rest.Length; i++)
            {
                bones[i] = new GameObject(((GoatBone)i).ToString()).transform;
                bones[i].SetParent(Parent[i] < 0 ? root.transform : bones[Parent[i]], false);
                bones[i].position = root.transform.TransformPoint(Rest[i]);
            }
            var skin = new SculptedSkin(Rest, End);
            var body = new SkinAtlas("goat_body", 2048);
            var head = new SkinAtlas("goat_head", 2048);
            Head(skin, head);
            Body(skin, body);
            head.Bake(skin);
            body.Bake(skin);
            renderer = skin.CreateRenderer(root, "Body", bones, container);
            renderer.localBounds = new Bounds(V(0f, 0.1f, 0f), Vector3.one * 4f);
            renderer.quality = SkinQuality.Bone4;
            return root;
        }

        // ---------------- Piel ----------------

        /// <summary>Cuánto pelo hay: patas, caderas, y la crin que baja por la espalda.</summary>
        private static float Fur(Vector3 p)
        {
            float shank = Smooth(0.68f, 0.50f, p.y + Lumps(p, 14f) * 0.07f), x = Mathf.Abs(p.x);
            // El muslo queda desnudo solo por delante; por detrás y por fuera el pelo baja hasta la rodilla.
            float rear = Smooth(0.030f, -0.045f, p.z - Mathf.Lerp(-0.05f, 0.19f, (1.05f - p.y) / 0.39f)), outer = Smooth(0.15f, 0.24f, x);
            float hips = Smooth(1.20f, 1.10f, p.y + Lumps(p, 16f) * 0.05f) * Smooth(0.82f, 0.94f, p.y + Lumps(p, 12f) * 0.11f + Mathf.Max(rear * 0.42f, outer * 0.26f)) * Smooth(0.36f, 0.24f, x);
            float mane = p.y > 1.15f ? Smooth(0.085f, 0.035f, x + Lumps(p, 20f) * 0.02f) * Smooth(0.0f, -0.06f, p.z - (p.y - 1.6f) * 0.55f) : 0f;
            return Mathf.Clamp01(Mathf.Max(shank, Mathf.Max(hips, mane)) * Smooth(0.34f, 0.26f, p.y < 1.2f ? x : 0f));
        }

        private static Surface Skin(Vector3 p, Vector3 n, float ao)
        {
            var hide = Picture.Load("goat_skin").Around(p, n, 0.55f);
            var s = new Surface(hide * new Color(0.98f, 0.88f, 0.84f), hide.grayscale * 0.0085f + Lumps(p, 75f) * 0.0010f, 0.22f + 0.12f * hide.grayscale);
            // Venas, y suciedad en manchas: la piel lisa parecía de muñeco.
            s = s.Tinted(new Color(0.66f, 0.55f, 0.60f), Smooth(0.10f, 0.02f, Mathf.Abs(Lumps(V(p.x, p.y * 0.45f, p.z), 17f))) * 0.45f);
            s = s.Tinted(new Color(0.55f, 0.46f, 0.39f), Smooth(0.10f, 0.75f, Lumps(p, 9f)) * 0.55f + Smooth(0.2f, 0.8f, Lumps(p, 28f)) * 0.30f);
            s = s.Tinted(new Color(1.12f, 0.78f, 0.74f), Smooth(0.0f, 0.6f, Lumps(p, 6f)) * 0.65f);
            var fur = Picture.Load("goat_fur").Around(p, n, 0.34f);
            s = Surface.Lerp(s, new Surface(fur * 0.80f, fur.grayscale * 0.0110f, 0.10f), Fur(p));
            // El cuello ya es de cabra: el pelo claro baja hasta los hombros y se pierde.
            var pale = Picture.Load("goat_fur").Around(p, n, 0.30f);
            float throat = Smooth(1.70f, 1.84f, p.y + Lumps(p, 16f) * 0.07f) * Smooth(0.24f, 0.15f, Mathf.Abs(p.x)) * (1f - Fur(p) * 0.6f);
            s = Surface.Lerp(s, new Surface(Color.Lerp(hide, pale * 2.1f, 0.55f), pale.grayscale * 0.010f, 0.16f), throat);
            // Manos y antebrazos, rojos de sangre seca.
            float arm = Smooth(0.28f, 0.36f, Mathf.Abs(p.x)), blood = arm * Smooth(1.16f, 0.82f, p.y + Lumps(p, 13f) * 0.10f);
            s = Surface.Lerp(s, new Surface(hide * new Color(0.62f, 0.17f, 0.14f), hide.grayscale * 0.004f + Lumps(p, 130f) * 0.0009f, 0.48f), blood * 0.86f);
            foreach (var (at, r) in new[] { (V(0.17f, 1.70f, 0.07f), 0.045f), (V(-0.10f, 1.50f, 0.12f), 0.030f), (V(0.05f, 1.36f, -0.12f), 0.040f), (V(-0.15f, 0.80f, 0.14f), 0.035f), (V(0.35f, 1.34f, 0.0f), 0.04f) })
                s = s.Tinted(new Color(0.62f, 0.20f, 0.17f), Smooth(r, r * 0.3f, Vector3.Distance(p, at) + Lumps(p, 45f) * 0.018f));
            s = s.Tinted(new Color(0.45f, 0.40f, 0.35f), Smooth(0.30f, 0.0f, p.y) * 0.6f);
            return s.Tinted(new Color(0.45f, 0.31f, 0.29f), Smooth(0.80f, 0.25f, ao) * 0.85f);
        }

        private static Surface Hoof(Vector3 p, Vector3 n, float ao)
        {
            var horn = Picture.Load("goat_horn").Around(p, n, 0.20f);
            var s = new Surface(horn * 0.34f, horn.grayscale * 0.004f + 0.0006f * Mathf.Sin(p.y * 700f), 0.42f);
            return s.Tinted(new Color(0.4f, 0.33f, 0.28f), Smooth(0.8f, 0.3f, ao));
        }

        private static Surface Flesh(Vector3 p, Vector3 n, float ao)
        {
            var hide = Picture.Load("goat_skin").Around(p, n, 0.16f);
            return new Surface(Color.Lerp(hide * new Color(0.62f, 0.19f, 0.18f), new Color(0.025f, 0.005f, 0.005f), Smooth(0.75f, 0.2f, ao) * 0.8f), hide.grayscale * 0.004f + Lumps(p, 130f) * 0.0012f, 0.70f);
        }

        private static Surface Face(Vector3 p, Vector3 n, float ao)
        {
            Vector3 q = Sheet(p);
            var hide = Picture.Load("goat_skin").Around(p, n, 0.45f);
            var fur = Picture.Load("goat_fur").Around(p, n, 0.30f);
            var s = new Surface(Color.Lerp(hide, fur * 2.1f, 0.55f), fur.grayscale * 0.009f, 0.16f);
            var front = Picture.Load("goat_head_front").View(-q.x, q.y, 0.497f, 0.002f, 0.4125f);
            var side = Picture.Load("goat_head_left").View(-q.z, q.y, 0.500f, 0.002f, 0.4125f);
            // La foto de frente trae la sombra de la nariz: en las mejillas manda la de perfil.
            float f = Smooth(0.40f, 0.80f, n.z) * front.a * (1f - Smooth(0.022f, 0.030f, Mathf.Abs(q.x)) * Smooth(0.195f, 0.178f, q.y)), l = Smooth(0.28f, 0.75f, Mathf.Abs(n.x)) * side.a * (1f - f) * Smooth(0.105f, 0.095f, Mathf.Abs(q.x));
            float below = Smooth(0.100f, 0.118f, q.y), back = Smooth(-0.075f, -0.040f, q.z);
            Draw(side, l * below * back);
            Draw(front, f * below);
            // Sangre del hocico, que es lo que cuenta de qué vive.
            float muzzle = Smooth(0.060f, 0.022f, Vector3.Distance(q, V(0f, 0.132f, 0.128f)) + Lumps(q, 60f) * 0.014f);
            s = s.Tinted(new Color(0.60f, 0.19f, 0.16f), muzzle * 0.8f);
            return s.Tinted(new Color(0.40f, 0.26f, 0.24f), Smooth(0.70f, 0.2f, ao) * 0.9f);

            void Draw(Color c, float w) => s = Surface.Lerp(s, new Surface(c * 0.92f, c.grayscale * 0.0080f, 0.22f), w * 0.96f);
        }

        private static Surface Eye(Vector3 p, Vector3 n, float ao)
        {
            float s = p.x < 0f ? -1f : 1f;
            Vector3 q = p - H(s * 0.0530f, 0.2467f, 0.0500f), look = V(s * 0.72f, 0.02f, 0.69f).normalized, across = Vector3.Cross(Vector3.up, look).normalized;
            float u = Vector3.Dot(q, across), v = q.y, r = new Vector2(u, v).magnitude;
            var c = Color.Lerp(new Color(0.78f, 0.50f, 0.09f), new Color(0.42f, 0.22f, 0.03f), Smooth(0.010f, 0.0185f, r) + 0.25f * Lumps(V(Mathf.Atan2(v, u) * 2f, 0f, r * 20f), 4f));
            c = Color.Lerp(c, new Color(0.30f, 0.10f, 0.07f), Smooth(0.0185f, 0.0210f, r));
            // Pupila horizontal.
            float slot = Mathf.Max(Mathf.Abs(u) - 0.0115f, 0f) * 1.2f + Mathf.Abs(v);
            c = Color.Lerp(new Color(0.004f, 0.004f, 0.004f), c, Smooth(0.0038f, 0.0050f, slot));
            return new Surface(c * Mathf.Lerp(0.55f, 1f, ao), 0f, 0.94f);
        }

        // ---------------- Cabeza ----------------

        private static readonly Vector3[] LongHorn = { V(-0.038f, 0.300f, 0.022f), V(-0.047f, 0.340f, 0.010f), V(-0.061f, 0.370f, -0.018f), V(-0.083f, 0.388f, -0.056f), V(-0.107f, 0.386f, -0.098f), V(-0.127f, 0.371f, -0.132f), V(-0.140f, 0.352f, -0.156f) };
        private static readonly Vector3[] StumpHorn = { V(0.038f, 0.300f, 0.022f), V(0.049f, 0.340f, 0.010f), V(0.064f, 0.374f, -0.014f), V(0.076f, 0.390f, -0.034f) };

        /// <summary>Cuerno anillado: distancia y cuánto se ha recorrido de él.</summary>
        private static float Horn(Vector3 q, Vector3[] path, float ra, float rb, out float along)
        {
            float best = 9f, total = 0f, run = 0f;
            along = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = path[i - 1], ab = path[i] - a;
                float t = Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude), length = ab.magnitude, at = run + t * length, r = Mathf.Lerp(ra, rb, Mathf.Pow(at / total, 1.15f));
                float d = (q - a - ab * t).magnitude - r;
                if (d < best) { best = d; along = at; }
                run += length;
            }
            return best;
        }

        private static float Rings(float along) => Mathf.Abs(Mathf.Sin(along * 430f + 0.5f * Mathf.Sin(along * 90f)));

        private static void Head(SculptedSkin skin, SkinAtlas atlas)
        {
            const int head = (int)GoatBone.Head, jaw = (int)GoatBone.Jaw;
            var mass = new List<Func<Vector3, float>>
            {
                Ellipsoid(V(0f, 0.274f, 0.010f), V(0.058f, 0.056f, 0.070f)), Limb(V(0f, 0.246f, 0.058f), V(0f, 0.180f, 0.118f), 0.0490f, 0.0270f),
                Ellipsoid(V(0f, 0.152f, 0.108f), V(0.033f, 0.020f, 0.036f)), Ellipsoid(V(0f, 0.118f, 0.112f), V(0.023f, 0.0145f, 0.025f)),
                Limb(V(0f, 0.225f, -0.020f), V(0f, 0.195f, -0.065f), 0.062f, 0.058f),
            };
            var detail = new List<Func<Vector3, float>> { Ellipsoid(V(0f, 0.1665f, 0.1290f), V(0.0260f, 0.0175f, 0.0190f)), Limb(V(0f, 0.262f, 0.092f), V(0f, 0.196f, 0.133f), 0.0150f, 0.0130f) };
            var holes = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
            {
                mass.Add(Ellipsoid(V(s * 0.033f, 0.196f, 0.026f), V(0.034f, 0.056f, 0.050f)));
                mass.Add(Limb(V(s * 0.032f, 0.166f, 0.008f), V(s * 0.013f, 0.120f, 0.104f), 0.023f, 0.0155f));
                Vector3 eye = V(s * 0.0530f, 0.2467f, 0.0500f), look = V(s * 0.72f, 0.02f, 0.69f).normalized;
                detail.Add(Ellipsoid(eye + V(s * -0.004f, 0.001f, -0.002f), V(0.0185f, 0.0200f, 0.0195f)));
                detail.Add(Cord(0.0080f, 0.0060f, V(s * 0.030f, 0.268f, 0.078f), V(s * 0.050f, 0.2695f, 0.061f), V(s * 0.063f, 0.262f, 0.035f)));
                detail.Add(Cord(0.0065f, 0.0040f, V(s * 0.060f, 0.232f, 0.034f), V(s * 0.047f, 0.214f, 0.064f), V(s * 0.030f, 0.194f, 0.098f)));
                holes.Add(Ellipsoid(eye, Vector3.one * 0.0131f));
                holes.Add(Turned(eye + look * 0.012f, V(0.0125f, 0.0082f, 0.0150f), Quaternion.LookRotation(look) * Quaternion.Euler(0f, 0f, s * 10f)));
                holes.Add(Turned(V(s * 0.0155f, 0.1650f, 0.1460f), V(0.0078f, 0.0042f, 0.0090f), Quaternion.Euler(0f, s * 24f, s * 34f)));
                // Orejas caídas; la izquierda, rota.
                var tilt = Quaternion.Euler(0f, s * 12f, s * -20f);
                var ear = Cut(Turned(V(s * 0.118f, 0.244f, -0.018f), V(0.059f, 0.0235f, 0.0085f), tilt), Turned(V(s * 0.122f, 0.241f, -0.010f), V(0.048f, 0.0155f, 0.0070f), tilt), 0.003f);
                if (s < 0f) ear = Cut(ear, Union(0f, Ellipsoid(V(-0.158f, 0.214f, -0.02f), V(0.010f, 0.016f, 0.03f)), Ellipsoid(V(-0.136f, 0.216f, -0.02f), V(0.006f, 0.011f, 0.03f))), 0.002f);
                detail.Add(Union(0.010f, ear, Limb(V(s * 0.056f, 0.262f, -0.012f), V(s * 0.082f, 0.256f, -0.016f), 0.0145f, 0.0110f)));
            }
            var skull = Cut(Union(0.009f, Union(0.024f, mass.ToArray()), Union(0.004f, detail.ToArray())), Union(0f, holes.ToArray()), 0.003f);
            // Boca: la raja cruza todo el hocico y llega mucho más atrás de lo normal.
            const float corner = 0.052f;
            float Line(Vector3 q) => 0.1285f + (0.140f - q.z) * 0.36f + q.x * q.x * 4f;
            var cavity = Ellipsoid(V(0f, 0.1440f, 0.092f), V(0.0175f, 0.0105f, 0.0420f));
            float Slit(Vector3 q) => Mathf.Max(Mathf.Abs(q.y - Line(q)) - 0.0020f, corner - q.z);
            float Inside(Vector3 q) => Mathf.Min(cavity(V(q.x, q.y - (0.092f - q.z) * 0.36f, q.z)), Slit(q));
            float Whole(Vector3 p) { Vector3 q = Sheet(p); return Mathf.Max(skull(q) - 0.0012f * Lumps(V(q.x * 1.8f, q.y * 0.6f, q.z * 0.6f), 120f), -Inside(q)) * K; }
            skin.Blend = p =>
            {
                Vector3 q = Sheet(p);
                float a = Mathf.Atan2(q.y - Line(q), q.z - corner) / Mathf.PI, w = a < 0f ? 1f - 0.5f * Smooth(0f, 1f, -a) : 0.5f * Smooth(0f, 1f, a);
                return w * Smooth(-0.030f, 0.030f, q.z) * Smooth(0.235f, 0.190f, q.y);
            };
            skin.AddPainted(atlas, (p, n, ao) =>
            {
                Vector3 q = Sheet(p);
                float inside = Smooth(0.0035f, 0.0012f, Mathf.Abs(Inside(q))) * Smooth(0.0010f, 0.0045f, -skull(q));
                return Surface.Lerp(Face(p, n, ao), Flesh(p, n, ao), inside);
            }, Whole, Box(H(-0.185f, 0.095f, -0.130f), H(0.185f, 0.345f, 0.160f)), 0.0050f, head, jaw);
            skin.Blend = null;
            foreach (float s in new[] { -1f, 1f }) skin.AddPainted(atlas, Eye, Ellipsoid(H(s * 0.0530f, 0.2467f, 0.0500f), Vector3.one * 0.0226f), new Bounds(H(s * 0.0530f, 0.2467f, 0.0500f), Vector3.one * 0.055f), 0.0030f, head);

            // ---- Cuernos ----
            Surface Keratin(Vector3 p, Vector3 n, float along, float tip)
            {
                var horn = Picture.Load("goat_horn").Around(p, n, 0.22f);
                float ring = Rings(along);
                var c = Color.Lerp(horn * new Color(1.05f, 0.98f, 0.88f), horn * 0.42f, Smooth(0.35f, 0.05f, ring) * 0.8f);
                c = Color.Lerp(c, horn * 0.5f, Smooth(0.5f, 1f, tip));
                return new Surface(c, ring * 0.0016f + horn.grayscale * 0.003f, 0.36f);
            }
            skin.AddPainted(atlas, (p, n, ao) => { Horn(Sheet(p), LongHorn, 0.0235f, 0.0035f, out float along); return Keratin(p, n, along, along / 0.24f); },
                p => { float d = Horn(Sheet(p), LongHorn, 0.0235f, 0.0035f, out float along); return (d - 0.0022f * Rings(along) * Smooth(0.21f, 0.10f, along)) * K; }, Box(H(-0.150f, 0.285f, -0.170f), H(-0.008f, 0.412f, 0.055f)), 0.0054f, head);
            Vector3 broken = StumpHorn[2], snap = (StumpHorn[3] - StumpHorn[1]).normalized;
            float Break(Vector3 q) => Vector3.Dot(q - broken, snap) - 0.012f * Lumps(q, 85f) - 0.010f * Mathf.Abs(Lumps(q, 190f)) - (q.x - broken.x) * 0.5f;
            skin.AddPainted(atlas, (p, n, ao) =>
            {
                Vector3 q = Sheet(p);
                Horn(q, StumpHorn, 0.0235f, 0.0180f, out float along);
                var s = Keratin(p, n, along, 0f);
                float raw = Smooth(-0.016f, -0.002f, Break(q) + Lumps(q, 110f) * 0.006f);
                return Surface.Lerp(s, new Surface(Color.Lerp(new Color(0.36f, 0.05f, 0.04f), new Color(0.55f, 0.46f, 0.33f), Smooth(0.2f, 0.7f, Lumps(q, 160f))), Lumps(q, 200f) * 0.002f, 0.55f), raw);
            }, p => { Vector3 q = Sheet(p); float d = Horn(q, StumpHorn, 0.0235f, 0.0180f, out float along) - 0.0022f * Rings(along); return Mathf.Max(d, Break(q)) * K; }, Box(H(0.008f, 0.285f, -0.060f), H(0.110f, 0.412f, 0.055f)), 0.0052f, head);

            // ---- Dientes, lengua y babas ----
            var random = new System.Random(12);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            foreach (float up in new[] { 1f, -1f })
                for (int i = 0; i < 19; i++)
                {
                    // Recorre la encía en U: muelas por los lados e incisivos delante.
                    float u = Mathf.Lerp(-1f, 1f, (i + 0.5f) / 19f), arc = Mathf.Clamp(Mathf.Abs(u) * 2f, 0f, 1f), x = Mathf.Sign(u) * 0.0185f * Mathf.Sin(arc * Mathf.PI * 0.5f), z = (Mathf.Abs(u) < 0.5f ? 0.1270f - 0.0105f * (1f - Mathf.Cos(arc * Mathf.PI * 0.5f)) : Mathf.Lerp(0.1165f, 0.066f, (Mathf.Abs(u) - 0.5f) * 2f)) - (up < 0f ? 0.003f : 0f);
                    bool fang = i is 5 or 13 || (up < 0f && i is 7 or 11);
                    float line = Line(V(x, 0f, z)), gum = line + up * 0.0105f, length = fang ? Next(0.0175f, 0.0215f) : Next(0.0085f, 0.0120f);
                    var path = new Vector3[6];
                    for (int k = 0; k < 6; k++) { float t = k / 5f; path[k] = H(x * (1f + 0.10f * t), gum - up * length * t, z + 0.002f * t); }
                    skin.Tube(LabMaterials.ClimberTooth, path, fang ? 0.0050f : Next(0.0046f, 0.0058f), fang ? 0.0004f : 0.0022f, 8, fang ? 1.4f : 5f, false, up > 0f ? head : jaw);
                }
            var tongue = Cord(0.0125f, 0.0085f, V(0f, 0.146f, 0.052f), V(0.001f, 0.1385f, 0.085f), V(0.003f, 0.1300f, 0.115f));
            skin.AddPainted(atlas, Flesh, p => tongue(Sheet(p)) * K, Box(H(-0.016f, 0.115f, 0.036f), H(0.020f, 0.162f, 0.128f)), 0.0055f, jaw);
            for (int i = 0; i < 12; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f, z = Next(0.058f, 0.112f), x = s * Next(0.014f, 0.024f);
                var path = new Vector3[6];
                for (int k = 0; k < 6; k++) path[k] = H(x, Line(V(x, 0f, z)) + Mathf.Lerp(0.005f, -0.005f, k / 5f), z);
                skin.Tube(i % 3 == 0 ? LabMaterials.CreatureMouth : LabMaterials.ClimberDrool, path, i % 3 == 0 ? 0.0024f : 0.0009f, i % 3 == 0 ? 0.0020f : 0.0009f, 6, 1f, true, head, jaw);
            }

            // ---- Barba y mechones ----
            for (int i = 0; i < 150; i++)
            {
                Vector3 at = H(Next(-0.016f, 0.016f), Next(0.106f, 0.112f), Next(0.070f, 0.122f));
                float length = Next(0.10f, 0.27f), gather = Next(0.2f, 0.9f);
                var path = new Vector3[9];
                for (int k = 0; k < 9; k++) { float t = k / 8f; path[k] = at + V(-at.x * gather * t + 0.010f * Mathf.Sin(t * 5f + i), -length * t, -0.04f * t * t + 0.008f * Mathf.Sin(t * 7f + i * 2f)); }
                skin.Tube(i % 5 < 2 ? LabMaterials.GoatBlood : LabMaterials.GoatMane, path, 0.0034f, 0.0003f, 4, 1.3f, false, jaw);
            }
            for (int i = 0; i < 260; i++)
            {
                // Pelo suelto por la nuca, las mejillas y el flequillo.
                Vector3 from = V(Next(-1f, 1f), Next(-0.2f, 1f), Next(-1f, 0.25f)).normalized;
                Vector3 q = Hit(skull, V(0f, 0.245f, -0.005f) + from * 0.16f, -from, 0.16f);
                Tuft(skin, i % 4 == 0 ? LabMaterials.GoatFur : LabMaterials.GoatMane, H(q), from, V(Next(-0.2f, 0.2f), -0.6f, -0.7f), Next(0.035f, 0.085f), 0.0028f, head);
            }
        }

        /// <summary>Mechón: sale de la piel, se tumba en la dirección del pelo y cae.</summary>
        private static void Tuft(SculptedSkin skin, Material material, Vector3 at, Vector3 normal, Vector3 lie, float length, float thick, params int[] bones)
        {
            lie.Normalize();
            Vector3 go = (normal * 0.55f + lie).normalized;
            var path = new Vector3[5];
            at -= normal * 0.004f;
            for (int k = 0; k < 5; k++)
            {
                path[k] = at;
                at += go * (length / 4f);
                go = Vector3.Slerp(go, lie, 0.35f);
            }
            skin.Tube(material, path, thick, 0.0003f, 4, 1.2f, false, bones);
        }

        // ---------------- Cuerpo ----------------

        private static void Body(SculptedSkin skin, SkinAtlas atlas)
        {
            const int hips = (int)GoatBone.Hips, spine = (int)GoatBone.Spine, chest = (int)GoatBone.Chest, neck = (int)GoatBone.Neck, head = (int)GoatBone.Head;
            var mass = new List<Func<Vector3, float>>
            {
                Ellipsoid(V(0f, 1.535f, -0.020f), V(0.188f, 0.200f, 0.138f)), Ellipsoid(V(0f, 1.430f, -0.022f), V(0.178f, 0.130f, 0.124f)), Ellipsoid(V(0f, 1.250f, -0.035f), V(0.118f, 0.170f, 0.092f)), Ellipsoid(V(0f, 1.070f, -0.060f), V(0.150f, 0.105f, 0.122f)),
                Limb(V(-0.190f, 1.675f, -0.02f), V(0.190f, 1.675f, -0.02f), 0.056f, 0.056f), Ellipsoid(V(0f, 1.690f, -0.085f), V(0.178f, 0.130f, 0.110f)),
                Cord(0.124f, 0.102f, V(0f, 1.68f, -0.03f), V(0f, 1.84f, 0.09f), H(0f, 0.215f, -0.042f)),
            };
            var ridges = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 7; i++)
                {
                    float y = 1.655f - i * 0.041f, wide = 0.188f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((y - 1.535f) / 0.24f, 2f))) - 0.003f, deep = wide * 0.735f;
                    var arc = new Vector3[8];
                    for (int k = 0; k < 8; k++) { float a = Mathf.Lerp(0.15f, 2.72f - Mathf.Max(0, i - 4) * 0.16f, k / 7f); arc[k] = V(s * wide * Mathf.Sin(a), y - 0.060f * (k / 7f) + 0.012f * Mathf.Sin(a), -0.020f - deep * Mathf.Cos(a)); }
                    ridges.Add(Cord(0.0082f, 0.0074f, arc));
                }
                ridges.Add(Cord(0.0105f, 0.0115f, V(s * 0.014f, 1.690f, 0.102f), V(s * 0.095f, 1.712f, 0.076f), V(s * 0.195f, 1.705f, 0.005f)));
                ridges.Add(Turned(V(s * 0.082f, 1.585f, 0.085f), V(0.078f, 0.042f, 0.028f), Quaternion.Euler(0f, s * 24f, s * -14f)));
                ridges.Add(Turned(V(s * 0.098f, 1.620f, -0.138f), V(0.048f, 0.085f, 0.018f), Quaternion.Euler(0f, s * -16f, s * 12f)));
                ridges.Add(Cord(0.0130f, 0.0150f, V(s * 0.045f, 1.120f, 0.045f), V(s * 0.105f, 1.135f, 0.020f), V(s * 0.138f, 1.110f, -0.050f)));
                ridges.Add(Cord(0.0150f, 0.0130f, V(s * 0.022f, 1.690f, 0.095f), V(s * 0.055f, 1.80f, 0.16f), H(s * 0.030f, 0.200f, -0.010f)));
                for (int i = 0; i < 3; i++) ridges.Add(Ellipsoid(V(s * 0.030f, 1.360f - i * 0.066f, 0.052f - i * 0.004f), V(0.031f, 0.027f, 0.014f)));
                mass.Add(Ellipsoid(V(s * 0.100f, 1.045f, -0.085f), V(0.085f, 0.090f, 0.090f)));
                mass.Add(Ellipsoid(V(s * 0.212f, 1.660f, -0.015f), V(0.060f, 0.064f, 0.062f)));
            }
            var torso = Union(0.013f, Union(0.042f, mass.ToArray()), Union(0.005f, ridges.ToArray()));

            var limbs = new List<Func<Vector3, float>> { Near(V(-0.28f, 0.93f, -0.22f), V(0.28f, 2.10f, 0.42f), torso) };
            var arms = new Func<Vector3, float>[2];
            var legs = new Func<Vector3, float>[2];
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                int up = (int)(side == 0 ? GoatBone.LeftUpperArm : GoatBone.RightUpperArm), leg = (int)(side == 0 ? GoatBone.LeftThigh : GoatBone.RightThigh);
                Vector3 At(int bone, float t, float x, float y, float z) => Vector3.Lerp(Rest[bone], Rest[bone + 1], t) + V(s * x, y, z);
                Vector3 elbow = Rest[up + 1], wrist = Rest[up + 2], knee = Rest[leg + 1], hock = Rest[leg + 2], fet = V(s * 0.203f, 0.088f, 0.022f);
                arms[side] = Union(0.005f, Union(0.014f,
                        Muscle(Rest[up], elbow, 0.047f, 0.030f, 0.005f), Muscle(At(up, 0.12f, 0.004f, 0f, 0.022f), At(up, 0.85f, 0f, 0f, 0.014f), 0.022f, 0.012f, 0.029f), Muscle(At(up, 0.10f, 0.008f, 0f, -0.022f), At(up, 0.82f, 0.002f, 0f, -0.014f), 0.020f, 0.012f, 0.025f),
                        Ellipsoid(elbow + V(s * 0.004f, 0f, -0.008f), V(0.031f, 0.034f, 0.033f)), Muscle(elbow, wrist, 0.031f, 0.019f, 0.005f), Muscle(At(up + 1, 0.04f, 0.012f, 0f, 0.010f), At(up + 1, 0.60f, 0.004f, 0f, 0.008f), 0.021f, 0.009f, 0.023f), Muscle(At(up + 1, 0.04f, -0.012f, 0f, 0f), At(up + 1, 0.68f, -0.004f, 0f, 0f), 0.016f, 0.008f, 0.014f)),
                    Cord(0.0062f, 0.0050f, At(up + 1, 0.35f, 0.004f, 0f, 0.022f), At(up + 1, 0.75f, 0f, 0f, 0.018f), wrist + V(0f, 0f, 0.016f)), Cord(0.0055f, 0.0045f, At(up, 0.30f, 0.030f, 0f, 0.020f), At(up, 0.80f, 0.026f, 0f, 0.014f), At(up + 1, 0.40f, 0.024f, 0f, 0.014f)));
                limbs.Add(Near(V(s > 0f ? 0.14f : -0.56f, 0.84f, -0.15f), V(s > 0f ? 0.56f : -0.14f, 1.73f, 0.12f), arms[side]));
                legs[side] = Union(0.005f, Union(0.020f,
                        Muscle(Rest[leg], knee, 0.094f, 0.046f, 0.016f), Muscle(At(leg, 0.05f, 0.012f, 0.01f, 0.040f), At(leg, 0.86f, 0.004f, 0.006f, 0.018f), 0.048f, 0.026f, 0.032f), Muscle(At(leg, 0.02f, 0.008f, -0.03f, -0.050f), At(leg, 0.80f, 0f, -0.012f, -0.030f), 0.058f, 0.024f, 0.022f),
                        Ellipsoid(knee + V(0f, 0.004f, 0.006f), V(0.046f, 0.050f, 0.046f)), Muscle(knee, hock, 0.040f, 0.022f, 0.004f), Muscle(Vector3.Lerp(knee, hock, 0.06f) + V(0f, -0.026f, 0f), Vector3.Lerp(knee, hock, 0.60f) + V(0f, -0.018f, 0f), 0.032f, 0.014f, 0.020f),
                        Ellipsoid(hock + V(0f, 0.006f, -0.006f), V(0.028f, 0.034f, 0.034f)), Limb(hock, fet, 0.0265f, 0.0250f), Ellipsoid(fet, V(0.036f, 0.032f, 0.036f))),
                    Cord(0.0080f, 0.0070f, Vector3.Lerp(knee, hock, 0.40f) + V(0f, -0.024f, -0.006f), Vector3.Lerp(knee, hock, 0.70f) + V(0f, -0.020f, -0.014f), hock + V(0f, 0.016f, -0.030f)));
                limbs.Add(Near(V(s > 0f ? 0.0f : -0.30f, 0.05f, -0.20f), V(s > 0f ? 0.30f : 0.0f, 1.15f, 0.30f), legs[side]));
            }
            var all = Union(0.028f, limbs.ToArray());
            skin.Influence = (p, b) =>
            {
                if (b < (int)GoatBone.LeftUpperArm) return 1f;
                bool right = b >= (int)GoatBone.RightThigh || (b >= (int)GoatBone.RightUpperArm && b <= (int)GoatBone.RightHand), arm = b < (int)GoatBone.LeftThigh;
                int side = right ? 1 : 0;
                if (arm) return Smooth(-0.015f, 0.040f, torso(p) - arms[side](p));
                return Smooth(-0.020f, 0.030f, right ? p.x : -p.x);
            };
            skin.AddPainted(atlas, Skin, p => all(p) - 0.0016f * Lumps(p, 34f) - 0.0006f * Lumps(p, 95f) - Fur(p) * (0.0040f + 0.0060f * Lumps(V(p.x, p.y * 0.35f, p.z), 70f)), Box(V(-0.57f, 0.045f, -0.23f), V(0.57f, 2.12f, 0.44f)), 0.0088f,
                hips, spine, chest, neck, head, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17);
            skin.Influence = null;

            // ---- Pezuñas ----
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                int foot = (int)(side == 0 ? GoatBone.LeftFoot : GoatBone.RightFoot);
                var toes = new List<Func<Vector3, float>>();
                foreach (float t in new[] { -1f, 1f })
                {
                    float x = s * 0.203f + t * 0.0235f;
                    var toe = Union(0.014f, Limb(V(x, 0.072f, 0.034f), V(x + t * 0.003f, 0.032f, 0.092f), 0.0270f, 0.0210f), Ellipsoid(V(x, 0.028f, 0.048f), V(0.0225f, 0.030f, 0.046f)), Limb(V(x + t * 0.003f, 0.024f, 0.092f), V(x - t * 0.002f, 0.010f, 0.126f), 0.0180f, 0.0070f));
                    toes.Add(p => Mathf.Max(toe(p), -p.y));
                    toes.Add(Limb(V(s * 0.203f + t * 0.019f, 0.098f, -0.012f), V(s * 0.203f + t * 0.022f, 0.074f, -0.024f), 0.0120f, 0.0075f));
                }
                skin.AddPainted(atlas, Hoof, Union(0f, toes.ToArray()), Box(V(s * 0.203f - 0.065f, -0.004f, -0.045f), V(s * 0.203f + 0.065f, 0.115f, 0.145f)), 0.0056f, foot);
            }

            // ---- Manos: dedos larguísimos con garras ----
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                int hand = (int)(side == 0 ? GoatBone.LeftHand : GoatBone.RightHand);
                Vector3 wrist = Rest[hand];
                var frame = Quaternion.LookRotation((End(hand) - wrist).normalized, V(s * 0.85f, 0.1f, 0.5f)); // z: dedos; y: dorso
                Vector3 L(float x, float y, float z) => wrist + frame * V(x, y, z);
                var shape = new List<Func<Vector3, float>> { Limb(L(0f, 0f, -0.03f), L(0f, 0f, 0.03f), 0.0185f, 0.0230f), Ellipsoid(L(0f, 0f, 0.070f), V(0.030f, 0.046f, 0.030f)), Turned(L(0f, 0f, 0.066f), V(0.044f, 0.0175f, 0.062f), frame) };
                shape.RemoveAt(1);
                var cords = new List<Func<Vector3, float>>();
                for (int i = 0; i < 5; i++)
                {
                    bool thumb = i == 4;
                    float k = thumb ? 0.80f : new[] { 0.94f, 1.06f, 1.02f, 0.84f }[i], x = -s * (i - 1.5f) * 0.0225f;
                    Vector3 a = thumb ? L(-s * -0.036f * -1f, -0.004f, 0.030f) : L(x, 0.001f, 0.116f - Mathf.Abs(i - 1.4f) * 0.005f), dir = frame * (Quaternion.Euler(0f, thumb ? s * -44f : -s * (i - 1.5f) * 8f, 0f) * Vector3.forward), curl = frame * Vector3.down;
                    Vector3 b = a + dir * (0.066f * k) - curl * 0.006f, c = b + dir * (0.052f * k) + curl * 0.024f, e = c + dir * (0.030f * k) + curl * 0.032f;
                    shape.Add(Union(0.004f, Limb(a, b, 0.0125f, 0.0092f), Ellipsoid(b, Vector3.one * 0.0122f), Limb(b, c, 0.0090f, 0.0080f), Ellipsoid(c, Vector3.one * 0.0104f), Limb(c, e, 0.0082f, 0.0086f)));
                    if (!thumb) cords.Add(Cord(0.0046f, 0.0042f, L(x * 0.35f, 0.018f, 0.004f), L(x * 0.9f, 0.014f, 0.095f), a - curl * 0.009f));
                    var claw = new Vector3[8];
                    Vector3 tip = (dir + curl * 0.9f).normalized;
                    for (int j = 0; j < 8; j++) { float t = j / 7f; claw[j] = e + tip * (0.046f * k * t) + curl * (0.014f * t * t) - dir * (0.006f * t * t); }
                    skin.Tube(LabMaterials.ClimberClaw, claw, 0.0078f, 0.0004f, 8, 1.4f, false, hand);
                }
                var palm = Union(0.005f, Union(0.013f, shape.ToArray()), Union(0f, cords.ToArray()));
                skin.AddPainted(atlas, Skin, palm, Box(wrist + V(-0.16f, -0.32f, -0.12f), wrist + V(0.16f, 0.05f, 0.18f)), 0.0046f, hand);
            }

            // ---- Pelo de verdad encima del pintado ----
            var random = new System.Random(77);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Vector3 Slope(Func<Vector3, float> f, Vector3 p) { const float e = 0.004f; return V(f(p + Vector3.right * e) - f(p - Vector3.right * e), f(p + Vector3.up * e) - f(p - Vector3.up * e), f(p + Vector3.forward * e) - f(p - Vector3.forward * e)).normalized; }
            for (int i = 0; i < 2300; i++)
            {
                int side = i % 2, leg = (int)(side == 0 ? GoatBone.LeftThigh : GoatBone.RightThigh);
                float s = side == 0 ? -1f : 1f, part = (float)random.NextDouble();
                Vector3 axisA, axisB;
                if (part < 0.34f) { axisA = Rest[leg] + V(s * 0.01f, 0.06f, -0.02f); axisB = Vector3.Lerp(Rest[leg], Rest[leg + 1], 0.75f); }
                else if (part < 0.60f) { axisA = Rest[leg + 1]; axisB = Rest[leg + 2]; }
                else { axisA = Rest[leg + 2]; axisB = V(s * 0.203f, 0.070f, 0.030f); }
                Vector3 along = (axisB - axisA).normalized, center = Vector3.Lerp(axisA, axisB, Next(0f, 1f)), round = Vector3.Cross(along, UnityOnSphere()).normalized;
                Vector3 at = Hit(legs[side], center + round * 0.20f, -round, 0.21f);
                if (part < 0.34f && (Fur(at) < 0.35f || at.x * s < 0.005f)) continue;
                bool cuff = part > 0.90f;
                Tuft(skin, i % 5 == 0 ? LabMaterials.GoatMane : LabMaterials.GoatFur, at, Slope(legs[side], at), along + V(0f, -0.5f, -0.10f), cuff ? Next(0.06f, 0.10f) : Next(0.045f, 0.100f), 0.0026f, leg, leg + 1, leg + 2);
            }
            for (int i = 0; i < 700; i++)
            {
                // Pubis, riñones y flancos.
                float a = Next(0f, Mathf.PI * 2f), y = Next(0.96f, 1.17f);
                Vector3 outward = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), at = Hit(torso, V(0f, y, -0.05f) + outward * 0.32f, -outward, 0.32f);
                if (Fur(at) < 0.3f) continue;
                Tuft(skin, i % 5 == 0 ? LabMaterials.GoatMane : LabMaterials.GoatFur, at, Slope(torso, at), V(0f, -1f, at.z < -0.1f ? -0.3f : 0.1f), Next(0.06f, 0.14f), 0.0027f, hips, spine);
            }
            for (int i = 0; i < 1500; i++)
            {
                // Crin: de la nuca a media espalda.
                float t = Mathf.Pow(Next(0f, 1f), 0.8f), x = (Next(-1f, 1f) + Next(-1f, 1f)) * 0.040f * Mathf.Lerp(1.3f, 0.7f, t);
                Vector3 from = t < 0.45f ? Vector3.Lerp(H(0f, 0.30f, -0.10f), V(0f, 1.92f, -0.20f), t / 0.45f) : Vector3.Lerp(V(0f, 1.92f, -0.20f), V(0f, 1.22f, -0.40f), (t - 0.45f) / 0.55f);
                Vector3 to = t < 0.45f ? V(0f, 1.84f, 0.12f) : V(0f, from.y - 0.10f, 0f);
                from.x = x;
                Vector3 at = Hit(torso, from, V(0f, to.y - from.y, to.z - from.z), 0.5f);
                Tuft(skin, i % 6 == 0 ? LabMaterials.GoatFur : LabMaterials.GoatMane, at, Slope(torso, at), V(x * 4f, -0.8f, -0.55f), Next(0.06f, 0.16f) * Mathf.Lerp(1f, 0.6f, t), 0.0027f, spine, chest, neck, head);
            }
            for (int i = 0; i < 900; i++)
            {
                // Pelo claro alrededor del cuello: tapa la unión con la cabeza.
                float t = Next(0f, 1f), a = Next(0f, Mathf.PI * 2f);
                Vector3 axis = Vector3.Lerp(H(0f, 0.215f, -0.045f), V(0f, 1.78f, 0.03f), t), up = (H(0f, 0.215f, -0.045f) - V(0f, 1.78f, 0.03f)).normalized, side = Vector3.Cross(up, Vector3.right).normalized;
                Vector3 outward = Vector3.right * Mathf.Cos(a) + side * Mathf.Sin(a), at = Hit(torso, axis + outward * 0.22f, -outward, 0.22f);
                Tuft(skin, i % 9 == 0 ? LabMaterials.GoatFur : LabMaterials.GoatMane, at, outward, -up + V(0f, -0.4f, 0f), Next(0.04f, 0.10f), 0.0023f, chest, neck, head);
            }
            for (int i = 0; i < 160; i++)
            {
                int up = i % 2 == 0 ? (int)GoatBone.LeftUpperArm : (int)GoatBone.RightUpperArm;
                Vector3 a = Rest[up + 1], b = Rest[up + 2], along = (b - a).normalized, round = Vector3.Cross(along, UnityOnSphere()).normalized, center = Vector3.Lerp(a, b, Next(-0.1f, 0.8f));
                if (round.x * (i % 2 == 0 ? -1f : 1f) < 0.1f) continue;
                Vector3 at = Hit(arms[i % 2], center + round * 0.10f, -round, 0.12f);
                Tuft(skin, LabMaterials.GoatFur, at, round, along, Next(0.03f, 0.06f), 0.0022f, up + 1);
            }
            // Vértebras como púas bajo la crin.
            var knobs = new List<Func<Vector3, float>>();
            for (int i = 0; i < 16; i++)
            {
                float y = Mathf.Lerp(1.76f, 1.12f, i / 15f);
                Vector3 at = Hit(torso, V(0f, y, -0.50f), Vector3.forward);
                knobs.Add(Limb(at + V(0f, 0f, 0.010f), at + V(0f, -0.006f, -0.010f), 0.0150f, 0.0070f));
            }
            skin.AddPainted(atlas, Skin, Union(0.008f, knobs.ToArray()), Box(V(-0.03f, 1.08f, -0.26f), V(0.03f, 1.80f, -0.04f)), 0.0060f, hips, spine, chest);

            Vector3 UnityOnSphere() => V(Next(-1f, 1f), Next(-1f, 1f), Next(-1f, 1f)).normalized;
        }
    }
}
