using System.IO;
using SomethingWaits.DebugTools;
using SomethingWaits.Inventory;
using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.UI;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Genera de forma reproducible los assets del prototipo (Fase 1): ajustes, prefab del jugador
    /// y escena de prueba de red. Menú: SOMETHING WAITS > Prototipo > Regenerar assets.
    /// Batch: -executeMethod SomethingWaits.DebugTools.Editor.PrototypeAssetBuilder.BuildAll
    /// Las escenas generadas pertenecen a Claude Code; no editarlas a mano (se sobrescriben).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string DataFolder = "Assets/_Project/Data/Players";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Players";
        public const string SceneFolder = "Assets/_Project/Scenes";
        public const string MovementSettingsPath = DataFolder + "/MovementSettings_Prototype.asset";
        public const string FlashlightSettingsPath = DataFolder + "/FlashlightSettings_Prototype.asset";
        public const string StimulusSettingsPath = "Assets/_Project/Data/World/StimulusSettings_Prototype.asset";
        public const string PlayerPrefabPath = PrefabFolder + "/Player.prefab";
        public const string NetworkTestScenePath = SceneFolder + "/Proto_NetworkTest.unity";
        public const string ItemFolder = "Assets/_Project/Data/Items";
        public const string ItemPrefabFolder = "Assets/_Project/Prefabs/Items";
        public const string CatalogPath = ItemFolder + "/ItemCatalog.asset";
        public const string PickupPrefabPath = ItemPrefabFolder + "/Pickup.prefab";
        public const string TextureFolder = "Assets/_Project/Art/Textures/Proto";
        public const string GridTexturePath = TextureFolder + "/Proto_Grid.png";
        public const string NetworkPrefabsListPath = "Assets/DefaultNetworkPrefabs.asset";

        // Paleta del greybox (legible, sin arte final).
        private static readonly Color FloorColor = new Color(0.30f, 0.31f, 0.33f);
        private static readonly Color WallColor = new Color(0.40f, 0.41f, 0.43f);
        private static readonly Color PartitionColor = new Color(0.47f, 0.45f, 0.42f);
        private static readonly Color TunnelColor = new Color(0.30f, 0.33f, 0.38f);
        private static readonly Color RampColor = new Color(0.40f, 0.38f, 0.34f);
        private static readonly Color CrateColor = new Color(0.52f, 0.40f, 0.26f);
        private static readonly Color MarkingColor = new Color(0.85f, 0.70f, 0.25f);
        private static readonly Color FogColor = new Color(0.05f, 0.056f, 0.072f);

        private static ItemCatalog catalog;
        private static ItemDefinition flashlightItem, batteryItem, keyItem, fuseItem;
        private static ItemDefinition screwdriverItem, crowbarItem, blackKeyItem, credentialItem, dartGunItem;
        // D-20 (usuario, 2026-12-17).
        private static ItemDefinition blueKeyItem, greenKeyItem, yellowKeyItem, boltCutterItem, vialItem, crankItem, codeNoteItem;
        // Encargo 011 Fase 2 (usuario, 2026-12-22): bengala, jeringa de adrenalina y cuña para puertas.
        private static ItemDefinition flareItem, syringeItem, doorWedgeItem;
        private static ItemDefinition welcomeTapeItem, escapeTapeItem, cellKeyItem;

        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar assets")]
        public static void BuildAll()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(SceneFolder);
            EnsureFolder(ItemFolder);
            EnsureFolder(ItemPrefabFolder);
            EnsureFolder("Assets/_Project/Data/World");

            var settings = GetOrCreateMovementSettings();
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            SetRef(catalog, "outline", LabMaterials.Asset("ItemOutline", "SOMETHING WAITS/Item Outline"));
            BuildItemModels();
            var pickup = BuildPickupPrefab();
            RegisterNetworkPrefab(pickup);
            var prefab = BuildPlayerPrefab(settings, pickup);
            var tracker = BuildTrackerPrefab();
            BuildRoster(("rastreador", tracker), ("huesped", BuildGuestPrefab()), ("observador", BuildObserverPrefab()), ("trepador", BuildClimberPrefab()), ("residente", BuildResidentPrefab()), ("cabrio", BuildGoatPrefab()), (MatchSetup.ForestOnly, BuildSwinePrefab()));
            BuildNetworkTestScene(prefab, pickup);
            BuildClimbScene(prefab);
            BuildLabScene(prefab, pickup);

            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Assets del prototipo regenerados.");
        }

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset; // No pisamos valores ajustados a mano.
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static MovementSettings GetOrCreateMovementSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementSettingsPath);
            if (settings != null) return settings; // No pisamos valores ajustados a mano.
            settings = ScriptableObject.CreateInstance<MovementSettings>();
            AssetDatabase.CreateAsset(settings, MovementSettingsPath);
            return settings;
        }

        // ---------------- Objetos (Hito 3) ----------------

        private static ItemCatalog GetOrCreateCatalog()
        {
            // Conserva los IDs 1–4 para compatibilidad (Linterna, Batería, Tarjeta roja/Llave, Fusible)
            // y añade IDs 5–8 para la misión variable (Desarmador, Palanca, Tarjeta negra, Credencial).
            flashlightItem = WriteItem("Item_Linterna", "Linterna", ItemKind.Flashlight, new Color(0.22f, 0.24f, 0.28f), new Vector3(0.1f, 0.1f, 0.3f), MissionItemRole.None);
            batteryItem = WriteItem("Item_Bateria", "Batería", ItemKind.Battery, new Color(0.95f, 0.80f, 0.22f), new Vector3(0.13f, 0.26f, 0.13f), MissionItemRole.Battery);
            keyItem = WriteItem("Item_Llave", "Tarjeta roja", ItemKind.Key, new Color(0.85f, 0.22f, 0.18f), new Vector3(0.32f, 0.07f, 0.14f), MissionItemRole.RedKeycard);
            fuseItem = WriteItem("Item_Fusible", "Fusible", ItemKind.Objective, new Color(0.30f, 0.80f, 0.75f), new Vector3(0.12f, 0.28f, 0.12f), MissionItemRole.Fuse);
            screwdriverItem = WriteItem("Item_Desarmador", "Desarmador", ItemKind.Tool, new Color(0.92f, 0.68f, 0.14f), new Vector3(0.08f, 0.06f, 0.30f), MissionItemRole.Screwdriver);
            crowbarItem = WriteItem("Item_Palanca", "Palanca", ItemKind.Tool, new Color(0.75f, 0.18f, 0.16f), new Vector3(0.12f, 0.08f, 0.50f), MissionItemRole.Crowbar);
            blackKeyItem = WriteItem("Item_TarjetaNegra", "Tarjeta negra", ItemKind.Key, new Color(0.14f, 0.15f, 0.18f), new Vector3(0.32f, 0.07f, 0.14f), MissionItemRole.BlackKeycard);
            credentialItem = WriteItem("Item_Credencial", "Credencial", ItemKind.Credential, new Color(0.26f, 0.58f, 0.82f), new Vector3(0.24f, 0.06f, 0.30f), MissionItemRole.Credential);

            dartGunItem = WriteItem("Item_Lanzadardos", "Lanzadardos", ItemKind.DartGun, new Color(0.20f, 0.42f, 0.30f), new Vector3(0.08f, 0.16f, 0.30f), MissionItemRole.None);
            decoyItem = WriteItem("Item_Mono", "Mono de cuerda", ItemKind.Decoy, new Color(0.86f, 0.62f, 0.07f), new Vector3(0.12f, 0.25f, 0.12f), MissionItemRole.None);
            // D-20: van al final para no cambiar los ids de los demás.
            blueKeyItem = WriteItem("Item_TarjetaAzul", "Tarjeta azul", ItemKind.Key, new Color(0.16f, 0.32f, 0.85f), new Vector3(0.32f, 0.07f, 0.14f), MissionItemRole.BlueKeycard);
            greenKeyItem = WriteItem("Item_TarjetaVerde", "Tarjeta verde", ItemKind.Key, new Color(0.18f, 0.66f, 0.28f), new Vector3(0.32f, 0.07f, 0.14f), MissionItemRole.GreenKeycard);
            yellowKeyItem = WriteItem("Item_TarjetaAmarilla", "Tarjeta amarilla", ItemKind.Key, new Color(0.92f, 0.74f, 0.14f), new Vector3(0.32f, 0.07f, 0.14f), MissionItemRole.YellowKeycard);
            boltCutterItem = WriteItem("Item_Cizalla", "Pinzas", ItemKind.Tool, new Color(0.80f, 0.20f, 0.14f), new Vector3(0.14f, 0.06f, 0.62f), MissionItemRole.BoltCutter);
            vialItem = WriteItem("Item_Vial", "Vial de muestra", ItemKind.Generic, new Color(0.40f, 0.95f, 0.55f), new Vector3(0.05f, 0.16f, 0.05f), MissionItemRole.Vial);
            crankItem = WriteItem("Item_Manivela", "Manivela", ItemKind.Tool, new Color(0.55f, 0.56f, 0.58f), new Vector3(0.10f, 0.08f, 0.42f), MissionItemRole.Crank);
            codeNoteItem = WriteItem("Item_NotaCodigo", "Nota con un código", ItemKind.Generic, new Color(0.85f, 0.82f, 0.70f), new Vector3(0.16f, 0.02f, 0.22f), MissionItemRole.CodeNote);
            // Fase 2 (2026-12-22): siempre al final para no cambiar ningún id anterior.
            flareItem = WriteItem("Item_Bengala", "Bengala de emergencia", ItemKind.Flare, new Color(0.88f, 0.16f, 0.14f), new Vector3(0.05f, 0.30f, 0.05f), MissionItemRole.None);
            syringeItem = WriteItem("Item_Jeringa", "Jeringa de adrenalina", ItemKind.Syringe, new Color(0.20f, 0.85f, 0.45f), new Vector3(0.04f, 0.18f, 0.04f), MissionItemRole.None);
            doorWedgeItem = WriteItem("Item_Cuna", "Cuña para puertas", ItemKind.DoorWedge, new Color(0.86f, 0.34f, 0.12f), new Vector3(0.08f, 0.05f, 0.17f), MissionItemRole.None);
            // Cintas del bosque (usuario, 2026-12-26).
            welcomeTapeItem = WriteItem("Item_CintaBienvenida", "Cinta VHS «Bienvenida»", ItemKind.VideoTape, new Color(0.10f, 0.10f, 0.11f), new Vector3(0.19f, 0.03f, 0.10f), MissionItemRole.None);
            escapeTapeItem = WriteItem("Item_CintaCierre", "Cinta VHS «Noche del cierre»", ItemKind.VideoTape, new Color(0.10f, 0.10f, 0.11f), new Vector3(0.19f, 0.03f, 0.10f), MissionItemRole.None);
            // Celda de Dogdi (usuario, 2026-12-26).
            cellKeyItem = WriteItem("Item_LlaveCelda", "Llave de la celda", ItemKind.Key, new Color(0.62f, 0.56f, 0.46f), new Vector3(0.05f, 0.02f, 0.13f), MissionItemRole.CellKey);

            var cat = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<ItemCatalog>();
                AssetDatabase.CreateAsset(cat, CatalogPath);
            }
            SetArray(cat, "items", new Object[]
            {
                flashlightItem, batteryItem, keyItem, fuseItem,
                screwdriverItem, crowbarItem, blackKeyItem, credentialItem, dartGunItem, decoyItem,
                blueKeyItem, greenKeyItem, yellowKeyItem, boltCutterItem, vialItem, crankItem, codeNoteItem,
                flareItem, syringeItem, doorWedgeItem,
                welcomeTapeItem, escapeTapeItem, cellKeyItem,
            });
            cat.AssignIds();
            EditorUtility.SetDirty(cat);
            return cat;
        }

        private static ItemDefinition WriteItem(string file, string displayName, ItemKind kind, Color color, Vector3 size, MissionItemRole role)
        {
            string path = $"{ItemFolder}/{file}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(item, path);
            }
            var so = new SerializedObject(item);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("kind").enumValueIndex = (int)kind;
            var roleProp = so.FindProperty("missionRole");
            if (roleProp != null) roleProp.intValue = (int)role;
            so.FindProperty("color").colorValue = color;
            so.FindProperty("size").vector3Value = size;
            so.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        private static GameObject BuildPickupPrefab()
        {
            var root = new GameObject("Pickup");
            try
            {
                root.AddComponent<NetworkObject>();
                // Collider bajo: se puede pisar (escalón 0.3 m) y el rayo de interacción lo detecta.
                var box = root.AddComponent<BoxCollider>();
                box.size = new Vector3(0.45f, 0.3f, 0.45f);
                box.center = new Vector3(0f, 0.15f, 0f);
                // Zona de detección amplia e invisible (trigger): no bloquea el paso y facilita apuntar.
                var aim = root.AddComponent<SphereCollider>();
                aim.isTrigger = true;
                aim.radius = 0.45f;
                aim.center = new Vector3(0f, 0.2f, 0f);
                var audio = AddAudio(root);

                var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.name = "Visual";
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                visual.transform.localScale = Vector3.one * 0.25f;
                Tint(visual, Color.white);

                var pickup = root.AddComponent<NetworkPickup>();
                SetRef(pickup, "catalog", catalog);
                SetRef(pickup, "visual", visual.transform);
                SetArray(pickup, "tinted", new Object[] { visual.GetComponent<Renderer>() });
                SetRef(pickup, "audioSource", audio);
                return PrefabUtility.SaveAsPrefabAsset(root, PickupPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void RegisterNetworkPrefab(GameObject prefab)
        {
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsListPath);
            if (list == null)
            {
                Debug.LogError($"[PrototypeAssetBuilder] No existe {NetworkPrefabsListPath}.");
                return;
            }
            if (!list.Contains(prefab)) list.Add(new NetworkPrefab { Prefab = prefab });
            EditorUtility.SetDirty(list);
        }

        private static GameObject BuildPlayerPrefab(MovementSettings settings, GameObject pickupPrefab)
        {
            var root = new GameObject("Player");
            try
            {
                var controller = root.AddComponent<CharacterController>();
                // 0: con fps altos los pasos agachado (1.8 m/s) quedan por debajo del mínimo por defecto (1 mm) y no se mueve.
                controller.minMoveDistance = 0f;
                controller.radius = 0.35f;
                controller.height = settings.StandingHeight;
                controller.center = new Vector3(0f, settings.StandingHeight * 0.5f, 0f);
                controller.stepOffset = 0.3f;
                controller.slopeLimit = 45f;
                controller.skinWidth = 0.03f;

                root.AddComponent<NetworkObject>();

                var nt = root.AddComponent<NetworkTransform>();
                nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
                nt.SyncRotAngleX = false;
                nt.SyncRotAngleZ = false;
                nt.SyncScaleX = false;
                nt.SyncScaleY = false;
                nt.SyncScaleZ = false;
                nt.Interpolate = true;

                var pivot = new GameObject("CameraPivot");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(0f, settings.StandingHeight - settings.EyeOffsetFromTop, 0f);

                var cam = pivot.AddComponent<Camera>();
                cam.nearClipPlane = 0.05f;
                cam.fieldOfView = 70f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = FogColor;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                cam.enabled = false;
                var listener = pivot.AddComponent<AudioListener>();
                listener.enabled = false;

                var input = root.AddComponent<PlayerInputReader>();

                var motor = root.AddComponent<PlayerMotor>();
                SetRef(motor, "settings", settings);
                SetRef(motor, "input", input);
                SetRef(motor, "cameraPivot", pivot.transform);

                var character = CharacterFactory.Build(root.transform, out var bones, out var bodyRenderer, out var accentRenderer);
                CharacterFactory.BuildFemale(character, bones, out var femaleBody, out var femaleAccent);
                var identity = root.AddComponent<PlayerIdentity>();
                SetArray(identity, "tintedRenderers", new Object[] { accentRenderer, femaleAccent });

                var rig = root.AddComponent<PlayerCameraRig>();
                SetRef(rig, "playerCamera", cam);
                SetRef(rig, "audioListener", listener);
                SetRef(rig, "input", input);
                SetArray(rig, "hideForOwner", new Object[] { bodyRenderer, accentRenderer, femaleBody, femaleAccent });

                root.AddComponent<ServerMovementGuard>();

                var interactor = root.AddComponent<PlayerInteractor>();
                SetFloat(interactor, "range", 2.8f);
                SetRef(interactor, "input", input);
                SetRef(interactor, "viewPoint", pivot.transform);

                // Linterna (Hito 4): foco en el pivote de cámara para seguir la mirada; lo ven todos.
                var flashlightSettings = GetOrCreate<FlashlightSettings>(FlashlightSettingsPath);
                if (Mathf.Approximately(flashlightSettings.DurationSeconds, 150f)) flashlightSettings.DurationSeconds = 780f; // valor de la Fase 2, sin tocar a mano
                EditorUtility.SetDirty(flashlightSettings);
                var hand = new GameObject("HandRig").transform;
                hand.SetParent(pivot.transform, false);
                hand.localPosition = new Vector3(0.22f, -0.23f, 0.46f);
                var torch = (GameObject)PrefabUtility.InstantiatePrefab(torchModel);
                torch.name = "Torch";
                torch.transform.SetParent(hand, false);
                foreach (var r in torch.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                var grip = new GameObject("Grip").transform; // muñeca de la mano que la sujeta
                grip.SetParent(hand, false);
                grip.localPosition = new Vector3(0.03f, -0.06f, -0.075f);
                var arm = CharacterFactory.BuildFirstPersonArm(hand);

                // Luz que rebota sobre el propio guante (solo la ve el propietario).
                var bounce = new GameObject("Bounce").AddComponent<Light>();
                bounce.transform.SetParent(arm.transform, false);
                bounce.transform.localPosition = new Vector3(-0.10f, 0.42f, -0.05f); // alta: pegada al brazo quemaba el codo
                bounce.type = LightType.Point;
                bounce.range = 1.2f;
                bounce.intensity = 0.11f;
                bounce.color = new Color(1f, 0.93f, 0.82f);

                var beamGo = new GameObject("Flashlight");
                beamGo.transform.SetParent(hand, false);
                beamGo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
                var beam = beamGo.AddComponent<Light>();
                beam.type = LightType.Spot;
                beam.enabled = false;
                CharacterModels.TorchShadow(beam);
                var flashlightAudio = AddAudio(beamGo);
                var flashlight = root.AddComponent<PlayerFlashlight>();
                SetRef(flashlight, "settings", flashlightSettings);
                SetRef(flashlight, "beam", beam);
                SetRef(flashlight, "audioSource", flashlightAudio);
                BuildFlashlightVisuals(root, beamGo.transform);

                var handRig = root.AddComponent<HandRig>();
                SetRef(handRig, "pivot", pivot.transform);
                SetRef(handRig, "rig", hand);
                SetRef(handRig, "grip", grip);
                SetRef(handRig, "torch", torch);
                SetRef(handRig, "firstPersonArm", arm);
                SetRef(handRig, "bounce", bounce);
                SetRef(handRig, "flashlight", flashlight);

                var animator = root.AddComponent<CharacterAnimator>();
                SetRef(animator, "motor", motor);
                SetRef(animator, "flashlight", flashlight);
                SetRef(animator, "handRig", handRig);
                SetRef(animator, "interactor", interactor);
                SetArray(animator, "bones", bones);
                var appearance = root.AddComponent<PlayerAppearance>();
                SetRef(appearance, "animator", animator);
                var feet = AddAudio(character);
                feet.maxDistance = 18f;
                SetRef(animator, "feetAudio", feet);

                var inventory = root.AddComponent<PlayerInventory>();
                SetRef(inventory, "catalog", catalog);
                SetRef(inventory, "pickupPrefab", pickupPrefab.GetComponent<NetworkObject>());
                SetRef(inventory, "dropOrigin", pivot.transform);
                SetRef(inventory, "darts", GetOrCreate<DartSettings>("Assets/_Project/Data/Items/DartSettings.asset"));
                var decoyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DecoyPrefabPath);
                if (decoyPrefab != null) SetRef(inventory, "decoyPrefab", decoyPrefab.GetComponent<NetworkObject>());
                SetRef(inventory, "decoys", GetOrCreate<DecoySettings>(DecoySettingsPath));
                SetArray(inventory, "startingItems", new Object[] { flashlightItem, batteryItem }); // handoff 003: linterna + 1 batería de repuesto

                // Mano izquierda: el objeto del hueco elegido. Es la derecha reflejada y se mueve con ella.
                var left = new GameObject("LeftHand").transform;
                left.SetParent(hand, false);
                left.localPosition = new Vector3(-0.43f, -0.015f, 0.02f);
                var leftArm = Object.Instantiate(arm, left, false);
                leftArm.name = "FirstPersonArm_Left";
                leftArm.transform.localScale = new Vector3(-1f, 1f, 1f);
                foreach (var extra in leftArm.GetComponentsInChildren<Light>()) Object.DestroyImmediate(extra.gameObject);
                var leftGrip = new GameObject("Grip").transform;
                leftGrip.SetParent(left, false);
                leftGrip.localPosition = new Vector3(-0.03f, -0.06f, -0.075f);
                var fill = new GameObject("Fill").AddComponent<Light>();
                fill.transform.SetParent(left, false);
                fill.transform.localPosition = new Vector3(0.12f, 0.22f, -0.12f);
                fill.type = LightType.Point;
                fill.range = 0.6f;
                fill.intensity = 0.03f;
                fill.enabled = false;
                var held = root.AddComponent<HeldItemVisuals>();
                SetRef(held, "palm", left);
                SetRef(held, "grip", leftGrip);
                SetRef(held, "firstPersonArm", leftArm);
                SetRef(held, "fill", fill);
                SetRef(held, "view", cam);

                // Lo que lleva encima, visible para los demás.
                var carried = root.AddComponent<CarriedItemVisuals>();
                SetRef(carried, "objective", Attach(fuseItem.Model, bones[(int)CharacterBone.Hips], new Vector3(-0.20f, -0.06f, 0.06f), Quaternion.Euler(0f, 0f, 8f)));
                SetRef(carried, "key", Attach(keyItem.Model, bones[(int)CharacterBone.Chest], new Vector3(0.10f, 0.02f, 0.145f), Quaternion.Euler(-90f, 0f, 0f)));

                AddVitals(root, pivot.transform, animator);

                // Estímulos de pasos (Hito 5): los calcula el host a partir del movimiento observado.
                root.AddComponent<PlayerNoiseEmitter>();

                AddRole(root);
                CharacterModels.Dress(root); // los seis personajes de Blender sustituyen a los cuerpos esculpidos
                return PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Linterna visible para los demás jugadores: cuerpo, lente, halo y haz.</summary>
        private static void BuildFlashlightVisuals(GameObject root, Transform beam)
        {
            var model = new GameObject("Glow");
            model.transform.SetParent(beam, false);

            var lens = VisualPart(PrimitiveType.Sphere, "Lens", model.transform, new Vector3(0f, 0f, -0.012f), new Vector3(0.062f, 0.062f, 0.02f));
            lens.GetComponent<Renderer>().sharedMaterial = GlowMaterial("Flashlight_Lens", "Universal Render Pipeline/Unlit", "_BaseColor", new Color(6f, 5.6f, 4.8f), 0f);

            var halo = VisualPart(PrimitiveType.Quad, "Halo", model.transform, new Vector3(0f, 0f, 0.02f), Vector3.one * 1.8f);
            halo.GetComponent<Renderer>().sharedMaterial = GlowMaterial("Flashlight_Halo", "SomethingWaits/LightGlow", "_Color", new Color(1f, 0.93f, 0.8f), 0f);

            var shaft = new GameObject("Beam", typeof(MeshFilter), typeof(MeshRenderer));
            shaft.transform.SetParent(model.transform, false);
            shaft.transform.localPosition = Vector3.zero;
            var shaftRenderer = shaft.GetComponent<Renderer>();
            shaftRenderer.shadowCastingMode = ShadowCastingMode.Off;
            shaftRenderer.receiveShadows = false;
            shaftRenderer.sharedMaterial = GlowMaterial("Flashlight_Beam", "SomethingWaits/LightGlow", "_Color", new Color(1f, 0.93f, 0.8f), 1f);

            var visuals = root.AddComponent<FlashlightVisuals>();
            SetRef(visuals, "model", model);
            SetRef(visuals, "lens", lens.GetComponent<Renderer>());
            SetRef(visuals, "halo", halo.GetComponent<Renderer>());
            SetRef(visuals, "beam", shaft.GetComponent<MeshFilter>());
        }

        private static GameObject VisualPart(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }

        private static Material GlowMaterial(string name, string shader, string colorProperty, Color color, float beam)
        {
            EnsureFolder(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor(colorProperty, color);
            if (mat.HasProperty("_Beam")) mat.SetFloat("_Beam", beam);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildNetworkTestScene(GameObject playerPrefab, GameObject pickupPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.5f; // noche: se orienta uno sin linterna, pero la linterna se nota
            light.color = new Color(0.62f, 0.72f, 0.95f);
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(38f, -35f, 0f);

            var geometry = new GameObject("Geometry").transform;
            var floor = Block(geometry, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f));
            floor.GetComponent<Renderer>().sharedMaterial = GridMaterial("Proto_Floor", FloorColor, new Vector2(40f, 40f));
            Block(geometry, "Wall_N", new Vector3(0f, 1.5f, 20f), new Vector3(40f, 3f, 0.5f), WallColor);
            Block(geometry, "Wall_S", new Vector3(0f, 1.5f, -20f), new Vector3(40f, 3f, 0.5f), WallColor);
            Block(geometry, "Wall_E", new Vector3(20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f), WallColor);
            Block(geometry, "Wall_W", new Vector3(-20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f), WallColor);

            // Túnel bajo (1.35 m) para probar agacharse: de pie no se cabe.
            Block(geometry, "CrouchTunnel_Roof", new Vector3(-8f, 1.6f, 4f), new Vector3(3f, 0.5f, 8f), TunnelColor);
            Block(geometry, "CrouchTunnel_WallL", new Vector3(-9.75f, 1f, 4f), new Vector3(0.5f, 2f, 8f), TunnelColor);
            Block(geometry, "CrouchTunnel_WallR", new Vector3(-6.25f, 1f, 4f), new Vector3(0.5f, 2f, 8f), TunnelColor);
            Marking(geometry, "Mark_Tunnel", new Vector3(-8f, 0f, -0.6f), new Vector2(3f, 0.15f));

            // Rampa y cajas para comprobar sincronización en desniveles y oclusión.
            var ramp = Block(geometry, "Ramp", new Vector3(8f, 0.6f, 4f), new Vector3(4f, 0.3f, 8f), RampColor);
            ramp.transform.rotation = Quaternion.Euler(-15f, 0f, 0f);
            Block(geometry, "Platform", new Vector3(8f, 1.05f, 10f), new Vector3(4f, 0.3f, 4f), RampColor);
            Block(geometry, "Crate_A", new Vector3(0f, 0.5f, 6f), new Vector3(1f, 1f, 1f), CrateColor);
            Block(geometry, "Crate_B", new Vector3(2.5f, 0.75f, 9f), new Vector3(1.5f, 1.5f, 1.5f), CrateColor);
            Block(geometry, "Pillar", new Vector3(-2f, 1.5f, 12f), new Vector3(1f, 3f, 1f), WallColor);

            BuildInteractionArea(geometry);
            BuildPickupArea(geometry, pickupPrefab);

            // Puntos de aparición (6 plazas).
            var spawnRoot = new GameObject("SpawnPoints");
            var points = new Transform[ConnectionRules.MaxPlayers];
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject($"Spawn_{i + 1}").transform;
                p.SetParent(spawnRoot.transform, false);
                p.position = new Vector3(-5f + i * 2f, 0.05f, -15f);
                p.rotation = Quaternion.identity;
                points[i] = p;
            }
            var spawnSet = spawnRoot.AddComponent<SpawnPointSet>();
            SetArray(spawnSet, "points", points);

            var overview = new GameObject("OverviewCamera");
            overview.transform.position = new Vector3(0f, 18f, -28f);
            overview.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            var overviewCam = overview.AddComponent<Camera>();
            overviewCam.clearFlags = CameraClearFlags.SolidColor;
            overviewCam.backgroundColor = FogColor;
            overview.AddComponent<AudioListener>();
            overview.AddComponent<OverviewCamera>();

            var netGo = new GameObject("NetworkManager");
            var nm = netGo.AddComponent<NetworkManager>();
            var transport = netGo.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = playerPrefab,
                ConnectionApproval = true,
            };
            var prefabList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsListPath);
            if (prefabList != null) nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabList);
            // Estímulos (Hito 5): servicio central del host y su herramienta de depuración (F2).
            var stimulusGo = new GameObject("StimulusService");
            var stimulusService = stimulusGo.AddComponent<StimulusService>();
            SetRef(stimulusService, "settings", GetOrCreate<StimulusSettings>(StimulusSettingsPath));
            stimulusGo.AddComponent<StimulusDebugOverlay>();

            var session = netGo.AddComponent<SessionService>();
            SetRef(session, "spawnPoints", spawnSet);
            var menu = netGo.AddComponent<ConnectionMenu>();
            SetRef(menu, "session", session);

            EditorSceneManager.SaveScene(scene, NetworkTestScenePath);
            AssignInSceneNetworkIds(scene);
            EditorSceneManager.SaveScene(scene, NetworkTestScenePath);
            AddSceneToBuildSettings(NetworkTestScenePath, first: false);
        }

        /// <summary>
        /// Netcode identifica los NetworkObject colocados en escena con un hash que calcula en OnValidate,
        /// pero solo cuando la escena ya está guardada. Al generarla por código hay que forzarlo.
        /// </summary>
        private static void AssignInSceneNetworkIds(Scene scene)
        {
            var validate = typeof(NetworkObject).GetMethod("OnValidate",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (validate == null)
            {
                Debug.LogError("[PrototypeAssetBuilder] NetworkObject.OnValidate no encontrado: revisar versión de Netcode.");
                return;
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var no in root.GetComponentsInChildren<NetworkObject>(true))
                {
                    validate.Invoke(no, null);
                    EditorUtility.SetDirty(no);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }

        // ---------- Hito 2: zona de interacción ----------
        // Tabique en z = 16 con tres puertas: normal (x = -4), con llave (x = 0) y con energía del generador (x = 4).
        private static void BuildInteractionArea(Transform geometry)
        {
            const float z = 16f, gap = 1.2f, doorH = 2.2f, wallH = 3f, thick = 0.3f;
            float[] doorCenters = { -4f, 0f, 4f };

            float left = -20f;
            foreach (float c in doorCenters)
            {
                float right = c - gap * 0.5f;
                Block(geometry, $"Partition_{left:0}_{right:0.0}", new Vector3((left + right) * 0.5f, wallH * 0.5f, z), new Vector3(right - left, wallH, thick));
                Block(geometry, $"Lintel_{c:0}", new Vector3(c, (doorH + wallH) * 0.5f, z), new Vector3(gap, wallH - doorH, thick));
                left = c + gap * 0.5f;
            }
            Block(geometry, $"Partition_{left:0.0}_20", new Vector3((left + 20f) * 0.5f, wallH * 0.5f, z), new Vector3(20f - left, wallH, thick));

            // Techo de la sala norte (z 16–20): queda a oscuras, para probar la linterna.
            Block(geometry, "NorthRoom_Roof", new Vector3(0f, wallH + 0.15f, 18f), new Vector3(40f, 0.3f, 4.3f), WallColor);

            foreach (float c in doorCenters) Marking(geometry, $"Mark_Door_{c:0}", new Vector3(c, 0f, z - 0.9f), new Vector2(gap, 0.1f));

            var interactables = new GameObject("Interactables").transform;

            var generator = BuildGenerator(interactables, new Vector3(10f, 0f, 13f));
            BuildDoor(interactables, "Door_Normal", new Vector3(-4f - gap * 0.5f, 0f, z), gap, doorH, locked: false, power: null);
            var lockedDoor = BuildDoor(interactables, "Door_Locked", new Vector3(0f - gap * 0.5f, 0f, z), gap, doorH, locked: true, power: null);
            var keyLock = lockedDoor.gameObject.AddComponent<KeyLock>();
            SetRef(keyLock, "catalog", catalog);
            SetRef(keyLock, "key", keyItem);
            BuildDoor(interactables, "Door_Powered", new Vector3(4f - gap * 0.5f, 0f, z), gap, doorH, locked: false, power: generator);
            Lamp(interactables, "Lamp_PoweredDoor", new Vector3(4f, 2.7f, z - 0.4f), generator);

            BuildNoisePanel(interactables, new Vector3(-12f, 1.2f, z - 0.2f));

            var sw = BuildSwitch(interactables, new Vector3(-8f, 1.3f, z - 0.2f));
            Lamp(interactables, "Lamp_Switch", new Vector3(-8f, 2.7f, z - 0.4f), sw);
        }

        private static NetworkDoor BuildDoor(Transform parent, string name, Vector3 hingePos, float width, float height, bool locked, MonoBehaviour power)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = hingePos;
            root.AddComponent<NetworkObject>();
            var audio = AddAudio(root);

            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "Leaf";
            leaf.transform.SetParent(hinge, false);
            leaf.transform.localPosition = new Vector3(width * 0.5f, height * 0.5f, 0f);
            leaf.transform.localScale = new Vector3(width - 0.04f, height - 0.02f, 0.08f);
            Tint(leaf, locked ? new Color(0.55f, 0.25f, 0.2f) : power != null ? new Color(0.25f, 0.35f, 0.55f) : new Color(0.45f, 0.35f, 0.25f));

            var door = root.AddComponent<NetworkDoor>();
            SetRef(door, "hinge", hinge);
            SetRef(door, "audioSource", audio);
            SetBool(door, "startLocked", locked);
            if (power != null) SetRef(door, "requiredPower", power);
            return door;
        }

        /// <summary>Panel metálico que se golpea con E: estímulo "Golpear estructura" (35).</summary>
        private static void BuildNoisePanel(Transform parent, Vector3 position)
        {
            var root = new GameObject("Panel_Metalico");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.AddComponent<NetworkObject>();
            var audio = AddAudio(root);
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Plate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localScale = new Vector3(1.2f, 1.2f, 0.06f);
            Tint(plate, new Color(0.55f, 0.58f, 0.62f));
            var maker = root.AddComponent<NetworkNoiseMaker>();
            SetRef(maker, "audioSource", audio);
        }

        private static NetworkSwitch BuildSwitch(Transform parent, Vector3 position)
        {
            var root = new GameObject("Switch_Lights");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.AddComponent<NetworkObject>();
            var audio = AddAudio(root);

            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Plate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localScale = new Vector3(0.3f, 0.4f, 0.08f);
            Tint(plate, new Color(0.7f, 0.7f, 0.65f));

            var lever = new GameObject("Lever").transform;
            lever.SetParent(root.transform, false);
            lever.localPosition = new Vector3(0f, 0f, -0.06f);
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handle.name = "Handle";
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            handle.transform.SetParent(lever, false);
            handle.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            handle.transform.localScale = new Vector3(0.06f, 0.16f, 0.06f);
            Tint(handle, new Color(0.2f, 0.2f, 0.2f));

            var sw = root.AddComponent<NetworkSwitch>();
            SetRef(sw, "lever", lever);
            SetRef(sw, "audioSource", audio);
            return sw;
        }

        private static NetworkGenerator BuildGenerator(Transform parent, Vector3 position)
        {
            var root = new GameObject("Generator");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.AddComponent<NetworkObject>();
            var audio = AddAudio(root);
            var hum = AddAudio(root);
            hum.loop = true;
            hum.volume = 0.5f;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            body.transform.localScale = new Vector3(1.4f, 1f, 0.9f);
            Tint(body, new Color(0.3f, 0.4f, 0.25f));

            var gen = root.AddComponent<NetworkGenerator>();
            SetRef(gen, "audioSource", audio);
            SetRef(gen, "humSource", hum);

            var indicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            indicator.name = "Indicator";
            Object.DestroyImmediate(indicator.GetComponent<Collider>());
            indicator.transform.SetParent(root.transform, false);
            indicator.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            indicator.transform.localScale = Vector3.one * 0.2f;
            var lights = indicator.AddComponent<PoweredLights>();
            SetRef(lights, "source", gen);
            SetArray(lights, "lights", new Object[0]);
            SetArray(lights, "indicators", new Object[] { indicator.GetComponent<Renderer>() });
            return gen;
        }

        private static void Lamp(Transform parent, string name, Vector3 position, MonoBehaviour source)
        {
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = name;
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.transform.SetParent(parent, false);
            bulb.transform.position = position;
            bulb.transform.localScale = Vector3.one * 0.25f;

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(bulb.transform, false);
            light.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            light.type = LightType.Point;
            light.range = 6f;
            light.intensity = 3f;
            light.color = new Color(1f, 0.85f, 0.6f);
            light.enabled = false;

            var powered = bulb.AddComponent<PoweredLights>();
            SetRef(powered, "source", source);
            SetArray(powered, "lights", new Object[] { light });
            SetArray(powered, "indicators", new Object[] { bulb.GetComponent<Renderer>() });
        }

        private static AudioSource AddAudio(GameObject go)
        {
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.minDistance = 1.5f;
            a.maxDistance = 25f;
            a.rolloffMode = AudioRolloffMode.Linear;
            return a;
        }

        public const string MaterialFolder = "Assets/_Project/Art/Materials/Proto";

        // Los MaterialPropertyBlock no se guardan en la escena: usamos materiales (uno por color).
        private static void Tint(GameObject go, Color color)
        {
            EnsureFolder(MaterialFolder);
            string path = $"{MaterialFolder}/Proto_{ColorUtility.ToHtmlStringRGB(color)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.SetColor("_BaseColor", color);
                mat.color = color;
                AssetDatabase.CreateAsset(mat, path);
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size, Color? color = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            Tint(go, color ?? PartitionColor);
            return go;
        }

        /// <summary>Marca pintada en el suelo (sin colisión) para orientar en el greybox.</summary>
        private static void Marking(Transform parent, string name, Vector3 position, Vector2 size)
        {
            var go = Block(parent, name, position + new Vector3(0f, 0.005f, 0f), new Vector3(size.x, 0.01f, size.y), MarkingColor);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        // ---------------- Zona de objetos (Hito 3) ----------------
        // Delante del punto de aparición: llave, dos baterías y dos fusibles. Cada jugador ya lleva
        // linterna y batería, así que caben 2 más: el tercero prueba el inventario lleno.
        private static void BuildPickupArea(Transform geometry, GameObject pickupPrefab)
        {
            var root = new GameObject("Pickups").transform;
            var items = new (string name, ItemDefinition item, float x)[]
            {
                ("Pickup_Llave", keyItem, -4f), ("Pickup_Bateria_A", batteryItem, -2f), ("Pickup_Bateria_B", batteryItem, -0.5f),
                ("Pickup_Fusible_A", fuseItem, 1f), ("Pickup_Fusible_B", fuseItem, 2.5f),
            };
            const float z = -10f;
            foreach (var (name, item, x) in items)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab);
                go.name = name;
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(x, 0f, z);
                SetRef(go.GetComponent<NetworkPickup>(), "initialItem", item);
            }
            Marking(geometry, "Mark_Pickups_Front", new Vector3(-0.75f, 0f, z - 0.8f), new Vector2(8f, 0.08f));
            Marking(geometry, "Mark_Pickups_Back", new Vector3(-0.75f, 0f, z + 0.8f), new Vector2(8f, 0.08f));
        }

        // ---------------- Ambiente del greybox ----------------

        /// <summary>Mapeo de tonos (la linterna no quema lo cercano) y resplandor suave en las fuentes de luz.</summary>
        private static VolumeProfile PostProcessProfile()
        {
            const string path = "Assets/_Project/Data/World/PostProcess_Prototype.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            AssetDatabase.AddObjectToAsset(tone, profile);
            AssetDatabase.AddObjectToAsset(bloom, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void SetupAtmosphere()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            // Ambiente bajo: al aire libre ilumina el sol; bajo techo hace falta la linterna (Hito 4).
            RenderSettings.ambientSkyColor = new Color(0.13f, 0.145f, 0.18f);
            RenderSettings.ambientEquatorColor = new Color(0.09f, 0.10f, 0.125f);
            RenderSettings.ambientGroundColor = new Color(0.045f, 0.047f, 0.06f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = 0.035f;
            // Sin reflejos de entorno: aclaraban los interiores aunque no hubiera luz.
            RenderSettings.reflectionIntensity = 0f;

            var volume = new GameObject("PostProcess").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = PostProcessProfile();
        }

        /// <summary>Material con cuadrícula de 1 m (textura generada) para leer distancias y velocidad.</summary>
        private static Material GridMaterial(string name, Color color, Vector2 tiling)
        {
            EnsureFolder(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = GetOrCreateGridTexture();
            mat.SetColor("_BaseColor", color);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.mainTexture = tex;
            mat.mainTextureScale = tiling;
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D GetOrCreateGridTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(GridTexturePath);
            if (existing != null) return existing;

            EnsureFolder(TextureFolder);
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool major = x < 3 || y < 3;
                    bool minor = x % 64 < 1 || y % 64 < 1;
                    float v = major ? 1.35f : minor ? 1.1f : 1f;
                    v *= 0.96f + 0.04f * Mathf.PerlinNoise(x * 0.07f, y * 0.07f);
                    float c = Mathf.Clamp01(v * 0.74f);
                    tex.SetPixel(x, y, new Color(c, c, c, 1f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(GridTexturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(GridTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(GridTexturePath);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(GridTexturePath);
        }

        private static void AddSceneToBuildSettings(string path, bool first)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            var entry = new EditorBuildSettingsScene(path, true);
            if (first) scenes.Insert(0, entry);
            else scenes.Add(entry);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PrototypeAssetBuilder] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PrototypeAssetBuilder] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PrototypeAssetBuilder] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            prop.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PrototypeAssetBuilder] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PrototypeAssetBuilder] Campo '{field}' no encontrado en {target.GetType().Name}.");
                return;
            }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
