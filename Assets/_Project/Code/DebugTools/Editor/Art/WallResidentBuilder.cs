using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Resident;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>El Residente de la pared (D-22): su cara, las paredes por las que cabe y el componente en su prefab. No toca la escena.</summary>
    internal static class WallResidentBuilder
    {
        private const string PatchesPath = "Assets/_Project/Data/World/WallPatches_Lab.asset";
        private const string FacePath = "Assets/_Project/Art/Models/ResidentWallFace.asset";
        private const string Materials = "Assets/_Project/Art/Materials/Creatures/", Textures = "Assets/_Project/Art/Textures/Creatures/";

        /// <summary>Después de regenerar el laboratorio: vuelve a buscar las paredes.</summary>
        [MenuItem("SOMETHING WAITS/Residente/Preparar paredes del laboratorio")]
        public static void Build()
        {
            BuildFace();
            BakePatches();
            var root = PrefabUtility.LoadPrefabContents(PrototypeAssetBuilder.ResidentPrefabPath);
            try
            {
                Attach(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrototypeAssetBuilder.ResidentPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Añade el componente si los assets ya existen.</summary>
        public static void Attach(GameObject root)
        {
            var patches = AssetDatabase.LoadAssetAtPath<WallPatches>(PatchesPath);
            if (patches == null) return;
            if (!root.TryGetComponent(out ResidentWallBody wall)) wall = root.AddComponent<ResidentWallBody>();
            var so = new SerializedObject(wall);
            void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Set("agent", root.GetComponent<CreatureAgent>());
            Set("animator", root.GetComponent<ResidentAnimator>());
            Set("scare", root.GetComponent<ResidentJumpscare>());
            Set("skin", root.GetComponentInChildren<SkinnedMeshRenderer>(true));
            Set("body", root.GetComponent<CapsuleCollider>());
            Set("patches", patches);
            Set("faceMesh", AssetDatabase.LoadAssetAtPath<Mesh>(FacePath));
            Set("sealedFace", AssetDatabase.LoadAssetAtPath<Material>(Materials + "resident_wall_sealed.mat"));
            Set("openFace", AssetDatabase.LoadAssetAtPath<Material>(Materials + "resident_wall_open.mat"));
            Set("dark", AssetDatabase.LoadAssetAtPath<Material>(Materials + "resident_wall_dark.mat"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material Get(string name, string shader)
        {
            string path = Materials + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), path);
            return m;
        }

        private static void BuildFace()
        {
            foreach (var name in new[] { "resident_wall_sealed", "resident_wall_open" })
            {
                var m = Get(name, "Universal Render Pipeline/Lit");
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + name + ".png"));
                m.SetFloat("_Smoothness", 0.38f);
                m.SetColor("_BaseColor", new Color(0.74f, 0.72f, 0.70f)); // la foto ya trae su luz
                if (name.EndsWith("sealed"))
                {
                    m.SetFloat("_AlphaClip", 1f);
                    m.SetFloat("_Cutoff", 0.02f);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.renderQueue = 2450;
                }
                EditorUtility.SetDirty(m);
            }
            var dark = Get("resident_wall_dark", "Universal Render Pipeline/Unlit");
            dark.SetColor("_BaseColor", new Color(0.004f, 0.004f, 0.004f));
            dark.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(dark);

            // Relieve de la lámina: óvalo con nariz, cuenca, pómulo y la grieta hundida. Mira a +Z; su derecha (+X) queda a la izquierda de la foto.
            const int W = 48, H = 64;
            const float Width = 510f, Height = 684f, Scale = 0.00064f;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            static float Bump(float x, float y, float cx, float cy, float rx, float ry) => Mathf.Exp(-((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry)));
            for (int j = 0; j <= H; j++)
                for (int i = 0; i <= W; i++)
                {
                    // Malla polar cuadrada: el borde coincide con el contorno de la cabeza.
                    float a = Mathf.Lerp(-1f, 1f, i / (float)W), b = Mathf.Lerp(-1f, 1f, j / (float)H);
                    float ex = a * Mathf.Sqrt(1f - b * b * 0.5f), ey = b * Mathf.Sqrt(1f - a * a * 0.5f);
                    float px = 247f + ex * 203f, py = 337f + ey * 318f;
                    float z = 0.185f * Mathf.Sqrt(Mathf.Max(0f, 1f - ex * ex - ey * ey));
                    z += 0.030f * Bump(px, py, 190f, 430f, 34f, 62f) + 0.012f * Bump(px, py, 110f, 262f, 80f, 26f) + 0.010f * Bump(px, py, 330f, 262f, 80f, 26f);
                    z -= 0.020f * Bump(px, py, 340f, 335f, 58f, 42f) + 0.030f * Bump(px, py, 265f, 430f, 30f, 120f);
                    z += 0.012f * Bump(px, py, 108f, 335f, 34f, 34f);
                    v.Add(new Vector3(-(px - 247f) * Scale, -(py - 337f) * Scale, z));
                    uv.Add(new Vector2(px / Width, 1f - py / Height));
                }
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int k = j * (W + 1) + i;
                    // +X va hacia la izquierda de la foto y Y hacia abajo: orden que mira a +Z.
                    tri.AddRange(new[] { k, k + W + 1, k + 1, k + 1, k + W + 1, k + W + 2 });
                }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(FacePath);
            if (mesh == null) AssetDatabase.CreateAsset(mesh = new Mesh { name = "ResidentWallFace" }, FacePath);
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            if (mesh.normals[(H / 2) * (W + 1) + W / 2].z < 0f)
            {
                tri.Reverse();
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }

        private struct Tri { public Vector3 A, B, C, Normal; public Vector2 Ua, Ub, Uc; public int Material; }

        private static void BakePatches()
        {
            var scene = EditorSceneManager.OpenScene(PrototypeAssetBuilder.LabScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
            var materials = new List<Material>();
            var tris = new List<Tri>();
            var details = new Dictionary<Vector3Int, List<Vector3>>(); // vértices visibles, en celdas de 25 cm
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || renderer == null || !renderer.enabled) continue;
                var mesh = filter.sharedMesh;
                var vs = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
                foreach (var p in vs)
                {
                    var cell = Vector3Int.FloorToInt(p * 4f);
                    if (!details.TryGetValue(cell, out var list)) details[cell] = list = new List<Vector3>();
                    list.Add(p);
                }
                // Puertas, válvulas, sensores…: estorban, pero no son pared.
                var us = mesh.uv;
                if (us.Length != vs.Length || filter.GetComponentInParent<NetworkObject>() != null) continue;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var material = renderer.sharedMaterials[Mathf.Min(s, renderer.sharedMaterials.Length - 1)];
                    if (material == null || material.renderQueue > 2500) continue;
                    int id = -1;
                    var t = mesh.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Vector3 a = vs[t[i]], b = vs[t[i + 1]], c = vs[t[i + 2]], n = Vector3.Cross(b - a, c - a);
                        if (n.magnitude < 0.3f || Mathf.Abs(n.normalized.y) > 0.02f) continue;
                        if (id < 0 && (id = materials.IndexOf(material)) < 0) { id = materials.Count; materials.Add(material); }
                        tris.Add(new Tri { A = a, B = b, C = c, Normal = n.normalized, Ua = us[t[i]], Ub = us[t[i + 1]], Uc = us[t[i + 2]], Material = id });
                    }
                }
            }

            var found = new List<WallPatches.Patch>();
            var used = new HashSet<(Vector3Int, Vector3Int)>();
            foreach (var t in tris)
                foreach (float floor in new[] { -4f, 0f, 4f })
                {
                    float y = floor + 1.3f;
                    var cut = new List<Vector3>();
                    foreach (var (p, q) in new[] { (t.A, t.B), (t.B, t.C), (t.C, t.A) })
                        if (p.y > y != q.y > y) cut.Add(Vector3.Lerp(p, q, (y - p.y) / (q.y - p.y)));
                    if (cut.Count < 2) continue;
                    Vector3 along = Vector3.Cross(Vector3.up, t.Normal).normalized;
                    float from = Vector3.Dot(cut[0], along), to = Vector3.Dot(cut[1], along);
                    if (from > to) (from, to) = (to, from);
                    for (float s = Mathf.Ceil(from / 0.4f) * 0.4f; s <= to; s += 0.4f)
                    {
                        Vector3 at = cut[0] + along * (s - Vector3.Dot(cut[0], along));
                        if (!used.Add((Vector3Int.RoundToInt(at * 10f), Vector3Int.RoundToInt(t.Normal * 10f)))) continue;
                        if (!NavMesh.SamplePosition(new Vector3(at.x, floor, at.z) + t.Normal * 0.8f, out var nav, 0.6f, NavMesh.AllAreas) || Mathf.Abs(nav.position.y - floor) > 0.4f) continue;
                        Vector3 foot = new(at.x, nav.position.y, at.z);
                        if (!Fits(foot, t.Normal, along, details) || !Map(t, foot, along, out var patch)) continue;
                        // Entera del mismo material y en el mismo plano: si a un lado cambia, se vería el recorte.
                        if (!Covered(tris, t, foot, along)) continue;
                        found.Add(patch);
                    }
                }

            var asset = AssetDatabase.LoadAssetAtPath<WallPatches>(PatchesPath);
            if (asset == null) AssetDatabase.CreateAsset(asset = ScriptableObject.CreateInstance<WallPatches>(), PatchesPath);
            asset.Scene = scene.name;
            asset.Materials = materials.ToArray();
            asset.All = found.ToArray();
            EditorUtility.SetDirty(asset);
            Debug.Log($"[WallResidentBuilder] {found.Count} trozos de pared: sótano {found.Count(p => p.Point.y < -2f)}, baja {found.Count(p => Mathf.Abs(p.Point.y) <= 2f)}, alta {found.Count(p => p.Point.y > 2f)}; de {used.Count} mirados");
        }

        private static bool Map(Tri t, Vector3 at, Vector3 along, out WallPatches.Patch patch)
        {
            // Las coordenadas de textura son lineales en el triángulo: se extienden a todo el trozo.
            Vector3 ab = t.B - t.A, ac = t.C - t.A, n = Vector3.Cross(ab, ac);
            Vector2 Uv(Vector3 p)
            {
                Vector3 ap = p - t.A;
                float v = Vector3.Dot(Vector3.Cross(ap, ac), n) / n.sqrMagnitude, w = Vector3.Dot(Vector3.Cross(ab, ap), n) / n.sqrMagnitude;
                return t.Ua + (t.Ub - t.Ua) * v + (t.Uc - t.Ua) * w;
            }
            Vector2 zero = Uv(at);
            patch = new WallPatches.Patch { Point = at, Out = t.Normal, Material = t.Material, Uv = zero, UvAlong = Uv(at + along) - zero, UvUp = Uv(at + Vector3.up) - zero };
            return patch.UvAlong.sqrMagnitude > 1e-6f && patch.UvUp.sqrMagnitude > 1e-6f;
        }

        private static bool Fits(Vector3 foot, Vector3 n, Vector3 along, Dictionary<Vector3Int, List<Vector3>> details)
        {
            foreach (float y in new[] { 0.45f, 1.0f, 1.6f, 2.15f })
                for (float x = -1.05f; x <= 1.06f; x += 0.35f)
                {
                    if (!Physics.Raycast(foot + Vector3.up * y + along * x + n * 0.55f, -n, out var hit, 0.6f, ~0, QueryTriggerInteraction.Ignore)) return false;
                    if (Mathf.Abs(hit.distance - 0.55f) > 0.025f || hit.collider.GetComponentInParent<NetworkObject>() != null) return false;
                }
            // Nada visible delante (tuberías, cuadros, carteles), aunque no choque.
            Vector3 one = foot - along * 1f + Vector3.up * 0.4f, two = foot + along * 1f + Vector3.up * 2.2f + n * 0.5f;
            Vector3Int low = Vector3Int.FloorToInt(Vector3.Min(one, two) * 4f), high = Vector3Int.FloorToInt(Vector3.Max(one, two) * 4f);
            for (int a = low.x; a <= high.x; a++)
                for (int b = low.y; b <= high.y; b++)
                    for (int c = low.z; c <= high.z; c++)
                        if (details.TryGetValue(new Vector3Int(a, b, c), out var list))
                            foreach (var p in list)
                            {
                                Vector3 to = p - foot;
                                float z = Vector3.Dot(to, n);
                                if (z > 0.004f && z < 0.5f && to.y > 0.4f && to.y < 2.2f && Mathf.Abs(Vector3.Dot(to, along)) < 0.95f) return false;
                            }
            return true;
        }

        private static bool Covered(List<Tri> tris, Tri own, Vector3 foot, Vector3 along)
        {
            foreach (var (x, y) in new[] { (-0.95f, 0.5f), (0.95f, 0.5f), (-0.95f, 1.95f), (0.95f, 1.95f), (0f, 1.95f), (0f, 0.5f) })
            {
                Vector3 p = foot + along * x + Vector3.up * y;
                bool any = false;
                foreach (var t in tris)
                {
                    if (t.Material != own.Material || Vector3.Dot(t.Normal, own.Normal) < 0.99f || Mathf.Abs(Vector3.Dot(p - t.A, t.Normal)) > 0.015f) continue;
                    float a = Vector3.Dot(Vector3.Cross(t.B - t.A, p - t.A), t.Normal), b = Vector3.Dot(Vector3.Cross(t.C - t.B, p - t.B), t.Normal), c = Vector3.Dot(Vector3.Cross(t.A - t.C, p - t.C), t.Normal);
                    if (a >= -0.01f && b >= -0.01f && c >= -0.01f) { any = true; break; }
                }
                if (!any) return false;
            }
            return true;
        }
    }
}
