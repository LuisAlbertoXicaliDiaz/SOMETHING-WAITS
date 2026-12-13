using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Modelos de los objetos (linterna, batería, llave, fusible) e iconos.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string ItemModelFolder = ItemPrefabFolder + "/Models";
        private static GameObject torchModel;

        /// <summary>Asset que guarda las mallas generadas; se vacía para regenerarlas.</summary>
        internal static Object MeshContainer(string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var main = AssetDatabase.LoadAssetAtPath<MeshLibrary>(path);
            if (main == null)
            {
                main = ScriptableObject.CreateInstance<MeshLibrary>();
                AssetDatabase.CreateAsset(main, path);
                return main;
            }
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub != null && sub != main) Object.DestroyImmediate(sub, true);
            return main;
        }

        private static void BuildItemModels()
        {
            EnsureFolder(ItemModelFolder);
            var meshes = MeshContainer("Assets/_Project/Art/Models/Items.asset");

            // Linterna: mango en el origen, lente hacia +Z. La comparten la mano y el objeto del suelo.
            var torch = new PropMesh();
            torch.Lathe(M.Rubber, new Vector3(0f, 0f, -0.115f), Vector3.forward, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.016f, 0f), new Vector2(0.021f, 0.005f), new Vector2(0.021f, 0.022f),
                new Vector2(0.0185f, 0.025f), new Vector2(0.0185f, 0.150f), new Vector2(0.022f, 0.155f), new Vector2(0.022f, 0.170f), new Vector2(0f, 0.170f),
            }, 24);
            for (int i = 0; i < 6; i++) torch.Cylinder(M.Rubber, new Vector3(0f, 0f, -0.075f + i * 0.017f), new Vector3(0f, 0f, -0.067f + i * 0.017f), 0.0205f, 24, 0.002f);
            torch.Lathe(M.MetalDark, new Vector3(0f, 0f, 0.050f), Vector3.forward, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.022f, 0f), new Vector2(0.036f, 0.035f), new Vector2(0.038f, 0.040f), new Vector2(0.038f, 0.085f),
                new Vector2(0.034f, 0.088f), new Vector2(0.030f, 0.075f), new Vector2(0f, 0.075f),
            }, 28);
            torch.Cylinder(M.MetalYellow, new Vector3(0f, 0f, 0.105f), new Vector3(0f, 0f, 0.112f), 0.0395f, 28, 0.002f);
            torch.Box(M.MetalRed, new Vector3(0f, 0.023f, 0.030f), new Vector3(0.012f, 0.008f, 0.022f), 0.003f);
            torchModel = SaveModel(torch, "Model_Linterna_Mano", meshes, Vector3.zero, Quaternion.identity);
            // En el suelo: tumbada y algo mayor para que se vea.
            var torchFloor = SaveModel(torch, "Model_Linterna", meshes, new Vector3(0f, 0.055f, 0f), Quaternion.Euler(0f, 25f, 0f), 1.35f);

            var battery = new PropMesh();
            battery.Box(M.Plastic, new Vector3(0f, 0.065f, 0f), new Vector3(0.12f, 0.13f, 0.075f), 0.008f);
            battery.Box(M.MetalYellow, new Vector3(0f, 0.105f, 0f), new Vector3(0.124f, 0.040f, 0.079f), 0.006f);
            battery.Cylinder(M.Copper, new Vector3(-0.032f, 0.125f, 0f), new Vector3(-0.032f, 0.142f, 0f), 0.013f, 16);
            battery.Cylinder(M.MetalBare, new Vector3(0.032f, 0.125f, 0f), new Vector3(0.032f, 0.142f, 0f), 0.013f, 16);
            battery.Box(M.GlowAmber, new Vector3(0f, 0.055f, 0.038f), new Vector3(0.05f, 0.010f, 0.004f), 0.001f);
            battery.Box(M.GlowAmber, new Vector3(0f, 0.055f, -0.038f), new Vector3(0.05f, 0.010f, 0.004f), 0.001f);
            var batteryFloor = SaveModel(battery, "Model_Bateria", meshes, Vector3.zero, Quaternion.Euler(0f, 15f, 0f), 1.25f);

            var card = new PropMesh();
            card.Box(M.MetalRed, Vector3.zero, new Vector3(0.095f, 0.005f, 0.140f), 0.002f);
            card.Box(M.Rubber, new Vector3(0f, 0.0028f, 0.040f), new Vector3(0.096f, 0.001f, 0.020f), 0f);
            card.Box(M.Copper, new Vector3(-0.022f, 0.0028f, -0.005f), new Vector3(0.026f, 0.002f, 0.022f), 0.001f);
            card.Box(M.Paper, new Vector3(0.018f, 0.0028f, -0.038f), new Vector3(0.040f, 0.001f, 0.036f), 0f);
            card.Box(M.GlowRed, new Vector3(0.030f, 0.0028f, 0.005f), new Vector3(0.012f, 0.002f, 0.012f), 0f);
            card.Cylinder(M.MetalBare, new Vector3(0f, 0f, 0.068f), new Vector3(0f, 0.006f, 0.068f), 0.008f, 14, 0.001f);
            var keyFloor = SaveModel(card, "Model_Llave", meshes, new Vector3(0f, 0.015f, 0f), Quaternion.Euler(0f, -20f, 0f), 1.5f);

            var fuse = new PropMesh();
            Fuse(fuse, Vector3.zero);
            var fuseFloor = SaveModel(fuse, "Model_Fusible", meshes, Vector3.zero, Quaternion.identity, 1.1f);

            SetModel(flashlightItem, torchFloor, "icon_linterna");
            SetModel(batteryItem, batteryFloor, "icon_bateria");
            SetModel(keyItem, keyFloor, "icon_llave");
            SetModel(fuseItem, fuseFloor, "icon_fusible");
            // En la mano (palma en el origen, dedos alrededor de Z).
            SetHeld(flashlightItem, Vector3.zero, Vector3.zero, 1f);
            SetHeld(batteryItem, new Vector3(0f, 0.005f, 0.01f), new Vector3(0f, 165f, 0f), 0.62f);
            SetHeld(keyItem, new Vector3(0f, 0.02f, 0.055f), new Vector3(-55f, 20f, 0f), 0.72f);
            SetHeld(fuseItem, new Vector3(0f, 0.0f, -0.02f), new Vector3(62f, 8f, 0f), 0.62f);
        }

        /// <summary>Fusible industrial de pie: casquillos de cobre, cuerpo de cristal y filamento encendido.</summary>
        internal static void Fuse(PropMesh m, Vector3 at)
        {
            m.Cylinder(M.Copper, at, at + Vector3.up * 0.065f, 0.055f, 26, 0.006f);
            m.Cylinder(M.Copper, at + Vector3.up * 0.215f, at + Vector3.up * 0.28f, 0.055f, 26, 0.006f);
            m.Cylinder(M.MetalBare, at + Vector3.up * 0.28f, at + Vector3.up * 0.30f, 0.022f, 18, 0.003f);
            m.Cylinder(M.GlowCyan, at + Vector3.up * 0.06f, at + Vector3.up * 0.22f, 0.008f, 12, 0f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.046f;
                m.Cylinder(M.MetalDark, at + side + Vector3.up * 0.06f, at + side + Vector3.up * 0.22f, 0.005f, 8, 0f);
            }
            m.Cylinder(M.Glass, at + Vector3.up * 0.063f, at + Vector3.up * 0.217f, 0.042f, 24, 0f);
        }

        private static void SetModel(ItemDefinition item, GameObject model, string icon)
        {
            SetRef(item, "model", model);
            SetRef(item, "icon", M.Texture(icon));
        }

        private static void SetHeld(ItemDefinition item, Vector3 position, Vector3 euler, float scale)
        {
            var so = new SerializedObject(item);
            so.FindProperty("heldPosition").vector3Value = position;
            so.FindProperty("heldEuler").vector3Value = euler;
            so.FindProperty("heldScale").floatValue = scale;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
        }

        private static GameObject SaveModel(PropMesh mesh, string name, Object container, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            var root = new GameObject(name);
            try
            {
                var part = mesh.Build(name, root.transform, container, isStatic: false);
                part.transform.localPosition = position;
                part.transform.localRotation = rotation;
                part.transform.localScale = Vector3.one * scale;
                return PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject Attach(GameObject model, Transform bone, Vector3 position, Quaternion rotation)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.transform.SetParent(bone, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.SetActive(false);
            return go;
        }
    }
}
