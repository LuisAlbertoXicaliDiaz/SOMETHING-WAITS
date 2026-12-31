using System.IO;
using SomethingWaits.Inventory;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Encargo 011 Fase 2: bengala de emergencia, jeringa de adrenalina y cuña para puertas.
    /// Genera modelos propios, prefabs, ScriptableObjects y enlaza al jugador sin tocar el resto del proyecto.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string FlarePrefabPath = ItemPrefabFolder + "/Flare.prefab";
        public const string FlareSettingsPath = "Assets/_Project/Data/Items/FlareSettings.asset";
        public const string SyringeSettingsPath = "Assets/_Project/Data/Items/SyringeSettings.asset";
        public const string DoorWedgeSettingsPath = "Assets/_Project/Data/Items/DoorWedgeSettings.asset";
        public const string SupportItemsSettingsPath = "Assets/_Project/Data/Items/SupportItemsSettings.asset";

        /// <summary>Crea o actualiza bengala, jeringa y cuña, sus ajustes y los enlaza al jugador. Después regenerar Lab + WallResident.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar objetos de apoyo (Fase 2)")]
        public static void BuildSupportItemsOnly()
        {
            EnsureFolder(ItemFolder);
            EnsureFolder(ItemPrefabFolder);
            EnsureFolder(ItemModelFolder);
            EnsureFolder(TextureFolder);

            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            SetRef(catalog, "outline", LabMaterials.Asset("ItemOutline", "SOMETHING WAITS/Item Outline"));

            var flareSettings = GetOrCreate<FlareSettings>(FlareSettingsPath);
            var syringeSettings = GetOrCreate<SyringeSettings>(SyringeSettingsPath);
            if (syringeSettings.AimMaxAngle < 48f) { syringeSettings.AimMaxAngle = 50f; EditorUtility.SetDirty(syringeSettings); }
            var wedgeSettings = GetOrCreate<DoorWedgeSettings>(DoorWedgeSettingsPath);
            GetOrCreate<SupportItemsSettings>(SupportItemsSettingsPath);

            BuildHandModels(); // bengala, jeringa y cuña, de Blender
            var flarePrefab = BuildFlarePrefab(flareSettings);

            LinkSupportItemsToPlayer(flarePrefab, flareSettings, syringeSettings, wedgeSettings);
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Objetos de apoyo (bengala, jeringa, cuña) regenerados.");
        }

        private static GameObject BuildFlarePrefab(FlareSettings settings)
        {
            var root = new GameObject("Flare");
            try
            {
                root.AddComponent<NetworkObject>();
                var nt = root.AddComponent<NetworkTransform>();
                nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
                nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
                nt.Interpolate = true;

                FlareBody(root.transform);

                var tip = new GameObject("Tip").transform;
                tip.SetParent(root.transform, false);
                tip.localPosition = new Vector3(0f, 0.165f, 0f);

                var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flame.name = "Llama";
                Object.DestroyImmediate(flame.GetComponent<Collider>());
                flame.transform.SetParent(tip, false);
                flame.transform.localScale = Vector3.one * 0.048f;
                var flameRenderer = flame.GetComponent<Renderer>();
                flameRenderer.sharedMaterial = M.GlowRed;
                flameRenderer.shadowCastingMode = ShadowCastingMode.Off;

                var light = tip.gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.20f, 0.12f, 1f);
                light.intensity = settings.LightIntensity;
                light.range = settings.VisualRange;
                light.shadows = LightShadows.None;

                var sparks = AddFlareParticles(tip, "Chispas", M.Spark, new Color(1f, 0.36f, 0.18f, 1f), 28f, 0.45f, 0.025f, 1.3f, 0.25f);
                var smoke = AddFlareParticles(tip, "Humo", M.Dust, new Color(0.75f, 0.65f, 0.65f, 0.28f), 7f, 1.6f, 0.14f, 0.38f, -0.05f);

                var audio = AddAudio(root);
                audio.minDistance = 1.2f;
                audio.maxDistance = 14f;
                audio.loop = true;

                var flare = root.AddComponent<NetworkFlare>();
                SetRef(flare, "settings", settings);
                SetRef(flare, "tip", tip);
                SetRef(flare, "flareLight", light);
                SetRef(flare, "flameRenderer", flameRenderer);
                SetRef(flare, "sparks", sparks);
                SetRef(flare, "smoke", smoke);
                SetRef(flare, "burnSource", audio);

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, FlarePrefabPath);
                RegisterNetworkPrefab(prefab);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static ParticleSystem AddFlareParticles(Transform parent, string name, Material mat, Color color, float rate, float lifetime, float size, float speed, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.012f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            return ps;
        }

        private static void LinkSupportItemsToPlayer(GameObject flarePrefab, FlareSettings flareSettings, SyringeSettings syringeSettings, DoorWedgeSettings wedgeSettings)
        {
            var player = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var inventory = player.GetComponent<PlayerInventory>();
                SetRef(inventory, "flarePrefab", flarePrefab.GetComponent<NetworkObject>());
                SetRef(inventory, "flares", flareSettings);
                SetRef(inventory, "syringes", syringeSettings);
                SetRef(inventory, "doorWedges", wedgeSettings);
                SetRef(inventory, "sampleVial", GetOrCreate<SampleVialSettings>("Assets/_Project/Data/Items/SampleVialSettings.asset"));
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        /// <summary>En la escena del laboratorio: reparte bengalas, jeringas y cuñas en los huecos libres.</summary>
        private static void BuildSupportItemScatter(GameObject pickupPrefab)
        {
            var go = new GameObject("Objetos_de_apoyo");
            var scatter = go.AddComponent<SupportItemScatter>();
            SetRef(scatter, "pickupPrefab", pickupPrefab.GetComponent<NetworkObject>());
            SetRef(scatter, "catalog", catalog);
            SetRef(scatter, "flareItem", flareItem);
            SetRef(scatter, "syringeItem", syringeItem);
            SetRef(scatter, "doorWedgeItem", doorWedgeItem);
            SetRef(scatter, "settings", GetOrCreate<SupportItemsSettings>(SupportItemsSettingsPath));
        }

    }
}
