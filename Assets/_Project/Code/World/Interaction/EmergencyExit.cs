using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Barra antipánico: la puerta está cerrada, pero desde dentro se abre sin llave. Desde fuera, no.
    /// Una vez abierta queda sin cerrojo. El lado de dentro es el -Z de la puerta. Decide el host.
    /// </summary>
    [RequireComponent(typeof(NetworkDoor))]
    public sealed class EmergencyExit : MonoBehaviour, IServerInteractionHook, ILockPromptProvider
    {
        public string GetLockedPrompt()
        {
            var network = Unity.Netcode.NetworkManager.Singleton;
            var me = network != null && network.LocalClient != null ? network.LocalClient.PlayerObject : null;
            return me != null && IsInside(me.transform.position) ? "Abrir salida de emergencia" : "Solo se abre desde dentro";
        }

        public InteractionResult ServerBeforeInteract(NetworkInteractable target, ulong clientId)
        {
            var door = (NetworkDoor)target;
            if (door.IsLocked && target.NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                && IsInside(client.PlayerObject.transform.position)) door.ServerSetLocked(false);
            return InteractionResult.Ok; // desde fuera seguirá cerrada
        }

        private bool IsInside(Vector3 at) => transform.InverseTransformPoint(at).z < 0f;
    }
}
