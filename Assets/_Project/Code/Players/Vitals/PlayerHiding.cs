using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// El jugador cuando está escondido: el host lo lleva dentro, se ve cómo entra y, al cerrarse la puerta, su cuerpo
    /// deja de verse. La linterna se queda como la llevara. El estado vive en <see cref="HidingSpot"/>.
    /// </summary>
    [RequireComponent(typeof(ServerMovementGuard))]
    public sealed class PlayerHiding : NetworkBehaviour, IHides
    {
        private HidingSpot shown;
        private bool concealed;
        private float changedAt = float.NegativeInfinity;

        /// <summary>Escondite actual (null = fuera). Igual en todos los equipos.</summary>
        public HidingSpot Spot => IsSpawned ? HidingSpot.Of(OwnerClientId) : null;
        /// <summary>El escondite en el que se mete o del que sale ahora mismo, o null si no está en ello.</summary>
        public HidingSpot Moving { get; private set; }
        /// <summary>0 = fuera, 1 = dentro del todo. Igual en todos los equipos.</summary>
        public float Depth { get; private set; }

        public void ServerPlace(Vector3 position, bool hurry)
        {
            if (IsServer) GetComponent<ServerMovementGuard>().ServerGlide(position, hurry ? HidingSpot.DragSeconds : HidingSpot.MoveSeconds);
        }

        private void Update()
        {
            var spot = Spot;
            if (spot != shown)
            {
                Moving = spot != null ? spot : shown;
                shown = spot;
                changedAt = Time.time;
            }
            float t = Mathf.Clamp01((Time.time - changedAt) / HidingSpot.MoveSeconds);
            Depth = spot != null ? t : 1f - t;
            if (t >= 1f) Moving = null;

            bool conceal = spot != null && t >= 0.92f;
            if (conceal == concealed) return;
            concealed = conceal;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = conceal;
        }
    }
}
