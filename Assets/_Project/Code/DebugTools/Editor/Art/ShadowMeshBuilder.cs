using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SomethingWaits.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Mallas de sombra: copias del decorado fijo sin materiales, reducidas, unidas y partidas por celdas, que solo
    /// proyectan sombra. Cada luz con sombra redibujaba el decorado entero, una orden por material.
    /// Las usa <see cref="ShadowMeshes"/> al cargar la escena; no toca la escena.
    /// </summary>
    public static class ShadowMeshBuilder
    {
        private const float CellSize = 6f, StoryHeight = 4f;
        /// <summary>Límite entre plantas: algo por debajo de cada suelo (sótano -4, baja 0, alta 4).</summary>
        private const float StoryOffset = 4.25f;
        private const int Heavy = 4000;
        private const float Keep = 0.4f;
        /// <summary>Las piezas sueltas de menos triángulos (tubos, cables, patas) no se reducen: su sombra desaparecería.</summary>
        private const int Loose = 100;
        private const string PrefabFolder = "Assets/_Project/Resources/Sombras";

        private static readonly (string scene, string root, string asset)[] Targets =
        {
            ("Lab_01", "Laboratorio", "Assets/_Project/Art/Models/Sombras_Lab.asset"),
            ("Forest_01", "Bosque_Edificios", "Assets/_Project/Art/Models/Sombras_Bosque.asset"),
        };

        private sealed class Part
        {
            public string Wing;
            public int Story, X, Z, Layer, Kind; // 0 sombra, 1 doble cara, 2 recorte por alfa
            public Material Material;
            public readonly List<Vector3> Positions = new(), Normals = new();
            public readonly List<Vector2> Uvs = new();
            public readonly List<int> Indices = new();
        }

        [MenuItem("SOMETHING WAITS/Rendimiento/Generar mallas de sombra")]
        public static void Build()
        {
            try
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                foreach (var target in Targets)
                    BuildFor(EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{target.scene}.unity", OpenSceneMode.Single));
                Debug.Log("[Sombras] Terminado.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        /// <summary>Rehace las mallas de sombra de una escena abierta. En otras escenas no hace nada.</summary>
        public static void BuildFor(Scene scene)
        {
            var target = Targets.FirstOrDefault(t => t.scene == scene.name);
            if (target.scene == null) return;
            var excluded = new List<string>();
            var sources = Eligible(scene, excluded);
            if (sources.Count == 0) throw new InvalidOperationException($"[Sombras] {scene.name}: no hay decorado que sustituir bajo {target.root}. Excluidos {excluded.Count}: {string.Join("; ", excluded.Take(5))}");

            var parts = new Dictionary<(string, int, int, int, int, int, Material), Part>();
            var originals = new List<ShadowMeshes.Original>();
            long before = 0, draws = 0;
            foreach (var r in sources)
            {
                int triangles = Add(r, parts, out bool reduced, out int casting);
                before += triangles;
                draws += casting;
                originals.Add(new ShadowMeshes.Original { path = ShadowMeshes.PathOf(r.transform), bounds = r.bounds, tight = Tight(r), triangles = triangles, reduced = reduced });
            }
            Save(target.asset, scene.name, parts.Values.Where(p => p.Indices.Count > 0)
                .OrderBy(p => p.Story).ThenBy(p => p.X).ThenBy(p => p.Z).ThenBy(p => p.Kind).ToList(), originals, out var made);

            long after = made.Sum(m => m.triangles);
            Debug.Log($"[Sombras] {scene.name}: {originals.Count} originales, {before / 1000f:0}k triángulos y {draws} órdenes de dibujo -> " +
                      $"{made.Count} mallas, {after / 1000f:0}k triángulos ({100f * after / Math.Max(1, before):0} %) y {made.Count} órdenes. " +
                      $"{target.asset}: {new FileInfo(target.asset).Length / 1048576f:0.0} MB; prefab: {new FileInfo($"{PrefabFolder}/{scene.name}.prefab").Length / 1024f:0} KB");
            Debug.Log($"[Sombras] {scene.name}, celdas más grandes:\n" +
                      string.Join("\n", made.OrderByDescending(m => m.triangles).Take(10).Select(m => $"  {m.name}: {m.triangles} triángulos")));
            if (excluded.Count > 0) Debug.Log($"[Sombras] {scene.name}, siguen dando su sombra ({excluded.Count}):\n  " + string.Join("\n  ", excluded));
        }

        private static Bounds Tight(MeshRenderer r)
        {
            var matrix = r.transform.localToWorldMatrix;
            var points = r.GetComponent<MeshFilter>().sharedMesh.vertices;
            var box = new Bounds(matrix.MultiplyPoint3x4(points[0]), Vector3.zero);
            foreach (var p in points) box.Encapsulate(matrix.MultiplyPoint3x4(p));
            return box;
        }

        /// <summary>El decorado fijo de la escena cuya sombra puede darla una copia.</summary>
        public static List<MeshRenderer> Eligible(Scene scene, List<string> excluded = null)
        {
            var result = new List<MeshRenderer>();
            var target = Targets.FirstOrDefault(t => t.scene == scene.name);
            var roots = scene.GetRootGameObjects();
            var root = roots.FirstOrDefault(g => g.name == target.root);
            if (root == null) return result;
            var referenced = Referenced(roots);
            var scripts = new List<MonoBehaviour>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.isStatic) continue;
                if (r.shadowCastingMode != ShadowCastingMode.On && r.shadowCastingMode != ShadowCastingMode.TwoSided) continue;
                if (!r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                var materials = r.sharedMaterials;
                int count = Math.Min(materials.Length, filter.sharedMesh.subMeshCount);
                var casting = Enumerable.Range(0, count).Where(s => Casts(materials[s]) && filter.sharedMesh.GetTopology(s) == MeshTopology.Triangles).ToArray();
                if (casting.Length == 0) continue;

                string why = Moves(r.transform, root.transform, referenced, scripts);
                // El viento mueve los vértices según dónde está cada objeto: una copia daría otra sombra.
                if (why == null && casting.Any(s => materials[s].shader.name == "SOMETHING WAITS/Forest Foliage")) why = "follaje con viento";
                if (why != null) excluded?.Add($"{ShadowMeshes.PathOf(r.transform)}: {why}");
                else result.Add(r);
            }
            return result;
        }

        /// <summary>Lo que algún script tiene apuntado puede moverlo, apagarlo o cambiarlo.</summary>
        private static HashSet<GameObject> Referenced(GameObject[] roots)
        {
            var found = new HashSet<GameObject>();
            foreach (var script in roots.SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                if (script == null) continue;
                var property = new SerializedObject(script).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script") continue;
                    var value = property.objectReferenceValue;
                    var other = value is GameObject go ? go : value is Renderer or MeshFilter or Transform ? ((Component)value).gameObject : null;
                    if (other != null && other != script.gameObject) found.Add(other);
                }
            }
            return found;
        }

        private static string Moves(Transform at, Transform root, HashSet<GameObject> referenced, List<MonoBehaviour> scripts)
        {
            for (; at != null; at = at.parent)
            {
                if (at.TryGetComponent(out LODGroup _)) return "LODGroup";
                if (at.TryGetComponent(out Animator _)) return "Animator";
                if (at.TryGetComponent(out Rigidbody _)) return "Rigidbody";
                at.GetComponents(scripts);
                foreach (var s in scripts)
                {
                    if (s == null || s is WingVisibility || s is NoisyGround) continue;
                    if (s.GetType().Namespace == "Unity.AI.Navigation") continue;
                    return s.GetType().Name; // incluye NetworkObject
                }
                if (at != root && referenced.Contains(at.gameObject)) return $"lo referencia un script ({at.name})";
            }
            return null;
        }

        private static bool Casts(Material m)
        {
            if (m == null || m.shader == null || !m.GetShaderPassEnabled("ShadowCaster")) return false;
            var mode = new ShaderTagId("LightMode");
            var caster = new ShaderTagId("ShadowCaster");
            // En todas las variantes: en batch, sin haber dibujado nada, la activa todavía no es la de URP.
            for (int sub = 0; sub < m.shader.subshaderCount; sub++)
                for (int i = 0; i < m.shader.GetPassCountInSubshader(sub); i++)
                    if (m.shader.FindPassTagValue(sub, i, mode) == caster) return true;
            return false;
        }

        private static bool Cutout(Material m) => m.IsKeywordEnabled("_ALPHATEST_ON") || (m.renderQueue >= (int)RenderQueue.AlphaTest && m.renderQueue < 3000);

        private static bool DoubleSided(Material m) => m.HasProperty("_Cull") && m.GetFloat("_Cull") < 1.5f;

        /// <summary>Muros, suelos y techos no se reducen: una grieta dejaría pasar la luz.</summary>
        public static bool Structural(string name) =>
            name.Contains("Muro") || name.Contains("Suelo") || name.Contains("Techo") || name.StartsWith("Pasillos_") || name.StartsWith("Hueco_");

        /// <summary>Reparte los triángulos de un renderer entre las celdas. Devuelve cuántos daban sombra.</summary>
        private static int Add(MeshRenderer r, Dictionary<(string, int, int, int, int, int, Material), Part> parts, out bool reduced, out int casting)
        {
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            var materials = r.sharedMaterials;
            var matrix = r.transform.localToWorldMatrix;
            var normalMatrix = matrix.inverse.transpose;
            bool mirrored = matrix.determinant < 0f, twoSided = r.shadowCastingMode == ShadowCastingMode.TwoSided;
            var positions = mesh.vertices.Select(v => matrix.MultiplyPoint3x4(v)).ToArray();
            var normals = mesh.normals.Select(n => normalMatrix.MultiplyVector(n).normalized).ToArray();
            if (normals.Length != positions.Length) normals = new Vector3[positions.Length];
            var uvs = mesh.uv;
            var wing = r.GetComponentInParent<WingVisibility>();
            string wingPath = wing != null ? ShadowMeshes.PathOf(wing.transform) : string.Empty;

            var solid = new[] { new List<int>(), new List<int>() };
            var cutouts = new List<(Material material, int[] indices)>();
            int total = 0;
            casting = 0;
            for (int s = 0; s < Math.Min(materials.Length, mesh.subMeshCount); s++)
            {
                if (!Casts(materials[s]) || mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                var indices = mesh.GetTriangles(s);
                if (mirrored) Flip(indices);
                total += indices.Length / 3;
                casting++;
                if (Cutout(materials[s])) cutouts.Add((materials[s], indices));
                else solid[twoSided || DoubleSided(materials[s]) ? 1 : 0].AddRange(indices);
            }

            var remap = new Dictionary<(Part, int), int>();
            void Triangle(int kind, Material material, int a, int b, int c, Vector3[] at, Vector3[] normal, Vector2[] uv)
            {
                Vector3 centre = (at[a] + at[b] + at[c]) / 3f;
                var key = (wingPath, Mathf.FloorToInt((centre.y + StoryOffset) / StoryHeight), Mathf.FloorToInt(centre.x / CellSize),
                    Mathf.FloorToInt(centre.z / CellSize), r.gameObject.layer, kind, material);
                if (!parts.TryGetValue(key, out var part))
                    parts[key] = part = new Part { Wing = wingPath, Story = key.Item2, X = key.Item3, Z = key.Item4, Layer = key.Item5, Kind = kind, Material = material };
                foreach (int v in stackalloc[] { a, b, c })
                {
                    if (!remap.TryGetValue((part, v), out int index))
                    {
                        remap[(part, v)] = index = part.Positions.Count;
                        part.Positions.Add(at[v]);
                        part.Normals.Add(normal[v]);
                        if (kind == 2) part.Uvs.Add(v < uv.Length ? uv[v] : Vector2.zero);
                    }
                    part.Indices.Add(index);
                }
            }

            // Recorte por alfa: tal cual, con sus UV y su material.
            foreach (var (material, indices) in cutouts)
            {
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Triangle(2, material, indices[i], indices[i + 1], indices[i + 2], positions, normals, uvs);
                    if (twoSided && !DoubleSided(material)) Triangle(2, material, indices[i], indices[i + 2], indices[i + 1], positions, normals, uvs);
                }
            }
            remap.Clear();

            reduced = total > Heavy && !Structural(mesh.name) && !Structural(r.name) && solid[0].Count + solid[1].Count > 0;
            if (solid[0].Count + solid[1].Count == 0) return total;

            // Soldar: por posición si se va a reducir (para que simplifique); si no, solo lo idéntico.
            var welded = new List<Vector3>();
            var sums = new List<Vector3>();
            var seen = new Dictionary<(Vector3Int, Vector3Int), int>();
            var target = new int[positions.Length];
            Array.Fill(target, -1);
            foreach (var list in solid)
                for (int i = 0; i < list.Count; i++)
                {
                    int v = list[i];
                    if (target[v] < 0)
                    {
                        var key = (Vector3Int.RoundToInt(positions[v] * 10000f), reduced ? Vector3Int.zero : Vector3Int.RoundToInt(normals[v] * 100f));
                        if (!seen.TryGetValue(key, out int index))
                        {
                            seen[key] = index = welded.Count;
                            welded.Add(positions[v]);
                            sums.Add(Vector3.zero);
                        }
                        target[v] = index;
                        sums[index] += normals[v];
                    }
                    list[i] = target[v];
                }
            var temp = new Mesh { name = mesh.name, indexFormat = IndexFormat.UInt32 };
            try
            {
                temp.SetVertices(welded);
                temp.SetNormals(sums.Select(n => n.normalized).ToList());
                // Sin submallas vacías: el simplificador no las necesita.
                var clean = new[] { WithArea(solid[0]), WithArea(solid[1]) };
                var loose = new[] { new List<int>(), new List<int>() };
                if (reduced) TakeLoose(clean, loose, welded.Count);
                Vector3[] weldedAt = temp.vertices, weldedNormal = temp.normals;
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i < loose[k].Count; i += 3)
                        Triangle(k, null, loose[k][i], loose[k][i + 1], loose[k][i + 2], weldedAt, weldedNormal, Array.Empty<Vector2>());
                remap.Clear();
                var kinds = new[] { 0, 1 }.Select(k => (kind: k, indices: clean[k])).Where(k => k.indices.Count > 0).ToArray();
                if (kinds.Length == 0) return total;
                temp.subMeshCount = kinds.Length;
                for (int s = 0; s < kinds.Length; s++) temp.SetTriangles(kinds[s].indices, s);

                int level = 0;
                if (reduced)
                {
                    MeshLodUtility.GenerateMeshLods(temp);
                    long Count(int l) => Enumerable.Range(0, kinds.Length).Sum(s => (long)temp.GetIndexCount(s, l)) / 3;
                    float wanted = Count(0) * Keep;
                    for (int l = 1; l < temp.lodCount; l++)
                        if (Count(l) > 0 && Math.Abs(Count(l) - wanted) < Math.Abs(Count(level) - wanted)) level = l;
                    reduced = level > 0;
                }
                var at = temp.vertices;
                var normal = temp.normals;
                for (int s = 0; s < kinds.Length; s++)
                {
                    var indices = level > 0 ? temp.GetTriangles(s, level, true) : temp.GetTriangles(s);
                    for (int i = 0; i < indices.Length; i += 3)
                        Triangle(kinds[s].kind, null, indices[i], indices[i + 1], indices[i + 2], at, normal, Array.Empty<Vector2>());
                }
            }
            finally { Object.DestroyImmediate(temp); }
            return total;
        }

        /// <summary>Pasa a <paramref name="loose"/> los triángulos de las piezas sueltas pequeñas (unidas por sus vértices soldados).</summary>
        private static void TakeLoose(List<int>[] solid, List<int>[] loose, int vertices)
        {
            var parent = new int[vertices];
            for (int i = 0; i < vertices; i++) parent[i] = i;
            int Root(int v)
            {
                while (parent[v] != v) v = parent[v] = parent[parent[v]];
                return v;
            }
            foreach (var list in solid)
                for (int i = 0; i < list.Count; i += 3)
                {
                    int a = Root(list[i]);
                    parent[Root(list[i + 1])] = a;
                    parent[Root(list[i + 2])] = a;
                }
            var size = new int[vertices];
            foreach (var list in solid)
                for (int i = 0; i < list.Count; i += 3) size[Root(list[i])]++;
            for (int k = 0; k < solid.Length; k++)
            {
                var big = new List<int>(solid[k].Count);
                for (int i = 0; i < solid[k].Count; i += 3)
                    (size[Root(solid[k][i])] <= Loose ? loose[k] : big).AddRange(new[] { solid[k][i], solid[k][i + 1], solid[k][i + 2] });
                solid[k] = big;
            }
        }

        private static void Flip(int[] indices)
        {
            for (int i = 0; i < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        }

        /// <summary>Sin los triángulos que la soldadura dejó sin área.</summary>
        private static List<int> WithArea(List<int> indices)
        {
            var kept = new List<int>(indices.Count);
            for (int i = 0; i < indices.Count; i += 3)
            {
                int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                if (a == b || b == c || a == c) continue;
                kept.Add(a);
                kept.Add(b);
                kept.Add(c);
            }
            return kept;
        }

        private static void Save(string assetPath, string scene, List<Part> parts, List<ShadowMeshes.Original> originals, out List<(string name, int triangles)> made)
        {
            var container = PrototypeAssetBuilder.MeshContainer(assetPath);
            var plain = new[] { Plain(container, "Sombra", CullMode.Back), Plain(container, "SombraDoble", CullMode.Off) };
            made = new List<(string, int)>();
            var stage = EditorSceneManager.NewPreviewScene(); // para no ensuciar la escena abierta
            try
            {
                var root = new GameObject(scene);
                SceneManager.MoveGameObjectToScene(root, stage);
                var holder = new GameObject("Celdas");
                holder.transform.SetParent(root.transform, false);
                var cells = new List<ShadowMeshes.Cell>();
                var names = new Dictionary<string, int>();
                foreach (var part in parts)
                {
                    string name = $"P{part.Story}_{part.X}_{part.Z}_{(part.Kind == 0 ? "Sombra" : part.Kind == 1 ? "Doble" : part.Material.name)}";
                    names.TryGetValue(name, out int repeated);
                    names[name] = repeated + 1;
                    if (repeated > 0) name += "_" + repeated;

                    var mesh = ToMesh(name, part);
                    AssetDatabase.AddObjectToAsset(mesh, container);
                    // Solo hace falta en la gráfica: legible, Unity guardaría otra copia en la memoria.
                    var stored = new SerializedObject(mesh);
                    stored.FindProperty("m_IsReadable").boolValue = false;
                    stored.ApplyModifiedPropertiesWithoutUndo();
                    var go = new GameObject(name) { layer = part.Layer };
                    go.transform.SetParent(holder.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = part.Kind == 2 ? part.Material : plain[part.Kind];
                    renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    renderer.allowOcclusionWhenDynamic = false;
                    cells.Add(new ShadowMeshes.Cell { renderer = renderer, wing = part.Wing });
                    made.Add((name, part.Indices.Count / 3));
                }
                root.AddComponent<ShadowMeshes>().Set(originals.ToArray(), cells.ToArray(), holder);
                EditorUtility.SetDirty(container);
                AssetDatabase.SaveAssetIfDirty(container);
                if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/_Project/Resources", "Sombras");
                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{scene}.prefab", out bool saved);
                if (!saved) throw new IOException($"[Sombras] No se pudo guardar el prefab de {scene}.");
            }
            finally { EditorSceneManager.ClosePreviewScene(stage); }
        }

        private static Material Plain(Object container, string name, CullMode cull)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetFloat("_Cull", (float)cull);
            AssetDatabase.AddObjectToAsset(material, container);
            return material;
        }

        private static Mesh ToMesh(string name, Part part)
        {
            int count = part.Positions.Count;
            var mesh = new Mesh { name = name, indexFormat = count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            var layout = new List<VertexAttributeDescriptor>
            {
                new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4, 1),
            };
            if (part.Kind == 2) layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 2));
            mesh.SetVertexBufferParams(count, layout.ToArray());
            mesh.SetVertexBufferData(part.Positions, 0, 0, count, 0);
            mesh.SetVertexBufferData(part.Normals.Select(n => new Color32(Signed(n.x), Signed(n.y), Signed(n.z), 0)).ToArray(), 0, 0, count, 1);
            if (part.Kind == 2) mesh.SetVertexBufferData(part.Uvs, 0, 0, count, 2);
            mesh.SetTriangles(part.Indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static byte Signed(float v) => unchecked((byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f));
    }
}
