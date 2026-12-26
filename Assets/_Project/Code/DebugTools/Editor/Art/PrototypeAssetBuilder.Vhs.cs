using System.Collections.Generic;
using SomethingWaits.Inventory;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Las dos cintas VHS del bosque y el televisor donde se ven (usuario, 2026-12-26). Carrito, vídeo, televisor y cinta, modelados en Blender
    /// (ArtSource/Props/Televisor y Cinta); las películas las monta Tools/make-vhs-tapes.py con lo rodado en el laboratorio.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string FilmFolder = "Assets/_Project/Art/Video", TapeMeshesPath = "Assets/_Project/Art/Models/Cinta/Cintas.asset";

        /// <summary>En el Archivo de la estación, contra la pared del fondo y de cara a la puerta.</summary>
        private static readonly Vector3 TelevisionAt = new(1.0f, 0f, 9.45f); // a la izquierda queda la puerta de atrás

        private static GameObject TapeModel(string name, string label, Object container)
        {
            EnsureFolder(ItemModelFolder);
            var parts = BakedProps.Load("ArtSource/Props/Cinta/salida/Cinta.bin", container);
            var root = new GameObject(name);
            BakedProps.Put("Cinta", root.transform, parts["Cuerpo"], BakedProps.Skin("Cinta"), Vector3.zero, Quaternion.identity, isStatic: false);
            // La etiqueta, pegada en el rebaje.
            const float w = 0.0375f, d = 0.0310f, y = 0.02495f, z0 = 0.006f;
            var sticker = new Mesh
            {
                name = name + "_Etiqueta",
                vertices = new[] { V(-w, y, z0 - d), V(w, y, z0 - d), V(w, y, z0 + d), V(-w, y, z0 + d) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
            sticker.RecalculateNormals();
            sticker.RecalculateTangents();
            AssetDatabase.AddObjectToAsset(sticker, container);
            BakedProps.Put("Etiqueta", root.transform, sticker, M.Image(label), Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static VideoClip Film(string name)
        {
            string path = $"{FilmFolder}/{name}.mp4";
            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(path);
            if (clip != null) return clip;
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<VideoClip>(path) ?? throw new System.InvalidOperationException($"Falta {path}: python Tools/make-vhs-tapes.py");
        }

        private static void BuildVhs(GameObject pickupPrefab)
        {
            var meshes = MeshContainer(TapeMeshesPath);
            SetModel(welcomeTapeItem, TapeModel("Model_CintaBienvenida", "etiqueta_cinta_1", meshes), null);
            SetModel(escapeTapeItem, TapeModel("Model_CintaCierre", "etiqueta_cinta_2", meshes), null);
            EditorUtility.SetDirty(meshes);
            AssetDatabase.SaveAssetIfDirty(meshes);
            HoldLikeInRealLife();

            // La primera, junto al fuego de la acampada; la otra se la llevó alguien al búnker.
            var c = plan.camp;
            float x = c.cx - 1.35f, z = c.cz + 1.55f;
            Pickup(labDynamic, pickupPrefab, "CintaBienvenida", welcomeTapeItem, V(x, GroundHeight(x, z) + 0.01f, z)).transform.rotation = Quaternion.Euler(0f, 24f, 0f);
            Pickup(labDynamic, pickupPrefab, "CintaCierre", escapeTapeItem, V(31.25f, 0.775f, 35.2f)).transform.rotation = Quaternion.Euler(0f, -14f, 0f);

            var root = Interactive("Televisor_VHS", TelevisionAt, 0f, out var audio);
            var box = root.AddComponent<BoxCollider>();
            box.center = V(0f, 0.70f, 0.02f);
            box.size = V(0.86f, 1.40f, 0.62f);
            var parts = BakedProps.Load("ArtSource/Props/Televisor/salida/Televisor.bin", labMeshes);
            BakedProps.Put("Cuerpo", root.transform, parts["Cuerpo"], BakedProps.Skin("Televisor"), Vector3.zero, Quaternion.identity, isStatic: false);

            // Antena de cuernos y reloj sin poner en hora.
            var m = new PropMesh();
            foreach (float s in new[] { -1f, 1f })
            {
                m.Cylinder(M.MetalBare, V(s * 0.02f, 1.385f, 0.03f), V(s * 0.26f, 1.79f, 0.09f), 0.0028f, 8);
                m.Sphere(M.MetalBare, V(s * 0.26f, 1.79f, 0.09f), 0.006f, 8);
            }
            Digits(m, "12:00", V(0.112f, 0.823f, -0.1735f), 0.0072f, M.GlowCyan);
            var extra = new GameObject("Antena_y_reloj");
            extra.transform.SetParent(root.transform, false);
            m.Fill(extra, labMeshes);
            var clock = PointLight(root.transform, V(0.112f, 0.83f, -0.24f), new Color(0.35f, 0.9f, 1f), 0.35f, 1.1f);
            clock.name = "Brillo_Reloj";

            var screen = BakedProps.Put("Pantalla", root.transform, ScreenMesh(0.436f, 0.336f, 0.020f), null, V(-0.068f, 1.125f, -0.158f), Quaternion.identity, isStatic: false, shadows: false);
            screen.GetComponent<Renderer>().sharedMaterial = ScreenMaterial();
            var glow = PointLight(root.transform, V(-0.068f, 1.15f, -0.62f), new Color(0.72f, 0.84f, 1f), 2.6f, 5.5f);
            glow.name = "Luz_Pantalla";
            glow.enabled = false;

            var tape = BakedProps.Put("Cinta_Entrando", root.transform, BakedProps.Load("ArtSource/Props/Cinta/salida/Cinta.bin", meshes)["Cuerpo"], BakedProps.Skin("Cinta"), V(-0.09f, 0.81f, -0.30f), Quaternion.identity, isStatic: false);
            tape.SetActive(false);
            // Tres más, en la balda de abajo: no son de nadie.
            foreach (var (tx, ty, tz, yaw) in new[] { (-0.20f, 0.311f, -0.02f, 8f), (-0.19f, 0.337f, -0.01f, -5f), (0.12f, 0.311f, 0.04f, 62f) })
                BakedProps.Put("Cinta_Vieja", root.transform, tape.GetComponent<MeshFilter>().sharedMesh, BakedProps.Skin("Cinta"), V(tx, ty, tz), Quaternion.Euler(0f, yaw, 0f), isStatic: false);

            var speaker = AddAudio(root);
            speaker.minDistance = 2f;
            speaker.maxDistance = 16f;
            speaker.volume = 0.9f;

            var player = root.AddComponent<VhsPlayer>();
            SetRef(player, "audioSource", audio);
            SetRef(player, "catalog", catalog);
            SetRef(player, "screen", screen.GetComponent<Renderer>());
            SetRef(player, "glow", glow);
            SetRef(player, "speaker", speaker);
            SetRef(player, "cassette", tape.transform);
            var so = new SerializedObject(player);
            so.FindProperty("cassetteOut").vector3Value = V(-0.09f, 0.810f, -0.30f);
            so.FindProperty("cassetteIn").vector3Value = V(-0.09f, 0.810f, -0.10f);
            var list = so.FindProperty("tapes");
            var all = new List<(ItemDefinition item, string title, VideoClip film)> { (welcomeTapeItem, "Bienvenida", Film("cinta_1")), (escapeTapeItem, "Noche del cierre", Film("cinta_2")) };
            list.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Item").objectReferenceValue = all[i].item;
                e.FindPropertyRelative("Title").stringValue = all[i].title;
                e.FindPropertyRelative("Film").objectReferenceValue = all[i].film;
                e.FindPropertyRelative("Seconds").floatValue = (float)all[i].film.length;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Vidrio del tubo: abombado y con la imagen entera.</summary>
        private static Mesh ScreenMesh(float width, float height, float bulge)
        {
            const int nx = 16, ny = 12;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float a = i / (float)nx * 2f - 1f, b = j / (float)ny * 2f - 1f;
                    v.Add(V(a * width * 0.5f, b * height * 0.5f, -bulge * (1f - 0.5f * (a * a + b * b))));
                    uv.Add(new Vector2(a * 0.5f + 0.5f, b * 0.5f + 0.5f));
                    if (i == nx || j == ny) continue;
                    int k = j * (nx + 1) + i;
                    tri.AddRange(new[] { k, k + nx + 1, k + 1, k + 1, k + nx + 1, k + nx + 2 });
                }
            var mesh = new Mesh { name = "Pantalla_Tubo", vertices = v.ToArray(), uv = uv.ToArray(), triangles = tri.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, labMeshes);
            return mesh;
        }

        private static Material ScreenMaterial()
        {
            const string path = "Assets/_Project/Art/Models/Televisor/Televisor_Pantalla.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")), path);
            mat.SetColor("_BaseColor", new Color(0.012f, 0.014f, 0.016f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Cifras de siete segmentos, mirando a −Z.</summary>
        private static void Digits(PropMesh m, string text, Vector3 centre, float size, Material lit)
        {
            string[] on = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcfgd" };
            float x = -(text.Length - 1) * size * 0.75f;
            foreach (char ch in text)
            {
                var at = centre + V(x, 0f, 0f);
                float w = size * 0.5f, t = size * 0.13f;
                void Bar(float bx, float by, float bw, float bh) => m.Box(lit, at + V(bx, by, 0f), V(bw, bh, 0.001f), 0f);
                if (ch == ':') { Bar(0f, w * 0.6f, t * 1.4f, t * 1.4f); Bar(0f, -w * 0.6f, t * 1.4f, t * 1.4f); }
                else
                    foreach (char s in on[ch - '0'])
                        switch (s)
                        {
                            case 'a': Bar(0f, size, size, t); break;
                            case 'g': Bar(0f, 0f, size, t); break;
                            case 'd': Bar(0f, -size, size, t); break;
                            case 'b': Bar(w, w, t, size); break;
                            case 'c': Bar(w, -w, t, size); break;
                            case 'e': Bar(-w, -w, t, size); break;
                            case 'f': Bar(-w, w, t, size); break;
                        }
                x += size * 1.5f;
            }
        }
    }
}
