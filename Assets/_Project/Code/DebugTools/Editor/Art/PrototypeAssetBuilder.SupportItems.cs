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
        private const string SupportMeshesPath = "Assets/_Project/Art/Models/SupportItems.asset";
        private const string FlareLabelTexturePath = TextureFolder + "/Label_Bengala.png";
        private const string FlareLabelMaterialPath = "Assets/_Project/Data/Items/Mat_FlareLabel.mat";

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

            var labelMat = EnsureFlareLabelMaterial();
            var meshes = MeshContainer(SupportMeshesPath);

            // 1. BENGALA DE EMERGENCIA (~30 cm: mitad inferior roja, mitad superior blanca, tapa negra y etiqueta propia).
            var flareMesh = BuildFlareMesh(labelMat);
            var flareFloor = SaveModel(flareMesh, "Model_Bengala", meshes, new Vector3(0f, 0.026f, 0f), Quaternion.Euler(0f, 22f, 90f), 1.0f);
            SetModel(flareItem, flareFloor, null);
            // Se sujeta por la parte roja, con la punta blanca hacia delante y arriba, lejos de la cara.
            SetHeld(flareItem, new Vector3(0.01f, 0.055f, 0.04f), new Vector3(36f, 0f, -90f), 0.92f);
            SetHand(flareItem, new Vector3(0.06f, 0.06f, 0.07f), new Vector3(-8f, 12f, 0f), new Vector3(-28f, 0f, 0f));

            // 2. JERINGA DE ADRENALINA (~18 cm: émbolo metálico, cuerpo de vidrio con líquido verde y aguja fina).
            var syringeMesh = BuildSyringeMesh();
            var syringeFloor = SaveModel(syringeMesh, "Model_Jeringa", meshes, new Vector3(0f, 0.020f, 0f), Quaternion.Euler(0f, -18f, 90f), 1.05f);
            SetModel(syringeItem, syringeFloor, null);
            SetHeld(syringeItem, new Vector3(0f, 0.02f, 0.02f), new Vector3(68f, 0f, -90f), 1.0f);
            SetHand(syringeItem, new Vector3(0.06f, 0.11f, 0.07f), new Vector3(-12f, 12f, 0f), new Vector3(-22f, 0f, 0f));

            // 3. CUÑA PARA PUERTAS (cuña sólida naranja/goma con estrías antideslizantes).
            var wedgeMesh = BuildDoorWedgeMesh();
            var wedgeFloor = SaveModel(wedgeMesh, "Model_Cuna", meshes, Vector3.zero, Quaternion.Euler(0f, 28f, 0f), 1.15f);
            SetModel(doorWedgeItem, wedgeFloor, null);
            SetHeld(doorWedgeItem, new Vector3(0f, 0.01f, 0.02f), new Vector3(14f, 18f, 0f), 0.92f);
            SetHand(doorWedgeItem, new Vector3(0.06f, 0.11f, 0.07f), new Vector3(-12f, 16f, 0f), new Vector3(24f, 0f, 0f));

            var flarePrefab = BuildFlarePrefab(flareMesh, flareSettings, meshes);
            AssetDatabase.SaveAssetIfDirty(meshes);

            LinkSupportItemsToPlayer(flarePrefab, flareSettings, syringeSettings, wedgeSettings);
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Objetos de apoyo (bengala, jeringa, cuña) regenerados.");
        }

        private static PropMesh BuildFlareMesh(Material labelMat)
        {
            var m = new PropMesh();
            // Tubo de 30 cm centrado en Y (-0.15 a +0.15), radio 2,2 cm.
            m.Cylinder(M.Rubber, new Vector3(0f, -0.155f, 0f), new Vector3(0f, -0.132f, 0f), 0.0235f, 20, 0.002f); // tapa base negra
            m.Cylinder(M.MetalRed, new Vector3(0f, -0.132f, 0f), new Vector3(0f, 0.000f, 0f), 0.022f, 20);          // mitad inferior roja (agarre)
            for (int i = 0; i < 4; i++)
                m.Cylinder(M.Rubber, new Vector3(0f, -0.112f + i * 0.024f, 0f), new Vector3(0f, -0.106f + i * 0.024f, 0f), 0.0228f, 20);
            m.Cylinder(M.MetalWhite, new Vector3(0f, 0.000f, 0f), new Vector3(0f, 0.135f, 0f), 0.022f, 20);         // mitad superior blanca
            m.Cylinder(M.Rubber, new Vector3(0f, 0.135f, 0f), new Vector3(0f, 0.155f, 0f), 0.0238f, 20, 0.002f);    // tapa negra superior
            m.Cylinder(M.MetalDark, new Vector3(0f, 0.152f, 0f), new Vector3(0f, 0.162f, 0f), 0.013f, 16);          // boquilla encendedor

            // Etiqueta propia «BENGALA DE EMERGENCIA» en la mitad superior blanca (dos caras opuestas ligeramente separadas).
            if (labelMat != null)
            {
                m.Panel(labelMat, new Vector3(0f, 0.068f, 0.0232f), Vector3.forward, new Vector2(0.026f, 0.110f));
                m.Panel(labelMat, new Vector3(0f, 0.068f, -0.0232f), Vector3.back, new Vector2(0.026f, 0.110f));
            }
            return m;
        }

        private static PropMesh BuildSyringeMesh()
        {
            var m = new PropMesh();
            // Jeringa de ~18 cm centrada en Y (-0.09 a +0.09).
            m.Cylinder(M.MetalDark, new Vector3(0f, -0.092f, 0f), new Vector3(0f, -0.084f, 0f), 0.017f, 16);  // tope émbolo
            m.Cylinder(M.Chrome, new Vector3(0f, -0.084f, 0f), new Vector3(0f, -0.038f, 0f), 0.005f, 12);     // vástago
            m.Box(M.MetalDark, new Vector3(0f, -0.036f, 0f), new Vector3(0.038f, 0.006f, 0.016f), 0.001f);    // pestaña dedos
            m.Cylinder(M.Glass, new Vector3(0f, -0.035f, 0f), new Vector3(0f, 0.048f, 0f), 0.0125f, 18);      // cuerpo transparente
            m.Cylinder(M.GlowGreen, new Vector3(0f, -0.028f, 0f), new Vector3(0f, 0.038f, 0f), 0.0095f, 16);  // adrenalina
            m.Cylinder(M.Rubber, new Vector3(0f, -0.034f, 0f), new Vector3(0f, -0.024f, 0f), 0.0108f, 16);    // junta émbolo
            m.Cylinder(M.MetalDark, new Vector3(0f, 0.048f, 0f), new Vector3(0f, 0.060f, 0f), 0.0075f, 14);   // collarín aguja
            m.Cylinder(M.Chrome, new Vector3(0f, 0.060f, 0f), new Vector3(0f, 0.096f, 0f), 0.0018f, 10);      // aguja
            return m;
        }

        private static PropMesh BuildDoorWedgeMesh()
        {
            var m = new PropMesh();
            // Cuña escalonada suave de 16 cm de largo (Z de -0.08 a +0.08), 7,5 cm de ancho, subiendo de 0,6 cm a 4,8 cm.
            const int slices = 10;
            float length = 0.16f;
            float width = 0.076f;
            for (int i = 0; i < slices; i++)
            {
                float t0 = i / (float)slices;
                float t1 = (i + 1) / (float)slices;
                float tm = (t0 + t1) * 0.5f;
                float h = Mathf.Lerp(0.008f, 0.048f, tm);
                float z = Mathf.Lerp(-length * 0.5f, length * 0.5f, tm);
                float segLen = length / slices + 0.001f;
                m.Box(M.Rubber, new Vector3(0f, 0.004f, z), new Vector3(width, 0.008f, segLen), 0.001f);
                if (h > 0.008f)
                    m.Box(M.MetalRed, new Vector3(0f, 0.008f + (h - 0.008f) * 0.5f, z), new Vector3(width * 0.96f, h - 0.008f, segLen), 0.001f);
                if (i % 2 == 1)
                    m.Box(M.Rubber, new Vector3(0f, h + 0.001f, z), new Vector3(width * 0.86f, 0.003f, segLen * 0.45f), 0f);
            }
            return m;
        }

        private static GameObject BuildFlarePrefab(PropMesh flareMesh, FlareSettings settings, Object meshes)
        {
            var root = new GameObject("Flare");
            try
            {
                root.AddComponent<NetworkObject>();
                var nt = root.AddComponent<NetworkTransform>();
                nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
                nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
                nt.Interpolate = true;

                flareMesh.Build("Bengala_Malla", root.transform, meshes, Vector3.zero, 0f, isStatic: false);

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

        /// <summary>Textura y material propios de la etiqueta «BENGALA DE EMERGENCIA» (generada por código).</summary>
        private static Material EnsureFlareLabelMaterial()
        {
            const int w = 256, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
            var pixels = new Color[w * h];
            Color white = new Color(0.95f, 0.94f, 0.91f, 1f);
            Color red = new Color(0.78f, 0.12f, 0.10f, 1f);
            Color ink = new Color(0.10f, 0.10f, 0.12f, 1f);

            for (int y = 0; y < h; y++)
            {
                bool border = y < 8 || y >= h - 8;
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = border ? red : white;
            }

            DrawBitmapText(pixels, w, h, "BENGALA DE", 28, 36, 4, ink);
            DrawBitmapText(pixels, w, h, "EMERGENCIA", 28, 12, 4, red);

            // El texto se lee a lo largo del tubo: la imagen se gira un cuarto de vuelta.
            var turned = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    turned[x * h + (h - 1 - y)] = pixels[y * w + x];
            tex.Reinitialize(h, w);
            tex.SetPixels(turned);
            tex.Apply();
            File.WriteAllBytes(FlareLabelTexturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(FlareLabelTexturePath, ImportAssetOptions.ForceUpdate);

            var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(FlareLabelTexturePath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(FlareLabelMaterialPath);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = "Mat_FlareLabel" };
                AssetDatabase.CreateAsset(mat, FlareLabelMaterialPath);
            }
            mat.SetTexture("_BaseMap", imported);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void DrawBitmapText(Color[] pixels, int w, int h, string text, int startX, int startY, int scale, Color color)
        {
            int x = startX;
            foreach (char ch in text)
            {
                var glyph = Glyph(ch);
                for (int row = 0; row < 5; row++)
                {
                    int bits = glyph[row];
                    for (int col = 0; col < 4; col++)
                    {
                        if ((bits & (1 << (3 - col))) == 0) continue;
                        for (int dy = 0; dy < scale; dy++)
                            for (int dx = 0; dx < scale; dx++)
                            {
                                int px = x + col * scale + dx;
                                int py = startY + (4 - row) * scale + dy;
                                if (px >= 0 && px < w && py >= 0 && py < h)
                                    pixels[py * w + px] = color;
                            }
                    }
                }
                x += 5 * scale;
            }
        }

        private static int[] Glyph(char c) => c switch
        {
            'A' => new[] { 0b0110, 0b1001, 0b1111, 0b1001, 0b1001 },
            'B' => new[] { 0b1110, 0b1001, 0b1110, 0b1001, 0b1110 },
            'C' => new[] { 0b0111, 0b1000, 0b1000, 0b1000, 0b0111 },
            'D' => new[] { 0b1110, 0b1001, 0b1001, 0b1001, 0b1110 },
            'E' => new[] { 0b1111, 0b1000, 0b1110, 0b1000, 0b1111 },
            'G' => new[] { 0b0111, 0b1000, 0b1011, 0b1001, 0b0111 },
            'I' => new[] { 0b1110, 0b0100, 0b0100, 0b0100, 0b1110 },
            'L' => new[] { 0b1000, 0b1000, 0b1000, 0b1000, 0b1111 },
            'M' => new[] { 0b1001, 0b1111, 0b1111, 0b1001, 0b1001 },
            'N' => new[] { 0b1001, 0b1101, 0b1011, 0b1001, 0b1001 },
            'R' => new[] { 0b1110, 0b1001, 0b1110, 0b1010, 0b1001 },
            _ => new[] { 0, 0, 0, 0, 0 },
        };
    }
}
