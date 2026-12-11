using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Solo en el jugador local: apunta desde la cámara, detecta el objeto interactuable
    /// y, al pulsar Interactuar, envía la solicitud al host. Nunca cambia estado por sí mismo.
    /// </summary>
    public sealed class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform viewPoint;
        [SerializeField, Min(0.5f)] private float range = 2.5f;
        [SerializeField] private LayerMask mask = ~0;

        public NetworkInteractable Target { get; private set; }
        public string Prompt => Target != null ? Target.GetPrompt() : null;
        public float Range => range;

        private void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            Target = FindTarget();

            // Con el cursor liberado (menú) no se interactúa.
            if (Cursor.lockState != CursorLockMode.Locked || input == null) return;
            if (input.Read().InteractPressed) TryInteract();
        }

        /// <summary>Envía la solicitud al objetivo actual. Devuelve false si no hay objetivo.</summary>
        public bool TryInteract()
        {
            if (Target == null) return false;
            Target.RequestInteract();
            return true;
        }

        public NetworkInteractable FindTarget()
        {
            if (viewPoint == null) return null;
            // El rayo nace dentro de la cápsula propia, que no lo bloquea.
            if (!Physics.Raycast(viewPoint.position, viewPoint.forward, out var hit, range, mask, QueryTriggerInteraction.Ignore))
                return null;
            return hit.collider.GetComponentInParent<NetworkInteractable>();
        }
    }
}
