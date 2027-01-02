using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Modelos hechos en Blender (ArtSource/Props/…): carga sus mallas (.bin, ya con los ejes de Unity y el origen en la articulación) y monta
    /// su material con las texturas horneadas de Art/Models/&lt;nombre&gt;. Cada script de modelado dice qué partes tiene.
    /// </summary>
    internal static class BakedProps
    {
        private static readonly Dictionary<string, Dictionary<string, Mesh>> Loaded = new();

        /// <summary>Las mallas de un modelo, guardadas en <paramref name="container"/>. Las repetidas comparten malla.</summary>
        public static Dictionary<string, Mesh> Load(string source, Object container, Action<Dictionary<string, Mesh>> prepare = null)
        {
            string key = AssetDatabase.GetAssetPath(container) + "|" + source, name = Path.GetFileNameWithoutExtension(source);
            if (Loaded.TryGetValue(key, out var made) && made.Values.AllAlive()) return made;
            made = new Dictionary<string, Mesh>();
            using (var r = new BinaryReader(File.OpenRead(source)))
                for (int k = r.ReadInt32(); k > 0; k--)
                {
                    string part = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    int n = r.ReadInt32(), t = r.ReadInt32();
                    Vector3[] V3() { var a = new Vector3[n]; for (int i = 0; i < n; i++) a[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return a; }
                    var mesh = new Mesh { name = name + "_" + part, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = V3(), normals = V3() };
                    var uv = new Vector2[n];
                    for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    mesh.uv = uv;
                    var tri = new int[t * 3];
                    for (int i = 0; i < tri.Length; i++) tri[i] = r.ReadInt32();
                    mesh.triangles = tri;
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    made[part] = mesh;
                }
            prepare?.Invoke(made); // antes de reordenar vértices: los pesos van por índice
            foreach (var mesh in made.Values)
            {
                MeshUtility.Optimize(mesh);
                AssetDatabase.AddObjectToAsset(mesh, container);
            }
            EditorUtility.SetDirty(container);
            return Loaded[key] = made;
        }

        private static bool AllAlive(this IEnumerable<Mesh> meshes)
        {
            foreach (var m in meshes) if (m == null) return false;
            return true;
        }

        /// <summary>Material con las texturas horneadas. <paramref name="tint"/> oscurece o tiñe; <paramref name="clear"/> menor que 1, cristal.</summary>
        public static Material Skin(string model, string colour = "color", string file = null, Color? tint = null, float clear = 1f)
        {
            string folder = $"Assets/_Project/Art/Models/{model}/", path = folder + (file ?? $"{model}_{colour}") + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
            var mask = Map(folder + model + "_mask.png", false); // R metal, G sombra, A brillo
            var c = tint ?? Color.white;
            m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, clear));
            m.SetTexture("_BaseMap", Map($"{folder}{model}_{colour}.png", true));
            m.SetTexture("_BumpMap", Map(folder + model + "_normal.png", false, normal: true));
            m.SetTexture("_MetallicGlossMap", mask);
            m.SetTexture("_OcclusionMap", mask);
            m.SetFloat("_Smoothness", 0.95f);
            foreach (string k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" }) m.EnableKeyword(k);
            if (clear < 1f)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One); // el brillo no se transparenta
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_BlendModePreserveSpecular", 1f);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Texture2D Map(string path, bool srgb, bool normal = false)
        {
            var i = AssetImporter.GetAtPath(path) as TextureImporter;
            if (i == null)
            {
                AssetDatabase.ImportAsset(path);
                i = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new InvalidOperationException("Falta " + path);
            }
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (i.textureType != type || !normal && i.sRGBTexture != srgb || i.anisoLevel != 4 || i.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                i.textureType = type;
                if (!normal) i.sRGBTexture = srgb;
                i.maxTextureSize = 2048;
                i.textureCompression = TextureImporterCompression.CompressedHQ;
                i.anisoLevel = 4;
                i.alphaIsTransparency = false;
                i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Una parte puesta en la escena.</summary>
        public static GameObject Put(string name, Transform parent, Mesh mesh, Material material, Vector3 at, Quaternion rotation, bool isStatic, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = rotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        /// <summary>
        /// El que se asoma (ArtSource/Props/Siluetas/siluetas.py): malla con quince huesos, sin giros en reposo. Lo mueve <see cref="World.WatcherPose"/>.
        /// </summary>
        public static Transform Watcher(Transform parent, Object container)
        {
            var names = new List<string>();
            var parents = new List<int>();
            var heads = new List<Vector3>();
            BoneWeight[] weights;
            using (var r = new BinaryReader(File.OpenRead("ArtSource/Props/Siluetas/salida/Silueta_huesos.bin")))
            {
                for (int k = r.ReadInt32(); k > 0; k--)
                {
                    names.Add(Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())));
                    parents.Add(r.ReadInt32());
                    heads.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                }
                int n = r.ReadInt32();
                weights = new BoneWeight[n];
                for (int i = 0; i < n; i++) (weights[i].boneIndex0, weights[i].boneIndex1, weights[i].boneIndex2, weights[i].boneIndex3) = (r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
                for (int i = 0; i < n; i++) (weights[i].weight0, weights[i].weight1, weights[i].weight2, weights[i].weight3) = (r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            }
            var mesh = Load("ArtSource/Props/Siluetas/salida/Silueta.bin", container, all =>
            {
                all["Figura"].boneWeights = weights;
                all["Figura"].bindposes = heads.ConvertAll(h => Matrix4x4.Translate(-h)).ToArray();
            })["Figura"];

            var root = new GameObject("Silueta").transform;
            root.SetParent(parent, false);
            var bones = new Transform[names.Count];
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = new GameObject(names[i]).transform;
                bones[i].SetParent(parents[i] < 0 ? root : bones[parents[i]], false);
                bones[i].localPosition = parents[i] < 0 ? heads[i] : heads[i] - heads[parents[i]];
            }
            var skin = new GameObject("Malla").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(root, false);
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = root;
            skin.localBounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(2.6f, 2.8f, 2.6f));
            skin.sharedMaterial = Skin("Silueta", tint: new Color(0.60f, 0.62f, 0.66f));
            skin.shadowCastingMode = ShadowCastingMode.Off;
            var so = new SerializedObject(root.gameObject.AddComponent<World.WatcherPose>());
            var list = so.FindProperty("bones");
            list.arraySize = bones.Length;
            for (int i = 0; i < bones.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = bones[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return root;
        }
    }
}
