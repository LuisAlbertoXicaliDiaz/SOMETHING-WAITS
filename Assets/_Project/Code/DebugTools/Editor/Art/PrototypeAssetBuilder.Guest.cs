using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Observer;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>El Huésped y el Observador: prefabs de red. Y la lista de criaturas que pueden tocar en una partida.</summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string GuestPrefabPath = "Assets/_Project/Prefabs/Creatures/Guest.prefab";
        public const string ObserverPrefabPath = "Assets/_Project/Prefabs/Creatures/Observer.prefab";
        private const string RosterPath = "Assets/_Project/Data/Creatures/CreatureRoster.asset";

        /// <summary>Lo común de una criatura que anda a dos patas: red, colisión, navegación y sentidos.</summary>
        private static CreatureAgent WalkingCreature(GameObject root, CreatureDefinition definition, float height, float eyes)
        {
            root.AddComponent<NetworkObject>();
            var nt = root.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            nt.SyncRotAngleX = nt.SyncRotAngleZ = false;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            nt.Interpolate = true;

            var body = root.AddComponent<CapsuleCollider>();
            body.radius = 0.24f;
            body.height = height;
            body.center = new Vector3(0f, height * 0.5f, 0f);
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var nav = root.AddComponent<NavMeshAgent>();
            nav.enabled = false;
            nav.radius = CreatureRadius;
            nav.height = CreatureHeight;
            nav.angularSpeed = 260f;
            nav.stoppingDistance = 0.2f;
            nav.autoBraking = true;

            var sense = new GameObject("Senses").transform;
            sense.SetParent(root.transform, false);
            sense.localPosition = new Vector3(0f, eyes, 0.16f);
            var agent = root.AddComponent<CreatureAgent>();
            SetRef(agent, "definition", definition);
            SetRef(agent, "senseOrigin", sense);
            root.AddComponent<ThreatPresence>();
            return agent;
        }

        private static GameObject BuildGuestPrefab()
        {
            EnsureFolder("Assets/_Project/Prefabs/Creatures");
            var root = new GameObject("Guest");
            try
            {
                GuestFactory.Build(root.transform, out var bones, out var skin);
                var agent = WalkingCreature(root, GetOrCreate<GuestDefinition>("Assets/_Project/Data/Creatures/Guest.asset"), 1.95f, 1.72f);
                var animator = root.AddComponent<GuestAnimator>();
                SetRef(animator, "root", root.transform);
                SetArray(animator, "bones", bones);
                var presence = root.AddComponent<GuestPresence>();
                var head = animator.Bone(GuestBone.Head).gameObject;
                SetRef(presence, "agent", agent);
                SetRef(presence, "animator", animator);
                SetRef(presence, "voice", CreatureAudio(head, 15f));
                SetRef(presence, "mouth", CreatureAudio(head, 26f));
                SetRef(presence, "feet", CreatureAudio(root, 9f));
                var scare = root.AddComponent<GuestJumpscare>();
                SetRef(scare, "agent", agent);
                SetRef(scare, "animator", animator);
                SetRef(scare, "body", skin);
                CreatureModels.Dress("Guest", root.transform, true);
                return PrefabUtility.SaveAsPrefabAsset(root, GuestPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildObserverPrefab()
        {
            var root = new GameObject("Observer");
            try
            {
                ObserverFactory.Build(root.transform, out var bones, out var skin);
                var agent = WalkingCreature(root, GetOrCreate<ObserverDefinition>("Assets/_Project/Data/Creatures/Observer.asset"), 2.0f, 1.80f);
                var animator = root.AddComponent<ObserverAnimator>();
                SetRef(animator, "agent", agent);
                SetRef(animator, "root", root.transform);
                SetArray(animator, "bones", bones);
                var presence = root.AddComponent<ObserverPresence>();
                var head = animator.Bone(ObserverBone.Head).gameObject;
                SetRef(presence, "agent", agent);
                SetRef(presence, "animator", animator);
                SetRef(presence, "joints", CreatureAudio(root, 12f));
                SetRef(presence, "skin", CreatureAudio(head, 12f));
                SetRef(presence, "mouth", CreatureAudio(head, 24f));
                var scare = root.AddComponent<ObserverJumpscare>();
                SetRef(scare, "agent", agent);
                SetRef(scare, "animator", animator);
                SetRef(scare, "body", skin);
                CreatureModels.Dress("Observer", root.transform, true);
                return PrefabUtility.SaveAsPrefabAsset(root, ObserverPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Lista de criaturas: se rellena la primera vez; después se respetan los pesos puestos a mano.</summary>
        private static CreatureRoster BuildRoster(params (string id, GameObject prefab)[] creatures)
        {
            var roster = GetOrCreate<CreatureRoster>(RosterPath);
            var entries = new System.Collections.Generic.List<CreatureRoster.Entry>(roster.Entries);
            foreach (var (id, prefab) in creatures)
            {
                int i = entries.FindIndex(e => e.Id == id);
                var entry = i >= 0 ? entries[i] : new CreatureRoster.Entry { Id = id, Weight = id == SomethingWaits.World.MatchSetup.ForestOnly ? 2f : 1f };
                entry.Prefab = prefab.GetComponent<NetworkObject>();
                if (i >= 0) entries[i] = entry;
                else entries.Add(entry);
                RegisterNetworkPrefab(prefab);
            }
            roster.Entries = entries.ToArray();
            EditorUtility.SetDirty(roster);
            return roster;
        }
    }
}
