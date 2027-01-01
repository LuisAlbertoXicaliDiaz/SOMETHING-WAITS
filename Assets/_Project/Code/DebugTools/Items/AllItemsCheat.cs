using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.DebugTools
{
    /// <summary>
    /// Para probar (pedido del usuario, 2026-12-15): F4 deja en el suelo, delante del host, uno de cada objeto del catálogo.
    /// También trae las piezas de la misión sorpresa que toque, y F8 devuelve la luz y lleva a cada sitio de esa misión (usuario, 2027-01-01).
    /// Solo el host (él decide qué existe) y solo en el editor o en versiones de desarrollo, nunca en la versión final.
    /// Excepción (usuario, 2026-12-31): «Compilar con modo Dios» deja F5, y solo F5, en ese .exe (símbolo SW_GOD de esa compilación).
    /// </summary>
    public sealed class AllItemsCheat : MonoBehaviour
    {
        public const float Radius = 1.3f;
#if SW_GOD
        private const bool GodBuild = true;
#else
        private const bool GodBuild = false;
#endif
        private static bool Everything => Application.isEditor || Debug.isDebugBuild;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Everything && !GodBuild) return;
            if (FindAnyObjectByType<AllItemsCheat>() != null) return;
            var go = new GameObject("Prueba_TodosLosObjetos (F4)");
            DontDestroyOnLoad(go);
            go.AddComponent<AllItemsCheat>();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            bool f4 = kb.f4Key.wasPressedThisFrame, f5 = kb.f5Key.wasPressedThisFrame, f6 = kb.f6Key.wasPressedThisFrame, f7 = kb.f7Key.wasPressedThisFrame, f8 = kb.f8Key.wasPressedThisFrame;
            if (!Everything) f4 = f6 = f7 = f8 = false;
            if (!f4 && !f5 && !f6 && !f7 && !f8) return;
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.LocalClient?.PlayerObject == null) return;
            if (!nm.IsServer)
            {
                PlayerFeedback.ShowLocal(Everything ? "Las teclas de prueba (F4–F8) solo funcionan en el host" : "El modo Dios solo funciona en quien crea la partida");
                return;
            }
            if (f4)
            {
                int pieces = SurpriseCheat.ServerBringPieces(nm.LocalClient.PlayerObject.transform);
                int n = ServerSpawnAll(nm.LocalClient.PlayerObject.GetComponent<PlayerInventory>());
                PlayerFeedback.ShowLocal(pieces > 0 ? $"Prueba: {n} objetos y {pieces} piezas de la misión · F8 te lleva a usarlas" : $"Prueba: {n} objetos en el suelo");
            }
            if (f5)
            {
                PlayerVitals.GodMode = !PlayerVitals.GodMode;
                PlayerFeedback.ShowLocal(PlayerVitals.GodMode ? "Modo Dios ACTIVADO (invulnerable, x1.6, estamina y habilidades sin recarga)" : "Modo Dios DESACTIVADO");
            }
            if (f6 && LabMission.Instance != null)
            {
                LabMission.Instance.ServerForceCompleteObjectives();
                PlayerFeedback.ShowLocal("Prueba: objetivos completados · ya puedes llamar a la extracción");
            }
            if (f8) PlayerFeedback.ShowLocal(SurpriseCheat.ServerNext(nm.LocalClient.PlayerObject));
            if (f7 && LabMission.Instance != null)
            {
                LabMission.Instance.ServerForceEscape();
                PlayerFeedback.ShowLocal("Prueba: lanzando cinemática final");
            }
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
