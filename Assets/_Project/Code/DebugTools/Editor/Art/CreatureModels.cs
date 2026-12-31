using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SomethingWaits.Creatures.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Cuerpos de las criaturas hechos en Blender (ArtSource/Creatures/Rediseno). El esqueleto es el de siempre: sus animadores,
    /// su inteligencia y su red no cambian. Export saca los cuerpos esculpidos por código, que son el punto de partida en Blender.
    /// </summary>
    public static partial class CreatureModels
    {
        public const string Source = "ArtSource/Creatures/Rediseno/";
        public static readonly string[] Names = { "Tracker", "Guest", "Observer", "Climber", "Resident", "Goat", "Swine", "Hound" };
        private static string Prefab(string name) => $"Assets/_Project/Prefabs/Creatures/{name}.prefab";

        /// <summary>Malla en reposo, pesos y huesos de cada criatura.</summary>
        public static void Export()
        {
            Directory.CreateDirectory(Source + "reposo");
            foreach (string name in Names.Where(n => n is not ("Swine" or "Hound"))) // estos nacieron en Blender: no hay cuerpo por código que sacar
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab(name));
                using var w = new BinaryWriter(File.Create($"{Source}reposo/{name}.bin"));
                var parts = root.GetComponentsInChildren<Renderer>(true).Where(r => r is SkinnedMeshRenderer || r.TryGetComponent<MeshFilter>(out _)).ToArray();
                w.Write(parts.Length);
                foreach (var r in parts)
                {
                    var skin = r as SkinnedMeshRenderer;
                    var mesh = skin != null ? skin.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
                    w.Write(r.name);
                    w.Write(skin != null);
                    var at = skin != null ? Matrix4x4.identity : root.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    w.Write(mesh.vertexCount);
                    foreach (var v in mesh.vertices) Write(w, at.MultiplyPoint3x4(v));
                    var bones = skin != null ? skin.bones : new Transform[0];
                    w.Write(bones.Length);
                    foreach (var b in bones)
                    {
                        w.Write(b.name);
                        w.Write(System.Array.IndexOf(bones, b.parent));
                        Write(w, root.transform.InverseTransformPoint(b.position));
                    }
                    if (skin == null) continue;
                    foreach (var b in mesh.bindposes) Write(w, -(Vector3)b.GetColumn(3));
                    foreach (var b in mesh.boneWeights)
                    {
                        w.Write(b.boneIndex0); w.Write(b.boneIndex1); w.Write(b.boneIndex2); w.Write(b.boneIndex3);
                        w.Write(b.weight0); w.Write(b.weight1); w.Write(b.weight2); w.Write(b.weight3);
                    }
                }
                Debug.Log($"[Criaturas] {name}: " + string.Join(", ", parts.Select(r => $"{r.name} {(r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh).triangles.Length / 3} tri en {r.transform.parent.name}")));
            }
        }

        // ---------- instalar ----------

        [Serializable] private class Bone { public string nombre; public int padre; public float x, y, z; public float[] giro; }
        [Serializable] private class Chain { public int[] huesos; public float x, y, z; }
        [Serializable] private class Info { public Bone[] huesos; public Chain[] cadenas; public float emision; public float[] abre; public int propios; public int dientes; }

        private static string Folder(string name) => $"Assets/_Project/Art/Creatures/{name}/";
        private static Info Read(string name) => JsonUtility.FromJson<Info>(File.ReadAllText($"{Source}salida/{name}.json"));

        /// <summary>Pone los cuerpos de Blender en los prefabs y en las copias de la cinemática final. Repetible.</summary>
        public static void Install() => Install(Names);

        private static void Install(string[] which)
        {
            foreach (string name in which.Where(n => File.Exists($"{Source}salida/{n}.json")))
            {
                Skin(name);
                var root = PrefabUtility.LoadPrefabContents(Prefab(name));
                try
                {
                    Dress(name, root.transform, true);
                    PrefabUtility.SaveAsPrefabAsset(root, Prefab(name));
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                if (!AssetDatabase.GetDependencies(path, true).Any(d => which.Any(n => d == Old(n) || d == Folder(n) + n + ".asset"))) continue;
                var scene = EditorSceneManager.OpenScene(path);
                int count = 0;
                foreach (var skin in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SkinnedMeshRenderer>(true)).ToArray())
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(skin)) continue;
                    string mesh = AssetDatabase.GetAssetPath(skin.sharedMesh), name = which.FirstOrDefault(n => mesh == Old(n) || mesh == Folder(n) + n + ".asset");
                    if (name == null || !File.Exists($"{Source}salida/{name}.json")) continue;
                    Dress(name, skin.transform.parent.parent, false);
                    count++;
                }
                if (count > 0) EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Criaturas] {path}: {count} copias");
            }
        }

        /// <summary>Solo la malla y el material del Huésped, después de cara_huesped.py. Los huesos no cambian: los prefabs y las escenas tampoco.</summary>
        public static void RefreshGuest()
        {
            Skin("Guest");
            AssetDatabase.SaveAssets();
        }

        /// <summary>El Huésped entero, después de juego.py y cara_huesped.py: malla, material, huesos del prefab y copias de las escenas. No toca a las demás.</summary>
        public static void InstallGuest() => Install(new[] { "Guest" });

        private static string Old(string name) => $"Assets/_Project/Art/Models/{name}.asset";

        /// <summary>Viste un cuerpo ya montado: mueve sus huesos a las proporciones nuevas, añade los que cuelgan y cambia malla y material.</summary>
        public static void Dress(string name, Transform root, bool prefab)
        {
            if (!File.Exists($"{Source}salida/{name}.json")) return; // sin el modelo de Blender se queda el esculpido por código
            var info = Read(name);
            var skin = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body");
            var model = skin.transform.parent;
            var have = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) have.TryAdd(t.name, t);
            var bones = new Transform[info.huesos.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                var b = info.huesos[i];
                if (!have.TryGetValue(b.nombre, out bones[i])) bones[i] = new GameObject(b.nombre).transform;
                bones[i].gameObject.layer = skin.gameObject.layer;
                bones[i].SetParent(b.padre < 0 ? model : bones[b.padre], false);
                var turn = b.giro != null && b.giro.Length == 4 ? new Quaternion(b.giro[0], b.giro[1], b.giro[2], b.giro[3]) : Quaternion.identity;
                bones[i].SetPositionAndRotation(model.TransformPoint(new Vector3(b.x, b.y, b.z)), model.rotation);
                bones[i].localRotation = turn;
            }
            foreach (var (key, t) in have) // de una versión anterior
                if (t != null && (key.StartsWith(CreatureDangle.Prefix) || key.StartsWith("Ojo_")) && !bones.Contains(t)) Object.DestroyImmediate(t.gameObject);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder(name) + name + ".asset");
            skin.sharedMesh = mesh;
            skin.sharedMaterials = new[] { name, name + "_dientes" }.Take(mesh.subMeshCount).Select(n => AssetDatabase.LoadAssetAtPath<Material>(Folder(name) + n + ".mat")).ToArray();
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.quality = SkinQuality.Bone4;
            var box = mesh.bounds;
            box.center -= model.InverseTransformPoint(bones[0].position);
            box.Expand(Mathf.Max(1.2f, box.size.magnitude * 0.45f));
            skin.localBounds = box;

            var hang = model.GetComponent<CreatureDangle>();
            if (hang == null) hang = model.gameObject.AddComponent<CreatureDangle>();
            var so = new SerializedObject(hang);
            so.FindProperty("skin").objectReferenceValue = skin;
            var list = so.FindProperty("strands");
            list.arraySize = info.cadenas.Length;
            for (int i = 0; i < info.cadenas.Length; i++)
            {
                var c = info.cadenas[i];
                var e = list.GetArrayElementAtIndex(i);
                var row = e.FindPropertyRelative("Bones");
                row.arraySize = c.huesos.Length;
                for (int k = 0; k < c.huesos.Length; k++) row.GetArrayElementAtIndex(k).objectReferenceValue = bones[c.huesos[k]];
                var last = info.huesos[c.huesos[^1]];
                e.FindPropertyRelative("Tip").vector3Value = new Vector3(c.x - last.x, c.y - last.y, c.z - last.z);
                string kind = last.nombre.Split('_')[1];
                (e.FindPropertyRelative("Stiff").floatValue, e.FindPropertyRelative("Limit").floatValue) = kind switch
                {
                    "lengua" when name == "Climber" => (0.02f, 170f), // vive boca abajo: todo le cae hacia la cabeza
                    _ when name == "Climber" => (0.012f, 175f),
                    "mandil" => (0.02f, 96f), // en reposo va pegado a la tripa: a cuatro patas cae hasta casi el suelo
                    "pelo" => (0.10f, 38f),
                    "tiras" when name == "Hound" => (0.22f, 45f), // la cadena y la placa: pesan
                    "tiras" => (0.05f, 70f),
                    "lengua" => (0.12f, 30f),
                    _ => (0.012f, 110f), // baba y sangre: siempre hacia el suelo
                };
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // El animador mueve el cuerpo y los ojos; lo que cuelga va por su cuenta.
            var animator = root.GetComponentsInChildren<IPuppetAnimator>(true).FirstOrDefault() as MonoBehaviour;
            if (animator != null)
            {
                var a = new SerializedObject(animator);
                var moved = bones.Where(b => !b.name.StartsWith(CreatureDangle.Prefix)).ToArray();
                var array = a.FindProperty("bones");
                array.arraySize = moved.Length;
                for (int i = 0; i < moved.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = moved[i];
                string moves = $"{Folder(name)}Movimientos_{name}.bytes";
                var file = a.FindProperty("motions");
                if (file != null && File.Exists(moves)) file.objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(moves);
                var door = a.FindProperty("door");
                if (door != null && info.abre != null && info.abre.Length == 9)
                    door.quaternionValue = Quaternion.LookRotation(new Vector3(info.abre[2], info.abre[5], info.abre[8]), new Vector3(info.abre[1], info.abre[4], info.abre[7]));
                a.ApplyModifiedPropertiesWithoutUndo();
            }
            if (prefab) Debug.Log($"[Criaturas] {name}: {mesh.triangles.Length / 3} triángulos, {bones.Length} huesos, {info.cadenas.Length} colgantes");
        }

        /// <summary>Malla y material a partir de lo que deja juego.py.</summary>
        internal static void Skin(string name)
        {
            AssetDatabase.Refresh();
            var info = Read(name);
            using var r = new BinaryReader(File.OpenRead($"{Source}salida/{name}.bin"));
            int n = r.ReadInt32(), t = r.ReadInt32();
            Vector3[] V3() { var a = new Vector3[n]; for (int i = 0; i < n; i++) a[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return a; }
            var made = new Mesh { name = name, indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            made.vertices = V3();
            made.normals = V3();
            var uv = new Vector2[n];
            for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            made.uv = uv;
            var w = new BoneWeight[n];
            for (int i = 0; i < n; i++) { w[i].boneIndex0 = r.ReadInt32(); w[i].boneIndex1 = r.ReadInt32(); w[i].boneIndex2 = r.ReadInt32(); w[i].boneIndex3 = r.ReadInt32(); }
            for (int i = 0; i < n; i++) { w[i].weight0 = r.ReadSingle(); w[i].weight1 = r.ReadSingle(); w[i].weight2 = r.ReadSingle(); w[i].weight3 = r.ReadSingle(); }
            made.boneWeights = w;
            var tri = new int[t * 3];
            for (int i = 0; i < tri.Length; i++) tri[i] = r.ReadInt32();
            // Los dientes que brillan van los últimos y con su propio material.
            made.subMeshCount = info.dientes > 0 ? 2 : 1;
            made.SetTriangles(tri, 0, (t - info.dientes) * 3, 0);
            if (info.dientes > 0) made.SetTriangles(tri, (t - info.dientes) * 3, info.dientes * 3, 1);
            made.bindposes = info.huesos.Select(b => Matrix4x4.Translate(new Vector3(-b.x, -b.y, -b.z))).ToArray();
            made.RecalculateTangents();
            made.RecalculateBounds();
            MeshUtility.Optimize(made);
            MeshLodBuilder.Generate(made);
            string path = Folder(name) + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (asset == null) AssetDatabase.CreateAsset(made, path);
            else
            {
                EditorUtility.CopySerialized(made, asset);
                EditorUtility.SetDirty(asset);
                Object.DestroyImmediate(made);
            }

            string file = Folder(name) + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), file);
            var mask = Map(name, "mask"); // R metal, A brillo
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", Map(name, "color"));
            m.SetTexture("_BumpMap", Map(name, "normal"));
            m.SetTexture("_MetallicGlossMap", mask);
            m.SetFloat("_Smoothness", 0.92f);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            if (info.emision > 0f)
            {
                m.SetTexture("_EmissionMap", Map(name, "emision"));
                m.SetColor("_EmissionColor", Color.white * Mathf.Min(info.emision, 6f));
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // con None, URP quita la emisión
            }
            if (Furry(name))
            {
                // Mechones: tiras con la punta recortada, que se ven por las dos caras.
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", FurCutoff);
                m.SetFloat("_AlphaToMask", 1f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(m);
            if (info.dientes == 0) return;
            string bite = Folder(name) + name + "_dientes.mat";
            var teeth = AssetDatabase.LoadAssetAtPath<Material>(bite);
            if (teeth == null) AssetDatabase.CreateAsset(teeth = new Material(m), bite);
            teeth.CopyPropertiesFromMaterial(m);
            teeth.SetTexture("_EmissionMap", null); // brilla el diente entero, con el color que le dé el animador
            teeth.SetColor("_EmissionColor", Color.black);
            teeth.EnableKeyword("_EMISSION");
            teeth.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(teeth);
        }

        private const float FurCutoff = 0.35f;
        private static bool Furry(string name) => name == "Hound";

        private static Texture2D Map(string name, string map)
        {
            string path = $"{Folder(name)}{name}_{map}.png";
            var i = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new InvalidOperationException("Falta " + path);
            var type = map == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            int size = map == "emision" ? 1024 : 2048;
            bool color = map is "color" or "emision", fur = map == "color" && Furry(name);
            bool mips = !(map == "emision" && Furry(name)); // reducida, el rojo de los ojos mancharía el pelo de al lado
            if (i.textureType != type || i.maxTextureSize != size || type == TextureImporterType.Default && i.sRGBTexture != color || i.textureCompression != TextureImporterCompression.CompressedHQ || i.mipMapsPreserveCoverage != fur || i.mipmapEnabled != mips)
            {
                i.textureType = type;
                if (type == TextureImporterType.Default) i.sRGBTexture = color;
                i.maxTextureSize = size;
                i.textureCompression = TextureImporterCompression.CompressedHQ;
                i.anisoLevel = 4;
                i.mipmapEnabled = mips;
                i.streamingMipmaps = mips; // de lejos solo se carga lo pequeño
                i.alphaIsTransparency = false;
                i.mipMapsPreserveCoverage = fur; // de lejos no se queda calvo
                if (fur) i.alphaTestReferenceValue = FurCutoff;
                i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Write(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    }
}
