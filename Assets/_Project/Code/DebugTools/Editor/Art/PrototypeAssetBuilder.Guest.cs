using System.Collections.Generic;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>El Huésped: prefab sin red y sitios del laboratorio donde se deja ver.</summary>
    public static partial class PrototypeAssetBuilder
    {
        public const string GuestPrefabPath = "Assets/_Project/Prefabs/Creatures/Guest.prefab";

        private static GameObject BuildGuestPrefab()
        {
            EnsureFolder("Assets/_Project/Prefabs/Creatures");
            var root = new GameObject("Guest");
            try
            {
                GuestFactory.Build(root.transform, out var bones, out _);
                var animator = root.AddComponent<GuestAnimator>();
                SetRef(animator, "root", root.transform);
                SetArray(animator, "bones", bones);
                return PrefabUtility.SaveAsPrefabAsset(root, GuestPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildLabGuest(GameObject prefab, params Vector3[] stands)
        {
            var go = new GameObject("Huesped");
            var apparition = go.AddComponent<GuestApparition>();
            var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            body.transform.SetParent(go.transform, false);
            var animator = body.GetComponent<GuestAnimator>();
            SetRef(apparition, "guest", animator);
            SetRef(apparition, "voice", CreatureAudio(animator.Bone(GuestBone.Head).gameObject, 16f));

            Physics.SyncTransforms();
            var posts = new List<Object>();
            foreach (var p in stands)
            {
                if (!NavMesh.SamplePosition(p, out var hit, 0.6f, NavMesh.AllAreas))
                {
                    Debug.LogWarning($"[PrototypeAssetBuilder] El Huésped no cabe en {p}");
                    continue;
                }
                posts.Add(Post($"DePie_{posts.Count + 1}", hit.position, Quaternion.identity, 0, null));
            }
            // Junto a cada puerta de mano, por las dos caras del muro, en el lado de la cerradura.
            foreach (var door in Object.FindObjectsByType<NetworkDoor>())
            {
                var hinge = door.transform.Find("Hinge");
                if (hinge == null || hinge.Find("Leaf") == null) continue;
                Vector3 along = door.transform.right;
                float width = Mathf.Abs(door.DoorwayCenter.x - door.transform.position.x + door.DoorwayCenter.z - door.transform.position.z) * 2f;
                foreach (float face in new[] { -1f, 1f })
                {
                    Vector3 normal = door.transform.forward * face, right = Vector3.Cross(Vector3.up, normal);
                    Vector3 at = door.transform.position + along * (width + 0.36f) - normal * 0.46f;
                    if (Physics.CheckCapsule(at + Vector3.up * 0.4f, at + Vector3.up * 1.7f, 0.20f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    posts.Add(Post($"Asomado_{door.name}_{(face < 0f ? 'a' : 'b')}", at, Quaternion.LookRotation(normal), Vector3.Dot(right, -along) > 0f ? 1 : -1, door));
                }
            }
            SetArray(apparition, "posts", posts.ToArray());
            body.SetActive(false);
            Debug.Log($"[PrototypeAssetBuilder] El Huésped puede aparecer en {posts.Count} sitios.");

            Object Post(string name, Vector3 at, Quaternion rotation, int side, NetworkDoor door)
            {
                var post = new GameObject(name).AddComponent<GuestPost>();
                post.transform.SetParent(go.transform, false);
                post.transform.SetPositionAndRotation(at, rotation);
                SetProperty(post, "side", p => p.intValue = side);
                if (door != null) SetRef(post, "door", door);
                return post;
            }
        }
    }
}
