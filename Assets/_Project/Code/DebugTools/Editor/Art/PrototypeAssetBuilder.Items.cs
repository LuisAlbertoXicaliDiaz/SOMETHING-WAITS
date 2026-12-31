using System.Collections.Generic;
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
            // No se guarda todavía: si la generación se corta a medias, en disco sigue la malla anterior y no un archivo vacío.
            EditorUtility.SetDirty(main);
            return main;
        }

        private static void BuildItemModels()
        {
            EnsureFolder(ItemModelFolder);
            BuildHandModels(); // los modelos, de Blender: PrototypeAssetBuilder.Hand.cs
            SetIcon(flashlightItem, "icon_linterna");
            SetIcon(fuseItem, "icon_fusible");
            BuildBattery();
            SetRef(keyItem, "icon", M.Texture("icon_llave"));
            // En la mano (palma en el origen, dedos alrededor de Z).
            SetHeld(flashlightItem, Vector3.zero, Vector3.zero, 1f);
            SetHeld(screwdriverItem, new Vector3(0.006f, -0.022f, 0.045f), Vector3.zero, 1.0f);
            SetHand(screwdriverItem, new Vector3(0.045f, 0.055f, 0f), new Vector3(-16f, 26f, 0f), new Vector3(0f, -6f, -70f)); // gira como al desatornillar
            SetHeld(crowbarItem, new Vector3(-0.007f, -0.010f, 0.02f), new Vector3(0f, 0f, -90f), 0.88f);
            SetHand(crowbarItem, new Vector3(0.04f, 0.045f, 0.02f), new Vector3(-36f, 24f, 0f), new Vector3(34f, 0f, 0f)); // hace palanca
            HoldD20Items();
            BuildCellKeyModel();
        }

        /// <summary>Objetos de D-20: tarjetas (las seis), cizalla, vial, manivela y nota con código. Con el detalle de la palanca y el desarmador.</summary>
        private static void HoldD20Items()
        {
            SetHeld(boltCutterItem, new Vector3(-0.012f, -0.04f, 0.16f), new Vector3(0f, 0f, -90f), 0.75f);
            SetHand(boltCutterItem, new Vector3(0.04f, 0.045f, 0.02f), new Vector3(-30f, 24f, 0f), new Vector3(20f, 0f, 0f));

            SetHeld(crankItem, new Vector3(-0.055f, -0.013f, 0.135f), Vector3.zero, 0.8f);
            SetHand(crankItem, new Vector3(0.03f, 0.03f, 0f), new Vector3(-18f, 14f, 0f), Vector3.zero); // se coge por el puño, no por el codo

            BuildCards();
        }

        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar modelos de objetos")]
        public static void BuildItemModelsOnly()
        {
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            BuildItemModels();
            var pickup = BuildPickupPrefab();
            RegisterNetworkPrefab(pickup);
            BuildPlayerPrefab(GetOrCreateMovementSettings(), pickup);
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Modelos de objetos y manos del jugador regenerados.");
        }

        /// <summary>
        /// Repara de forma atómica los contenedores de mallas y prefabs (objetos, jugador y criaturas)
        /// sin regenerar ni modificar ninguna escena .unity.
        /// </summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Reparar mallas y prefabs (sin escenas)")]
        public static void RepairPrefabsWithoutScenes()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(ItemFolder);
            EnsureFolder(ItemPrefabFolder);
            EnsureFolder("Assets/_Project/Data/World");

            var settings = GetOrCreateMovementSettings();
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            BuildItemModels();
            var pickup = BuildPickupPrefab();
            RegisterNetworkPrefab(pickup);
            BuildPlayerPrefab(settings, pickup);
            var tracker = BuildTrackerPrefab();
            BuildRoster(
                ("rastreador", tracker),
                ("huesped", BuildGuestPrefab()),
                ("observador", BuildObserverPrefab()),
                ("trepador", BuildClimberPrefab()),
                ("residente", BuildResidentPrefab()),
                ("cabrio", BuildGoatPrefab()),
                (MatchSetup.ForestOnly, BuildSwinePrefab()));
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Contenedores de mallas y prefabs sincronizados (escenas intactas).");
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

        private static void SetIcon(ItemDefinition item, string icon) => SetRef(item, "icon", M.Texture(icon));

        private static void SetModel(ItemDefinition item, GameObject model, string icon)
        {
            SetRef(item, "model", model);
            SetRef(item, "icon", string.IsNullOrEmpty(icon) ? null : M.Texture(icon));
        }

        /// <summary>
        /// Lo que se coge de lado, como un vaso, o por el mango: cada cosa derecha en la mano, no apoyada en la palma abierta.
        /// Los dedos los cierra CharacterModels.Grips con el mismo criterio; si se cambia algo aquí, hay que volver a poner los personajes.
        /// </summary>
        internal static void HoldLikeInRealLife()
        {
            ItemDefinition I(string n) => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Item_" + n + " t:ItemDefinition")[0]));
            SetUpright(I("Bateria"), Vector3.up, new Vector3(0f, 0.041f * BatteryOnFloor, 0f), 180f, 1f / BatteryOnFloor, new Vector3(0.05f, 0.05f, 0.03f), new Vector3(-78f, 14f, 0f), new Vector3(16f, 0f, 0f));
            SetUpright(I("Fusible"), Vector3.up, new Vector3(0f, 0.150f, 0f), 0f, 0.50f, new Vector3(0.05f, 0.05f, 0.04f), new Vector3(-70f, 14f, 0f), new Vector3(24f, 0f, 0f));
            SetUpright(I("Mono"), Vector3.up, new Vector3(0f, 0.060f, 0f), -25f, 0.85f, new Vector3(0.05f, 0.125f, 0.11f), new Vector3(-80f, 16f, 0f), new Vector3(0f, 0f, 30f));
            var up = new Vector3(-0.927f, 0f, 0.375f); // tumbada en el suelo y girada 22°
            SetUpright(I("Bengala"), up, new Vector3(0.061f, 0.024f, -0.024f), 0f, 0.92f, new Vector3(0.06f, 0.05f, 0.07f), new Vector3(-58f, 12f, 0f), new Vector3(-28f, 0f, 0f));
            SetUpright(I("Vial"), new Vector3(-0.93f, 0f, 0.365f), new Vector3(-0.076f, 0.020f, 0.025f), 0f, 0.85f, new Vector3(0.06f, 0.10f, 0.06f), new Vector3(-66f, 12f, 0f), Vector3.zero);
            // La aguja, hacia abajo y hacia delante; el émbolo, bajo el pulgar.
            SetUpright(I("Jeringa"), new Vector3(0.951f, 0f, 0.309f), new Vector3(-0.002f, 0.020f, -0.001f), 0f, 1f, new Vector3(0.06f, 0.11f, 0.07f), new Vector3(-112f, 10f, 0f), new Vector3(-22f, 0f, 0f));
            // La cuña, por el lado grueso y con la punta hacia la puerta.
            SetHeld(I("Cuna"), new Vector3(0f, -0.02f, 0.045f), new Vector3(0f, 152f, 0f), 0.92f);
            SetHand(I("Cuna"), new Vector3(0.09f, 0.06f, 0.07f), new Vector3(-12f, 10f, 0f), new Vector3(24f, 0f, 0f));
            // Las cintas, cogidas por un lado y con la etiqueta hacia quien las lleva.
            foreach (string tape in new[] { "CintaBienvenida", "CintaCierre" })
                if (AssetDatabase.FindAssets("Item_" + tape + " t:ItemDefinition").Length > 0)
                    SetUpright(I(tape), Vector3.right, new Vector3(-0.075f, 0.0125f, 0f), 0f, 0.95f, new Vector3(0.05f, 0.08f, 0.06f), new Vector3(-74f, 14f, 0f), new Vector3(20f, 0f, 0f));
        }

        /// <summary>
        /// Coloca un objeto con su eje a lo largo de la palma y lo que se agarra en su centro. Eje y punto, en el espacio del modelo sin escalar;
        /// «spin» lo gira sobre sí mismo y «hand» y «turn» llevan la mano a su postura.
        /// </summary>
        internal static void SetUpright(ItemDefinition item, Vector3 axis, Vector3 at, float spin, float scale, Vector3 hand, Vector3 turn, Vector3 use)
        {
            var q = Quaternion.AngleAxis(spin, Vector3.forward) * Quaternion.FromToRotation(axis.normalized, Vector3.forward);
            SetHeld(item, -(q * at * scale), q.eulerAngles, scale);
            SetHand(item, hand, turn, use);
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

        private static void SetAim(ItemDefinition item, Vector3 sight, Vector3 forward, Vector3 up)
        {
            var so = new SerializedObject(item);
            so.FindProperty("canAim").boolValue = true;
            so.FindProperty("sightPoint").vector3Value = sight;
            so.FindProperty("sightForward").vector3Value = forward;
            so.FindProperty("sightUp").vector3Value = up;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
        }

        /// <summary>Inclinación de la empuñadura del lanzadardos hacia atrás (grados).</summary>
        private const float DartGunRake = 22f;

        private static void SetHand(ItemDefinition item, Vector3 position, Vector3 euler, Vector3 use)
        {
            var so = new SerializedObject(item);
            so.FindProperty("handPosition").vector3Value = position;
            so.FindProperty("handEuler").vector3Value = euler;
            so.FindProperty("useEuler").vector3Value = use;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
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
