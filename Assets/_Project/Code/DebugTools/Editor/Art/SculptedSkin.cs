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

        /// <summary>Multiplica el peso de un hueso en un punto: la cercanía sola pega el costado del cuerpo a un brazo que cuelga al lado.</summary>
        public Func<Vector3, int, float> Influence;

        /// <summary>Con dos huesos: cuánto sigue cada punto al segundo (0–1), en vez de repartirse por cercanía. Para bocas que se abren.</summary>
        public Func<Vector3, float> Blend;

        private readonly Vector3[] rest;
        private readonly Func<int, Vector3> end;

        public SculptedSkin(Vector3[] rest, Func<int, Vector3> end)
        {
            this.rest = rest;
            this.end = end;
        }

        private int Sub(Material material)
        {
            int sub = Subs.FindIndex(x => x.material == material);
            if (sub >= 0) return sub;
            Subs.Add((material, new List<int>()));
            return Subs.Count - 1;
        }

        /// <summary>
        /// Pieza esculpida con su propio desplegado: permite pintar una textura única (ojeras, sangre, suciedad) en su sitio.
        /// Si u da la vuelta (0–1), el triángulo que cruza la costura duplica vértices.
        /// </summary>
        public void AddMapped(Material material, Func<Vector3, float> shape, Bounds bounds, float cell, Func<Vector3, Vector2> uv, bool wraps, params int[] bones)
        {
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var tri = new List<int>();
            Extract(shape, bounds, cell, pos, nor, tri);
            if (tri.Count == 0) Debug.LogError($"[SculptedSkin] Pieza vacía: {material.name}");
            int sub = Sub(material);
            var map = new Dictionary<(int, bool), int>();
            for (int t = 0; t < tri.Count; t += 3)
            {
                float a = uv(pos[tri[t]]).x, b = uv(pos[tri[t + 1]]).x, c = uv(pos[tri[t + 2]]).x;
                bool seam = wraps && Mathf.Max(a, Mathf.Max(b, c)) - Mathf.Min(a, Mathf.Min(b, c)) > 0.5f;
                for (int k = 0; k < 3; k++)
                {
                    int src = tri[t + k];
                    var q = uv(pos[src]);
                    bool moved = seam && q.x < 0.5f;
                    if (moved) q.x += 1f;
                    if (!map.TryGetValue((src, moved), out int dst))
                    {
                        dst = Positions.Count;
                        map[(src, moved)] = dst;
                        Positions.Add(pos[src]);
                        Normals.Add(nor[src]);
                        Uvs.Add(q);
                        Weights.Add(Weigh(pos[src], bones));
                    }
                    Subs[sub].triangles.Add(dst);
                }
            }
        }

        /// <summary>
        /// Tubo afilado a lo largo de un camino: pelo, dientes, uñas, hilos. Mucho más fino que lo que permite esculpir.
        /// v va de 0 (raíz) a 1 (punta). Con dos huesos y <paramref name="stretch"/>, la raíz sigue a uno y la punta al otro.
        /// </summary>
        public void Tube(Material material, Vector3[] path, float root, float tip, int sides, float power, bool stretch, params int[] bones)
        {
            int sub = Sub(material), first = Positions.Count, n = path.Length;
            Vector3 axis = (path[1] - path[0]).normalized, side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            for (int i = 0; i < n; i++)
            {
                Vector3 next = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                side = Quaternion.FromToRotation(axis, next) * side;
                axis = next;
                Vector3 up = Vector3.Cross(axis, side);
                float t = i / (n - 1f), r = Mathf.Lerp(root, tip, Mathf.Pow(t, power));
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    Vector3 o = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Vector3 p = path[i] + o * r;
                    Positions.Add(p);
                    Normals.Add((o + axis * ((root - tip) / Mathf.Max(0.001f, Vector3.Distance(path[0], path[n - 1])))).normalized);
                    Uvs.Add(new Vector2(k / (float)sides, t));
                    Weights.Add(stretch ? new BoneWeight { boneIndex0 = bones[0], weight0 = 1f - t, boneIndex1 = bones[1], weight1 = t } : Weigh(path[i], bones));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = first + i * (sides + 1) + k, b = a + 1, c = a + sides + 1, d = c + 1;
                    Face(a, b, d);
                    Face(a, d, c);
                }

            void Face(int a, int b, int c)
            {
                bool flip = Vector3.Dot(Vector3.Cross(Positions[b] - Positions[a], Positions[c] - Positions[a]), Normals[a] + Normals[b] + Normals[c]) < 0f;
                Subs[sub].triangles.AddRange(flip ? new[] { a, c, b } : new[] { a, b, c });
            }
        }

        internal int SubOf(Material material) => Sub(material);

        /// <summary>Pieza cuya piel se pinta punto a punto en el atlas. Hay que llamar a <see cref="SkinAtlas.Bake"/> al terminar.</summary>
        public void AddPainted(SkinAtlas atlas, Painter painter, Func<Vector3, float> shape, Bounds bounds, float cell, params int[] bones)
        {
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var tri = new List<int>();
            Extract(shape, bounds, cell, pos, nor, tri);
            if (tri.Count == 0) Debug.LogError("[SculptedSkin] Pieza pintada vacía");
            var open = new float[pos.Count];
            var weights = new BoneWeight[pos.Count];
            System.Threading.Tasks.Parallel.For(0, pos.Count, i =>
            {
                // Oclusión: cuánto se acerca la propia forma al alejarse de la superficie.
                float closed = 0f, share = 0.5f;
                foreach (float h in new[] { 0.008f, 0.020f, 0.045f, 0.090f })
                {
                    closed += share * Mathf.Clamp01((h - shape(pos[i] + nor[i] * h)) / h);
                    share *= 0.75f;
                }
                open[i] = 1f - Mathf.Clamp01(closed * 1.1f);
                weights[i] = Weigh(pos[i], bones);
            });
            atlas.Add(painter, pos, nor, new List<float>(open), new List<BoneWeight>(weights), tri);
        }

        public void Add(Material material, Func<Vector3, float> shape, Bounds bounds, float cell, params int[] bones)
        {
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var tri = new List<int>();
            Extract(shape, bounds, cell, pos, nor, tri);
            if (tri.Count == 0) Debug.LogError($"[SculptedSkin] Pieza vacía: {material.name}");

            int sub = Sub(material);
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
            if (Blend != null && candidates.Length == 2)
            {
                float w = Mathf.Clamp01(Blend(p));
                return new BoneWeight { boneIndex0 = candidates[0], weight0 = 1f - w, boneIndex1 = candidates[1], weight1 = w };
            }
            var best = new List<(int bone, float weight)>();
            foreach (int b in candidates)
            {
                Vector3 a = rest[b], ab = end(b) - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = Mathf.Max(0.012f, (p - a - ab * t).magnitude);
                best.Add((b, Mathf.Pow(d, -5f) * (Influence != null ? Influence(p, b) : 1f)));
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
            EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssetIfDirty(container);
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
