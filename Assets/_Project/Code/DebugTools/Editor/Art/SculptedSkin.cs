using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Malla con huesos formada por piezas esculpidas. Reparte los pesos según la cercanía a cada hueso.</summary>
    internal sealed class SculptedSkin
    {
        public readonly List<Vector3> Positions = new();
        public readonly List<Vector3> Normals = new();
        public readonly List<Vector2> Uvs = new();
        public readonly List<BoneWeight> Weights = new();
        public readonly List<(Material material, List<int> triangles)> Subs = new();

        private readonly Vector3[] rest;
        private readonly Func<int, Vector3> end;

        public SculptedSkin(Vector3[] rest, Func<int, Vector3> end)
        {
            this.rest = rest;
            this.end = end;
        }

        public void Add(Material material, Func<Vector3, float> shape, Bounds bounds, float cell, params int[] bones)
        {
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var tri = new List<int>();
            Extract(shape, bounds, cell, pos, nor, tri);
            if (tri.Count == 0) Debug.LogError($"[SculptedSkin] Pieza vacía: {material.name}");

            int sub = Subs.FindIndex(x => x.material == material);
            if (sub < 0)
            {
                sub = Subs.Count;
                Subs.Add((material, new List<int>()));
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
                        dst = Positions.Count;
                        map[(src, axis)] = dst;
                        Vector3 p = pos[src];
                        Positions.Add(p);
                        Normals.Add(nor[src]);
                        Uvs.Add(axis == 0 ? new Vector2(p.z, p.y) : axis == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y));
                        Weights.Add(Weigh(p, bones));
                    }
                    Subs[sub].triangles.Add(dst);
                }
            }
        }

        private BoneWeight Weigh(Vector3 p, int[] candidates)
        {
            var best = new List<(int bone, float weight)>();
            foreach (int b in candidates)
            {
                Vector3 a = rest[b], ab = end(b) - a;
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

        public Material[] Materials => Subs.ConvertAll(s => s.material).ToArray();

        public Mesh ToMesh(string name, Object container, bool skinned)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(Positions);
            mesh.SetNormals(Normals);
            mesh.SetUVs(0, Uvs);
            mesh.subMeshCount = Subs.Count;
            for (int i = 0; i < Subs.Count; i++) mesh.SetTriangles(Subs[i].triangles, i);
            if (skinned)
            {
                mesh.boneWeights = Weights.ToArray();
                var bind = new Matrix4x4[rest.Length];
                for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-rest[i]);
                mesh.bindposes = bind;
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, container);
            Debug.Log($"[SculptedSkin] {name}: {Positions.Count} vértices");
            return mesh;
        }

        public SkinnedMeshRenderer CreateRenderer(GameObject root, string name, Transform[] bones, Object container)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = ToMesh(name, container, skinned: true);
            r.sharedMaterials = Materials;
            r.bones = bones;
            r.rootBone = bones[0];
            r.localBounds = new Bounds(new Vector3(0f, -0.05f, 0f), new Vector3(1.8f, 2.2f, 1.8f));
            return r;
        }
    }
}
