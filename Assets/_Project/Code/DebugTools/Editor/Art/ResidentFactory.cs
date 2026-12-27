using System;
using System.Collections.Generic;
using SomethingWaits.Creatures.Resident;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// El Residente, según las láminas del usuario: jorobado, con un brazo derecho enorme que arrastra el puño, el izquierdo
    /// consumido, media cara de corteza y trozos del edificio (rejilla, tuberías, mangueras) metidos en la espalda.
    /// Mira a +Z; su derecha es +X.
    /// </summary>
    internal static class ResidentFactory
    {
        public const string MeshPath = "Assets/_Project/Art/Models/Resident.asset";
        public const string GrowthMeshPath = "Assets/_Project/Art/Models/ResidentGrowth.asset";

        private const float HeadX = 1.70f, HeadY = 1.60f, HeadZ = 1.55f;
        private static readonly Vector3 HeadAt = new(0f, 1.66f, 0.36f);

        private static Vector3 V(float x, float y, float z) => new(x, y, z);
        /// <summary>Punto de la cabeza en las medidas de la lámina (m): y desde el cero de la regla, z desde el eje del cuello.</summary>
        private static Vector3 H(float x, float y, float z) => new(HeadAt.x + x * HeadX, HeadAt.y + (y - 0.14f) * HeadY, HeadAt.z + (z + 0.02f) * HeadZ);
        private static Vector3 Sheet(Vector3 p) => new((p.x - HeadAt.x) / HeadX, (p.y - HeadAt.y) / HeadY + 0.14f, (p.z - HeadAt.z) / HeadZ - 0.02f);

        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 2, 6, 7, 2, 9, 10, 0, 12, 13, 0, 15, 16 };
        private static readonly Vector3[] Rest =
        {
            V(0f, 0.92f, -0.05f), V(0f, 1.14f, -0.02f), V(0f, 1.42f, -0.02f), V(0f, 1.62f, 0.14f), H(0f, 0.14f, -0.02f), H(0f, 0.125f, -0.004f),
            V(-0.35f, 1.55f, 0.02f), V(-0.58f, 1.22f, 0.00f), V(-0.74f, 0.88f, 0.10f),
            V(0.40f, 1.55f, 0.00f), V(0.57f, 0.98f, -0.02f), V(0.51f, 0.38f, 0.22f),
            V(-0.13f, 0.88f, -0.04f), V(-0.22f, 0.50f, 0.07f), V(-0.24f, 0.095f, -0.06f),
            V(0.13f, 0.88f, -0.04f), V(0.22f, 0.50f, 0.07f), V(0.24f, 0.095f, -0.06f),
        };

        private static Vector3 End(int bone) => (ResidentBone)bone switch
        {
            ResidentBone.Head => H(0f, 0.28f, 0.01f),
            ResidentBone.Jaw => H(0f, 0.085f, 0.075f),
            ResidentBone.LeftHand => V(-0.80f, 0.70f, 0.16f),
            ResidentBone.RightHand => V(0.50f, 0.12f, 0.34f),
            ResidentBone.LeftFoot => V(-0.26f, 0.02f, 0.16f),
            ResidentBone.RightFoot => V(0.26f, 0.02f, 0.16f),
            _ => Rest[bone + 1],
        };

        // Rejilla metida en la espalda, a su derecha.
        private static readonly Vector3 Grate = new(0.185f, 1.640f, -0.265f);
        private static readonly Quaternion GrateTurn = Quaternion.Euler(12f, -24f, 8f);

        public static GameObject Build(Transform parent, out Transform[] bones, out SkinnedMeshRenderer renderer)
        {
            var container = PrototypeAssetBuilder.MeshContainer(MeshPath);
            Picture.Open("resident");
            var root = new GameObject("Model");
            root.transform.SetParent(parent, false);
            bones = new Transform[Rest.Length];
            for (int i = 0; i < Rest.Length; i++)
            {
                bones[i] = new GameObject(((ResidentBone)i).ToString()).transform;
                bones[i].SetParent(Parent[i] < 0 ? root.transform : bones[Parent[i]], false);
                bones[i].position = root.transform.TransformPoint(Rest[i]);
            }
            var skin = new SculptedSkin(Rest, End);
            var body = new SkinAtlas("resident_body", 2048);
            var head = new SkinAtlas("resident_head", 2048);
            Head(skin, head);
            Body(skin, body);
            head.Bake(skin);
            body.Bake(skin);
            renderer = skin.CreateRenderer(root, "Body", bones, container);
            renderer.localBounds = new Bounds(V(0f, 0.2f, 0f), Vector3.one * 4f);
            renderer.quality = SkinQuality.Bone4;
            return root;
        }

        // ---------------- Piel ----------------

        private static float Wound(Vector3 p)
        {
            Vector3 q = Quaternion.Inverse(GrateTurn) * (p - Grate);
            float rim = new Vector2(q.x / 0.15f, q.y / 0.20f).magnitude;
            float grate = Mathf.Abs(q.z) < 0.16f ? Smooth(1.75f, 1.0f, rim + Lumps(p, 22f) * 0.22f) : 0f;
            float w = grate;
            foreach (var (at, r) in new[] { (V(0.40f, 1.70f, 0.10f), 0.10f), (V(0.21f, 1.88f, -0.08f), 0.10f), (V(-0.20f, 1.80f, -0.22f), 0.07f), (V(-0.12f, 1.84f, 0.06f), 0.06f), (V(0.60f, 0.72f, 0.14f), 0.08f), (V(0.18f, 1.30f, 0.24f), 0.05f) })
                w = Mathf.Max(w, Smooth(r, r * 0.45f, Vector3.Distance(p, at) + Lumps(p, 30f) * 0.025f));
            return w;
        }

        private static float Bark(Vector3 p)
        {
            float side = 0.75f * Smooth(0.10f, 0.46f, p.x) + 0.45f * Smooth(0.02f, -0.24f, p.z) * Smooth(-0.15f, 0.15f, p.x) - 0.42f;
            return Smooth(0.02f, 0.30f, Lumps(p, 3.4f) * 0.55f + Lumps(p, 9f) * 0.22f + side);
        }

        private static Surface Skin(Vector3 p, Vector3 n, float ao)
        {
            var hide = Picture.Load("resident_skin").Around(p, n, 0.62f);
            var bark = Picture.Load("resident_bark").Around(p, n, 0.50f);
            var s = new Surface(hide * new Color(0.96f, 0.89f, 0.88f), hide.grayscale * 0.0060f + Lumps(p, 70f) * 0.0008f, 0.17f + 0.16f * hide.grayscale);
            s = Surface.Lerp(s, new Surface(bark * 1.05f, bark.grayscale * 0.0150f, 0.16f + 0.2f * (1f - bark.grayscale)), Bark(p) * 0.92f);
            float wound = Wound(p);
            var raw = new Surface(hide * new Color(0.74f, 0.34f, 0.30f), hide.grayscale * 0.0050f + Lumps(p, 110f) * 0.0022f, 0.56f);
            s = Surface.Lerp(s, raw, wound * 0.85f);
            // Rojeces y moratones a manchas, óxido que chorrea desde la espalda.
            s = s.Tinted(new Color(1.10f, 0.74f, 0.70f), Smooth(0.1f, 0.6f, Lumps(p, 5.5f)) * 0.6f);
            s = s.Tinted(new Color(0.95f, 0.62f, 0.38f), Smooth(0.15f, 0.7f, Lumps(V(p.x * 3f, p.y * 0.5f, p.z * 3f), 9f)) * Smooth(0.9f, 1.4f, p.y) * Smooth(0f, 0.2f, p.x) * 0.6f);
            s = s.Tinted(new Color(0.40f, 0.35f, 0.30f), Smooth(0.16f, 0f, p.y) * (0.6f + 0.4f * Lumps(p, 30f)));
            return s.Tinted(new Color(0.42f, 0.29f, 0.26f), Smooth(0.80f, 0.25f, ao) * 0.85f);
        }

        private static Surface Denim(Vector3 p, Vector3 n, float ao)
        {
            float weave = Mathf.Sin((p.x + p.y + p.z) * 1500f) * 0.5f + Mathf.Sin((p.x - p.y) * 1100f) * 0.3f, worn = Smooth(0.1f, 0.7f, Lumps(p, 8f) * 0.7f + Lumps(p, 33f) * 0.3f), dirt = Smooth(0f, 0.6f, Lumps(p, 4.3f)) + Smooth(0.60f, 0.40f, p.y) * 0.6f;
            var c = Color.Lerp(new Color(0.115f, 0.135f, 0.160f), new Color(0.26f, 0.28f, 0.29f), worn * 0.7f + 0.10f * weave);
            c = Color.Lerp(c, new Color(0.15f, 0.105f, 0.07f), Mathf.Clamp01(dirt) * 0.62f);
            c = Color.Lerp(c, new Color(0.16f, 0.03f, 0.025f), Smooth(0.35f, 0.75f, Lumps(p + Vector3.one * 3f, 6f)) * 0.6f);
            return new Surface(c * Mathf.Lerp(0.45f, 1f, ao), weave * 0.00025f + Lumps(p, 45f) * 0.0022f, 0.12f);
        }

        private static Surface Flesh(Vector3 p, Vector3 n, float ao)
        {
            var hide = Picture.Load("resident_skin").Around(p, n, 0.22f);
            return new Surface(Color.Lerp(hide * new Color(0.50f, 0.15f, 0.13f), new Color(0.03f, 0.006f, 0.006f), Smooth(0.75f, 0.2f, ao) * 0.8f), hide.grayscale * 0.004f + Lumps(p, 120f) * 0.0018f, 0.62f);
        }

        private static Surface Face(Vector3 p, Vector3 n, float ao)
        {
            Vector3 q = Sheet(p);
            var s = Skin(p, n, ao);
            var front = Picture.Load("resident_head_front").View(-q.x, q.y, 0.506f, 0.002f, 0.3064f);
            // La mirada viene del modelo, no del dibujo: el ojo pintado se tapa con el párpado de debajo.
            var side = q.x > 0f ? Picture.Load("resident_head_right").View(q.z, q.y, 0.525f, 0.002f, 0.3064f) : Picture.Load("resident_head_left").View(-q.z, q.y, 0.478f, 0.002f, 0.3064f);
            float f = Smooth(0.35f, 0.78f, n.z) * front.a, l = Smooth(0.30f, 0.82f, Mathf.Abs(n.x)) * side.a * (1f - f);
            float neck = Smooth(0.070f, 0.095f, q.y + Mathf.Max(0f, q.z) * 0.1f) * Smooth(-0.095f, -0.070f, q.z + Mathf.Max(0f, q.y - 0.14f));
            Draw(side, l * neck);
            Draw(front, f * neck);
            // Más corteza y menos persona: la mitad derecha es edificio.
            var bark = Picture.Load("resident_bark").Around(p, n, 0.30f);
            float crust = Smooth(0.008f, 0.040f, q.x + Lumps(q, 55f) * 0.012f) * Smooth(0.55f, 0.15f, n.z * 0.6f) * 0.8f;
            s = Surface.Lerp(s, new Surface(bark, bark.grayscale * 0.013f, 0.2f), crust * 0.7f);
            return s.Tinted(new Color(0.34f, 0.20f, 0.18f), Smooth(0.70f, 0.2f, ao) * 0.9f);

            void Draw(Color c, float w) => s = Surface.Lerp(s, new Surface(Color.Lerp(c, new Color(c.grayscale, c.grayscale, c.grayscale) * new Color(0.98f, 0.95f, 0.90f), 0.30f), c.grayscale * 0.0075f, 0.27f), w * 0.97f);
        }

        private static Surface Eye(Vector3 p, Vector3 n, float ao)
        {
            float r = Vector2.Distance(p, H(-0.0285f, 0.187f, 0f));
            var c = Color.Lerp(new Color(0.58f, 0.60f, 0.58f), new Color(0.70f, 0.66f, 0.58f), Smooth(0.010f, 0.013f, r));
            c = Color.Lerp(c, new Color(0.45f, 0.10f, 0.08f), Smooth(0.2f, 0.8f, Lumps(p, 260f)) * Smooth(0.009f, 0.018f, r) * 0.7f);
            return new Surface(c * Mathf.Lerp(0.5f, 1f, ao), 0f, 0.93f);
        }

        // ---------------- Cabeza ----------------

        private static void Head(SculptedSkin skin, SkinAtlas atlas)
        {
            const int head = (int)ResidentBone.Head, jaw = (int)ResidentBone.Jaw;
            var mass = new List<Func<Vector3, float>>
            {
                Ellipsoid(V(0f, 0.205f, 0.004f), V(0.063f, 0.084f, 0.087f)),
                Ellipsoid(V(0f, 0.140f, 0.036f), V(0.054f, 0.060f, 0.050f)),
                Ellipsoid(V(0f, 0.092f, 0.064f), V(0.028f, 0.018f, 0.022f)),
                Limb(V(0f, 0.155f, -0.030f), V(0f, 0.128f, -0.062f), 0.050f, 0.048f),
            };
            var detail = new List<Func<Vector3, float>>
            {
                Limb(V(-0.044f, 0.206f, 0.071f), V(0.044f, 0.203f, 0.071f), 0.0135f, 0.0150f),
                Cord(0.0075f, 0.0120f, V(0f, 0.196f, 0.085f), V(0.001f, 0.175f, 0.094f), V(0.002f, 0.158f, 0.099f)),
                Ellipsoid(V(0f, 0.153f, 0.094f), V(0.0165f, 0.0090f, 0.0120f)),
                Cord(0.0062f, 0.0062f, V(-0.028f, 0.1215f, 0.073f), V(-0.013f, 0.1245f, 0.0845f), V(0f, 0.1240f, 0.0875f), V(0.013f, 0.1245f, 0.0845f), V(0.028f, 0.1205f, 0.073f)),
                Cord(0.0066f, 0.0066f, V(-0.027f, 0.1155f, 0.072f), V(-0.013f, 0.1135f, 0.0835f), V(0f, 0.1130f, 0.0865f), V(0.013f, 0.1135f, 0.0835f), V(0.027f, 0.1145f, 0.072f)),
            };
            var holes = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
            {
                mass.Add(Limb(V(s * 0.052f, 0.135f, -0.008f), V(s * 0.022f, 0.090f, 0.060f), 0.017f, 0.015f));
                detail.Add(Ellipsoid(V(s * 0.044f, 0.166f, 0.056f), V(0.019f, 0.013f, 0.018f)));
                detail.Add(Turned(V(s * 0.0285f, 0.187f, 0.074f), V(0.0185f, 0.0165f, 0.0155f), Quaternion.Euler(0f, s * 16f, 0f)));
                var lean = Quaternion.Euler(0f, s * -24f, s * -6f);
                detail.Add(Cut(Turned(V(s * 0.070f, 0.177f, -0.022f), V(0.0075f, 0.029f, 0.0175f), lean), Turned(V(s * 0.077f, 0.180f, -0.019f), V(0.0065f, 0.019f, 0.0095f), lean), 0.004f));
                holes.Add(Ellipsoid(V(s * 0.0070f, 0.1475f, 0.0985f), V(0.0042f, 0.0040f, 0.0065f)));
                holes.Add(Ellipsoid(V(s * 0.060f, 0.142f, 0.050f), V(0.016f, 0.018f, 0.022f))); // mejilla chupada
            }
            // Ojo izquierdo abierto; el derecho, una cuenca vacía y hundida.
            holes.Add(Ellipsoid(V(-0.0285f, 0.187f, 0.074f), Vector3.one * 0.0142f));
            holes.Add(Turned(V(-0.0290f, 0.1865f, 0.090f), V(0.0125f, 0.0074f, 0.0160f), Quaternion.Euler(0f, 0f, 8f)));
            holes.Add(Turned(V(0.0310f, 0.1840f, 0.084f), V(0.0165f, 0.0125f, 0.0230f), Quaternion.Euler(0f, 0f, -14f)));
            // Agujeros en la corteza.
            foreach (var (x, y, z, r) in new[] { (0.052f, 0.152f, 0.048f, 0.0080f), (0.046f, 0.136f, 0.058f, 0.0065f), (0.060f, 0.196f, 0.034f, 0.0085f), (0.056f, 0.126f, 0.030f, 0.0070f), (0.046f, 0.232f, 0.056f, 0.0060f), (0.066f, 0.170f, 0.010f, 0.0065f) })
                holes.Add(Turned(V(x, y, z), V(r, r * 1.3f, r * 1.2f), Quaternion.Euler(20f * x, 300f * y, 0f)));
            var skull = Union(0.010f, Union(0.022f, mass.ToArray()), Union(0.005f, detail.ToArray()));
            // Placas de corteza: relieve de verdad, no pintado.
            float Crust(Vector3 q) => Smooth(0.006f, 0.030f, q.x + Lumps(q, 55f) * 0.012f) * (0.0030f + 0.0048f * Lumps(q, 62f) + 0.0022f * Mathf.Abs(Lumps(q, 150f)));
            var shaped = Cut(q => skull(q) - Crust(q) - 0.0007f * Lumps(q, 90f), Union(0f, holes.ToArray()), 0.0035f);
            // Boca: una raja que separa los labios y, detrás, el hueco. Al bajar la mandíbula se estira la mejilla.
            var cavity = Ellipsoid(V(0f, 0.1170f, 0.042f), V(0.0330f, 0.0175f, 0.0400f));
            float Line(float x) => 0.1188f + 0.10f * Mathf.Abs(x) * -0.6f + x * 0.03f;
            float Slit(Vector3 q) => Mathf.Max(Mathf.Abs(q.y - Line(q.x)) - 0.0021f, Mathf.Max(Mathf.Abs(q.x) - 0.0285f, 0.045f - q.z));
            float Inside(Vector3 q) => Mathf.Min(cavity(q), Slit(q));
            float Whole(Vector3 p) { Vector3 q = Sheet(p); return Mathf.Max(shaped(q), -Inside(q)) * HeadZ; }

            skin.Blend = p =>
            {
                Vector3 q = Sheet(p);
                float dy = q.y - Line(q.x), back = q.z - 0.048f, corner = Mathf.Max(0f, Mathf.Abs(q.x) - 0.027f);
                float a = Mathf.Atan2(dy, back - corner * 1.6f) / Mathf.PI; // -1…1: 0 justo en los labios
                float w = a < 0f ? 1f - 0.5f * Smooth(0f, 1f, -a) : 0.5f * Smooth(0f, 1f, a);
                // Hacia las comisuras los dos labios se juntan: si no, la boca se abre como un cajón.
                float lip = Mathf.Sqrt(Mathf.Clamp01(1f - q.x * q.x / (0.0285f * 0.0285f)));
                w = Mathf.Lerp(0.45f, w, Mathf.Max(lip, Smooth(0.004f, 0.034f, Mathf.Abs(dy))));
                return w * Smooth(-0.030f, 0.028f, q.z) * Smooth(0.205f, 0.150f, q.y);
            };
            skin.AddPainted(atlas, (p, n, ao) =>
            {
                Vector3 q = Sheet(p);
                float inside = Smooth(0.0035f, 0.0010f, Mathf.Abs(Inside(q))) * Smooth(0.0905f, 0.0860f, q.z + Mathf.Abs(q.x) * 0.35f);
                return Surface.Lerp(Face(p, n, ao), Flesh(p, n, ao), inside);
            }, Whole, Box(H(-0.088f, 0.035f, -0.110f), H(0.092f, 0.300f, 0.118f)), 0.0046f, head, jaw);
            skin.Blend = null;

            // Lengua y dientes.
            var tongue = Cord(0.0105f, 0.0080f, V(0f, 0.108f, 0.020f), V(0.002f, 0.111f, 0.045f), V(0.003f, 0.108f, 0.066f));
            skin.AddPainted(atlas, Flesh, p => tongue(Sheet(p)) * HeadZ, Box(H(-0.016f, 0.090f, 0.004f), H(0.018f, 0.125f, 0.082f)), 0.0050f, jaw);
            var random = new System.Random(9);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            foreach (float up in new[] { 1f, -1f })
                for (int i = 0; i < 12; i++)
                {
                    if (i == (up > 0f ? 4 : 9)) continue; // le faltan
                    float a = Mathf.Lerp(-74f, 74f, (i + 0.5f) / 12f) * Mathf.Deg2Rad, x = Mathf.Sin(a) * 0.0265f, z = 0.044f + Mathf.Cos(a) * 0.0335f, gum = Line(x) + up * 0.0125f, length = Next(0.0105f, 0.0135f), lean = Next(-0.0015f, 0.0015f);
                    var path = new Vector3[7];
                    for (int k = 0; k < 7; k++) { float t = k / 6f; path[k] = H(x + lean * t, gum - up * length * t, z - 0.0012f * t); }
                    skin.Tube(LabMaterials.ClimberTooth, path, Next(0.0048f, 0.0058f), 0.0015f, 8, 5f, false, up > 0f ? head : jaw);
                }
            // Fibras de la mejilla de corteza, como en la lámina con la boca abierta.
            for (int i = 0; i < 9; i++)
            {
                float x = 0.020f + 0.0040f * i, z = 0.080f - 0.0042f * i;
                var path = new Vector3[6];
                for (int k = 0; k < 6; k++) path[k] = H(x + Next(-0.001f, 0.001f), Mathf.Lerp(0.1250f, 0.1120f, k / 5f), z - 0.004f);
                skin.Tube(LabMaterials.CreatureMouth, path, 0.0030f, 0.0026f, 6, 1f, true, head, jaw);
            }
            skin.AddPainted(atlas, Eye, Ellipsoid(H(-0.0285f, 0.187f, 0.0705f), Vector3.one * 0.0218f), new Bounds(H(-0.0285f, 0.187f, 0.0705f), Vector3.one * 0.054f), 0.0030f, head);

            // Manguera de la sien al hombro: sigue a los dos.
            Vector3 port = H(0.058f, 0.236f, 0.004f);
            skin.Tube(LabMaterials.MetalBare, new[] { port - V(0.02f, 0f, 0f), port + V(0.012f, 0f, 0f), port + V(0.030f, 0.004f, -0.006f) }, 0.026f, 0.024f, 14, 1f, false, head);
            Hose(skin, 0.0175f, (int)ResidentBone.Head, (int)ResidentBone.Chest, port + V(0.02f, 0.003f, -0.002f), port + V(0.085f, 0.015f, -0.03f), V(0.245f, 1.80f, 0.27f), V(0.285f, 1.70f, 0.18f), V(0.275f, 1.62f, 0.08f));
        }

        /// <summary>Manguera corrugada por varios puntos (curva suave).</summary>
        private static void Hose(SculptedSkin skin, float r, int from, int to, params Vector3[] points)
        {
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += Vector3.Distance(points[i - 1], points[i]);
            int steps = Mathf.CeilToInt(length / (r * 0.42f)), rings = steps / 2;
            var path = new Vector3[rings + 1];
            for (int i = 0; i <= rings; i++) path[i] = Curve(points, i / (float)rings);
            skin.Tube(LabMaterials.Rubber, path, r * 0.86f, r * 0.86f, 12, 1f, from != to, from, to);
            for (int i = 1; i < rings; i++)
            {
                Vector3 along = (path[Mathf.Min(i + 1, rings)] - path[i - 1]).normalized * (r * 0.26f);
                int bone = from == to || i < rings / 2 ? from : to;
                if (from == to) skin.Tube(LabMaterials.Rubber, new[] { path[i] - along, path[i] - along * 0.4f, path[i] + along * 0.4f, path[i] + along }, r * 1.06f, r * 1.04f, 12, 1f, false, bone);
                else Ring(i / (float)rings);

                void Ring(float t)
                {
                    int first = skin.Positions.Count;
                    skin.Tube(LabMaterials.Rubber, new[] { path[i] - along, path[i] - along * 0.4f, path[i] + along * 0.4f, path[i] + along }, r * 1.06f, r * 1.04f, 12, 1f, false, from);
                    for (int v = first; v < skin.Positions.Count; v++) skin.Weights[v] = new BoneWeight { boneIndex0 = from, weight0 = 1f - t, boneIndex1 = to, weight1 = t };
                }
            }
        }

        private static Vector3 Curve(Vector3[] p, float t)
        {
            float x = t * (p.Length - 1);
            int i = Mathf.Min(p.Length - 2, Mathf.FloorToInt(x));
            float u = x - i;
            Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
            return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u);
        }

        // ---------------- Cuerpo ----------------

        private static void Body(SculptedSkin skin, SkinAtlas atlas)
        {
            const int hips = (int)ResidentBone.Hips, spine = (int)ResidentBone.Spine, chest = (int)ResidentBone.Chest, neck = (int)ResidentBone.Neck, head = (int)ResidentBone.Head;
            const int left = (int)ResidentBone.LeftUpperArm, right = (int)ResidentBone.RightUpperArm;
            Vector3 At(int bone, float t, float x, float y, float z) => Vector3.Lerp(Rest[bone], Rest[bone + 1], t) + V(x, y, z);

            // ---- Tronco ----
            var mass = new List<Func<Vector3, float>>
            {
                Ellipsoid(V(0f, 1.05f, 0.035f), V(0.245f, 0.190f, 0.200f)), Ellipsoid(V(0.01f, 1.40f, 0.000f), V(0.310f, 0.290f, 0.235f)),
                Turned(V(0.045f, 1.690f, -0.085f), V(0.340f, 0.250f, 0.225f), Quaternion.Euler(0f, 0f, -7f)), Ellipsoid(V(0f, 0.92f, -0.035f), V(0.225f, 0.140f, 0.180f)),
                Limb(V(0f, 1.60f, 0.10f), H(0f, 0.134f, -0.034f), 0.138f, 0.102f),
                Limb(V(0.10f, 1.72f, 0.10f), V(0.36f, 1.62f, 0.00f), 0.105f, 0.125f), Limb(V(-0.08f, 1.71f, 0.10f), V(-0.31f, 1.57f, 0.01f), 0.095f, 0.085f),
            };
            var ridges = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
            {
                ridges.Add(Turned(V(s * 0.135f, 1.405f, 0.180f), V(0.145f, 0.088f, 0.066f), Quaternion.Euler(-14f, s * 18f, s * -10f)));
                ridges.Add(Muscle(V(s * 0.285f, 1.52f, -0.090f), V(s * 0.150f, 1.08f, -0.115f), 0.062f, 0.040f, 0.026f));
                ridges.Add(Cord(0.0230f, 0.0180f, V(s * 0.020f, 1.545f, 0.250f), V(s * 0.140f, 1.575f, 0.205f), V(s * 0.290f, 1.610f, 0.080f)));
                ridges.Add(Cord(0.0220f, 0.0160f, V(s * 0.030f, 1.520f, 0.230f), V(s * 0.062f, 1.610f, 0.260f), H(s * 0.040f, 0.140f, -0.020f)));
                for (int i = 0; i < 5; i++)
                {
                    float y = 1.335f - i * 0.052f;
                    ridges.Add(Cord(0.0150f, 0.0120f, V(s * (0.255f - i * 0.004f), y + 0.045f, -0.060f), V(s * (0.268f - i * 0.006f), y, 0.050f), V(s * (0.205f - i * 0.010f), y - 0.045f, 0.155f), V(s * 0.120f, y - 0.050f, 0.200f)));
                }
                for (int i = 0; i < 3; i++) ridges.Add(Ellipsoid(V(s * 0.062f, 1.245f - i * 0.085f, 0.205f + i * 0.004f), V(0.064f, 0.040f, 0.030f)));
            }
            // Bultos del injerto en la joroba y el hombro grande.
            foreach (var (x, y, z, r) in new[] { (0.26f, 1.86f, -0.04f, 0.085f), (0.10f, 1.90f, -0.14f, 0.095f), (-0.12f, 1.84f, -0.12f, 0.085f), (0.32f, 1.73f, -0.16f, 0.080f), (-0.02f, 1.86f, 0.02f, 0.075f), (0.06f, 1.46f, -0.25f, 0.070f) })
                mass.Add(Ellipsoid(V(x, y, z), V(r, r * 0.8f, r)));
            var torso = Union(0.030f, Union(0.065f, mass.ToArray()), Union(0.012f, ridges.ToArray()));

            // ---- Brazo enorme ----
            Vector3 fist = V(0.505f, 0.200f, 0.280f);
            var giant = new List<Func<Vector3, float>>
            {
                Ellipsoid(V(0.415f, 1.555f, 0.00f), V(0.165f, 0.180f, 0.172f)), Muscle(Rest[right], Rest[right + 1], 0.096f, 0.066f, 0.006f),
                Muscle(At(right, 0.18f, -0.01f, 0f, 0.060f), At(right, 0.84f, 0f, 0f, 0.036f), 0.054f, 0.034f, 0.052f), Muscle(At(right, 0.12f, 0.020f, 0f, -0.060f), At(right, 0.88f, 0.010f, 0f, -0.032f), 0.052f, 0.032f, 0.048f),
                Ellipsoid(Rest[right + 1] + V(0.012f, 0f, -0.018f), V(0.074f, 0.080f, 0.080f)), Muscle(Rest[right + 1], Rest[right + 2], 0.076f, 0.062f, 0.022f),
                Muscle(At(right + 1, 0.04f, 0.045f, 0f, 0.030f), At(right + 1, 0.70f, 0.026f, 0f, 0.030f), 0.048f, 0.028f, 0.046f), Muscle(At(right + 1, 0.04f, -0.040f, 0f, 0.010f), At(right + 1, 0.80f, -0.024f, 0f, 0.015f), 0.042f, 0.026f, 0.040f),
                Ellipsoid(fist + V(0f, 0.035f, -0.015f), V(0.092f, 0.105f, 0.085f)), Limb(Rest[right + 2], fist, 0.066f, 0.088f),
            };
            foreach (var (t, x, y, z, r) in new[] { (0.35f, 0.095f, 0f, 0.02f, 0.045f), (0.62f, -0.07f, 0f, 0.05f, 0.035f), (1.25f, 0.085f, 0f, 0.03f, 0.048f), (1.52f, -0.055f, 0f, 0.055f, 0.040f), (1.72f, 0.070f, 0f, -0.02f, 0.038f) })
                giant.Add(Ellipsoid(t < 1f ? At(right, t, x, y, z) : At(right + 1, t - 1f, x, y, z), Vector3.one * r));
            var cords = new List<Func<Vector3, float>>
            {
                Cord(0.0110f, 0.0080f, V(0.36f, 1.66f, 0.145f), At(right, 0.35f, -0.030f, 0f, 0.128f), At(right, 0.75f, 0.020f, 0f, 0.104f), At(right + 1, 0.10f, -0.010f, 0f, 0.104f), At(right + 1, 0.45f, 0.020f, 0f, 0.104f), At(right + 1, 0.85f, -0.005f, 0f, 0.084f)),
                Cord(0.0080f, 0.0070f, At(right, 0.50f, 0.095f, 0f, 0.060f), At(right, 0.85f, 0.095f, 0f, 0.030f), At(right + 1, 0.25f, 0.110f, 0f, 0.050f), At(right + 1, 0.70f, 0.085f, 0f, 0.060f)),
            };
            var arm = Union(0.008f, Union(0.018f, giant.ToArray()), Union(0f, cords.ToArray()));
            // Puño apoyado en los nudillos.
            var fingers = new List<Func<Vector3, float>>();
            for (int i = 0; i < 4; i++)
            {
                float x = fist.x + (i - 1.5f) * 0.047f, big = i is 1 or 2 ? 1.06f : 0.96f;
                Vector3 a = V(x, 0.215f, 0.335f - Mathf.Abs(i - 1.5f) * 0.008f), b = V(x, 0.080f, 0.365f - Mathf.Abs(i - 1.5f) * 0.010f), c = V(x, 0.062f, 0.275f), e = V(x, 0.130f, 0.255f);
                fingers.Add(Union(0.008f, Limb(a, b, 0.0290f * big, 0.0265f * big), Ellipsoid(a, V(0.030f, 0.030f, 0.030f) * big), Ellipsoid(b, V(0.0285f, 0.0280f, 0.0285f) * big), Limb(b, c, 0.0250f * big, 0.0235f), Limb(c, e, 0.0230f, 0.0200f)));
            }
            fingers.Add(Union(0.010f, Limb(fist + V(-0.070f, 0.060f, 0.010f), fist + V(-0.105f, -0.015f, 0.085f), 0.038f, 0.029f), Limb(fist + V(-0.105f, -0.015f, 0.085f), fist + V(-0.040f, -0.055f, 0.130f), 0.028f, 0.023f)));
            arm = Union(0.010f, arm, Union(0.003f, fingers.ToArray()));

            // ---- Brazo consumido ----
            Vector3 lw = Rest[left + 2], le = Rest[left + 1];
            Quaternion hand = Quaternion.LookRotation((End(left + 2) - lw).normalized, V(-0.6f, 0.2f, 0.75f)); // z: hacia los dedos; y: dorso
            Vector3 L(float x, float y, float z) => lw + hand * V(x, y, z);
            var thin = new List<Func<Vector3, float>>
            {
                Ellipsoid(V(-0.335f, 1.555f, 0.02f), V(0.098f, 0.105f, 0.100f)), Muscle(Rest[left], le, 0.056f, 0.038f, 0.010f), Muscle(At(left, 0.15f, 0.01f, 0f, 0.026f), At(left, 0.82f, 0f, 0f, 0.018f), 0.030f, 0.020f, 0.018f),
                Ellipsoid(le, V(0.040f, 0.042f, 0.042f)), Muscle(le, lw, 0.038f, 0.024f, 0.008f), Muscle(At(left + 1, 0.05f, -0.014f, 0f, 0.010f), At(left + 1, 0.6f, -0.004f, 0f, 0.006f), 0.026f, 0.014f, 0.012f),
                Ellipsoid(L(0f, 0f, 0.055f), V(0.042f, 0.018f, 0.056f)), Limb(lw, L(0f, 0f, 0.04f), 0.0235f, 0.022f),
            };
            var bony = new List<Func<Vector3, float>>();
            for (int i = 0; i < 5; i++)
            {
                bool thumb = i == 4;
                Vector3 a = thumb ? L(0.030f, -0.004f, 0.030f) : L((i - 1.5f) * 0.0225f, 0.002f, 0.100f - Mathf.Abs(i - 1.3f) * 0.004f), dir = hand * (Quaternion.Euler(0f, thumb ? 52f : (i - 1.5f) * 7f, 0f) * Vector3.forward), curl = hand * Vector3.down;
                float k = thumb ? 0.80f : 1f - Mathf.Abs(i - 1.4f) * 0.07f;
                Vector3 b = a + dir * (0.046f * k) + curl * 0.008f, c = b + dir * (0.034f * k) + curl * 0.020f, e = c + dir * (0.018f * k) + curl * 0.022f;
                bony.Add(Union(0.004f, Limb(a, b, 0.0115f, 0.0095f), Ellipsoid(b, Vector3.one * 0.0115f), Limb(b, c, 0.0092f, 0.0085f), Ellipsoid(c, Vector3.one * 0.0098f), Limb(c, e, 0.0085f, 0.0075f)));
                if (!thumb) cords.Add(Cord(0.0050f, 0.0045f, L((i - 1.5f) * 0.010f, 0.018f, 0.010f), L((i - 1.5f) * 0.021f, 0.016f, 0.085f)));
            }
            var frail = Union(0.007f, Union(0.018f, thin.ToArray()), Union(0.003f, bony.ToArray()), Union(0f, cords.GetRange(2, 4).ToArray()));

            // ---- Piernas ----
            var legs = new Func<Vector3, float>[2];
            var feet = new List<Func<Vector3, float>>();
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                int leg = (int)(side == 0 ? ResidentBone.LeftThigh : ResidentBone.RightThigh);
                Vector3 knee = Rest[leg + 1], ankle = Rest[leg + 2];
                legs[side] = Union(0.020f, Muscle(Rest[leg], knee, 0.112f, 0.072f, 0.014f), Ellipsoid(knee + V(0f, 0.004f, 0.012f), V(0.074f, 0.078f, 0.074f)), Ellipsoid(knee + V(0f, 0.004f, 0.058f), V(0.036f, 0.042f, 0.030f)),
                    Muscle(knee, ankle, 0.064f, 0.044f, 0.004f), Muscle(Vector3.Lerp(knee, ankle, 0.05f) + V(0f, 0f, -0.026f), Vector3.Lerp(knee, ankle, 0.60f) + V(0f, 0f, -0.026f), 0.044f, 0.024f, 0.030f), Ellipsoid(ankle, V(0.052f, 0.044f, 0.052f)));
                var foot = new List<Func<Vector3, float>> { Ellipsoid(V(ankle.x, 0.046f, ankle.z - 0.048f), V(0.046f, 0.046f, 0.050f)), Limb(V(ankle.x, 0.075f, ankle.z), V(ankle.x + s * 0.008f, 0.040f, ankle.z + 0.150f), 0.048f, 0.038f), Ellipsoid(V(ankle.x + s * 0.010f, 0.032f, ankle.z + 0.160f), V(0.062f, 0.031f, 0.045f)) };
                for (int i = 0; i < 5; i++)
                {
                    float x = ankle.x + s * (0.010f + (i - 2f) * 0.0255f), r = i == 0 ? 0.0215f : 0.0158f - i * 0.0008f, z = ankle.z + 0.190f - i * 0.009f;
                    foot.Add(Union(0.004f, Limb(V(x, 0.026f, z), V(x + s * (i - 2) * 0.003f, 0.019f, z + 0.034f), r, r * 0.95f), Ellipsoid(V(x + s * (i - 2) * 0.003f, 0.020f, z + 0.038f), V(r * 1.05f, r * 0.92f, r * 1.05f))));
                }
                feet.Add(Union(0.012f, foot.ToArray()));
            }

            // ---- Agujeros: rejilla y heridas abiertas ----
            var unturn = Quaternion.Inverse(GrateTurn);
            float Pit(Vector3 p)
            {
                Vector3 q = unturn * (p - Grate);
                float edge = new Vector2(q.x / 0.138f, q.y / 0.185f).magnitude - 1f + 0.13f * Lumps(p, 24f);
                return Mathf.Max(edge * 0.14f, Mathf.Max(q.z - 0.075f, -0.30f - q.z));
            }
            var gashes = Union(0f, Ellipsoid(V(0.395f, 1.745f, 0.060f), V(0.050f, 0.030f, 0.065f)), Ellipsoid(V(-0.205f, 1.830f, -0.200f), V(0.042f, 0.040f, 0.030f)), Ellipsoid(V(-0.110f, 1.885f, 0.040f), V(0.034f, 0.026f, 0.030f)), Pit);

            var whole = Union(0.040f, Near(V(-0.40f, 0.78f, -0.36f), V(0.48f, 2.02f, 0.56f), torso), Near(V(0.22f, 0.02f, -0.22f), V(0.74f, 1.76f, 0.42f), arm), Near(V(-0.90f, 0.62f, -0.12f), V(-0.22f, 1.68f, 0.28f), frail));
            float Naked(Vector3 p) => Mathf.Max(whole(p), -gashes(p)) - 0.0030f * Lumps(p, 26f) - 0.0012f * Lumps(p, 75f) - Bark(p) * (0.0055f * Lumps(p, 40f) + 0.003f * Mathf.Abs(Lumps(p, 90f)));

            skin.Influence = (p, b) =>
            {
                if (b < left) return 1f;
                // Manda la pieza en la que está el punto: el costado no se va con el brazo.
                return Smooth(-0.020f, 0.060f, torso(p) - (b >= right ? arm(p) : frail(p)));
            };
            skin.AddPainted(atlas, (p, n, ao) => Surface.Lerp(Skin(p, n, ao), Flesh(p, n, ao), Smooth(0.014f, 0.004f, Mathf.Abs(gashes(p)))), Naked, Box(V(-0.93f, 0.02f, -0.37f), V(0.76f, 2.03f, 0.57f)), 0.0098f,
                hips, spine, chest, neck, head, left, left + 1, left + 2, right, right + 1, right + 2);

            // ---- Piernas desnudas y pantalón ----
            skin.Influence = (p, b) => b < (int)ResidentBone.LeftThigh ? 1f : b < (int)ResidentBone.RightThigh ? Smooth(0.03f, -0.06f, p.x) : Smooth(-0.03f, 0.06f, p.x);
            var bothLegs = Union(0f, legs);
            for (int side = 0; side < 2; side++)
            {
                int leg = (int)(side == 0 ? ResidentBone.LeftThigh : ResidentBone.RightThigh);
                float x0 = side == 0 ? -0.36f : 0.10f, x1 = side == 0 ? -0.10f : 0.36f;
                var one = Union(0.018f, legs[side], feet[side]);
                skin.AddPainted(atlas, Skin, p => one(p) - 0.0016f * Lumps(p, 40f), Box(V(x0, -0.004f, -0.22f), V(x1, 0.66f, 0.24f)), 0.0074f, leg, leg + 1, leg + 2);
                // Uñas rotas
                for (int i = 0; i < 5; i++)
                {
                    float s = side == 0 ? -1f : 1f, x = Rest[leg + 2].x + s * (0.010f + (i - 2f) * 0.0255f) + s * (i - 2) * 0.003f, z = Rest[leg + 2].z + 0.222f - i * 0.009f;
                    skin.Tube(LabMaterials.ClimberClaw, new[] { V(x, 0.034f, z), V(x, 0.036f, z + 0.012f), V(x, 0.028f, z + 0.026f) }, i == 0 ? 0.0125f : 0.0085f, 0.002f, 8, 3f, false, leg + 2);
                }
            }
            float Hem(Vector3 p)
            {
                float around = Mathf.Atan2(p.z - 0.02f, Mathf.Abs(p.x) - 0.23f);
                return 0.375f + 0.055f * Mathf.Abs(Mathf.Sin(around * 3.5f + (p.x > 0f ? 1f : 0f))) + 0.030f * Lumps(p, 30f) + (p.x > 0f ? 0.03f : 0f);
            }
            float Waist(Vector3 p) => 1.000f + 0.020f * Lumps(p, 20f) + 0.018f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 5f) - 0.06f * Smooth(0.05f, 0.22f, p.z);
            var seat = Union(0.050f, Ellipsoid(V(0f, 0.92f, -0.035f), V(0.232f, 0.145f, 0.188f)), Ellipsoid(V(0f, 1.00f, 0.015f), V(0.240f, 0.130f, 0.195f)), legs[0], legs[1]);
            var kneeHoles = Union(0f, Ellipsoid(Rest[13] + V(-0.005f, 0.006f, 0.10f), V(0.058f, 0.066f, 0.075f)), Ellipsoid(Rest[16] + V(0.005f, 0.012f, 0.10f), V(0.050f, 0.056f, 0.075f)), Ellipsoid(V(0.21f, 0.69f, 0.12f), V(0.030f, 0.018f, 0.06f)));
            var cloth = Wrinkled(p => seat(p) - 0.0250f, 0.0085f, p => 0.35f + 0.65f * Mathf.Max(Smooth(0.62f, 0.48f, p.y), Smooth(0.70f, 0.84f, p.y)));
            float Pants(Vector3 p)
            {
                float outer = cloth(p), inner = outer + 0.0150f;
                return Mathf.Max(Mathf.Max(outer, -inner), Mathf.Max(Mathf.Max(Hem(p) - p.y, p.y - Waist(p)), 0.012f * Lumps(p, 50f) - kneeHoles(p)));
            }
            float Flap(Vector3 p)
            {
                float y = p.y, w = Mathf.Lerp(0.030f, 0.115f, Smooth(0.60f, 0.95f, y)), z = 0.225f - 0.05f * (0.95f - y) + 0.012f * Mathf.Sin(p.x * 60f + y * 12f);
                return Mathf.Max(Mathf.Abs(p.z - z) - 0.0085f, Mathf.Max(Mathf.Abs(p.x - 0.02f) - w, Mathf.Max(0.62f + 0.05f * Lumps(p, 35f) + 0.45f * Mathf.Abs(p.x - 0.02f) - y, y - 0.955f))) * 0.8f;
            }
            skin.AddPainted(atlas, Denim, p => Mathf.Min(Pants(p), Flap(p)), Box(V(-0.40f, 0.28f, -0.30f), V(0.40f, 1.06f, 0.30f)), 0.0076f, hips, 12, 13, 15, 16);
            skin.Influence = null;

            // ---- Metal ----
            Vector3 G(float x, float y, float z) => Grate + GrateTurn * V(x, y, z);
            for (int i = -3; i <= 3; i++)
            {
                float h = 0.205f * Mathf.Sqrt(1f - i * i / 14f), w = 0.155f * Mathf.Sqrt(1f - i * i / 16f);
                Rod(G(i * 0.040f, -h, 0.004f), G(i * 0.040f, h, 0.004f), 0.0065f);
                Rod(G(-w, i * 0.052f, -0.006f), G(w, i * 0.052f, -0.006f), 0.0065f);
            }
            void Rod(Vector3 a, Vector3 b, float r) => skin.Tube(LabMaterials.ResidentIron, new[] { a, Vector3.Lerp(a, b, 0.5f), b }, r, r, 8, 1f, false, chest);

            Pipe(0.038f, V(0.205f, 1.83f, -0.09f), V(0.215f, 2.00f, -0.10f), V(0.225f, 2.045f, -0.115f), V(0.250f, 2.085f, -0.160f), V(0.270f, 2.095f, -0.205f));
            Pipe(0.026f, V(0.430f, 1.66f, -0.05f), V(0.485f, 1.755f, -0.07f), V(0.515f, 1.785f, -0.08f), V(0.560f, 1.795f, -0.10f));
            void Pipe(float r, params Vector3[] path)
            {
                var fine = new Vector3[17];
                for (int i = 0; i < 17; i++) fine[i] = Curve(path, i / 16f);
                int bone = path[0].x > 0.4f ? right : chest;
                skin.Tube(LabMaterials.ResidentCopper, fine, r, r, 18, 1f, false, bone);
                skin.Tube(LabMaterials.ClimberEye, new[] { fine[15], fine[16], fine[16] + (fine[16] - fine[15]) * 0.02f }, r * 0.80f, r * 0.80f, 18, 1f, false, bone);
                foreach (int k in new[] { 6, 15 })
                {
                    Vector3 along = (fine[k + 1] - fine[k - 1]).normalized * 0.016f;
                    skin.Tube(LabMaterials.ResidentCopper, new[] { fine[k] - along * 1.02f, fine[k] - along, fine[k] + along, fine[k] + along * 1.02f }, r * 1.22f, r * 1.22f, 18, 1f, false, bone);
                }
            }
            Hose(skin, 0.0175f, chest, chest, V(0.06f, 1.86f, -0.02f), V(0.05f, 2.03f, 0.00f), V(0.07f, 2.085f, -0.10f), V(0.08f, 2.00f, -0.20f), V(0.08f, 1.82f, -0.22f));
            Hose(skin, 0.0165f, right, right, V(0.42f, 1.64f, 0.09f), V(0.46f, 1.80f, 0.10f), V(0.52f, 1.84f, 0.02f), V(0.555f, 1.72f, -0.06f), V(0.50f, 1.58f, -0.10f));
            Hose(skin, 0.0150f, chest, chest, V(-0.13f, 1.66f, -0.24f), V(-0.17f, 1.64f, -0.36f), V(-0.14f, 1.50f, -0.37f), V(-0.10f, 1.34f, -0.30f), V(-0.09f, 1.26f, -0.20f));
            // Cables arrancados que cuelgan del antebrazo.
            foreach (var (t, x, z, l) in new[] { (0.30f, 0.100f, 0.02f, 0.46f), (0.36f, -0.085f, 0.05f, 0.40f), (0.55f, 0.02f, 0.105f, 0.26f), (0.22f, 0.05f, -0.09f, 0.50f) })
            {
                Vector3 a = At(right + 1, t, x * 0.75f, 0f, z * 0.75f);
                var path = new Vector3[12];
                for (int k = 0; k < 12; k++) { float u = k / 11f; path[k] = a + V(x * 0.9f * Mathf.Sin(u * 2.2f) * 0.6f, 0.035f * Mathf.Sin(u * 5f) - l * u * u, z * 0.8f * Mathf.Sin(u * 2f) * 0.6f); }
                skin.Tube(LabMaterials.Rubber, path, 0.0085f, 0.0080f, 8, 1f, false, right + 1);
                for (int k = 0; k < 3; k++) skin.Tube(LabMaterials.ResidentCopper, new[] { path[11], path[11] + V((k - 1) * 0.006f, -0.014f, 0.003f * k), path[11] + V((k - 1) * 0.015f, -0.030f, 0.004f * k) }, 0.0020f, 0.0012f, 5, 1f, false, right + 1);
            }
            // Vértebras: asoman por la piel.
            var knobs = new List<Func<Vector3, float>>();
            for (int i = 0; i < 15; i++)
            {
                float y = Mathf.Lerp(1.90f, 1.06f, i / 14f);
                knobs.Add(Ellipsoid(Hit(torso, V(-0.015f, y, -0.60f), Vector3.forward) + V(0f, 0f, 0.004f), V(0.021f, 0.023f, 0.022f)));
            }
            skin.AddPainted(atlas, (p, n, ao) => Skin(p, n, ao).Tinted(new Color(1.25f, 1.15f, 1.02f), 0.8f), Union(0.012f, knobs.ToArray()), Box(V(-0.06f, 0.99f, -0.42f), V(0.04f, 1.97f, -0.05f)), 0.0075f, spine, chest);
        }

        // ---------------- Lo que crece por las paredes ----------------

        /// <summary>Raíces con cables pegadas a una pared (plano z = 0, hacia +Z). Es la señal de que se ha entrado en su zona.</summary>
        public static Mesh BuildGrowth(out Material[] materials)
        {
            var container = PrototypeAssetBuilder.MeshContainer(GrowthMeshPath);
            Picture.Open("resident");
            var skin = new SculptedSkin(new[] { Vector3.zero }, _ => Vector3.up);
            var atlas = new SkinAtlas("resident_growth", 1024);
            var random = new System.Random(4);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var roots = new List<Func<Vector3, float>> { Ellipsoid(V(0f, 0.15f, 0f), V(0.16f, 0.22f, 0.07f)), Ellipsoid(V(0.07f, 0.02f, 0f), V(0.12f, 0.14f, 0.06f)) };
            for (int i = 0; i < 13; i++)
            {
                float a = i / 13f * Mathf.PI * 2f + Next(-0.2f, 0.2f), length = Next(0.35f, 0.95f), r = Next(0.026f, 0.046f);
                var path = new Vector3[7];
                Vector3 at = V(Mathf.Cos(a) * 0.08f, 0.1f + Mathf.Sin(a) * 0.12f, 0.012f);
                for (int k = 0; k < 7; k++)
                {
                    path[k] = at;
                    a += Next(-0.45f, 0.45f);
                    at += V(Mathf.Cos(a), Mathf.Sin(a) * 1.1f, 0f) * (length / 6f);
                    at.z = 0.010f + 0.02f * Next(0f, 1f);
                }
                roots.Add(Near(Min(path) - Vector3.one * 0.05f, Max(path) + Vector3.one * 0.05f, Cord(r, 0.005f, path)));
                if (i % 4 == 1) skin.Tube(LabMaterials.Rubber, System.Array.ConvertAll(path, p => p + V(0.03f, 0.02f, 0.02f)), 0.009f, 0.008f, 8, 1f, false, 0);
            }
            var shape = Union(0.030f, roots.ToArray());
            skin.AddPainted(atlas, (p, n, ao) =>
            {
                var bark = Picture.Load("resident_bark").Around(p, n, 0.45f);
                var s = new Surface(bark * 0.95f, bark.grayscale * 0.012f, 0.22f);
                s = Surface.Lerp(s, Flesh(p, n, 1f), Smooth(0.25f, 0.65f, Lumps(p, 8f)) * 0.5f);
                return s.Tinted(new Color(0.35f, 0.25f, 0.22f), Smooth(0.8f, 0.2f, ao));
            }, p => Mathf.Max(shape(p) - 0.006f * Lumps(p, 30f) - 0.003f * Lumps(p, 80f), -0.015f - p.z), Box(V(-1.15f, -1.15f, -0.02f), V(1.15f, 1.35f, 0.12f)), 0.0165f, 0);
            atlas.Bake(skin);
            materials = skin.Materials;
            var mesh = skin.ToMesh("Growth", container, false);
            MeshLodBuilder.Generate(mesh);
            return mesh;

            static Vector3 Min(Vector3[] p) { Vector3 m = p[0]; foreach (var q in p) m = Vector3.Min(m, q); return m; }
            static Vector3 Max(Vector3[] p) { Vector3 m = p[0]; foreach (var q in p) m = Vector3.Max(m, q); return m; }
        }
    }
}
