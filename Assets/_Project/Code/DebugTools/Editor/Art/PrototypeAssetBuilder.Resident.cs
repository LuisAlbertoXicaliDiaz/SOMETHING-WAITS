using SomethingWaits.Creatures.Resident;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>El Residente y lo que crece en su zona.</summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string ResidentPrefabPath = "Assets/_Project/Prefabs/Creatures/Resident.prefab";

        /// <summary>Solo el Residente y la lista, para iterar deprisa.</summary>
        public static void BuildResidentOnly()
        {
            LabMaterials.Build();
            BuildRoster(("residente", BuildResidentPrefab()));
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildResidentPrefab()
        {
            var growth = ResidentFactory.BuildGrowth(out var growthMaterials);
            var root = new GameObject("Resident");
            try
            {
                ResidentFactory.Build(root.transform, out var bones, out var skin);
                var agent = WalkingCreature(root, GetOrCreate<ResidentDefinition>("Assets/_Project/Data/Creatures/Resident.asset"), 1.95f, 1.60f);
                root.transform.Find("Senses").localPosition = new Vector3(0f, 1.60f, 0.45f);
                root.GetComponent<CapsuleCollider>().radius = 0.36f;
                var animator = root.AddComponent<ResidentAnimator>();
                SetRef(animator, "agent", agent);
                SetRef(animator, "root", root.transform);
                SetArray(animator, "bones", bones);
                var presence = root.AddComponent<ResidentPresence>();
                var head = animator.Bone(ResidentBone.Head).gameObject;
                var hum = new GameObject("Zumbido");
                hum.transform.SetParent(root.transform, false);
                SetRef(presence, "agent", agent);
                SetRef(presence, "animator", animator);
                SetRef(presence, "feet", CreatureAudio(root, 24f));
                SetRef(presence, "throat", CreatureAudio(head, 28f));
                SetRef(presence, "breath", CreatureAudio(head, 11f));
                SetRef(presence, "hum", CreatureAudio(hum, 16f));
                SetRef(presence, "growth", growth);
                SetArray(presence, "growthMaterials", growthMaterials);
                var scare = root.AddComponent<ResidentJumpscare>();
                SetRef(scare, "agent", agent);
                SetRef(scare, "animator", animator);
                SetRef(scare, "body", skin);
                WallResidentBuilder.Attach(root);
                CreatureModels.Dress("Resident", root.transform, true);
                return PrefabUtility.SaveAsPrefabAsset(root, ResidentPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
