using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// El jugador cuando está escondido: el host lo coloca, su cuerpo deja de verse en todos los equipos
    /// y su vista pasa a la rendija del escondite. El estado vive en <see cref="HidingSpot"/>.
    /// </summary>
    [RequireComponent(typeof(ServerMovementGuard))]
    public sealed class PlayerHiding : NetworkBehaviour, IHides
    {
        private HidingSpot shown;

        /// <summary>Escondite actual (null = fuera). Igual en todos los equipos.</summary>
        public HidingSpot Spot => IsSpawned ? HidingSpot.Of(OwnerClientId) : null;

        public void ServerPlace(Vector3 position)
        {
            if (!IsServer) return;
            GetComponent<ServerMovementGuard>().ServerMove(position);
            if (Spot != null && TryGetComponent(out PlayerFlashlight light)) light.ServerTurnOff();
        }

        private void Update()
        {
            var spot = Spot;
            if (spot == shown) return;
            shown = spot;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = spot != null;
        }
    }
}
