using SomethingWaits.Inventory;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using Part = SomethingWaits.DebugTools.Editor.MonkeyFactory.Part;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Mono de cuerda con platillos (2026-12-15): objeto, modelo, prefab lanzado y ajustes.</summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string DecoyPrefabPath = ItemPrefabFolder + "/Decoy.prefab";
        public const string DecoySettingsPath = "Assets/_Project/Data/Items/DecoySettings.asset";
        private const string DecoyMeshesPath = "Assets/_Project/Art/Models/Decoy.asset";

        private static ItemDefinition decoyItem;

        /// <summary>Crea o actualiza el mono, su prefab lanzado y lo enlaza al jugador. Después hay que regenerar el laboratorio.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar el mono de cuerda")]
        public static void BuildDecoyOnly()
        {
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            var prefab = BuildDecoy();
            LinkDecoyToPlayer(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[PrototypeAssetBuilder] Mono de cuerda regenerado.");
        }

        private static GameObject BuildDecoy()
        {
            EnsureFolder(ItemModelFolder);
            var settings = GetOrCreate<DecoySettings>(DecoySettingsPath);
            var meshes = MeshContainer(DecoyMeshesPath);

            // En el suelo y en la mano: todo en una pieza, con los platillos a medio abrir.
            var whole = new PropMesh();
            MonkeyFactory.Whole(whole);
            var floor = SaveModel(whole, "Model_Mono", meshes, Vector3.zero, Quaternion.Euler(0f, 150f, 0f), 1f);
            SetModel(decoyItem, floor, null);
            // Mano izquierda: de pie en la palma, mirando al jugador, mientras le da cuerda.
            SetHeld(decoyItem, new Vector3(0f, 0.005f, 0.01f), new Vector3(0f, 195f, 0f), 0.85f);
            SetHand(decoyItem, new Vector3(0.07f, 0.11f, 0.06f), new Vector3(-14f, 22f, 0f), new Vector3(0f, 0f, 30f));

            var root = new GameObject("Decoy");
            try
            {
                root.AddComponent<NetworkObject>();
                var nt = root.AddComponent<NetworkTransform>();
                nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
                nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
                nt.Interpolate = true;

                Transform Piece(Part part, string name, Vector3 at)
                {
                    var m = new PropMesh();
                    MonkeyFactory.Build(m, part, Matrix4x4.identity);
                    var pivot = new GameObject(name).transform;
                    pivot.SetParent(root.transform, false);
                    pivot.localPosition = at;
                    m.Build(name + "_Malla", pivot, meshes, Vector3.zero, 0f, isStatic: false);
                    return pivot;
                }
                Piece(Part.Body, "Cuerpo", Vector3.zero);
                var head = Piece(Part.Head, "Cabeza", MonkeyFactory.Neck);
                var armL = Piece(Part.ArmLeft, "Hombro_I", MonkeyFactory.ShoulderLeft);
                var armR = Piece(Part.ArmRight, "Hombro_D", MonkeyFactory.ShoulderRight);
                var key = Piece(Part.Key, "Llave", MonkeyFactory.KeyRoot);

                var clap = AddAudio(root);
                clap.minDistance = 2f;
                clap.maxDistance = 32f;
                var gear = AddAudio(root);
                gear.minDistance = 0.8f;
                gear.maxDistance = 12f;

                var decoy = root.AddComponent<NetworkDecoy>();
                SetRef(decoy, "settings", settings);
                SetRef(decoy, "leftArm", armL);
                SetRef(decoy, "rightArm", armR);
                SetRef(decoy, "key", key);
                SetRef(decoy, "head", head);
                SetRef(decoy, "clapSource", clap);
                SetRef(decoy, "gearSource", gear);
                AssetDatabase.SaveAssetIfDirty(meshes);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, DecoyPrefabPath);
                RegisterNetworkPrefab(prefab);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Solo los dos campos del mono en el inventario del jugador: el resto del prefab no se toca.</summary>
        private static void LinkDecoyToPlayer(GameObject decoyPrefab)
        {
            var player = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var inventory = player.GetComponent<PlayerInventory>();
                SetRef(inventory, "decoyPrefab", decoyPrefab.GetComponent<NetworkObject>());
                SetRef(inventory, "decoys", GetOrCreate<DecoySettings>(DecoySettingsPath));
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        /// <summary>En la escena: el que reparte los monos al empezar cada partida.</summary>
        private static void BuildDecoyScatter(GameObject pickupPrefab)
        {
            var go = new GameObject("Monos_de_cuerda");
            var scatter = go.AddComponent<DecoyScatter>();
            SetRef(scatter, "pickupPrefab", pickupPrefab.GetComponent<NetworkObject>());
            SetRef(scatter, "catalog", catalog);
            SetRef(scatter, "decoyItem", decoyItem);
            SetRef(scatter, "settings", GetOrCreate<DecoySettings>(DecoySettingsPath));
        }
    }
}
