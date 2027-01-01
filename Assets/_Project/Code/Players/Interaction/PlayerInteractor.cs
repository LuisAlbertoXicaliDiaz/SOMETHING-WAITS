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
        [SerializeField, Min(0.5f)] private float range = 2.8f;
        [Tooltip("Radio de la ayuda al apuntado: detecta objetos cercanos al centro de la pantalla aunque no estén justo debajo.")]
        [SerializeField, Min(0f)] private float aimAssistRadius = 0.25f;
        [SerializeField] private LayerMask mask = ~0;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        public NetworkInteractable Target { get; private set; }
        public string Prompt => Target != null ? Target.GetPrompt() : null;
        public float Range => range;
        /// <summary>Lo que se está haciendo con el botón mantenido (un candado), o null.</summary>
        public IHoldInteractable Holding { get; private set; }

        /// <summary>En los equipos de los demás: este jugador acaba de usar algo (gesto de la mano).</summary>
        public event System.Action RemoteUsed;

        private PlayerVitals vitals;
        private IHeldItem held;

        private void Awake()
        {
            vitals = GetComponent<PlayerVitals>();
            held = GetComponent<IHeldItem>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) NetworkInteractable.ServerInteracted += OnServerInteracted;
        }

        public override void OnNetworkDespawn() => NetworkInteractable.ServerInteracted -= OnServerInteracted;

        private void OnServerInteracted(NetworkInteractable target, ulong clientId)
        {
            if (clientId == OwnerClientId) UsedRpc();
        }

        [Rpc(SendTo.NotOwner)]
        private void UsedRpc()
        {
            held?.PlayUse();
            RemoteUsed?.Invoke();
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            var hidden = HidingSpot.Of(OwnerClientId);
            Target = vitals != null && vitals.IsDowned ? null : hidden != null ? hidden : FindTarget();

            if (Holding != null && (!ReferenceEquals(Holding, Target) || input == null || !input.Read().InteractHeld))
            {
                Holding.RequestRelease();
                Holding = null;
            }

            // Con el cursor liberado (menú) no se interactúa.
            if (Cursor.lockState != CursorLockMode.Locked || input == null) return;
            if (input.Read().InteractPressed) TryInteract();
        }

        /// <summary>Envía la solicitud al objetivo actual. Devuelve false si no hay objetivo.</summary>
        public bool TryInteract()
        {
            if (Target == null) return false;
            Target.RequestInteract();
            Holding = Target as IHoldInteractable;
            held?.PlayUse();
            return true;
        }

        public NetworkInteractable FindTarget()
        {
            if (viewPoint == null) return null;
            var ray = new Ray(viewPoint.position, viewPoint.forward);

            // 1) Rayo exacto. Incluye triggers: los objetos recogibles tienen una zona de detección amplia.
            //    Al mirar hacia abajo el rayo toca la cápsula propia: se ignoran siempre los colliders del jugador.
            if (TryNearest(Physics.RaycastNonAlloc(ray, Hits, range, mask, QueryTriggerInteraction.Collide), out var hit))
            {
                var exact = hit.collider.GetComponentInParent<NetworkInteractable>();
                if (exact != null && exact.IsAvailable) return exact;
            }

            // 2) Ayuda al apuntado: un rayo grueso busca el interactuable más centrado en la vista,
            //    siempre que haya línea de visión directa hasta él (no atraviesa paredes).
            if (aimAssistRadius <= 0f) return null;
            int n = Physics.SphereCastNonAlloc(ray, aimAssistRadius, Hits, range, mask, QueryTriggerInteraction.Collide);
            NetworkInteractable best = null;
            Collider bestCollider = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = Hits[i];
                if (h.distance <= 0f || Own(h.collider)) continue;
                var candidate = h.collider.GetComponentInParent<NetworkInteractable>();
                if (candidate == null || !candidate.IsAvailable) continue;
                Vector3 toCenter = h.collider.bounds.center - ray.origin;
                float offAxis = Vector3.Cross(ray.direction, toCenter).magnitude; // lo más centrado gana
                if (offAxis < bestScore)
                {
                    bestScore = offAxis;
                    best = candidate;
                    bestCollider = h.collider;
                }
            }
            if (best == null || !HasLineOfSight(ray.origin, bestCollider.bounds.center, best)) return null;
            return best;
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to, NetworkInteractable target)
        {
            Vector3 delta = to - from;
            int n = Physics.RaycastNonAlloc(from, delta.normalized, Hits, delta.magnitude, mask, QueryTriggerInteraction.Ignore);
            if (!TryNearest(n, out var block)) return true;
            return block.collider.GetComponentInParent<NetworkInteractable>() == target;
        }

        /// <summary>Su propio cuerpo, y la cápsula que lleva en brazos.</summary>
        private bool Own(Collider c) => c.transform.IsChildOf(transform) || TransferMission.IsOwnCapsule(c, OwnerClientId);

        /// <summary>Impacto más cercano que no sea del propio jugador.</summary>
        private bool TryNearest(int count, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                var h = Hits[i];
                if (Own(h.collider)) continue;
                if (h.distance < best)
                {
                    best = h.distance;
                    nearest = h;
                    found = true;
                }
            }
            return found;
        }
    }
}
