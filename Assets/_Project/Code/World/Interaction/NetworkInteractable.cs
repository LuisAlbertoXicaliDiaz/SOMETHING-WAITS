using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Base de todo objeto con el que se interactúa. El cliente solo *solicita* (RPC al servidor);
    /// el host valida distancia, enfriamiento, cerradura y energía, y es el único que cambia el estado.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public abstract class NetworkInteractable : NetworkBehaviour
    {
        /// <summary>Margen del host sobre el alcance del cliente (latencia y altura de los ojos).</summary>
        public const float ServerSlack = 0.75f;
        /// <summary>Altura desde la que el host mide la distancia del jugador.</summary>
        public const float PlayerCenterHeight = 0.9f;

        [SerializeField, Min(0.5f)] private float interactionRange = 2.5f;
        [SerializeField, Min(0f)] private float cooldownSeconds = 0.35f;
        [Tooltip("Fuente de energía necesaria (interruptor o generador). Vacío = no necesita energía.")]
        [SerializeField] private MonoBehaviour requiredPower;
        [SerializeField] protected AudioSource audioSource;

        /// <summary>Solo en el cliente que hizo la solicitud: el host la rechazó.</summary>
        public static event Action<InteractionResult> LocalInteractionRejected;
        /// <summary>Solo en el cliente que hizo la solicitud: el host la rechazó con el texto concreto a mostrar.</summary>
        public static event Action<InteractionResult, string> LocalInteractionRejectedWithMessage;
        /// <summary>Solo en el host: interacción aceptada (lo usarán los estímulos del Hito 5).</summary>
        public static event Action<NetworkInteractable, ulong> ServerInteracted;

        private IPowerSource power;
        private IServerInteractionHook[] hooks;
        private Collider[] colliders;
        private float lastInteractTime = float.NegativeInfinity;

        public float InteractionRange => interactionRange;
        public IPowerSource RequiredPower => power;
        public bool HasPower => power == null || power.IsPowered;
        public virtual bool IsLocked => false;
        /// <summary>Ahora mismo se puede apuntar a él. Falso = como si no fuera interactuable (p. ej. un compañero en pie).</summary>
        public virtual bool IsAvailable => true;

        /// <summary>Se puede usar llevando la cápsula de «El traslado».</summary>
        public virtual bool WorksWithFullHands => false;

        /// <summary>Texto de la acción que se muestra al apuntar (p. ej. "Abrir puerta").</summary>
        public abstract string GetPrompt();

        protected virtual void Awake()
        {
            colliders = GetComponentsInChildren<Collider>();
            hooks = GetComponents<IServerInteractionHook>();
            if (requiredPower != null)
            {
                power = requiredPower as IPowerSource;
                if (power == null) Debug.LogError($"[{name}] {requiredPower.name} no es una fuente de energía.", this);
            }
        }

        /// <summary>Llamado por el jugador local. No cambia nada: pide al host que lo haga.</summary>
        public void RequestInteract()
        {
            if (!IsSpawned || IsLocked && TryGetComponent(out ILocalLockPanel panel) && panel.OpenPanel()) return;
            InteractRpc();
        }

        [Rpc(SendTo.Server)]
        private void InteractRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            var result = ServerTryInteract(sender);
            string message = DescribeRejectionForClient(result, sender);
            if (message != null)
                RejectedRpc(result, message, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        /// <summary>Solo host: calcula el texto de rechazo para el cliente (usa KeyLock si falta herramienta/tarjeta).</summary>
        public string DescribeRejectionForClient(InteractionResult result, ulong clientId)
        {
            if (result == InteractionResult.Locked)
            {
                var provider = GetComponent<ILockPromptProvider>();
                string missing = provider?.DescribeMissingForClient(this, clientId);
                if (!string.IsNullOrEmpty(missing)) return missing;
            }
            return InteractionText.Describe(result);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void RejectedRpc(InteractionResult result, string message, RpcParams rpcParams)
        {
            LocalInteractionRejected?.Invoke(result);
            LocalInteractionRejectedWithMessage?.Invoke(result, string.IsNullOrEmpty(message) ? InteractionText.Describe(result) : message);
        }

        /// <summary>Validación y aplicación en el host. Público para pruebas.</summary>
        public InteractionResult ServerTryInteract(ulong clientId)
        {
            if (!IsServer) return InteractionResult.NotAllowed;
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                return InteractionResult.NotAllowed;
            if (client.PlayerObject.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDarted)) return InteractionResult.NotAllowed;
            // Con la cápsula en brazos no queda mano para nada más.
            if (!WorksWithFullHands && TransferMission.IsCarrying(clientId)) return InteractionResult.HandsFull;
            // Desde dentro de un escondite solo se puede salir de él.
            if (HidingSpot.Of(clientId) is { } hiding && hiding != this) return InteractionResult.NotAllowed;

            Vector3 origin = client.PlayerObject.transform.position + Vector3.up * PlayerCenterHeight;
            var check = new InteractionCheck
            {
                Distance = DistanceFrom(origin),
                MaxDistance = interactionRange + ServerSlack,
                SecondsSinceLast = Time.time - lastInteractTime,
                CooldownSeconds = cooldownSeconds,
                Locked = false,
                Powered = true,
            };

            // 1) Distancia y enfriamiento. 2) Ganchos (p. ej. una llave que abre la cerradura).
            // 3) Cerradura y energía con el estado ya actualizado por los ganchos.
            var result = InteractionRules.Evaluate(check);
            if (result != InteractionResult.Ok) return result;
            foreach (var hook in hooks)
            {
                result = hook.ServerBeforeInteract(this, clientId);
                if (result != InteractionResult.Ok) return result;
            }
            check.Locked = IsLocked;
            check.Powered = HasPower;
            result = InteractionRules.Evaluate(check);
            if (result == InteractionResult.Ok) result = ServerCanInteract(clientId);
            if (result != InteractionResult.Ok) return result;

            lastInteractTime = Time.time;
            ServerInteract(clientId);
            ServerInteracted?.Invoke(this, clientId);
            return InteractionResult.Ok;
        }

        /// <summary>Comprobaciones propias del objeto (p. ej. puerta bloqueada). Solo host.</summary>
        protected virtual InteractionResult ServerCanInteract(ulong clientId) => InteractionResult.Ok;

        /// <summary>Aplica la acción. Solo host; debe cambiar estado replicado.</summary>
        protected abstract void ServerInteract(ulong clientId);

        /// <summary>Solo host: sigue en pie, fuera de un escondite y al alcance, para lo que se hace manteniendo pulsado.</summary>
        protected bool ServerStillHolds(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return false;
            var body = client.PlayerObject;
            if (body.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDarted) || HidingSpot.Of(clientId) != null) return false;
            return DistanceFrom(body.transform.position + Vector3.up * PlayerCenterHeight) <= interactionRange + ServerSlack;
        }

        public float DistanceFrom(Vector3 point)
        {
            if (colliders == null || colliders.Length == 0) return Vector3.Distance(point, transform.position);
            float best = float.MaxValue;
            foreach (var c in colliders)
            {
                if (c == null || !c.enabled) continue;
                best = Mathf.Min(best, Vector3.Distance(point, c.ClosestPoint(point)));
            }
            return best;
        }

        protected void PlaySound(AudioClip clip, float volume = 1f)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, volume);
        }
    }
}
