using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Teclado de la caja fuerte (D-20). El código cambia en cada partida (<see cref="SafeCombination"/>) y está escrito
    /// en una nota que aparece en algún sitio: quien la lleva marca el código y la caja se abre. La nota no se gasta,
    /// y lo que ponga puede decirse por el chat de voz a quien está delante del teclado: entonces basta con que
    /// cualquiera del grupo la lleve encima y esté cerca.
    /// </summary>
    public sealed class CodeLock : MonoBehaviour, IServerInteractionHook, ILockPromptProvider
    {
        [Tooltip("Metros a los que un compañero con la nota puede dictar el código.")]
        [SerializeField, Min(0f)] private float dictateRange = 6f;

        public string GetLockedPrompt()
        {
            var network = NetworkManager.Singleton;
            var local = network != null && network.LocalClient != null ? network.LocalClient.PlayerObject : null;
            bool carries = local != null && local.TryGetComponent(out IMissionItemCarrier bag) && (bag.CarriedRoles & MissionItemRole.CodeNote) != 0;
            return carries && SafeCombination.Known
                ? $"Marcar {SafeCombination.Spaced(SafeCombination.Code)}"
                : "Teclado de la caja fuerte · falta el código";
        }

        public InteractionResult ServerBeforeInteract(NetworkInteractable target, ulong clientId)
        {
            if (target is not ILockable safe || !safe.IsLocked) return InteractionResult.Ok;
            var network = target.NetworkManager;
            if (!network.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return InteractionResult.Ok;
            Vector3 at = client.PlayerObject.transform.position;
            foreach (var other in network.ConnectedClientsList)
            {
                var body = other.PlayerObject;
                if (body == null || !body.TryGetComponent(out IMissionItemCarrier bag) || (bag.CarriedRoles & MissionItemRole.CodeNote) == 0) continue;
                if (other.ClientId != clientId && Vector3.Distance(body.transform.position, at) > dictateRange) continue;
                if (other.ClientId != clientId && body.TryGetComponent(out IVitals vitals) && (vitals.IsDead || vitals.IsDowned)) continue;
                safe.ServerSetLocked(false);
                return InteractionResult.Ok;
            }
            return InteractionResult.Ok; // sigue cerrada
        }
    }
}
