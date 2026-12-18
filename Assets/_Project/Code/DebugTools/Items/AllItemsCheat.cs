using SomethingWaits.Inventory;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.DebugTools
{
    /// <summary>
    /// Para probar (pedido del usuario, 2026-12-15): F4 deja en el suelo, delante del host, uno de cada objeto del catálogo.
    /// Solo el host (él decide qué existe) y solo en el editor o en versiones de desarrollo, nunca en la versión final.
    /// </summary>
    public sealed class AllItemsCheat : MonoBehaviour
    {
        public const float Radius = 1.3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (FindAnyObjectByType<AllItemsCheat>() != null) return;
            var go = new GameObject("Prueba_TodosLosObjetos (F4)");
            DontDestroyOnLoad(go);
            go.AddComponent<AllItemsCheat>();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.f4Key.wasPressedThisFrame) return;
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.LocalClient?.PlayerObject == null) return;
            if (!nm.IsServer)
            {
                PlayerFeedback.ShowLocal("F4 solo funciona en el host");
                return;
            }
            int n = ServerSpawnAll(nm.LocalClient.PlayerObject.GetComponent<PlayerInventory>());
            PlayerFeedback.ShowLocal($"Prueba: {n} objetos en el suelo");
        }

        /// <summary>Solo host: uno de cada objeto, en un semicírculo delante del jugador, sobre el suelo y sin atravesar paredes.</summary>
        public static int ServerSpawnAll(PlayerInventory inventory)
        {
            if (inventory == null || !inventory.IsServer || inventory.Catalog == null) return 0;
            var catalog = inventory.Catalog;
            var body = inventory.transform;
            Vector3 forward = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            Vector3 chest = body.position + Vector3.up * 1.0f;
            int count = catalog.Count, made = 0;
            for (int i = 0; i < count; i++)
            {
                int id = i + 1;
                if (catalog.Get(id) == null) continue;
                float angle = count == 1 ? 0f : Mathf.Lerp(-80f, 80f, i / (float)(count - 1));
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forward;
                float reach = Radius;
                if (Physics.SphereCast(chest, 0.15f, dir, out var wall, Radius, ~0, QueryTriggerInteraction.Ignore) && !wall.collider.transform.IsChildOf(body))
                    reach = Mathf.Max(0.35f, wall.distance - 0.2f);
                Vector3 at = chest + dir * reach;
                if (Physics.Raycast(at, Vector3.down, out var floor, 3f, ~0, QueryTriggerInteraction.Ignore)) at = floor.point;
                else at.y = body.position.y;
                if (inventory.ServerSpawnItemAt(id, at) != null) made++;
            }
            return made;
        }
    }
}
