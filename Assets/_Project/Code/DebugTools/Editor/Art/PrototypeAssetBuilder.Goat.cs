using SomethingWaits.Creatures.Goat;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>El Cabrío.</summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string GoatPrefabPath = "Assets/_Project/Prefabs/Creatures/Goat.prefab";

        /// <summary>Solo el Cabrío y la lista, para iterar deprisa.</summary>
        public static void BuildGoatOnly()
        {
            LabMaterials.Build();
            BuildRoster(("cabrio", BuildGoatPrefab()));
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildGoatPrefab()
        {
            var root = new GameObject("Goat");
            try
            {
                GoatFactory.Build(root.transform, out var bones, out var skin);
                var agent = WalkingCreature(root, GetOrCreate<GoatDefinition>("Assets/_Project/Data/Creatures/Goat.asset"), 1.95f, 1.85f);
                root.transform.Find("Senses").localPosition = new Vector3(0f, 1.80f, 0.35f);
                var animator = root.AddComponent<GoatAnimator>();
                SetRef(animator, "agent", agent);
                SetRef(animator, "root", root.transform);
                SetArray(animator, "bones", bones);
                var presence = root.AddComponent<GoatPresence>();
                var head = animator.Bone(GoatBone.Head).gameObject;
                SetRef(presence, "agent", agent);
                SetRef(presence, "animator", animator);
                SetRef(presence, "feet", CreatureAudio(root, 40f));
                SetRef(presence, "throat", CreatureAudio(head, 48f));
                SetRef(presence, "chewing", CreatureAudio(head, 14f));
                var scare = root.AddComponent<GoatJumpscare>();
                SetRef(scare, "agent", agent);
                SetRef(scare, "animator", animator);
                SetRef(scare, "body", skin);
                CreatureModels.Dress("Goat", root.transform, true);
                return PrefabUtility.SaveAsPrefabAsset(root, GoatPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
