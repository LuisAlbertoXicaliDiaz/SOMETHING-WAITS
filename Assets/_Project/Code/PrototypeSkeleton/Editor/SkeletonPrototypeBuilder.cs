using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SomethingWaits.PrototypeSkeleton.Editor
{
    /// <summary>
    /// Monta la prueba técnica de esqueletos: importa los FBX, crea los maniquíes y una escena aparte.
    /// Lee Player.prefab, Proto_NetworkTest y Lab_01, pero no guarda nada en ellos.
    /// </summary>
    public static class SkeletonPrototypeBuilder
    {
        public const string Folder = "Assets/_Project/Prototypes/SkeletonBridge";
        public const string ScenePath = Folder + "/Prueba_Esqueletos.unity";
        private static readonly string[] Models = { "Maniqui_Hombre", "Maniqui_Mujer", "Maniqui_Hombre_PoseT", "Maniqui_Hombre_25k" };

        [MenuItem("SOMETHING WAITS/Prototipo/Prueba de esqueletos: regenerar")]
        public static void Build()
        {
            foreach (var m in Models) Import($"{Folder}/Models/{m}.fbx");
            var prefabs = Models.Select(BuildMannequin).ToArray();
            BuildScene(prefabs);
            AssetDatabase.SaveAssets();
            Debug.Log("[ESQ] prueba montada");
        }

        private static void Import(string path)
        {
            var i = (ModelImporter)AssetImporter.GetAtPath(path);
            i.globalScale = 1f;
            i.useFileUnits = true;
            i.bakeAxisConversion = true;
            i.importCameras = i.importLights = i.importBlendShapes = i.addCollider = false;
            i.importNormals = ModelImporterNormals.Import;
            i.importTangents = ModelImporterTangents.CalculateMikk;
            i.isReadable = true; // solo para poder medir la deformación en la prueba
            i.animationType = ModelImporterAnimationType.Generic;
            i.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            i.optimizeGameObjects = false;
            i.optimizeBones = false; // «Strip Bones»
            i.importAnimation = false;
            i.materialImportMode = ModelImporterMaterialImportMode.None;
            i.SaveAndReimport();
        }

        private static Material Mat(string name, Color color, string texture, float smoothness)
        {
            string path = $"{Folder}/Materials/{name}.mat";
            if (!AssetDatabase.IsValidFolder(Folder + "/Materials")) AssetDatabase.CreateFolder(Folder, "Materials");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            if (texture != null)
            {
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/Lab/{texture}_color.png"));
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/Lab/{texture}_normal.png"));
                m.EnableKeyword("_NORMALMAP");
            }
            else
            {
                m.SetTexture("_BaseMap", null);
                m.SetTexture("_BumpMap", null);
                m.DisableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject BuildMannequin(string name)
        {
            var body = Mat("Maniqui_Gris", new Color(0.62f, 0.60f, 0.57f), null, 0.25f);
            var dark = Mat("Maniqui_Oscuro", new Color(0.10f, 0.10f, 0.11f), null, 0.35f);
            var band = Mat("Maniqui_Banda", Color.white, "fabric", 0.2f);

            var root = new GameObject(name);
            var fbx = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/Models/{name}.fbx"), root.transform, false);
            fbx.name = "Modelo";
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                bool accent = r.name == "Accent";
                r.sharedMaterials = Enumerable.Range(0, r.sharedMesh.subMeshCount).Select(k => accent ? band : k == 0 ? body : dark).ToArray();
                r.shadowCastingMode = accent ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                r.updateWhenOffscreen = false;
            }

            var all = root.GetComponentsInChildren<Transform>();
            Transform Bone(string n) => all.First(t => t.name == "SW_" + n);
            var a = root.AddComponent<SkeletonAdapter>();
            a.Real = System.Enum.GetNames(typeof(CharacterBone)).Select(Bone).ToArray();

            // Dedos antes de alinear: los ejes van en el espacio de cada hueso y no cambian.
            var fingers = new List<SkeletonAdapter.Finger>();
            for (int s = 0; s < 2; s++)
            {
                string side = s == 0 ? "Left" : "Right";
                Vector3 wrist = Bone(side + "Hand").position, knuckle = Bone(side + "Fingers1").position;
                Vector3 along = (knuckle - wrist).normalized;
                Vector3 toThumb = Vector3.ProjectOnPlane(Bone(side + "Index1").position - knuckle, along).normalized;
                Vector3 palm = Vector3.Cross(along, toThumb).normalized;
                if (palm.y > 0f) palm = -palm;
                a.PalmNormal[s] = Quaternion.Inverse(Bone(side + "Hand").rotation) * palm;
                a.FingerDirection[s] = Quaternion.Inverse(Bone(side + "Hand").rotation) * along;
                foreach (string f in new[] { "Thumb", "Index", "Fingers" })
                    for (int j = 1; j <= 3; j++)
                    {
                        var b = Bone(side + f + j);
                        bool thumb = f == "Thumb";
                        Vector3 pointing = thumb ? (Bone(side + "Thumb3").position - Bone(side + "Thumb1").position).normalized : along;
                        Vector3 axis = Vector3.Cross(pointing, thumb ? (palm - toThumb * 0.9f).normalized : palm).normalized;
                        fingers.Add(new SkeletonAdapter.Finger
                        {
                            Bone = b, Rest = b.localRotation, Axis = Quaternion.Inverse(b.rotation) * axis,
                            Relaxed = thumb ? 6f : 14f, Closed = thumb ? 34f : j == 1 ? 58f : 64f, Right = s == 1,
                        });
                    }
            }
            a.Fingers = fingers.ToArray();

            // Los brazos, a la dirección de reposo del esqueleto lógico, leída de Player.prefab.
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Players/Player.prefab");
            var logic = System.Enum.GetNames(typeof(CharacterBone)).Select(n => player.transform.Find("Character").GetComponentsInChildren<Transform>(true).First(t => t.name == n)).ToArray();
            float turned = 0f;
            foreach (int u in new[] { 5, 8 })
                for (int i = u; i < u + 2; i++)
                {
                    var turn = Quaternion.FromToRotation(a.Real[i + 1].position - a.Real[i].position, logic[i + 1].position - logic[i].position);
                    turned = Mathf.Max(turned, Quaternion.Angle(turn, Quaternion.identity));
                    a.Real[i].rotation = turn * a.Real[i].rotation;
                }
            a.RestPose = a.Real.Select(t => root.transform.InverseTransformPoint(t.position)).ToArray();
            a.Offset = a.Real.Select(t => Quaternion.Inverse(root.transform.rotation) * t.rotation).ToArray();

            var lods = root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.StartsWith("Body_LOD")).OrderBy(r => r.name).ToArray();
            if (lods.Length == 3)
            {
                var accent = root.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "Accent");
                var g = root.AddComponent<LODGroup>();
                float[] at = { 0.32f, 0.143f, 0.005f };
                g.SetLODs(lods.Select((r, i) => new LOD(at[i], new Renderer[] { r, accent })).ToArray());
                g.RecalculateBounds();
            }

            var scale = a.Real[0].lossyScale;
            Debug.Log($"[ESQ] {name}: huesos {all.Count(t => t.name.StartsWith("SW_"))}, escala {scale.x:0.0000}/{scale.y:0.0000}/{scale.z:0.0000}, giro de la raíz {Quaternion.Angle(fbx.transform.localRotation, Quaternion.identity):0.00}°, " +
                      $"izquierda en x {a.RestPose[5].x:0.000}, puntas z {root.transform.InverseTransformPoint(Bone("LeftToes").position).z - a.RestPose[13].z:0.000}, tobillo {a.RestPose[13].y:0.000}, cabeza {a.RestPose[4].y:0.000}, brazos girados al alinear {turned:0.0}°, " +
                      $"triángulos {string.Join("+", root.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r => r.name + " " + r.sharedMesh.triangles.Length / 3))}, materiales {string.Join("+", root.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r => r.sharedMesh.subMeshCount))}");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildScene(GameObject[] mannequins)
        {
            // Copia de la escena de mecánicas: trae red, menú y jugador. La original no se toca.
            AssetDatabase.DeleteAsset(ScenePath);
            if (!AssetDatabase.CopyAsset("Assets/_Project/Scenes/Proto_NetworkTest.unity", ScenePath)) throw new System.Exception("No se pudo copiar la escena");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var config = new GameObject("PruebaEsqueletos").AddComponent<SkeletonTestConfig>();
            config.Mannequins = mannequins;

            var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Lab/FloorConcrete.mat");
            GameObject Slab(string n, Vector3 at, Vector3 size)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = n;
                g.transform.position = at;
                g.transform.localScale = size;
                g.GetComponent<Renderer>().sharedMaterial = floorMat;
                return g;
            }
            Slab("Pista", new Vector3(60f, -0.25f, 0f), new Vector3(30f, 0.5f, 30f));
            Slab("Pared", new Vector3(60f, 1.5f, 8.55f), new Vector3(30f, 3f, 0.2f));
            for (int i = 0; i < 6; i++) GameObject.Find("Spawn_" + (i + 1)).transform.SetPositionAndRotation(new Vector3(52.5f + 3f * i, 0.05f, 0f), Quaternion.identity);

            // Escondites reales del laboratorio, duplicados aquí.
            var lab = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Lab_01.unity", OpenSceneMode.Additive);
            var spots = lab.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HidingSpot>(true)).ToArray();
            string[] pick = { "Taquilla_Pasillo", "Contenedor_Almacen", "Catre_1", "Taquilla_Laboratorio", "Contenedor_Extraccion", "Catre_2" };
            for (int i = 0; i < pick.Length; i++)
            {
                var from = spots.First(s => s.name == "Escondite_" + pick[i]);
                var copy = Object.Instantiate(from.gameObject);
                SceneManager.MoveGameObjectToScene(copy, scene);
                copy.name = $"Escondite_{i + 1}";
                copy.transform.SetPositionAndRotation(new Vector3(52.5f + 3f * i, 0f, 8.0f), Quaternion.identity);
            }
            EditorSceneManager.CloseScene(lab, true);
            SceneManager.SetActiveScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        /// <summary>Ejecutable solo para esta prueba, en Builds/Esqueletos. No cambia la lista de escenas del proyecto.</summary>
        public static void BuildPlayer()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath, "Assets/_Project/Scenes/Lab_01.unity" },
                locationPathName = "Builds/Esqueletos/PruebaEsqueletos.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "SKELETON_PROTOTYPE" },
            });
            Debug.Log($"[ESQ] compilación {report.summary.result}, {report.summary.totalErrors} errores");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
