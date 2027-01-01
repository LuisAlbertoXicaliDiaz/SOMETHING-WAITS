using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Consola de un solo uso (autorizar la entrada, llamar al ascensor). El host la activa y el estado se replica.
    /// También es fuente de energía: las luces o puertas asociadas reaccionan al activarla.
    /// </summary>
    public sealed class NetworkConsole : NetworkInteractable, IPowerSource, ILockPromptProvider
    {
        [SerializeField] private string prompt = "Activar consola";
        [SerializeField] private string activatedPrompt = "Consola activada";
        [Tooltip("Texto cuando aún no responde. Vacío = el de siempre.")]
        [SerializeField] private string unpoweredPrompt = "";
        [Tooltip("Nombre corto para el objetivo de la misión.")]
        [SerializeField] private string displayName = "";

        private readonly NetworkVariable<bool> activated = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public event Action<bool> PowerChanged;
        /// <summary>Solo host: se acaba de activar.</summary>
        public event Action ServerActivated;

        public bool IsActivated => activated.Value;
        public string DisplayName => displayName;
        public bool IsPowered => activated.Value;

        /// <summary>La misión de esta partida no la usa: no se apunta a ella ni acepta nada. Se decide igual en todos los equipos.</summary>
        public bool OutOfService { get; set; }
        /// <summary>Es de un solo uso: ya activada, no ofrece nada más.</summary>
        public override bool IsAvailable => !OutOfService && !activated.Value;

        /// <summary>
        /// Por qué no se puede usar todavía, o null. Se mira antes de activarla: es de un solo uso y, si se gastara sin efecto, la partida no se podría terminar.
        /// </summary>
        public Func<string> Refusal { get; set; }

        public string GetLockedPrompt() => Refusal?.Invoke() ?? string.Empty;
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => GetLockedPrompt();

        public override void OnNetworkSpawn()
        {
            activated.OnValueChanged += OnChanged;
            PowerChanged?.Invoke(activated.Value);
        }

        public override void OnNetworkDespawn() => activated.OnValueChanged -= OnChanged;

        private void OnChanged(bool previous, bool current)
        {
            PlaySound(ProceduralSounds.ConsoleBeep);
            if (current) SoundSubtitles.ReportSpatial("Consola activada", transform.position, audioSource != null ? audioSource.maxDistance : 14f);
            PowerChanged?.Invoke(current);
        }

        public override string GetPrompt() => activated.Value ? activatedPrompt : !HasPower && unpoweredPrompt.Length > 0 ? unpoweredPrompt : HasPower && Refusal?.Invoke() is { Length: > 0 } why ? why : prompt;

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            OutOfService ? InteractionResult.NotAllowed : activated.Value ? InteractionResult.Busy : GetLockedPrompt().Length > 0 ? InteractionResult.Locked : InteractionResult.Ok;

        protected override void ServerInteract(ulong clientId)
        {
            activated.Value = true;
            StimulusService.TryEmit(StimulusType.Switch, transform.position, clientId);
            ServerActivated?.Invoke();
        }

        /// <summary>Solo host, para probar: se activa sin tener que estar delante.</summary>
        public void ServerForceActivated()
        {
            if (!IsServer || OutOfService || activated.Value) return;
            activated.Value = true;
            ServerActivated?.Invoke();
        }
    }
}
