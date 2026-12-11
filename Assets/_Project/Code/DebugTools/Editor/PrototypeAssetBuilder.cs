using System.IO;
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
using UnityEngine.SceneManagement;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Genera de forma reproducible los assets del prototipo (Fase 1): ajustes, prefab del jugador
    /// y escena de prueba de red. Menú: SOMETHING WAITS > Prototipo > Regenerar assets.
    /// Batch: -executeMethod SomethingWaits.DebugTools.Editor.PrototypeAssetBuilder.BuildAll
    /// Las escenas generadas pertenecen a Claude Code; no editarlas a mano (se sobrescriben).
    /// </summary>
    public static class PrototypeAssetBuilder
    {
        public const string DataFolder = "Assets/_Project/Data/Players";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Players";
        public const string SceneFolder = "Assets/_Project/Scenes";
        public const string MovementSettingsPath = DataFolder + "/MovementSettings_Prototype.asset";
        public const string PlayerPrefabPath = PrefabFolder + "/Player.prefab";
        public const string NetworkTestScenePath = SceneFolder + "/Proto_NetworkTest.unity";

        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar assets")]
        public static void BuildAll()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(SceneFolder);

            var settings = GetOrCreateMovementSettings();
            var prefab = BuildPlayerPrefab(settings);
            BuildNetworkTestScene(prefab);

            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Assets del prototipo regenerados.");
        }

        private static MovementSettings GetOrCreateMovementSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementSettingsPath);
            if (settings != null) return settings; // No pisamos valores ajustados a mano.
            settings = ScriptableObject.CreateInstance<MovementSettings>();
            AssetDatabase.CreateAsset(settings, MovementSettingsPath);
            return settings;
        }

        private static GameObject BuildPlayerPrefab(MovementSettings settings)
        {
            var root = new GameObject("Player");
            try
            {
                var controller = root.AddComponent<CharacterController>();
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

                // Cuerpo provisional (cápsula) y visor para ver hacia dónde mira cada jugador.
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = new Vector3(0.7f, settings.StandingHeight * 0.5f, 0.7f);
                body.transform.localPosition = new Vector3(0f, settings.StandingHeight * 0.5f, 0f);
                var bodyRenderer = body.GetComponent<Renderer>();

                var pivot = new GameObject("CameraPivot");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(0f, settings.StandingHeight - settings.EyeOffsetFromTop, 0f);

                var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visor.name = "Visor";
                Object.DestroyImmediate(visor.GetComponent<Collider>());
                visor.transform.SetParent(pivot.transform, false);
                visor.transform.localPosition = new Vector3(0f, 0f, 0.3f);
                visor.transform.localScale = new Vector3(0.45f, 0.12f, 0.12f);
                var visorRenderer = visor.GetComponent<Renderer>();

                var cam = pivot.AddComponent<Camera>();
                cam.nearClipPlane = 0.05f;
                cam.fieldOfView = 70f;
                cam.enabled = false;
                var listener = pivot.AddComponent<AudioListener>();
                listener.enabled = false;

                var input = root.AddComponent<PlayerInputReader>();

                var motor = root.AddComponent<PlayerMotor>();
                SetRef(motor, "settings", settings);
                SetRef(motor, "input", input);
                SetRef(motor, "cameraPivot", pivot.transform);
                SetRef(motor, "body", body.transform);

                var identity = root.AddComponent<PlayerIdentity>();
                SetArray(identity, "tintedRenderers", new Object[] { bodyRenderer });

                var rig = root.AddComponent<PlayerCameraRig>();
                SetRef(rig, "playerCamera", cam);
                SetRef(rig, "audioListener", listener);
                SetRef(rig, "input", input);
                SetArray(rig, "hideForOwner", new Object[] { bodyRenderer, visorRenderer });

                root.AddComponent<ServerMovementGuard>();

                return PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildNetworkTestScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var geometry = new GameObject("Geometry").transform;
            Block(geometry, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f));
            Block(geometry, "Wall_N", new Vector3(0f, 1.5f, 20f), new Vector3(40f, 3f, 0.5f));
            Block(geometry, "Wall_S", new Vector3(0f, 1.5f, -20f), new Vector3(40f, 3f, 0.5f));
            Block(geometry, "Wall_E", new Vector3(20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f));
            Block(geometry, "Wall_W", new Vector3(-20f, 1.5f, 0f), new Vector3(0.5f, 3f, 40f));

            // Túnel bajo (1.35 m) para probar agacharse: de pie no se cabe.
            Block(geometry, "CrouchTunnel_Roof", new Vector3(-8f, 1.6f, 4f), new Vector3(3f, 0.5f, 8f));
            Block(geometry, "CrouchTunnel_WallL", new Vector3(-9.75f, 1f, 4f), new Vector3(0.5f, 2f, 8f));
            Block(geometry, "CrouchTunnel_WallR", new Vector3(-6.25f, 1f, 4f), new Vector3(0.5f, 2f, 8f));

            // Rampa y cajas para comprobar sincronización en desniveles y oclusión.
            var ramp = Block(geometry, "Ramp", new Vector3(8f, 0.6f, 4f), new Vector3(4f, 0.3f, 8f));
            ramp.transform.rotation = Quaternion.Euler(-15f, 0f, 0f);
            Block(geometry, "Platform", new Vector3(8f, 1.05f, 10f), new Vector3(4f, 0.3f, 4f));
            Block(geometry, "Crate_A", new Vector3(0f, 0.5f, 6f), new Vector3(1f, 1f, 1f));
            Block(geometry, "Crate_B", new Vector3(2.5f, 0.75f, 9f), new Vector3(1.5f, 1.5f, 1.5f));
            Block(geometry, "Pillar", new Vector3(-2f, 1.5f, 12f), new Vector3(1f, 3f, 1f));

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
            overview.AddComponent<Camera>();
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
            var session = netGo.AddComponent<SessionService>();
            SetRef(session, "spawnPoints", spawnSet);
            var menu = netGo.AddComponent<ConnectionMenu>();
            SetRef(menu, "session", session);

            EditorSceneManager.SaveScene(scene, NetworkTestScenePath);
            AddSceneToBuildSettings(NetworkTestScenePath, first: true);
        }

        private static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            return go;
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

        private static void EnsureFolder(string path)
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
