using SomethingWaits.Creatures.Swine;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>El Carnicero, la criatura del bosque. Cuerpo de Blender (ArtSource/Creatures/Rediseno/cerdo.py): no tiene versión por código.</summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string SwinePrefabPath = "Assets/_Project/Prefabs/Creatures/Swine.prefab";

        /// <summary>Solo el Carnicero y la lista, para iterar deprisa.</summary>
        public static void BuildSwineOnly()
        {
            CreatureModels.Skin("Swine");
            BuildRoster((MatchSetup.ForestOnly, BuildSwinePrefab()));
            AssetDatabase.SaveAssets();
        }

        private static readonly int[] SwineParent = { -1, 0, 1, 2, 3, 4, 2, 6, 7, 2, 9, 10, 0, 12, 13, 0, 15, 16 };

        private static GameObject BuildSwinePrefab()
        {
            var root = new GameObject("Swine");
            try
            {
                // Los huesos por nombre; sus sitios, la malla y lo que cuelga los pone CreatureModels.Dress.
                var model = new GameObject("Model").transform;
                model.SetParent(root.transform, false);
                var bones = new Transform[SwineParent.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i] = new GameObject(((SwineBone)i).ToString()).transform;
                    bones[i].SetParent(SwineParent[i] < 0 ? model : bones[SwineParent[i]], false);
                }
                var body = new GameObject("Body");
                body.transform.SetParent(model, false);
                var skin = body.AddComponent<SkinnedMeshRenderer>();

                var agent = WalkingCreature(root, GetOrCreate<SwineDefinition>("Assets/_Project/Data/Creatures/Swine.asset"), 1.9f, 1.45f);
                root.transform.Find("Senses").localPosition = new Vector3(0f, 1.45f, 0.45f);
                var animator = root.AddComponent<SwineAnimator>();
                SetRef(animator, "agent", agent);
                SetRef(animator, "root", root.transform);
                SetArray(animator, "bones", bones);
                var presence = root.AddComponent<SwinePresence>();
                var head = animator.Bone(SwineBone.Head).gameObject;
                SetRef(presence, "agent", agent);
                SetRef(presence, "animator", animator);
                SetRef(presence, "feet", CreatureAudio(root, 32f));
                SetRef(presence, "throat", CreatureAudio(head, 50f));
                SetRef(presence, "nose", CreatureAudio(head, 18f));
                SetRef(presence, "breath", CreatureAudio(head, 22f));
                var scare = root.AddComponent<SwineJumpscare>();
                SetRef(scare, "agent", agent);
                SetRef(scare, "animator", animator);
                SetRef(scare, "body", skin);
                CreatureModels.Dress("Swine", root.transform, true);
                return PrefabUtility.SaveAsPrefabAsset(root, SwinePrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
