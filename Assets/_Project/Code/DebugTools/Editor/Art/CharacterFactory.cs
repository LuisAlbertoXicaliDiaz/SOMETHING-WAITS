using System;
using System.Collections.Generic;
using SomethingWaits.Players;
using UnityEditor;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Personaje jugador: técnico con traje de protección, casco, respirador y mochila de aire.
    /// Se esculpe por código en pose de reposo, mirando a +Z, con los pies en el origen y 1.80 m de alto.
    /// </summary>
    internal static class CharacterFactory
    {
        public const string MeshPath = "Assets/_Project/Art/Models/Character.asset";

        /// <summary>Posición de cada hueso en reposo (orden de <see cref="CharacterBone"/>).</summary>
        private static readonly Vector3[] Rest =
        {
            new(0f, 0.97f, 0f), new(0f, 1.10f, 0f), new(0f, 1.28f, 0f), new(0f, 1.50f, -0.01f), new(0f, 1.57f, 0f),
            new(-0.205f, 1.435f, -0.01f), new(-0.308f, 1.18f, -0.01f), new(-0.383f, 0.943f, 0.01f),
            new(0.205f, 1.435f, -0.01f), new(0.308f, 1.18f, -0.01f), new(0.383f, 0.943f, 0.01f),
            new(-0.095f, 0.93f, 0f), new(-0.105f, 0.50f, 0.012f), new(-0.11f, 0.10f, -0.02f),
            new(0.095f, 0.93f, 0f), new(0.105f, 0.50f, 0.012f), new(0.11f, 0.10f, -0.02f),
        };

        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        /// <summary>Final de cada hueso, para repartir los pesos.</summary>
        private static Vector3 End(int bone) => (CharacterBone)bone switch
        {
            CharacterBone.Hips => Rest[(int)CharacterBone.Spine],
            CharacterBone.Spine => Rest[(int)CharacterBone.Chest],
            CharacterBone.Chest => Rest[(int)CharacterBone.Neck],
            CharacterBone.Neck => Rest[(int)CharacterBone.Head],
            CharacterBone.Head => new Vector3(0f, 1.78f, 0f),
            CharacterBone.LeftUpperArm => Rest[(int)CharacterBone.LeftLowerArm],
            CharacterBone.LeftLowerArm => Rest[(int)CharacterBone.LeftHand],
            CharacterBone.LeftHand => Rest[bone] + new Vector3(-0.04f, -0.14f, 0.01f),
            CharacterBone.RightUpperArm => Rest[(int)CharacterBone.RightLowerArm],
            CharacterBone.RightLowerArm => Rest[(int)CharacterBone.RightHand],
            CharacterBone.RightHand => Rest[bone] + new Vector3(0.04f, -0.14f, 0.01f),
            CharacterBone.LeftUpperLeg => Rest[(int)CharacterBone.LeftLowerLeg],
            CharacterBone.LeftLowerLeg => Rest[(int)CharacterBone.LeftFoot],
            CharacterBone.RightUpperLeg => Rest[(int)CharacterBone.RightLowerLeg],
            CharacterBone.RightLowerLeg => Rest[(int)CharacterBone.RightFoot],
            _ => Rest[bone] + new Vector3(0f, -0.05f, 0.14f),
        };

        private sealed class Skin
        {
            public readonly List<Vector3> Positions = new();
            public readonly List<Vector3> Normals = new();
            public readonly List<Vector2> Uvs = new();
            public readonly List<BoneWeight> Weights = new();
            public readonly List<(Material material, List<int> triangles)> Subs = new();
        }

        /// <summary>Crea el modelo bajo <paramref name="parent"/> y devuelve la raíz con sus huesos y mallas.</summary>
        public static GameObject Build(Transform parent, out Transform[] bones, out SkinnedMeshRenderer body, out SkinnedMeshRenderer accent)
        {
            var container = PrototypeAssetBuilder.MeshContainer(MeshPath);
            var root = new GameObject("Character");
            root.transform.SetParent(parent, false);

            bones = new Transform[Rest.Length];
            for (int i = 0; i < Rest.Length; i++)
            {
                bones[i] = new GameObject(((CharacterBone)i).ToString()).transform;
                bones[i].SetParent(Parent[i] < 0 ? root.transform : bones[Parent[i]], false);
                bones[i].position = root.transform.position + Rest[i];
            }

            var main = new Skin();
            var color = new Skin();
            Sculpt(main, color);
            body = Renderer(root, "Body", main, bones, container);
            accent = Renderer(root, "Accent", color, bones, container);
            return root;
        }

        private static void Sculpt(Skin main, Skin color)
        {
            var all = new List<int>();
            for (int i = 0; i < Rest.Length; i++) all.Add(i);
            var everything = all.ToArray();

            // ---- Traje ----
            var torso = Union(0.07f,
                Ellipsoid(new(0f, 1.30f, 0.005f), new(0.190f, 0.22f, 0.135f)),
                Ellipsoid(new(0f, 1.10f, 0.005f), new(0.165f, 0.19f, 0.125f)),
                Ellipsoid(new(0f, 0.96f, -0.005f), new(0.170f, 0.12f, 0.130f)),
                Limb(new(-0.175f, 1.43f, -0.01f), new(0.175f, 1.43f, -0.01f), 0.074f, 0.074f),
                Limb(new(0f, 1.46f, -0.01f), new(0f, 1.54f, 0f), 0.085f, 0.075f));
            var legs = Union(0.012f, Leg(-1), Leg(1));
            var arms = Union(0f, Arm(-1), Arm(1));
            var suit = Union(0.05f, torso, legs, arms);
            var wrinkled = Wrinkled(suit, 0.0042f, p =>
            {
                float w = 0.25f;
                foreach (int b in new[] { 6, 9, 12, 15, 13, 16, 5, 8, 1 }) w = Mathf.Max(w, 1f - Mathf.Abs(p.y - Rest[b].y) / 0.15f);
                return Mathf.Clamp01(w);
            });
            Add(main, LabMaterials.Suit, wrinkled, new Bounds(new(0f, 0.83f, 0f), new(0.98f, 1.50f, 0.42f)), 0.0125f, everything);

            // ---- Botas ----
            Func<Vector3, float> Boot(int s) => p => Mathf.Max(Union(0.03f,
                Limb(new(s * 0.109f, 0.27f, -0.015f), new(s * 0.11f, 0.08f, -0.022f), 0.086f, 0.070f),
                Limb(new(s * 0.112f, 0.058f, -0.045f), new(s * 0.119f, 0.048f, 0.125f), 0.058f, 0.050f))(p), -p.y);
            var boots = Union(0f, Boot(-1), Boot(1));
            Add(main, LabMaterials.SuitDark, boots, new Bounds(new(0f, 0.17f, 0.02f), new(0.42f, 0.38f, 0.42f)), 0.010f, 12, 13, 15, 16);
            Func<Vector3, float> Sole(int s) => Union(0.02f,
                RoundBox(new(s * 0.112f, 0.014f, -0.035f), new(0.118f, 0.030f, 0.135f), 0.012f),
                RoundBox(new(s * 0.118f, 0.014f, 0.085f), new(0.112f, 0.030f, 0.180f), 0.014f));
            Add(main, LabMaterials.Rubber, Union(0f, Sole(-1), Sole(1)), new Bounds(new(0f, 0.02f, 0.03f), new(0.42f, 0.08f, 0.34f)), 0.008f, 13, 16);

            // ---- Guantes ----
            Add(main, LabMaterials.Glove, Fist(-1), new Bounds(new(-0.40f, 0.88f, 0.01f), new(0.20f, 0.30f, 0.20f)), 0.007f, 6, 7);
            Add(main, LabMaterials.Glove, Fist(1), new Bounds(new(0.40f, 0.88f, 0.01f), new(0.20f, 0.30f, 0.20f)), 0.007f, 9, 10);

            // ---- Correajes, rodilleras y coderas ----
            Func<Vector3, float> above = p => 1.02f - p.y; // solo por encima de la cintura
            var straps = Union(0.01f,
                Band(suit, new(0f, 1.005f, 0f), Vector3.up, 0.026f, 0.010f),
                Intersect(Band(torso, new(-0.105f, 1.2f, 0f), new(1f, 0.12f, 0f), 0.022f, 0.009f), above),
                Intersect(Band(torso, new(0.105f, 1.2f, 0f), new(1f, -0.12f, 0f), 0.022f, 0.009f), above),
                Intersect(Band(torso, new(0f, 1.29f, 0f), Vector3.up, 0.016f, 0.012f), p => Mathf.Abs(p.x) - 0.12f),
                RoundBox(new(-0.15f, 0.985f, 0.09f), new(0.085f, 0.10f, 0.055f), 0.014f),
                RoundBox(new(0.165f, 0.985f, 0.06f), new(0.06f, 0.12f, 0.07f), 0.014f),
                RoundBox(new(0f, 1.005f, 0.135f), new(0.06f, 0.05f, 0.02f), 0.006f));
            Add(main, LabMaterials.SuitDark, straps, new Bounds(new(0f, 1.24f, 0f), new(0.56f, 0.66f, 0.42f)), 0.0095f, 0, 1, 2);
            var pads = Union(0f,
                Ellipsoid(new(-0.106f, 0.505f, 0.066f), new(0.056f, 0.075f, 0.032f)), Ellipsoid(new(0.106f, 0.505f, 0.066f), new(0.056f, 0.075f, 0.032f)));
            Add(main, LabMaterials.Rubber, pads, new Bounds(new(0f, 0.505f, 0.07f), new(0.36f, 0.20f, 0.12f)), 0.009f, 11, 12, 14, 15);

            // ---- Mochila de aire ----
            var pack = Union(0.015f,
                RoundBox(new(0f, 1.27f, -0.185f), new(0.29f, 0.38f, 0.12f), 0.035f),
                RoundBox(new(0f, 1.06f, -0.185f), new(0.22f, 0.10f, 0.13f), 0.03f));
            Add(main, LabMaterials.MetalDark, pack, new Bounds(new(0f, 1.23f, -0.19f), new(0.36f, 0.50f, 0.20f)), 0.011f, 2);
            var tanks = Union(0f, Limb(new(-0.072f, 1.15f, -0.272f), new(-0.072f, 1.39f, -0.272f), 0.052f, 0.052f), Limb(new(0.072f, 1.15f, -0.272f), new(0.072f, 1.39f, -0.272f), 0.052f, 0.052f));
            Add(main, LabMaterials.MetalYellow, tanks, new Bounds(new(0f, 1.27f, -0.27f), new(0.28f, 0.38f, 0.13f)), 0.010f, 2);

            // ---- Casco, visor y respirador ----
            var shell = Union(0.03f,
                Ellipsoid(new(0f, 1.668f, -0.005f), new(0.124f, 0.132f, 0.142f)),
                Limb(new(0f, 1.60f, -0.01f), new(0f, 1.555f, -0.01f), 0.105f, 0.108f));
            var window = Ellipsoid(new(0f, 1.655f, 0.115f), new(0.100f, 0.062f, 0.095f));
            Add(main, LabMaterials.Helmet, Cut(shell, window, 0.014f), new Bounds(new(0f, 1.63f, 0f), new(0.30f, 0.40f, 0.34f)), 0.0085f, 4);
            var visor = Intersect(Ellipsoid(new(0f, 1.662f, 0.0f), new(0.117f, 0.122f, 0.137f)), p => 0.035f - p.z);
            Add(main, LabMaterials.Visor, visor, new Bounds(new(0f, 1.66f, 0.08f), new(0.28f, 0.28f, 0.16f)), 0.0085f, 4);
            var mask = Union(0.02f,
                Ellipsoid(new(0f, 1.565f, 0.108f), new(0.052f, 0.044f, 0.050f)),
                Limb(new(-0.045f, 1.562f, 0.105f), new(-0.085f, 1.552f, 0.135f), 0.034f, 0.036f),
                Limb(new(0.045f, 1.562f, 0.105f), new(0.085f, 1.552f, 0.135f), 0.034f, 0.036f));
            Add(main, LabMaterials.Rubber, mask, new Bounds(new(0f, 1.56f, 0.11f), new(0.30f, 0.14f, 0.16f)), 0.0075f, 4);
            // Manguera del respirador a la mochila.
            var hose = Union(0.02f,
                Limb(new(-0.085f, 1.545f, 0.12f), new(-0.155f, 1.47f, 0.085f), 0.019f, 0.019f),
                Limb(new(-0.155f, 1.47f, 0.085f), new(-0.175f, 1.50f, -0.05f), 0.019f, 0.019f),
                Limb(new(-0.175f, 1.50f, -0.05f), new(-0.11f, 1.42f, -0.19f), 0.019f, 0.019f));
            Add(main, LabMaterials.Rubber, hose, new Bounds(new(-0.13f, 1.48f, -0.03f), new(0.18f, 0.22f, 0.40f)), 0.0075f, 2, 4);

            // ---- Color del jugador: brazaletes, casco y pecho ----
            Func<Vector3, float> Armband(int s) => Band(Arm(s), Vector3.Lerp(Rest[s < 0 ? 5 : 8], Rest[s < 0 ? 6 : 9], 0.45f), Rest[s < 0 ? 6 : 9] - Rest[s < 0 ? 5 : 8], 0.032f, 0.006f);
            Add(color, LabMaterials.Accent, Union(0f, Armband(-1), Armband(1)), new Bounds(new(0f, 1.31f, -0.01f), new(0.72f, 0.28f, 0.22f)), 0.009f, 5, 8);
            var crest = Intersect(p => shell(p) - 0.006f, p => Mathf.Max(Mathf.Abs(p.x) - 0.018f, 1.70f - p.y));
            Add(color, LabMaterials.Accent, crest, new Bounds(new(0f, 1.74f, 0f), new(0.08f, 0.16f, 0.34f)), 0.0075f, 4);
            Add(color, LabMaterials.Accent, RoundBox(new(0f, 1.36f, -0.252f), new(0.10f, 0.14f, 0.02f), 0.008f), new Bounds(new(0f, 1.36f, -0.25f), new(0.14f, 0.18f, 0.05f)), 0.007f, 2);
        }

        private static Func<Vector3, float> Intersect(Func<Vector3, float> a, Func<Vector3, float> b) => p => Mathf.Max(a(p), b(p));

        private static Func<Vector3, float> Arm(int s)
        {
            Vector3 a = Rest[s < 0 ? 5 : 8], b = Rest[s < 0 ? 6 : 9], c = Rest[s < 0 ? 7 : 10];
            return Union(0.035f, Limb(a, b, 0.071f, 0.056f), Limb(b, c, 0.058f, 0.050f));
        }

        private static Func<Vector3, float> Leg(int s)
        {
            Vector3 a = Rest[s < 0 ? 11 : 14], b = Rest[s < 0 ? 12 : 15], c = Rest[s < 0 ? 13 : 16];
            return Union(0.04f, Limb(a, b, 0.090f, 0.072f), Limb(b, c + new Vector3(0f, 0.12f, 0f), 0.073f, 0.060f));
        }

        /// <summary>Guante cerrado en puño alrededor de un mango.</summary>
        private static Func<Vector3, float> Fist(int s)
        {
            Vector3 wrist = Rest[s < 0 ? 7 : 10], elbow = Rest[s < 0 ? 6 : 9];
            Vector3 down = (wrist - elbow).normalized;
            Vector3 side = Vector3.Cross(Vector3.forward, down).normalized * s; // hacia fuera de la palma
            Vector3 front = Vector3.Cross(down, side).normalized * s;
            if (front.z < 0f) front = -front;
            var shapes = new List<Func<Vector3, float>>
            {
                Limb(wrist - down * 0.055f, wrist + down * 0.01f, 0.058f, 0.044f),
                Ellipsoid(wrist + down * 0.065f, new Vector3(0.036f, 0.050f, 0.046f)),
            };
            for (int i = 0; i < 4; i++)
            {
                Vector3 knuckle = wrist + down * (0.102f - Mathf.Abs(i - 1.2f) * 0.004f) + front * (0.034f - i * 0.023f) + side * 0.010f;
                Vector3 mid = knuckle + down * 0.016f - side * 0.030f;
                shapes.Add(Limb(knuckle, mid, 0.0135f, 0.0125f));
                shapes.Add(Limb(mid, mid - down * 0.032f - side * 0.010f, 0.0125f, 0.0115f));
            }
            shapes.Add(Limb(wrist + down * 0.035f + front * 0.036f, wrist + down * 0.075f + front * 0.050f - side * 0.018f, 0.016f, 0.013f));
            return Union(0.010f, shapes.ToArray());
        }

        /// <summary>Guante y antebrazo derechos en primera persona, con el mango de la linterna en el origen (+Z = delante).</summary>
        public static GameObject BuildFirstPersonArm(Transform parent)
        {
            var container = AssetDatabase.LoadMainAssetAtPath(MeshPath);
            var skin = new Skin();
            Vector3 wrist = new(0.030f, -0.052f, -0.085f), elbow = new(0.10f, -0.25f, -0.36f);
            Vector3 fore = (wrist - elbow).normalized;
            var hand = new List<Func<Vector3, float>>
            {
                Limb(wrist - fore * 0.06f, wrist, 0.055f, 0.042f),
                Ellipsoid(new(0.026f, -0.026f, -0.030f), new(0.034f, 0.036f, 0.052f)),
                Limb(new(0.020f, 0.010f, -0.058f), new(-0.010f, 0.034f, -0.012f), 0.017f, 0.0135f), // pulgar
            };
            for (int i = 0; i < 4; i++)
            {
                float z = 0.018f - i * 0.024f;
                hand.Add(Limb(new(0.034f, -0.020f, z), new(0.010f, -0.040f, z + 0.004f), 0.0145f, 0.0135f));
                hand.Add(Limb(new(0.010f, -0.040f, z + 0.004f), new(-0.030f, -0.022f, z + 0.004f), 0.0135f, 0.012f));
                hand.Add(Limb(new(-0.030f, -0.022f, z + 0.004f), new(-0.034f, 0.006f, z + 0.002f), 0.012f, 0.011f));
            }
            Add(skin, LabMaterials.Glove, Union(0.008f, hand.ToArray()), new Bounds(new(0.02f, -0.05f, -0.06f), new(0.20f, 0.24f, 0.26f)), 0.0055f, 0);
            var sleeve = Wrinkled(Limb(elbow, wrist - fore * 0.045f, 0.075f, 0.058f), 0.004f, _ => 1f);
            Add(skin, LabMaterials.Suit, sleeve, new Bounds((wrist + elbow) * 0.5f, new(0.30f, 0.40f, 0.46f)), 0.009f, 0);

            var go = new GameObject("FirstPersonArm");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(skin, "FirstPersonArm", container, skinned: false);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = Materials(skin);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ---------------- Malla ----------------

        private static void Add(Skin skin, Material material, Func<Vector3, float> shape, Bounds bounds, float cell, params int[] bones)
        {
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var tri = new List<int>();
            Extract(shape, bounds, cell, pos, nor, tri);
            if (tri.Count == 0) Debug.LogError($"[CharacterFactory] Pieza vacía: {material.name}");

            int sub = skin.Subs.FindIndex(x => x.material == material);
            if (sub < 0)
            {
                sub = skin.Subs.Count;
                skin.Subs.Add((material, new List<int>()));
            }
            // UV por proyección en el eje dominante de cada triángulo; se separan vértices solo donde cambia el eje.
            var map = new Dictionary<(int, int), int>();
            for (int t = 0; t < tri.Count; t += 3)
            {
                Vector3 n = nor[tri[t]] + nor[tri[t + 1]] + nor[tri[t + 2]];
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                int axis = ax >= ay && ax >= az ? 0 : ay >= az ? 1 : 2;
                for (int k = 0; k < 3; k++)
                {
                    int src = tri[t + k];
                    if (!map.TryGetValue((src, axis), out int dst))
                    {
                        dst = skin.Positions.Count;
                        map[(src, axis)] = dst;
                        Vector3 p = pos[src];
                        skin.Positions.Add(p);
                        skin.Normals.Add(nor[src]);
                        skin.Uvs.Add(axis == 0 ? new Vector2(p.z, p.y) : axis == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y));
                        skin.Weights.Add(Weigh(p, bones));
                    }
                    skin.Subs[sub].triangles.Add(dst);
                }
            }
        }

        private static BoneWeight Weigh(Vector3 p, int[] candidates)
        {
            var best = new List<(int bone, float weight)>();
            foreach (int b in candidates)
            {
                Vector3 a = Rest[b], ab = End(b) - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = Mathf.Max(0.012f, (p - a - ab * t).magnitude);
                best.Add((b, Mathf.Pow(d, -5f)));
            }
            best.Sort((x, y) => y.weight.CompareTo(x.weight));
            while (best.Count < 4) best.Add((best[0].bone, 0f));
            float sum = best[0].weight + best[1].weight + best[2].weight + best[3].weight;
            return new BoneWeight
            {
                boneIndex0 = best[0].bone, weight0 = best[0].weight / sum,
                boneIndex1 = best[1].bone, weight1 = best[1].weight / sum,
                boneIndex2 = best[2].bone, weight2 = best[2].weight / sum,
                boneIndex3 = best[3].bone, weight3 = best[3].weight / sum,
            };
        }

        private static Material[] Materials(Skin skin) => skin.Subs.ConvertAll(s => s.material).ToArray();

        private static Mesh ToMesh(Skin skin, string name, Object container, bool skinned)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(skin.Positions);
            mesh.SetNormals(skin.Normals);
            mesh.SetUVs(0, skin.Uvs);
            mesh.subMeshCount = skin.Subs.Count;
            for (int i = 0; i < skin.Subs.Count; i++) mesh.SetTriangles(skin.Subs[i].triangles, i);
            if (skinned)
            {
                mesh.boneWeights = skin.Weights.ToArray();
                var bind = new Matrix4x4[Rest.Length];
                for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-Rest[i]);
                mesh.bindposes = bind;
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, container);
            Debug.Log($"[CharacterFactory] {name}: {skin.Positions.Count} vértices");
            return mesh;
        }

        private static SkinnedMeshRenderer Renderer(GameObject root, string name, Skin skin, Transform[] bones, Object container)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = ToMesh(skin, name, container, skinned: true);
            r.sharedMaterials = Materials(skin);
            r.bones = bones;
            r.rootBone = bones[0];
            r.localBounds = new Bounds(new Vector3(0f, -0.05f, 0f), new Vector3(1.8f, 2.2f, 1.8f));
            return r;
        }
    }
}
