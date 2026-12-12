using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Consola de un solo uso (autorizar la entrada, llamar al ascensor). El host la activa y el estado se replica.
    /// También es fuente de energía: las luces o puertas asociadas reaccionan al activarla.
    /// </summary>
    public sealed class NetworkConsole : NetworkInteractable, IPowerSource
    {
        [SerializeField] private string prompt = "Activar consola";
        [SerializeField] private string activatedPrompt = "Consola activada";

        private readonly NetworkVariable<bool> activated = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public event Action<bool> PowerChanged;
        /// <summary>Solo host: se acaba de activar.</summary>
        public event Action ServerActivated;

        public bool IsActivated => activated.Value;
        public bool IsPowered => activated.Value;

        public override void OnNetworkSpawn()
        {
            activated.OnValueChanged += OnChanged;
            PowerChanged?.Invoke(activated.Value);
        }

        public override void OnNetworkDespawn() => activated.OnValueChanged -= OnChanged;

        private void OnChanged(bool previous, bool current)
        {
            PlaySound(ProceduralSounds.ConsoleBeep);
            PowerChanged?.Invoke(current);
        }

        public override string GetPrompt() => activated.Value ? activatedPrompt : prompt;

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            activated.Value ? InteractionResult.Busy : InteractionResult.Ok;

        protected override void ServerInteract(ulong clientId)
        {
            activated.Value = true;
            StimulusService.TryEmit(StimulusType.Switch, transform.position, clientId);
            ServerActivated?.Invoke();
        }
    }
}
