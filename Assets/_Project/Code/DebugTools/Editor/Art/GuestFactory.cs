using System;
using System.Collections.Generic;
using SomethingWaits.Creatures.Guest;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// El Huésped: altísimo, con una bata blanca hasta el suelo, cara larga de cera, pelo negro ralo y mojado, ojos hundidos
    /// sin párpados y una boca descolgada llena de agujas. Inspirado en el folclore del «hob» (el espíritu que se instala en casa),
    /// con diseño propio. Esculpido por código, mirando a +Z con los pies en y = 0.
    /// </summary>
    internal static class GuestFactory
    {
        public const string MeshPath = "Assets/_Project/Art/Models/Guest.asset";
        private const float HeadScale = 1.27f;
        private static readonly Vector3 HeadPivot = new(0f, 1.80f, 0.02f);

        private static readonly Vector3[] Rest =
        {
            new(0f, 1.02f, 0f), new(0f, 1.19f, -0.005f), new(0f, 1.38f, -0.01f), new(0f, 1.575f, -0.02f), new(0f, 1.69f, 0f), new(0f, 1.80f, 0.02f), HeadAt(0f, 1.885f, 0.030f),
            new(-0.165f, 1.515f, -0.02f), new(-0.205f, 1.13f, -0.045f), new(-0.205f, 0.755f, 0.01f), new(-0.205f, 0.665f, 0.018f),
            new(0.165f, 1.515f, -0.02f), new(0.205f, 1.13f, -0.045f), new(0.205f, 0.755f, 0.01f), new(0.205f, 0.665f, 0.018f),
            new(-0.082f, 0.98f, 0f), new(-0.088f, 0.53f, 0.022f), new(-0.088f, 0.085f, -0.02f),
            new(0.082f, 0.98f, 0f), new(0.088f, 0.53f, 0.022f), new(0.088f, 0.085f, -0.02f),
        };

        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 5, 2, 7, 8, 9, 2, 11, 12, 13, 0, 15, 16, 0, 18, 19 };

        private static Vector3 End(int bone) => (GuestBone)bone switch
        {
            GuestBone.Head => HeadAt(0f, 2.02f, 0.02f),
            GuestBone.Jaw => HeadAt(0f, 1.835f, 0.10f),
            GuestBone.LeftFingers => new Vector3(-0.205f, 0.50f, 0.03f),
            GuestBone.RightFingers => new Vector3(0.205f, 0.50f, 0.03f),
            GuestBone.LeftFoot => new Vector3(-0.092f, 0.02f, 0.15f),
            GuestBone.RightFoot => new Vector3(0.092f, 0.02f, 0.15f),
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
                bones[i] = new GameObject(((GuestBone)i).ToString()).transform;
                bones[i].SetParent(Parent[i] < 0 ? root.transform : bones[Parent[i]], false);
                bones[i].position = root.transform.position + Rest[i];
            }
            var skin = new SculptedSkin(Rest, End);
            Head(skin);
            Body(skin);
            Hair(skin);
            renderer = skin.CreateRenderer(root, "Body", bones, container);
            renderer.localBounds = new Bounds(new Vector3(0f, 0f, 0f), new Vector3(2.4f, 3.2f, 2.4f));
            renderer.quality = SkinQuality.Bone4;
            return root;
        }

        private static Vector3 HeadAt(float x, float y, float z) => HeadPivot + (new Vector3(x, y, z) - HeadPivot) * HeadScale;
        private static Func<Vector3, float> Big(Func<Vector3, float> shape) => p => shape(HeadPivot + (p - HeadPivot) / HeadScale) * HeadScale;
        private static Bounds Big(Bounds b) => new(HeadPivot + (b.center - HeadPivot) * HeadScale, b.size * HeadScale);
        private static Bounds Box(Vector3 min, Vector3 max) { var b = new Bounds(); b.SetMinMax(min, max); return b; }
        private static Vector3 V(float x, float y, float z) => new(x, y, z);

        // ---------------- Cara ----------------

        private const float MouthWidth = 0.066f;
        private static float MouthY(float t) => 1.858f + 0.048f * t * t;
        private static float MouthOpen(float t) => 0.021f * Mathf.Pow(Mathf.Clamp01(1f - t * t), 0.6f);

        /// <summary>Arcada dental: u de -1 a 1.</summary>
        private static Vector3 Arch(float u) => V(0.061f * Mathf.Sin(u * 1.35f) / Mathf.Sin(1.35f), MouthY(u), 0.1015f - 0.056f * u * u);

        private static Vector2 FaceUv(Vector3 p)
        {
            p = HeadPivot + (p - HeadPivot) / HeadScale;
            // Las paredes de dentro de la boca toman el negro del fondo de las cuencas.
            float t = p.x / MouthWidth;
            if (Mathf.Abs(t) < 1.05f && p.z < 0.0985f - 0.054f * t * t && Mathf.Abs(p.y - MouthY(t)) < MouthOpen(t) + 0.0035f) return new Vector2(0.5838f, 0.561f);
            return new Vector2(Mathf.Clamp01(Mathf.Atan2(p.x, p.z) / 4.2f + 0.5f), (p.y - 1.77f) / 0.36f);
        }

        private static float Lumps(Vector3 p, float scale) =>
            Mathf.PerlinNoise(p.x * scale + 31f, p.y * scale + p.z * scale * 0.7f + 17f) + Mathf.PerlinNoise(p.z * scale + 71f, p.y * scale * 1.3f + 53f) - 1f;

        private static void Head(SculptedSkin skin)
        {
            const int head = (int)GuestBone.Head, jaw = (int)GuestBone.Jaw;
            float Gap(Vector3 p)
            {
                float t = p.x / MouthWidth;
                return Mathf.Max(Mathf.Abs(p.y - MouthY(t)) - MouthOpen(t), Mathf.Max(Mathf.Abs(p.x) - MouthWidth, 0.030f - p.z));
            }

            // ---- Cráneo: frente enorme, sienes hundidas, pómulos que asoman bajo la piel ----
            var skull = Union(0.030f,
                Ellipsoid(V(0f, 2.030f, -0.012f), V(0.080f, 0.092f, 0.104f)),
                Ellipsoid(V(0f, 2.020f, 0.036f), V(0.069f, 0.088f, 0.063f)),
                Ellipsoid(V(0f, 1.945f, 0.036f), V(0.058f, 0.090f, 0.063f)),
                Ellipsoid(V(0f, 1.905f, 0.060f), V(0.052f, 0.036f, 0.049f)));
            skull = Union(0.016f, skull,
                Ellipsoid(V(-0.052f, 1.944f, 0.060f), V(0.017f, 0.012f, 0.024f)), Ellipsoid(V(0.052f, 1.944f, 0.060f), V(0.017f, 0.012f, 0.024f)),
                Limb(V(-0.054f, 2.004f, 0.068f), V(-0.013f, 1.998f, 0.095f), 0.0105f, 0.0090f), Limb(V(0.054f, 2.007f, 0.068f), V(0.013f, 1.998f, 0.095f), 0.0105f, 0.0090f));
            skull = Union(0.009f, skull,
                Limb(V(0f, 1.996f, 0.096f), V(0f, 1.950f, 0.1100f), 0.0062f, 0.0066f), Limb(V(0f, 1.950f, 0.1100f), V(0f, 1.929f, 0.1160f), 0.0066f, 0.0080f),
                Ellipsoid(V(-0.0095f, 1.9265f, 0.1080f), V(0.0062f, 0.0062f, 0.0085f)), Ellipsoid(V(0.0095f, 1.9265f, 0.1080f), V(0.0062f, 0.0062f, 0.0085f)));
            // Hundidos amplios y blandos: cuencas, sienes y mejillas.
            skull = Cut(skull, Union(0.01f, Ellipsoid(V(-0.036f, 1.973f, 0.122f), V(0.030f, 0.027f, 0.031f)), Ellipsoid(V(0.036f, 1.974f, 0.122f), V(0.030f, 0.028f, 0.031f)),
                Ellipsoid(V(-0.094f, 2.010f, 0.050f), V(0.024f, 0.036f, 0.036f)), Ellipsoid(V(0.094f, 2.010f, 0.050f), V(0.024f, 0.036f, 0.036f)),
                Ellipsoid(V(-0.086f, 1.922f, 0.056f), V(0.023f, 0.026f, 0.034f)), Ellipsoid(V(0.086f, 1.922f, 0.056f), V(0.023f, 0.026f, 0.034f))), 0.022f);
            skull = Cut(skull, Union(0f, Ellipsoid(V(-0.0345f, 1.971f, 0.096f), V(0.0225f, 0.0205f, 0.038f)), Ellipsoid(V(0.0345f, 1.972f, 0.096f), V(0.0225f, 0.0218f, 0.038f)),
                Ellipsoid(V(-0.0058f, 1.9205f, 0.1150f), V(0.0036f, 0.0040f, 0.010f)), Ellipsoid(V(0.0058f, 1.9205f, 0.1150f), V(0.0036f, 0.0040f, 0.010f))), 0.005f);
            var face = Cut(skull, Gap, 0.0045f);
            skin.AddMapped(LabMaterials.GuestFace, Big(p => face(p) - 0.0010f * Lumps(p, 70f) - 0.0005f * Lumps(p, 190f)), Big(Box(V(-0.10f, 1.850f, -0.125f), V(0.10f, 2.135f, 0.135f))), 0.0024f, FaceUv, false, head);

            // ---- Mandíbula: estrecha, descolgada ----
            var chin = Union(0.018f,
                Limb(V(-0.047f, 1.905f, 0.016f), V(-0.047f, 1.846f, 0.048f), 0.0110f, 0.0145f), Limb(V(0.047f, 1.905f, 0.016f), V(0.047f, 1.846f, 0.048f), 0.0110f, 0.0145f),
                Limb(V(-0.047f, 1.846f, 0.048f), V(-0.015f, 1.818f, 0.086f), 0.0150f, 0.0165f), Limb(V(0.047f, 1.846f, 0.048f), V(0.015f, 1.818f, 0.086f), 0.0150f, 0.0165f),
                Ellipsoid(V(0f, 1.815f, 0.088f), V(0.026f, 0.019f, 0.021f)), Ellipsoid(V(0f, 1.830f, 0.060f), V(0.040f, 0.016f, 0.036f)));
            chin = Cut(chin, Gap, 0.0045f);
            skin.AddMapped(LabMaterials.GuestFace, Big(p => chin(p) - 0.0012f * Lumps(p, 70f) - 0.0005f * Lumps(p, 190f)), Big(Box(V(-0.085f, 1.785f, -0.005f), V(0.085f, 1.945f, 0.125f))), 0.0026f, FaceUv, false, jaw);

            // ---- Garganta, lengua y encías ----
            skin.Add(LabMaterials.GuestThroat, Big(Ellipsoid(V(0f, 1.900f, 0.050f), V(0.050f, 0.020f, 0.042f))), Big(Box(V(-0.06f, 1.87f, 0.0f), V(0.06f, 1.93f, 0.11f))), 0.0045f, head);
            skin.Add(LabMaterials.GuestThroat, Big(Ellipsoid(V(0f, 1.838f, 0.050f), V(0.044f, 0.014f, 0.040f))), Big(Box(V(-0.055f, 1.815f, 0.0f), V(0.055f, 1.86f, 0.10f))), 0.0045f, jaw);
            skin.Add(LabMaterials.GuestLip, Big(Union(0.010f, Limb(V(0f, 1.846f, 0.030f), V(0.004f, 1.852f, 0.070f), 0.015f, 0.012f), Limb(V(0.004f, 1.852f, 0.070f), V(0.010f, 1.846f, 0.092f), 0.012f, 0.006f))), Big(Box(V(-0.03f, 1.82f, 0.0f), V(0.035f, 1.88f, 0.11f))), 0.0034f, jaw);
            foreach (int way in new[] { 1, -1 })
            {
                var gum = new List<Func<Vector3, float>>();
                for (int i = 0; i < 22; i++)
                {
                    Vector3 At(int k) { float u = Mathf.Lerp(-0.97f, 0.97f, k / 22f); return Arch(u) + V(0f, way * (MouthOpen(u) + 0.0006f), -0.0045f); }
                    gum.Add(Limb(At(i), At(i + 1), 0.0054f, 0.0054f));
                    gum.Add(Limb(At(i) + V(0f, -way * 0.002f, 0.0016f), At(i) + V(0f, -way * 0.0068f, 0.0010f), 0.0034f, 0.0020f)); // la carne sube por cada diente
                }
                skin.Add(LabMaterials.GuestLip, Big(Union(0.0035f, gum.ToArray())), Big(Box(V(-0.075f, 1.825f, 0.030f), V(0.075f, 1.925f, 0.112f))), 0.0020f, way > 0 ? head : jaw);
            }

            // ---- Dientes: agujas. Dos filas arriba y dos abajo, que no encajan entre sí ----
            var random = new System.Random(1301);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            foreach (int way in new[] { 1, -1 })
                for (int row = 0; row < 2; row++)
                {
                    int count = row == 0 ? 21 : 16;
                    for (int i = 0; i < count; i++)
                    {
                        float u = Mathf.Lerp(-0.93f, 0.93f, (i + (way < 0 ? 0.5f : 0f)) / (count - (way < 0 ? 0f : 1f))) + Next(-0.012f, 0.012f), open = MouthOpen(u);
                        bool fang = row == 0 && (way > 0 ? i is 5 or 8 or 12 or 15 : i is 4 or 7 or 13 or 17);
                        float length = (0.0085f + open * (fang ? 1.75f : Next(0.90f, 1.35f))) * (row == 0 ? 1f : 0.80f), thick = (fang ? 0.0039f : Next(0.0026f, 0.0033f)) * Mathf.Lerp(1f, 0.62f, Mathf.Abs(u));
                        Vector3 root = Arch(u) + V(0f, way * (open + 0.001f), row == 0 ? -0.0035f : -0.0115f);
                        Vector3 side = V(Next(-0.0028f, 0.0028f), 0f, 0f), dir = V(0f, -way, 0f);
                        var path = new Vector3[7];
                        for (int k = 0; k < 7; k++)
                        {
                            float t = k / 6f;
                            Vector3 p = root + dir * (length * t) + side * (t * t) + V(0f, 0f, 0.0035f * Mathf.Sin(t * Mathf.PI) - (fang ? 0f : 0.0022f) * t * t);
                            path[k] = HeadAt(p.x, p.y, p.z);
                        }
                        skin.Tube(LabMaterials.GuestTooth, path, thick * HeadScale, 0.00012f, 9, 1.15f, false, way > 0 ? head : jaw);
                    }
                }

            // ---- Labios: no quedan; un borde desgarrado con colgajos ----
            foreach (int way in new[] { 1, -1 })
            {
                var rim = new List<Func<Vector3, float>>();
                for (int i = 0; i < 26; i++)
                {
                    Vector3 At(int k)
                    {
                        float u = Mathf.Lerp(-0.99f, 0.99f, k / 26f), rag = Mathf.Sin(k * 2.3f) * 0.0011f;
                        return V(MouthWidth * u, MouthY(u) + way * (MouthOpen(u) + 0.0004f + rag), 0.1085f - 0.054f * u * u);
                    }
                    rim.Add(Limb(At(i), At(i + 1), 0.0021f + 0.0008f * Mathf.Sin(i * 1.7f), 0.0021f));
                }
                skin.Add(LabMaterials.GuestLip, Big(Union(0.002f, rim.ToArray())), Big(Box(V(-0.078f, 1.828f, 0.042f), V(0.078f, 1.925f, 0.118f))), 0.0018f, way > 0 ? head : jaw);
            }
            // Hebras que se estiran entre las dos mandíbulas al abrir.
            for (int i = 0; i < 14; i++)
            {
                float u = i < 10 ? (i % 2 == 0 ? -1f : 1f) * Mathf.Lerp(0.62f, 0.98f, i / 10f) : Mathf.Lerp(-0.5f, 0.5f, (i - 10) / 3f), open = MouthOpen(u);
                Vector3 a = Arch(u) + V(0f, open, 0.001f), b = Arch(u + Next(-0.05f, 0.05f)) + V(0f, -open, 0.001f);
                var path = new Vector3[6];
                for (int k = 0; k < 6; k++) { Vector3 p = Vector3.Lerp(a, b, k / 5f) + V(0f, 0f, 0.0015f * Mathf.Sin(k / 5f * Mathf.PI)); path[k] = HeadAt(p.x, p.y, p.z); }
                skin.Tube(LabMaterials.GuestLip, path, (i < 10 ? 0.0021f : 0.0008f) * HeadScale, (i < 10 ? 0.0015f : 0.0005f) * HeadScale, 6, 1f, true, head, jaw);
            }

            // Fondo negro que se estira con la mandíbula, y tendones en las comisuras.
            for (int i = 0; i < 19; i++)
            {
                float u = Mathf.Lerp(-0.96f, 0.96f, i / 18f);
                Vector3 a = Arch(u) + V(0f, MouthOpen(u) + 0.006f, -0.024f), b = Arch(u) + V(0f, -MouthOpen(u) - 0.006f, -0.024f);
                var path = new Vector3[5];
                for (int k = 0; k < 5; k++) { Vector3 p = Vector3.Lerp(a, b, k / 4f) + V(0f, 0f, -0.010f * Mathf.Sin(k / 4f * Mathf.PI)); path[k] = HeadAt(p.x, p.y, p.z); }
                skin.Tube(LabMaterials.GuestThroat, path, 0.0052f * HeadScale, 0.0052f * HeadScale, 7, 1f, true, head, jaw);
            }
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 9; i++)
                {
                    float u = s * Mathf.Lerp(0.74f, 1.02f, i / 8f);
                    Vector3 a = Arch(u) + V(s * 0.001f, MouthOpen(u) + 0.003f, -0.003f), b = Arch(u - s * Next(0f, 0.05f)) + V(s * 0.001f, -MouthOpen(u) - 0.004f, -0.003f);
                    var path = new Vector3[5];
                    for (int k = 0; k < 5; k++) { Vector3 p = Vector3.Lerp(a, b, k / 4f); path[k] = HeadAt(p.x, p.y, p.z); }
                    skin.Tube(LabMaterials.GuestLip, path, Next(0.0016f, 0.0030f) * HeadScale, Next(0.0016f, 0.0026f) * HeadScale, 6, 1f, true, head, jaw);
                }

            // ---- Ojos ----
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 c = HeadAt(s * 0.0345f, s < 0f ? 1.9715f : 1.9725f, 0.0715f);
                float r = 0.0150f * HeadScale;
                // Cada uno mira un poco a su aire.
                var turn = Quaternion.Inverse(Quaternion.Euler(s < 0f ? 3f : -2f, s < 0f ? 5f : -8f, 0f));
                skin.AddMapped(LabMaterials.GuestEye, Ellipsoid(c, Vector3.one * r), new Bounds(c, Vector3.one * (r * 2.3f)), 0.0020f, p => { Vector3 q = turn * (p - c) / (r * 2.04f); return new Vector2(q.x + 0.5f, q.y + 0.5f); }, false, head);
            }
        }

        // ---------------- Cuerpo ----------------

        private static float RobeWidth(float y)
        {
            float Between(float y0, float y1, float a, float b) => Mathf.Lerp(a, b, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(y0, y1, y)));
            return y < 0.50f ? Between(0f, 0.50f, 0.262f, 0.208f) : y < 1.10f ? Between(0.50f, 1.10f, 0.208f, 0.146f) : y < 1.34f ? Between(1.10f, 1.34f, 0.146f, 0.172f) : Between(1.34f, 1.52f, 0.172f, 0.150f);
        }

        /// <summary>Canto de la bata cruzada: por aquí se ve una capa montada sobre la otra.</summary>
        private static float RobeEdge(float y) => y > 1.12f ? Mathf.Lerp(-0.030f, 0.078f, (y - 1.12f) / 0.42f) : -0.030f - 0.055f * (1.12f - y) + 0.012f * Mathf.Sin(y * 9f);

        /// <summary>Arrugas de tela en crestas irregulares, de -0,5 a 0,5.</summary>
        private static float Ridge(float x, float y) => 0.5f - 2.4f * Mathf.Abs(Mathf.PerlinNoise(x + 40f, y + 40f) - 0.5f);

        private static float Robe(Vector3 p, float inset, bool plain)
        {
            float angle = Mathf.Atan2(p.x, p.z + 0.008f), skirt = Mathf.InverseLerp(1.08f, 0.30f, p.y), fold = 0f;
            if (!plain)
            {
                // Pliegues: crestas marcadas que nacen en el cinturón y se abren al caer.
                float cx = Mathf.Sin(angle), cz = Mathf.Cos(angle);
                float warp = (Mathf.PerlinNoise(cx * 1.6f + 20f, p.y * 1.5f + cz * 1.6f + 20f) - 0.5f) * 1.3f;
                float Crest(float n, float shift) => 1f - Mathf.Abs(Mathf.Sin((angle + warp) * n * 0.5f + shift));
                fold += (Mathf.Pow(Crest(9f, 0.4f), 1.6f) - 0.36f) * 0.046f * skirt + (Mathf.Pow(Crest(17f, 1.1f), 1.5f) - 0.38f) * 0.020f * Mathf.Sqrt(skirt);
                float waist = Mathf.Exp(-Mathf.Pow((p.y - 1.10f) / 0.10f, 2f));
                fold += (Crest(31f, p.y * 5f) - 0.4f) * 0.010f * waist;
                float torso = Mathf.InverseLerp(1.10f, 1.24f, p.y);
                fold += torso * (0.0150f * Ridge(p.x * 5f + p.z * 4f + 11f, p.y * 9f + Mathf.Abs(p.x) * 13f) + 0.0065f * Ridge(p.x * 15f - p.z * 9f + 31f, p.y * 17f - Mathf.Abs(p.x) * 11f));
                if (p.z > 0f) fold += 0.0085f * Mathf.SmoothStep(0f, 1f, (p.x - RobeEdge(p.y)) / 0.007f);
            }
            float rx = RobeWidth(p.y) + fold - inset, rz = rx * 0.80f;
            float k = Mathf.Sqrt(p.x * p.x / (rx * rx) + (p.z + 0.008f) * (p.z + 0.008f) / (rz * rz));
            float hem = plain ? -1f : 0.016f + 0.105f * Mathf.Pow(Mathf.PerlinNoise(Mathf.Sin(angle) * 4f + 9f, Mathf.Cos(angle) * 4f + 9f), 2.2f) + 0.014f * Mathf.Sin(angle * 23f);
            return Mathf.Max((k - 1f) * rz, Mathf.Max(hem - p.y, p.y - 1.53f));
        }

        private static float RobeFront(float x, float y)
        {
            float rx = RobeWidth(y);
            return rx * 0.80f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - x * x / (rx * rx))) - 0.008f;
        }

        private static void Body(SculptedSkin skin)
        {
            int hips = (int)GuestBone.Hips, spine = (int)GuestBone.Spine, chest = (int)GuestBone.Chest;

            // ---- Cuello largo y pecho hundido, con los huesos a la vista por el escote ----
            var neck = new List<Func<Vector3, float>> { Limb(V(0f, 1.54f, -0.02f), V(0f, 1.69f, 0f), 0.046f, 0.037f), Limb(V(0f, 1.69f, 0f), V(0f, 1.835f, -0.012f), 0.037f, 0.036f), Ellipsoid(V(0f, 1.38f, 0.020f), V(0.105f, 0.190f, 0.082f)), Ellipsoid(V(0f, 1.700f, 0.032f), V(0.010f, 0.016f, 0.013f)) };
            foreach (float s in new[] { -1f, 1f })
            {
                neck.Add(Limb(V(s * 0.014f, 1.530f, 0.050f), V(s * 0.036f, 1.81f, -0.004f), 0.0085f, 0.010f));
                neck.Add(Limb(V(s * 0.016f, 1.520f, 0.062f), V(s * 0.135f, 1.545f, 0.005f), 0.0125f, 0.014f));
            }
            for (int i = 0; i < 6; i++) neck.Add(Ellipsoid(V(0f, 1.57f + i * 0.044f, -0.052f + i * 0.0065f), V(0.011f, 0.014f, 0.012f)));
            var flesh = Union(0.018f, neck.ToArray());
            var bones = new List<Func<Vector3, float>> { Limb(V(0f, 1.49f, 0.076f), V(0f, 1.26f, 0.096f), 0.008f, 0.008f) };
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 6; i++) bones.Add(Limb(V(s * 0.010f, 1.465f - i * 0.038f, 0.084f + i * 0.002f), V(s * 0.095f, 1.490f - i * 0.040f, 0.048f), 0.0072f, 0.0072f));
            flesh = Union(0.010f, flesh, Union(0.004f, bones.ToArray()));
            skin.Add(LabMaterials.GuestSkin, p => flesh(p) - 0.0010f * Lumps(p, 60f), Box(V(-0.17f, 1.20f, -0.10f), V(0.17f, 1.90f, 0.115f)), 0.0056f, spine, chest, (int)GuestBone.Neck, (int)GuestBone.Neck2, (int)GuestBone.Head);

            // ---- Bata hasta el suelo, cruzada, con solapas de chal ----
            Func<Vector3, float> robe = p => Robe(p, 0f, false);
            robe = Union(0.040f, robe, Limb(V(-0.05f, 1.500f, -0.015f), V(-0.158f, 1.492f, -0.02f), 0.060f, 0.053f), Limb(V(0.05f, 1.500f, -0.015f), V(0.158f, 1.492f, -0.02f), 0.060f, 0.053f));
            robe = Cut(robe, p => Mathf.Max(Robe(p, 0.021f, false), p.y - 0.30f), 0.004f);
            robe = Cut(robe, p => Mathf.Max(Mathf.Abs(p.x - 0.004f) - 0.070f * Mathf.Clamp01((p.y - 1.19f) / 0.34f), Mathf.Max(1.19f - p.y, -0.045f - p.z)), 0.008f);
            robe = Cut(robe, Ellipsoid(V(0f, 1.60f, 0.0f), V(0.066f, 0.075f, 0.070f)), 0.008f);
            var lapels = new List<Func<Vector3, float>>();
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 last = V(0f, 1.590f, -0.078f);
                for (int i = 1; i <= 12; i++)
                {
                    float t = i / 12f;
                    Vector3 next;
                    if (t < 0.34f) { float a = t / 0.34f; next = V(s * 0.078f * Mathf.Sin(a * 1.45f), 1.590f - 0.030f * a, -0.078f * Mathf.Cos(a * 1.45f)); }
                    else { float a = (t - 0.34f) / 0.66f, x = s * Mathf.Lerp(0.078f, s < 0f ? 0.004f : 0.012f, a), y = Mathf.Lerp(1.560f, 1.165f, a); next = V(x, y, Mathf.Lerp(0.010f, RobeFront(x, y), Mathf.SmoothStep(0f, 1f, a * 2.2f))); }
                    float r = Mathf.Lerp(0.015f, 0.019f, Mathf.Sin(t * Mathf.PI));
                    lapels.Add(Limb(last, next, r, r));
                    last = next;
                }
            }
            var collar = Union(0.006f, lapels.ToArray());
            robe = Union(0.007f, robe, p => collar(p) - 0.006f * Ridge(p.x * 12f + p.z * 10f, p.y * 14f));
            skin.AddMapped(LabMaterials.GuestRobe, robe, Box(V(-0.34f, 0.0f, -0.29f), V(0.34f, 1.63f, 0.29f)), 0.0066f,
                p => new Vector2(Mathf.Atan2(p.x, p.z + 0.008f) / (2f * Mathf.PI) + 0.5f, p.y / 1.65f), true,
                hips, spine, chest, (int)GuestBone.LeftThigh, (int)GuestBone.RightThigh, (int)GuestBone.LeftShin, (int)GuestBone.RightShin);

            // ---- Cinturón anudado, con los cabos colgando ----
            var belt = Union(0.010f, Band(p => Robe(p, -0.004f, true), V(0f, 1.105f, 0f), V(0.04f, 1f, 0f), 0.021f, 0.008f), Ellipsoid(V(0.034f, 1.104f, 0.126f), V(0.027f, 0.023f, 0.017f)), Ellipsoid(V(0.012f, 1.112f, 0.130f), V(0.017f, 0.017f, 0.014f)));
            foreach (var (x, length, lean) in new[] { (0.026f, 0.46f, -0.020f), (0.044f, 0.34f, 0.026f) })
            {
                Vector3 last = V(x, 1.095f, 0.132f);
                for (int i = 1; i <= 8; i++)
                {
                    float t = i / 8f, y = 1.095f - length * t, px = x + lean * t + 0.006f * Mathf.Sin(t * 8f);
                    Vector3 next = V(px, y, RobeFront(px, y) + 0.026f + 0.016f * t), a = last, b = next;
                    belt = Union(0.004f, belt, Union(0f, Limb(a + V(-0.009f, 0f, 0f), b + V(-0.009f, 0f, 0f), 0.0062f, 0.0062f), Limb(a + V(0.009f, 0f, 0f), b + V(0.009f, 0f, 0f), 0.0062f, 0.0062f)));
                    last = next;
                }
            }
            skin.Add(LabMaterials.GuestGown, belt, Box(V(-0.19f, 0.58f, -0.16f), V(0.19f, 1.15f, 0.24f)), 0.0058f, hips);

            foreach (float s in new[] { -1f, 1f })
            {
                int up = (int)(s < 0f ? GuestBone.LeftUpperArm : GuestBone.RightUpperArm), leg = (int)(s < 0f ? GuestBone.LeftThigh : GuestBone.RightThigh);
                Vector3 shoulder = Rest[up], elbow = Rest[up + 1], wrist = Rest[up + 2];

                // ---- Manga ancha, arrugada en el codo y deshilachada ----
                Vector3 cuff = wrist + V(0f, -0.015f, 0f), outer = shoulder + V(-s * 0.010f, -0.015f, 0f);
                float Sleeve(Vector3 p, float inset)
                {
                    float low = Mathf.InverseLerp(elbow.y, cuff.y, p.y), a = Mathf.Atan2(p.x - wrist.x, p.z);
                    float bunch = Mathf.Exp(-Mathf.Pow((p.y - elbow.y) / 0.11f, 2f));
                    float crease = (0.0160f * Ridge(Mathf.Cos(a) * 0.9f + s * 7f, p.y * 13f + Mathf.Sin(a) * 1.3f) + 0.0070f * Ridge(Mathf.Sin(a) * 1.6f + 9f, p.y * 24f - Mathf.Cos(a) * 1.8f)) * (0.50f + 0.8f * bunch) + 0.0105f * low * (1f - 2f * Mathf.Abs(Mathf.Sin(a * 3.5f + p.y * 4f))) + 0.005f * Lumps(p, 14f);
                    float d = Mathf.Min(Limb(outer, elbow, 0.053f, 0.054f)(p), Limb(elbow, cuff + V(0f, -0.10f, 0f), 0.054f, 0.094f)(p)) - crease + inset;
                    float edge = cuff.y + 0.010f * Mathf.Sin(a * 5f) + 0.020f * (Mathf.PerlinNoise(Mathf.Sin(a) * 4f + 5f, Mathf.Cos(a) * 4f + 5f) - 0.5f);
                    return Mathf.Max(d, edge - p.y);
                }
                var sleeve = Cut(p => Sleeve(p, 0f), p => Mathf.Max(Sleeve(p, 0.020f), p.y - (elbow.y - 0.16f)), 0.003f);
                skin.Add(LabMaterials.GuestGown, sleeve, Box(V(Mathf.Min(s * 0.09f, s * 0.34f), 0.70f, -0.17f), V(Mathf.Max(s * 0.09f, s * 0.34f), 1.585f, 0.15f)), 0.0066f, up, up + 1, chest);
                skin.AddMapped(LabMaterials.GuestHand, Union(0.012f, Limb(elbow, wrist, 0.024f, 0.0165f), Limb(elbow + V(s * 0.006f, 0f, 0.010f), Vector3.Lerp(elbow, wrist, 0.6f), 0.017f, 0.013f)), Box(elbow + V(-0.05f, -0.42f, -0.06f), elbow + V(0.05f, 0.03f, 0.10f)), 0.0060f, HandUv, true, up + 1);

                // ---- Mano: huesos, tendones y garras ----
                Vector2 HandUv(Vector3 p) => new(Mathf.Atan2(p.x - wrist.x, p.z - 0.02f) / (2f * Mathf.PI) + 0.5f, Mathf.Clamp(0.04f + (wrist.y - p.y) / 0.36f, 0.02f, 0.98f));
                var palm = new List<Func<Vector3, float>> { Limb(wrist + V(0f, 0.03f, -0.002f), wrist + V(0f, -0.030f, 0.004f), 0.0165f, 0.020f), Ellipsoid(wrist + V(0f, -0.060f, 0.006f), V(0.0145f, 0.044f, 0.034f)) };
                var fingers = new List<Func<Vector3, float>>();
                var reach = new[] { 0.205f, 0.240f, 0.225f, 0.180f };
                void Finger(Vector3 a, Vector3 b, Vector3 c, Vector3 e, float thick)
                {
                    fingers.Add(Union(0.0045f, Limb(a, b, 0.0082f * thick, 0.0056f * thick), Ellipsoid(b, Vector3.one * (0.0086f * thick)), Limb(b, c, 0.0056f * thick, 0.0046f * thick), Ellipsoid(c, Vector3.one * (0.0072f * thick)), Limb(c, e, 0.0048f * thick, 0.0040f * thick)));
                    Vector3 dir = (e - c).normalized, hook = V(-s, 0f, 0f);
                    var claw = new Vector3[8];
                    for (int k = 0; k < 8; k++) { float t = k / 7f; claw[k] = e - dir * 0.010f + dir * (0.062f * t * thick) + hook * (0.016f * t * t); }
                    skin.Tube(LabMaterials.GuestNail, claw, 0.0054f * thick, 0.0002f, 8, 1.3f, false, up + 3);
                }
                for (int i = 0; i < 4; i++)
                {
                    float z = 0.037f - i * 0.0205f, spread = (1.5f - i) * 0.010f, length = reach[i];
                    Vector3 a = wrist + V(0f, -0.086f, z), b = a + V(s * 0.006f, -length * 0.42f, spread), c = b + V(-s * 0.008f, -length * 0.31f, spread * 0.4f), e = c + V(-s * 0.014f, -length * 0.22f, 0f);
                    Finger(a, b, c, e, 1f);
                    palm.Add(Limb(wrist + V(s * 0.009f, -0.005f, z * 0.4f), a + V(s * 0.005f, 0.006f, 0f), 0.0050f, 0.0062f)); // tendones del dorso
                }
                Finger(wrist + V(-s * 0.006f, -0.040f, 0.032f), wrist + V(-s * 0.014f, -0.090f, 0.064f), wrist + V(-s * 0.018f, -0.140f, 0.078f), wrist + V(-s * 0.026f, -0.175f, 0.080f), 1.05f);
                skin.AddMapped(LabMaterials.GuestHand, Union(0.010f, palm.ToArray()), Box(wrist + V(-0.045f, -0.12f, -0.055f), wrist + V(0.045f, 0.05f, 0.070f)), 0.0040f, HandUv, true, up + 2);
                skin.AddMapped(LabMaterials.GuestHand, Union(0f, fingers.ToArray()), Box(wrist + V(-0.06f, -0.33f, -0.075f), wrist + V(0.06f, -0.025f, 0.105f)), 0.0032f, HandUv, true, up + 3);

                // Correa de sujeción arrancada: asoma por la manga.
                var strap = new Vector3[7];
                for (int k = 0; k < 7; k++) strap[k] = wrist + V(s * (0.030f + 0.004f * k), 0.05f - 0.032f * k, -0.020f - 0.004f * k + 0.005f * Mathf.Sin(k * 1.4f));
                skin.Tube(LabMaterials.SuitDark, strap, 0.0085f, 0.0065f, 5, 1f, false, up + 1);

                // ---- Pies: solo asoman las puntas bajo la bata ----
                Vector3 ankle = Rest[leg + 2];
                var foot = new List<Func<Vector3, float>> { Limb(ankle + V(0f, 0.16f, 0.004f), ankle + V(0f, -0.045f, -0.02f), 0.026f, 0.024f), Limb(ankle + V(0f, -0.025f, 0.01f), ankle + V(s * 0.004f, -0.062f, 0.15f), 0.024f, 0.019f) };
                for (int i = 0; i < 5; i++)
                {
                    Vector3 a = ankle + V(s * (-0.024f + i * 0.0125f), -0.064f, 0.155f), e = ankle + V(s * (-0.028f + i * 0.0145f), -0.070f, 0.232f - i * 0.011f);
                    foot.Add(Limb(a, e, 0.0105f, i == 0 ? 0.0105f : 0.0075f));
                    skin.Tube(LabMaterials.GuestNail, new[] { e, e + V(0f, 0.002f, 0.014f), e + V(0f, -0.004f, 0.030f) }, 0.0062f, 0.0006f, 7, 1.2f, false, leg + 2);
                }
                skin.Add(LabMaterials.GuestSkin, Union(0.010f, foot.ToArray()), Box(V(ankle.x - 0.06f, -0.005f, -0.08f), V(ankle.x + 0.06f, 0.26f, 0.25f)), 0.0054f, leg + 2);
            }
        }

        // ---------------- Pelo ----------------

        /// <summary>Pelo ralo y empapado: nace muy atrás, cae pegado a los lados en mechones finos y deja la frente desnuda.</summary>
        private static void Hair(SculptedSkin skin)
        {
            int[] bones = { (int)GuestBone.Head, (int)GuestBone.Neck2, (int)GuestBone.Neck, (int)GuestBone.Chest };
            var cap = Cut(Union(0.02f, Ellipsoid(V(0f, 2.032f, -0.016f), V(0.0835f, 0.0945f, 0.1070f)), Ellipsoid(V(0f, 1.94f, -0.050f), V(0.074f, 0.10f, 0.066f))),
                Union(0.012f, Ellipsoid(V(0f, 1.990f, 0.095f), V(0.082f, 0.160f, 0.098f)), Ellipsoid(V(0f, 2.10f, 0.060f), V(0.050f, 0.05f, 0.062f))), 0.004f);
            skin.Add(LabMaterials.GuestHair, Big(p => cap(p) - 0.0012f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 70f)), Big(Box(V(-0.10f, 1.82f, -0.135f), V(0.10f, 2.135f, 0.09f))), 0.0034f, (int)GuestBone.Head);

            var random = new System.Random(77);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            foreach (float s in new[] { -1f, 1f })
                for (int clump = 0; clump < 27; clump++)
                {
                    float t = clump / 26f, angle = Mathf.Lerp(52f, 178f, Mathf.Pow(t, 0.85f)) * Mathf.Deg2Rad, dx = Mathf.Sin(angle), dz = Mathf.Cos(angle);
                    bool front = t < 0.36f;
                    float end = front ? Next(1.12f, 1.42f) : Next(1.20f, 1.52f), wide = front ? Next(0.092f, 0.128f) : Next(0.112f, 0.150f);
                    Vector3 p0 = HeadAt(s * Next(0.004f, 0.018f), 2.1225f - 0.012f * t, 0.020f - 0.095f * t), p1 = HeadAt(s * dx * 0.0800f, 2.070f, dz * 0.092f - 0.010f), p2 = HeadAt(s * dx * 0.0905f, 1.985f, dz * 0.1000f - 0.010f);
                    Vector3 p3 = HeadAt(s * dx * Next(0.088f, 0.100f), 1.875f, dz * 0.1020f - 0.012f);
                    Vector3 p4 = V(s * wide * (front ? 0.92f : dx * 0.6f + 0.35f), 1.63f, front ? Next(0.050f, 0.085f) : Mathf.Lerp(0.02f, -0.125f, t));
                    Vector3 p5 = V(s * wide * (front ? 0.86f : dx * 0.6f + 0.42f), Mathf.Lerp(1.63f, end, 0.5f), front ? Next(0.125f, 0.145f) : Mathf.Lerp(-0.02f, -0.168f, t));
                    Vector3 p6 = V(p5.x + s * Next(-0.022f, 0.016f), end, front ? Next(0.160f, 0.176f) : p5.z - 0.006f);
                    var guide = new[] { p0, p1, p2, p3, p4, p5, p6 };
                    int hairs = clump % 3 == 0 ? 11 : 8;
                    for (int h = 0; h < hairs; h++) Strand(guide, h == 0 ? 0f : 0.0075f, Next(0.0013f, 0.0024f));
                }
            // Sueltos: cruzan la cara y se pegan a la piel.
            foreach (var (x0, x1, x2, y, z) in new[] { (0.030f, 0.056f, 0.050f, 1.70f, 0.112f), (0.036f, 0.066f, 0.074f, 1.60f, 0.120f), (-0.026f, -0.050f, -0.026f, 1.84f, 0.1205f), (-0.032f, -0.063f, -0.070f, 1.56f, 0.130f), (-0.014f, -0.012f, -0.030f, 1.93f, 0.123f), (-0.040f, -0.068f, -0.060f, 1.66f, 0.110f), (0.020f, 0.022f, 0.040f, 1.90f, 0.121f) })
                for (int h = 0; h < 3; h++)
                    Strand(new[] { HeadAt(x0 * 0.4f, 2.122f, 0.030f), HeadAt(x0, 2.085f, 0.0865f), HeadAt(x1 * 0.9f, 2.020f, 0.1105f - Mathf.Abs(x1) * 0.26f), HeadAt(x1, 1.955f, 0.122f - Mathf.Abs(x1) * 0.30f), HeadAt(x2, y, z - Mathf.Abs(x2) * 0.25f) }, 0.0035f, Next(0.0008f, 0.0013f));

            void Strand(Vector3[] guide, float spread, float radius)
            {
                const int points = 18;
                Vector3 offset = V(Next(-1f, 1f), 0f, Next(-1f, 1f)) * spread;
                float wave = Next(0f, 6.28f), curl = Next(0.0008f, 0.0030f);
                var path = new Vector3[points];
                for (int i = 0; i < points; i++)
                {
                    float t = i / (points - 1f), k = t * (guide.Length - 1);
                    int a = Mathf.Min((int)k, guide.Length - 2);
                    // Se separan a media caída y vuelven a juntarse mojados en la punta.
                    path[i] = Spline(guide, a, k - a) + offset * (0.35f + Mathf.Sin(t * Mathf.PI) * 1.1f) * (1f - t * 0.55f) + V(Mathf.Sin(wave + t * 11f), 0f, Mathf.Cos(wave * 1.7f + t * 9f)) * (curl * t);
                }
                skin.Tube(LabMaterials.GuestStrand, path, radius, 0.0003f, 5, 2.2f, false, bones);
            }

            static Vector3 Spline(Vector3[] p, int i, float t)
            {
                Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
                return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
            }
        }
    }
}
