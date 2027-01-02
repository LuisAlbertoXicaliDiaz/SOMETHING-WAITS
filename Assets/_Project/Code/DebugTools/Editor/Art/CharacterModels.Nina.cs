using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Vanesa de niña (ArtSource/Characters/VanesaNina): solo el modelo, con sus materiales y un prefab. No es un personaje jugable
    /// y ninguna escena la usa todavía; es para la cinemática del bosque.
    /// </summary>
    internal static partial class CharacterModels
    {
        private const string Nina = "VanesaNina";
        public const string NinaPrefab = Folder + "/" + Nina + "/" + Nina + ".prefab";

        [MenuItem("SOMETHING WAITS/Prototipo/Importar a Vanesa de niña")]
        public static void InstallNina()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Model(Nina);
            string path = $"{Folder}/{Nina}/CH_{Nina}.fbx";

            // La piel comparte el relieve con la adulta, y las manos, todo el material.
            var head = NinaZone("Cabeza", "Vigia");
            var eyes = Asset($"{Folder}/{Nina}/M_{Nina}_Ojos.mat");
            eyes.shader = Shader.Find("SOMETHING WAITS/Character Eyes");
            eyes.CopyPropertiesFromMaterial(head);
            var mats = new (string slot, Material m)[]
            {
                ("Ropa", Zone(Nina, "Ropa")), ("Cabeza", head), ("CabezaCerca", eyes), ("Pelo", Zone(Nina, "Pelo")), ("Manos", Zone("Vigia", "Manos")),
            };
            AssetDatabase.SaveAssets();
            var i = (ModelImporter)AssetImporter.GetAtPath(path);
            i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var (slot, m) in mats) i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), $"{Nina}_{slot}"), m);
            i.SaveAndReimport();

            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            go.name = Nina;
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            var skins = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(r => r.name).ToArray();
            var hips = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "SW_Hips");
            foreach (var r in skins)
            {
                r.rootBone = hips;
                r.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.8f);
                r.shadowCastingMode = ShadowCastingMode.On;
                if (r.sharedMaterials.Any(m => m == null || !mats.Any(x => x.m == m))) throw new InvalidOperationException($"{r.name}: un trozo se quedó sin su material");
            }
            var group = go.GetComponent<LODGroup>();
            if (group == null) group = go.AddComponent<LODGroup>();
            float[] at = { 0.2f, 0.004f };
            group.SetLODs(skins.Select((r, k) => new LOD(at[k], new Renderer[] { r })).ToArray());
            group.localReferencePoint = new Vector3(0f, 0.63f, 0f);
            group.size = 1.26f;
            PrefabUtility.SaveAsPrefabAsset(go, NinaPrefab);
            var bones = skins[0].bones.Count(b => b != null);
            Debug.Log($"[Personajes] {Nina}: huesos {bones}, cadera {hips.position.ToString("0.000")}, escala {hips.lossyScale.x:0.000}, " +
                      string.Join(", ", skins.Select(r => $"{r.name} {r.sharedMesh.triangles.Length / 3} ({r.sharedMesh.subMeshCount}), formas {r.sharedMesh.blendShapeCount}")));
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// La niña como actriz: el mismo montaje que un jugador («Character» con los 17 huesos y su cuerpo encima) para que
        /// <see cref="World.EscapeActor"/> la mueva igual que a los demás, con sus movimientos propios (nina_mover.py).
        /// </summary>
        public static void SaveNinaActress(string path)
        {
            var root = new GameObject(Nina);
            var character = new GameObject("Character").transform;
            character.SetParent(root.transform, false);
            var look = new GameObject("Look_" + Nina);
            look.transform.SetParent(character, false);
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(NinaPrefab), look.transform, false);
            model.name = "Modelo";
            var all = look.GetComponentsInChildren<Transform>(true);
            Transform Bone(string n) => all.First(t => t.name == "SW_" + n);
            string[] names = Enum.GetNames(typeof(Players.CharacterBone));
            var s = look.AddComponent<Players.CharacterSkeleton>();
            s.Real = names.Select(Bone).ToArray();
            s.Fingers = Fingers(s, Bone);
            var rest = CharacterFactory.RestPose(false);
            foreach (int u in new[] { (int)Players.CharacterBone.LeftUpperArm, (int)Players.CharacterBone.RightUpperArm })
                for (int i = u; i < u + 2; i++)
                    s.Real[i].rotation = Quaternion.FromToRotation(s.Real[i + 1].position - s.Real[i].position, rest[i + 1] - rest[i]) * s.Real[i].rotation;
            s.RestPose = s.Real.Select(t => look.transform.InverseTransformPoint(t.position)).ToArray();
            s.Offset = s.Real.Select(t => Quaternion.Inverse(look.transform.rotation) * t.rotation).ToArray();
            int[] parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };
            s.Logic = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                s.Logic[i] = new GameObject(names[i]).transform;
                s.Logic[i].SetParent(parent[i] < 0 ? character : s.Logic[parent[i]], false);
                s.Logic[i].position = s.RestPose[i];
            }
            s.Motion = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Resources/Cine/Cine_VanesaNina.bytes");
            if (s.Motion == null) throw new InvalidOperationException("Faltan los movimientos de la niña");
            s.Toes = new[] { Bone("LeftToes"), Bone("RightToes") };
            s.ToeRest = new[] { Quaternion.Inverse(Bone("LeftFoot").rotation) * Bone("LeftToes").rotation, Quaternion.Inverse(Bone("RightFoot").rotation) * Bone("RightToes").rotation };
            s.Gears = Array.Empty<Players.CharacterSkeleton.Gear>();
            // La mano de una niña es más corta: la palma queda más cerca de la muñeca.
            s.PalmReach *= 0.72f;
            s.PalmDepth *= 0.72f;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static Material NinaZone(string zone, string from)
        {
            var m = Asset($"{Folder}/{Nina}/M_{Nina}_{zone}.mat");
            m.CopyPropertiesFromMaterial(Zone(from, zone));
            m.SetTexture("_BaseMap", Texture(Nina, zone, "BaseColor"));
            var mask = Texture(Nina, zone, "Mask");
            m.SetTexture("_MetallicGlossMap", mask);
            m.SetTexture("_OcclusionMap", mask);
            return m;
        }

        /// <summary>Fotos de la niña con la luz de Unity, para revisarla: BuildLogs/VanesaNina/unity_*.png.</summary>
        public static void PhotographNina()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NinaPrefab));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.37f, 0.42f);
            void Sun(Vector3 turn, float power, Color color)
            {
                var l = new GameObject("Luz").AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = power;
                l.color = color;
                l.shadows = LightShadows.Soft;
                l.transform.rotation = Quaternion.Euler(turn);
            }
            Sun(new Vector3(38f, 205f, 0f), 1.5f, new Color(1f, 0.95f, 0.88f));
            var cam = new GameObject("Cámara").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.33f, 0.36f);
            cam.nearClipPlane = 0.05f;
            foreach (var (name, from, to, fov, w, h) in new[]
            {
                ("frente", new Vector3(0f, 0.8f, 3.6f), new Vector3(0f, 0.645f, 0f), 22f, 620, 1080), ("tres", new Vector3(-2.1f, 0.95f, 2.9f), new Vector3(0f, 0.645f, 0f), 22f, 620, 1080),
                ("atras", new Vector3(1f, 1f, -3.5f), new Vector3(0f, 0.645f, 0f), 22f, 620, 1080), ("cara", new Vector3(0.16f, 1.165f, 0.92f), new Vector3(0f, 1.135f, 0f), 24f, 900, 900),
            })
            {
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                cam.fieldOfView = fov;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                cam.Render();
                RenderTexture.active = rt;
                var shot = new Texture2D(w, h, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                System.IO.File.WriteAllBytes($"BuildLogs/VanesaNina/unity_{name}.png", shot.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
            }
            Debug.Log("[Personajes] Fotos de la niña: " + go.name + " en " + scene.name);
        }
    }
}
