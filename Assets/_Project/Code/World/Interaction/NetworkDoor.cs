using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Puerta abatible. Estado (abierta, con llave) replicado y escrito solo por el host;
    /// cada equipo anima la hoja localmente a partir de ese estado.
    /// Estructura: raíz en la bisagra (este componente) → "Hinge" (gira) → hoja con collider.
    /// </summary>
    public sealed class NetworkDoor : NetworkInteractable
    {
        [SerializeField] private Transform hinge;
        [SerializeField] private Vector2 doorSize = new Vector2(1.2f, 2.2f);
        [SerializeField] private float openAngle = -100f;
        [SerializeField, Min(0.05f)] private float swingSeconds = 0.6f;
        [SerializeField] private bool startLocked;

        private readonly NetworkVariable<bool> isOpen = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> isLocked = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Quaternion closedRotation;
        private float currentAngle;
        private static readonly Collider[] OverlapBuffer = new Collider[8];

        public bool IsOpen => isOpen.Value;
        public override bool IsLocked => isLocked.Value;
        public Vector2 DoorSize => doorSize;

        protected override void Awake()
        {
            base.Awake();
            if (hinge == null) hinge = transform;
            closedRotation = hinge.localRotation;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) isLocked.Value = startLocked;
            currentAngle = isOpen.Value ? openAngle : 0f;
            ApplyAngle();
            isOpen.OnValueChanged += OnOpenChanged;
        }

        public override void OnNetworkDespawn() => isOpen.OnValueChanged -= OnOpenChanged;

        private void OnOpenChanged(bool previous, bool current) => PlaySound(ProceduralSounds.Thunk);

        private void Update()
        {
            float target = isOpen.Value ? openAngle : 0f;
            if (Mathf.Approximately(currentAngle, target)) return;
            currentAngle = Mathf.MoveTowards(currentAngle, target, Mathf.Abs(openAngle) / swingSeconds * Time.deltaTime);
            ApplyAngle();
        }

        private void ApplyAngle() => hinge.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);

        public override string GetPrompt()
        {
            if (IsLocked) return "Puerta cerrada con llave";
            return isOpen.Value ? "Cerrar puerta" : "Abrir puerta";
        }

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            // No se cierra sobre un jugador que está en el umbral.
            if (isOpen.Value && IsDoorwayOccupied()) return InteractionResult.Blocked;
            return InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId) => isOpen.Value = !isOpen.Value;

        /// <summary>Solo host: cerrar/abrir la cerradura (lo usarán llaves y misiones).</summary>
        public void ServerSetLocked(bool locked)
        {
            if (IsServer) isLocked.Value = locked;
        }

        /// <summary>Solo host: fuerza el estado (misiones, pruebas).</summary>
        public void ServerSetOpen(bool open)
        {
            if (IsServer) isOpen.Value = open;
        }

        public bool IsDoorwayOccupied()
        {
            Vector3 center = transform.TransformPoint(new Vector3(doorSize.x * 0.5f, doorSize.y * 0.5f, 0f));
            Vector3 half = new Vector3(doorSize.x * 0.5f, doorSize.y * 0.5f, 0.45f);
            int n = Physics.OverlapBoxNonAlloc(center, half, OverlapBuffer, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (OverlapBuffer[i] is CharacterController) return true;
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(doorSize.x * 0.5f, doorSize.y * 0.5f, 0f), new Vector3(doorSize.x, doorSize.y, 0.9f));
        }
    }
}
