using SomethingWaits.Inventory;
using SomethingWaits.Roles;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Roles: su hoja de ajustes y el componente del jugador.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private const string RoleSettingsPath = DataFolder + "/RoleSettings.asset";

        private static void AddRole(GameObject player)
        {
            var settings = GetOrCreate<RoleSettings>(RoleSettingsPath);
            if (settings.Supply == null)
            {
                settings.Supply = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Items/Item_Bateria.asset");
                EditorUtility.SetDirty(settings);
            }
            settings.Lantern = LanternPrefab();
            EditorUtility.SetDirty(settings);
            if (!player.TryGetComponent(out PlayerRole role)) role = player.AddComponent<PlayerRole>();
            SetRef(role, "settings", settings);
        }

        /// <summary>Pone el rol en el jugador que ya existe, sin rehacer lo demás.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Poner los roles en el jugador")]
        public static void InstallRoles()
        {
            LabMaterials.Build();
            var player = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                AddRole(player);
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
