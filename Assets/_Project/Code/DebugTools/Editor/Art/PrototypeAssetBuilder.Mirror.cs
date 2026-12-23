using System.Linq;
using SomethingWaits.Players;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Espejo de la sala de aparición y retratos del menú.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string MirrorName = "Espejo_Aparicion";

        /// <summary>Pone (o rehace) el espejo en la escena del laboratorio sin regenerar nada más.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Poner el espejo de la entrada")]
        public static void InstallMirror()
        {
            foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Resources/UI/Portraits" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var i = (TextureImporter)AssetImporter.GetAtPath(path);
                i.npotScale = TextureImporterNPOTScale.None;
                i.mipmapEnabled = true; // se dibujan mucho más pequeños de lo que son
                i.wrapMode = TextureWrapMode.Clamp;
                i.textureCompression = TextureImporterCompression.CompressedHQ;
                i.SaveAndReimport();
            }
            var scene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            var parent = scene.GetRootGameObjects().First(g => g.name == "Laboratorio").transform;
            var old = parent.Find(MirrorName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            BuildMirror(parent);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Espejo] Puesto en la sala de aparición");
        }

        /// <summary>Pared izquierda de la sala de aparición, entre las taquillas y la puerta, bajo la segunda lámpara.</summary>
        private static void BuildMirror(Transform parent)
        {
            const float w = 1.2f, h = 2.1f, bar = 0.05f;
            var root = new GameObject(MirrorName).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(new Vector3(-3.81f, 1.15f, -26.1f), Quaternion.Euler(0f, 90f, 0f));

            var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Lab/MetalDark.mat");
            void Bar(string name, Vector3 at, Vector3 size)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(b.GetComponent<Collider>()); // pegado a la pared: no estorba el paso
                b.name = name;
                b.transform.SetParent(root, false);
                b.transform.localPosition = at;
                b.transform.localScale = size;
                b.GetComponent<MeshRenderer>().sharedMaterial = metal;
            }
            Bar("Fondo", new Vector3(0f, 0f, -0.03f), new Vector3(w + bar, h + bar, 0.04f));
            foreach (float s in new[] { -1f, 1f })
            {
                Bar("Marco", new Vector3(s * (w + bar) * 0.5f, 0f, 0f), new Vector3(bar, h + bar * 2f, 0.05f));
                Bar("Marco", new Vector3(0f, s * (h + bar) * 0.5f, 0f), new Vector3(w, bar, 0.05f));
            }
            PointLight(root, new Vector3(0f, 1.05f, 0.75f), new Color(1f, 0.93f, 0.82f), 4.5f, 4.5f).name = "Luz_Espejo"; // para verse sin linterna

            var mirror = root.gameObject.AddComponent<FullBodyMirror>();
            SetRef(mirror, "glass", M.Asset("MirrorGlass", "Universal Render Pipeline/Unlit"));
        }
    }
}
