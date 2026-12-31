using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Lo que se lleva en la mano, modelado en Blender (ArtSource/Props/Mano): linterna, lanzadardos, herramientas, fusible, vial, jeringa, bengala,
    /// cuña, nota y la escopeta con sus cartuchos (usuario, 2026-12-31). Mismos prefabs y medidas que antes: no hay que regenerar las escenas.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string HandArt = "ArtSource/Props/Mano/salida/", ObjectIcons = "Assets/_Project/Resources/UI/Objetos/";
        private const string ShotgunSettingsPath = "Assets/_Project/Data/Items/ShotgunSettings.asset";
        private static ItemDefinition shotgunItem, shellsItem;

        private static readonly Dictionary<string, Dictionary<string, Mesh>> handSheets = new();

        /// <summary>Las piezas de una lámina. Una sola vez: abrir el contenedor lo vacía, y los modelos ya hechos se quedarían sin malla.</summary>
        private static Dictionary<string, Mesh> HandParts(string sheet)
        {
            if (!handSheets.TryGetValue(sheet, out var parts) || parts.Values.Any(m => m == null))
                handSheets[sheet] = parts = BakedProps.Load(HandArt + sheet + ".bin", MeshContainer($"Assets/_Project/Art/Models/{sheet}/{sheet}.asset"));
            return parts;
        }

        /// <summary>Del disco: LabMaterials solo los tiene a mano cuando se genera todo el laboratorio.</summary>
        private static Material LabMaterial(string name) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Art/Materials/Lab/{name}.mat") ?? throw new System.InvalidOperationException("Falta el material " + name);

        /// <summary>Un objeto: su pieza principal, colocada como va en el suelo, y dentro de ella el cristal, el líquido o la luz.</summary>
        private static GameObject HandModel(string name, string sheet, string part, Vector3 at, Quaternion turn, float scale, params (string part, string material)[] inside)
        {
            var parts = HandParts(sheet);
            var root = new GameObject("Model_" + name);
            try
            {
                var body = BakedProps.Put("Model_" + name, root.transform, parts[part], BakedProps.Skin(sheet), at, turn, isStatic: false);
                body.transform.localScale = Vector3.one * scale;
                foreach (var (p, material) in inside) BakedProps.Put(p, body.transform, parts[p], LabMaterial(material), Vector3.zero, Quaternion.identity, isStatic: false, shadows: false);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/Model_{name}.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void BuildHandModels()
        {
            EnsureFolder(ItemModelFolder);
            void Item(string name, string sheet, string part, Vector3 at, Quaternion turn, float scale, params (string, string)[] inside) => SetRef(ItemNamed(name), "model", HandModel(name, sheet, part, at, turn, scale, inside));
            const string tools = "Herramientas", small = "Utiles";
            // Linterna: mango en el origen, lente hacia +Z. La comparten la mano y el objeto del suelo, donde va tumbada y algo mayor.
            torchModel = HandModel("Linterna_Mano", tools, "Linterna", Vector3.zero, Quaternion.identity, 1f);
            Item("Linterna", tools, "Linterna", new Vector3(0f, 0.055f, 0f), Quaternion.Euler(0f, 25f, 0f), 1.35f);
            Item("Desarmador", tools, "Desarmador", new Vector3(0f, 0.018f, 0f), Quaternion.identity, 1f);
            Item("Palanca", tools, "Palanca", new Vector3(0f, 0.019f, 0f), Quaternion.identity, 1.05f);
            Item("Cizalla", tools, "Cizalla", new Vector3(0f, 0.016f, 0f), Quaternion.Euler(0f, 30f, 0f), 1f);
            Item("Manivela", tools, "Manivela", new Vector3(-0.05f, 0.017f, -0.05f), Quaternion.Euler(0f, 25f, 0f), 1f);
            Item("Fusible", small, "Fusible", Vector3.zero, Quaternion.identity, 1.1f, ("FusibleVidrio", "Glass"), ("FusibleLuz", "GlowCyan"));
            Item("Vial", small, "Vial", new Vector3(0f, 0.021f, 0f), Quaternion.Euler(0f, 20f, 90f), 1.4f, ("VialVidrio", "Glass"), ("VialLiquido", "GlassGreen"));
            Item("NotaCodigo", small, "Nota", new Vector3(0f, 0.004f, 0f), Quaternion.Euler(0f, -12f, 0f), 1.4f);
            Item("Bengala", small, "Bengala", new Vector3(0f, 0.026f, 0f), Quaternion.Euler(0f, 22f, 90f), 1f);
            Item("Jeringa", small, "Jeringa", new Vector3(0f, 0.020f, 0f), Quaternion.Euler(0f, -18f, 90f), 1.05f, ("JeringaVidrio", "Glass"), ("JeringaLiquido", "GlowGreen"));
            Item("Cuna", small, "Cuna", Vector3.zero, Quaternion.Euler(0f, 28f, 0f), 1.15f);

            // Lanzadardos. Espacio del arma: origen en el centro de la empuñadura (donde cierra el puño), cañón hacia +Z, arriba +Y.
            var lift = new Vector3(0f, 0.027f, 0f);
            var gun = HandModel("Lanzadardos", tools, "Lanzadardos", lift, Lying, 1f);
            AddSight(gun);
            SetRef(ItemNamed("Lanzadardos"), "model", gun);
            HoldGun(ItemNamed("Lanzadardos"), lift, 0.9f, DartGunRake, new Vector3(0f, 0f, -0.035f), new Vector3(0.05f, 0.03f, 0.02f), new Vector3(-12f, 0f, 0f), DartGunSight);

            BuildShotgun();
            foreach (string sheet in new[] { tools, small, "Escopeta" }) AssetDatabase.SaveAssetIfDirty(MeshLibraryOf(sheet));
        }

        private static Object MeshLibraryOf(string sheet) => AssetDatabase.LoadMainAssetAtPath($"Assets/_Project/Art/Models/{sheet}/{sheet}.asset");

        /// <summary>Las armas van tumbadas en el suelo.</summary>
        internal static readonly Quaternion Lying = Quaternion.Euler(0f, 0f, 90f);
        private static readonly Vector3 DartGunSight = new(0f, 0.142f, 0.031f);

        private static void AddSight(GameObject prefab)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                BakedProps.Put("Mirilla", root.transform.GetChild(0), HandParts("Herramientas")["Mirilla"], SightGlass(), DartGunSight, Quaternion.identity, isStatic: false, shadows: false);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>
        /// Un arma en la mano: el puño (eje Z de la palma) sigue la empuñadura y el cañón apunta al frente. El modelo es el del suelo, que va tumbado:
        /// el giro de la mano lo deshace. Todo lo demás, en el espacio del arma.
        /// </summary>
        private static void HoldGun(ItemDefinition item, Vector3 lift, float scale, float rake, Vector3 inPalm, Vector3 hand, Vector3 use, Vector3 sight)
        {
            var fist = Quaternion.Euler(-(90f - rake), 0f, 0f);
            var turn = Quaternion.Inverse(fist) * Quaternion.Inverse(Lying);
            SetHeld(item, inPalm - turn * lift * scale, turn.eulerAngles, scale);
            SetHand(item, hand, fist.eulerAngles, use);
            SetAim(item, lift + Lying * sight, Lying * Vector3.forward, Lying * Vector3.up);
        }

        internal static readonly Vector3 ShotgunLift = new(0f, 0.024f, 0f), ShotgunHinge = new(0f, 0.0355f, 0.184f);

        /// <summary>El cristal de la mira: limpio del todo. El de los frascos brilla y refleja, y al apuntar tapaba lo que hay detrás (usuario, 2026-12-31).</summary>
        private static Material SightGlass()
        {
            const string path = "Assets/_Project/Art/Materials/Lab/CristalMira.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(LabMaterial("Glass")), path);
            mat.SetColor("_BaseColor", new Color(0.70f, 0.85f, 0.95f, 0.035f));
            mat.SetFloat("_Smoothness", 0f);
            mat.SetFloat("_SpecularHighlights", 0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildShotgun()
        {
            WriteShotgunItems();
            var parts = HandParts("Escopeta");
            var skin = BakedProps.Skin("Escopeta");
            var lift = ShotgunLift;
            var root = new GameObject("Model_Escopeta");
            var body = BakedProps.Put("Cuerpo", root.transform, parts["Cuerpo"], skin, lift, Lying, isStatic: false).transform;
            // Las mismas articulaciones que en escopeta.py (HINGE y LEVER, desde el puño).
            var barrels = BakedProps.Put("Canones", body, parts["Canones"], skin, ShotgunHinge, Quaternion.identity, isStatic: false).transform;
            var lever = BakedProps.Put("Palanca", body, parts["Palanca"], skin, new Vector3(0f, 0.0945f, 0.094f), Quaternion.identity, isStatic: false, shadows: false).transform;
            var shells = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                var shell = BakedProps.Put(i == 0 ? "CartuchoAbajo" : "CartuchoArriba", barrels, parts["Cartucho"], skin, new Vector3(0f, i == 0 ? 0.016f : 0.041f, -0.0535f), Quaternion.Euler(90f, 0f, 0f), isStatic: false, shadows: false);
                shell.SetActive(false);
                shells[i] = shell.transform;
            }
            var model = root.AddComponent<ShotgunModel>();
            SetRef(model, "body", body);
            SetRef(model, "barrels", barrels);
            SetRef(model, "lever", lever);
            SetArray(model, "shells", shells);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/Model_Escopeta.prefab");
            Object.DestroyImmediate(root);
            SetRef(shotgunItem, "model", saved);
            HoldGun(shotgunItem, lift, 0.95f, 24f, new Vector3(0f, 0f, -0.030f), new Vector3(0.075f, 0.085f, -0.06f), new Vector3(-6f, 0f, 0f), new Vector3(0f, 0.124f, 0.185f));

            // Un par de cartuchos: de pie en el suelo y mayores, para que se vean; en la mano, a su tamaño.
            const float floor = 1.7f;
            root = new GameObject("Model_Cartuchos");
            for (int i = 0; i < 2; i++)
                BakedProps.Put("Cartucho" + (i + 1), root.transform, parts["Cartucho"], skin, new Vector3((i * 2 - 1) * 0.0118f * floor, 0f, 0f), Quaternion.Euler(0f, i * 70f, 0f), isStatic: false).transform.localScale = Vector3.one * floor;
            saved = PrefabUtility.SaveAsPrefabAsset(root, $"{ItemModelFolder}/Model_Cartuchos.prefab");
            Object.DestroyImmediate(root);
            SetRef(shellsItem, "model", saved);
            SetUpright(shellsItem, Vector3.up, new Vector3(0f, 0.034f * floor, 0f), 90f, 1f / floor, new Vector3(0.05f, 0.06f, 0.03f), new Vector3(-74f, 14f, 0f), new Vector3(16f, 0f, 0f));
            foreach (string icon in new[] { "Escopeta", "Cartuchos" }) SmallIcon(ObjectIcons + icon + ".png");
        }

        /// <summary>Los dos objetos nuevos, al final del catálogo: los ids de los demás no cambian.</summary>
        internal static void WriteShotgunItems()
        {
            shotgunItem = WriteItem("Item_Escopeta", "Escopeta", ItemKind.Shotgun, new Color(0.42f, 0.26f, 0.15f), new Vector3(0.10f, 0.06f, 0.74f), MissionItemRole.None);
            shellsItem = WriteItem("Item_Cartuchos", "Cartuchos", ItemKind.Shells, new Color(0.72f, 0.10f, 0.08f), new Vector3(0.08f, 0.12f, 0.05f), MissionItemRole.None);
            var cat = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            var so = new SerializedObject(cat);
            var list = so.FindProperty("items");
            var all = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue).ToList();
            foreach (var item in new[] { shotgunItem, shellsItem }) if (!all.Contains(item)) all.Add(item);
            SetArray(cat, "items", all.ToArray());
            cat.AssignIds();
            EditorUtility.SetDirty(cat);
        }

        /// <summary>Como los iconos dibujados por código: 128 px, sin comprimir y legibles.</summary>
        private static void SmallIcon(string path)
        {
            AssetDatabase.ImportAsset(path);
            var i = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new System.InvalidOperationException("Falta " + path);
            if (i.maxTextureSize == 128 && i.isReadable) return;
            i.alphaIsTransparency = i.isReadable = true;
            i.maxTextureSize = 128;
            i.textureCompression = TextureImporterCompression.Uncompressed;
            i.wrapMode = TextureWrapMode.Clamp;
            i.SaveAndReimport();
        }

        private static void FlareBody(Transform root) => BakedProps.Put("Bengala_Malla", root, HandParts("Utiles")["Bengala"], BakedProps.Skin("Utiles"), Vector3.zero, Quaternion.identity, isStatic: false);

        /// <summary>La bengala encendida que se lanza es otro prefab: solo se le cambia la malla.</summary>
        private static void DressFlare()
        {
            var root = PrefabUtility.LoadPrefabContents(FlarePrefabPath);
            try
            {
                if (root.transform.Find("Bengala_Malla") is { } old) Object.DestroyImmediate(old.gameObject);
                FlareBody(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, FlarePrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Todo lo de la mano, sin tocar escenas: modelos, bengala lanzada, ajustes de la escopeta y agarres de los ocho personajes.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Poner la escopeta y los objetos de la mano")]
        public static void InstallHandItems()
        {
            BuildHandModels();
            DressFlare();
            var player = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                SetRef(player.GetComponent<PlayerInventory>(), "shotgun", GetOrCreate<ShotgunSettings>(ShotgunSettingsPath));
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
            AssetDatabase.SaveAssets();
            CharacterModels.Install();
            Debug.Log("[Mano] Escopeta y objetos puestos");
        }
    }
}
