using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Interruptor de dos estados. Es una fuente de energía: da energía cuando está encendido
    /// y, si depende de otra fuente (generador), solo cuando esa fuente también la da.
    /// </summary>
    public sealed class NetworkSwitch : NetworkInteractable, IPowerSource
    {
        [SerializeField] private bool startOn;
        [SerializeField] private Transform lever;
        [SerializeField] private float leverAngle = 40f;

        private readonly NetworkVariable<bool> isOn = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private bool lastPowered;

        public event Action<bool> PowerChanged;
        public bool IsOn => isOn.Value;
        public bool IsPowered => isOn.Value && HasPower;

        public override void OnNetworkSpawn()
        {
            if (IsServer) isOn.Value = startOn;
            isOn.OnValueChanged += OnSwitched;
            if (RequiredPower != null) RequiredPower.PowerChanged += OnUpstreamChanged;
            ApplyLever();
            RaiseIfChanged(force: true);
        }

        public override void OnNetworkDespawn()
        {
            isOn.OnValueChanged -= OnSwitched;
            if (RequiredPower != null) RequiredPower.PowerChanged -= OnUpstreamChanged;
        }

        private void OnSwitched(bool previous, bool current)
        {
            PlaySound(ProceduralSounds.Click);
            ApplyLever();
            RaiseIfChanged(force: false);
        }

        private void OnUpstreamChanged(bool _) => RaiseIfChanged(force: false);

        private void RaiseIfChanged(bool force)
        {
            bool now = IsPowered;
            if (!force && now == lastPowered) return;
            lastPowered = now;
            PowerChanged?.Invoke(now);
        }

        private void ApplyLever()
        {
            if (lever != null) lever.localRotation = Quaternion.Euler(isOn.Value ? -leverAngle : leverAngle, 0f, 0f);
        }

        public override string GetPrompt() => isOn.Value ? "Apagar interruptor" : "Encender interruptor";

        protected override void ServerInteract(ulong clientId)
        {
            isOn.Value = !isOn.Value;
            StimulusService.TryEmit(StimulusType.Switch, transform.position, clientId);
        }
    }
}
