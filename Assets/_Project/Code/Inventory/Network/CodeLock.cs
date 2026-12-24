using System;
using System.Collections.Generic;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Teclado de la caja fuerte (D-20). El código cambia en cada partida (<see cref="SafeCombination"/>) y está escrito en una nota.
    /// Se marca a mano (usuario, 2026-12-23): vale leerlo en la nota, recordarlo o que lo dicten por el chat de voz; ya no hace falta
    /// llevar la nota encima. El host comprueba el código. Fallar suena, y las criaturas pueden oírlo.
    /// </summary>
    public sealed class CodeLock : NetworkBehaviour, ILockPromptProvider, ILocalLockPanel
    {
        public const int Digits = 4;
        private const float LeaveMargin = 0.8f, RetrySeconds = 0.6f;

        /// <summary>El teclado que tiene delante el jugador local, o null.</summary>
        public static CodeLock Open { get; private set; }
        public static int OpenedFrame { get; private set; }
        /// <summary>Solo en quien ha marcado: ¿era ese?</summary>
        public static event Action<bool> Answered;

        private NetworkInteractable box;
        private float unlockedFor;
        private readonly Dictionary<ulong, float> nextTry = new(); // por jugador: que uno pruebe no estorba al otro

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Open = null; Answered = null; }

        private NetworkInteractable Box => box != null ? box : box = GetComponent<NetworkInteractable>();

        public string GetLockedPrompt() => "Marcar el código";

        public bool OpenPanel()
        {
            if (!IsSpawned || !LocalStillThere()) return false;
            Open = this;
            unlockedFor = 0f;
            OpenedFrame = Time.frameCount;
            return true;
        }

        public static void Close() => Open = null;

        /// <summary>Lo llama quien está delante, con las cuatro cifras ya marcadas.</summary>
        public void RequestCode(int code)
        {
            if (IsSpawned) CodeRpc(code);
        }

        [Rpc(SendTo.Server)]
        private void CodeRpc(int code, RpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            AnswerRpc(ServerTryCode(sender, code) == InteractionResult.Ok, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void AnswerRpc(bool right, RpcParams rpc) => Answered?.Invoke(right);

        /// <summary>Solo host. Con el código bueno la abre; con uno malo pita.</summary>
        public InteractionResult ServerTryCode(ulong clientId, int code)
        {
            if (!IsServer || Box is not ILockable safe) return InteractionResult.NotAllowed;
            if (!safe.IsLocked) return InteractionResult.Ok; // otro se ha adelantado
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return InteractionResult.NotAllowed;
            var body = client.PlayerObject;
            if (body.TryGetComponent(out IVitals vitals) && (vitals.IsDead || vitals.IsDowned || vitals.IsDarted) || HidingSpot.Of(clientId) != null) return InteractionResult.NotAllowed;
            if (Box.DistanceFrom(body.transform.position + Vector3.up * NetworkInteractable.PlayerCenterHeight) > Box.InteractionRange + NetworkInteractable.ServerSlack + LeaveMargin) return InteractionResult.TooFar;
            if (nextTry.TryGetValue(clientId, out float when) && Time.time < when) return InteractionResult.Busy;
            nextTry[clientId] = Time.time + RetrySeconds;
            if (!SafeCombination.Known || code != SafeCombination.Code)
            {
                StimulusService.TryEmit(StimulusType.Switch, transform.position, clientId);
                return InteractionResult.Locked;
            }
            safe.ServerSetLocked(false);
            Box.ServerTryInteract(clientId);
            return InteractionResult.Ok;
        }

        private void Update()
        {
            if (Open != this) return;
            unlockedFor = Box.IsLocked || Opening ? 0f : unlockedFor + Time.deltaTime;
            // Ya abierta: si la ha abierto otro se quita solo; el margen deja llegar la respuesta a quien acaba de acertar.
            if (unlockedFor > 0.4f || !LocalStillThere()) Open = null;
        }

        /// <summary>Lo pone la pantalla mientras enseña que el código era bueno, para que no se cierre de golpe.</summary>
        public static bool Opening { get; set; }

        private bool LocalStillThere()
        {
            var me = IsSpawned && NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            if (me == null || ThreatSense.IsScaring || !me.TryGetComponent(out IPrey prey) || prey.IsHidden) return false;
            if (me.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDead || vitals.IsDarted)) return false;
            return Box.DistanceFrom(me.transform.position + Vector3.up * NetworkInteractable.PlayerCenterHeight) <= Box.InteractionRange + LeaveMargin;
        }

        public override void OnNetworkDespawn()
        {
            if (Open == this) Open = null;
        }
    }
}
