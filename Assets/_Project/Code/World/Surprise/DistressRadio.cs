using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>La mesa de radio: primero se montan las piezas y, con la antena orientada, se transmite.</summary>
    public sealed class DistressRadio : NetworkInteractable, ILockPromptProvider
    {
        [SerializeField] private DistressMission mission;

        private int told = -1;
        private string prompt;

        public override bool IsAvailable => mission != null && mission.IsSpawned && mission.IsActiveMission && !mission.IsComplete;

        private string Missing()
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var p in mission.Pieces) if (!mission.Has(p)) names.Add(SurpriseRules.NameOf(p));
            return names.Count > 0 ? "Le falta: " + SurpriseRules.Join(names) : "Antes hay que orientar la antena";
        }

        public override string GetPrompt()
        {
            if (!IsAvailable) return string.Empty;
            int now = (int)mission.NextToMount | mission.PiecesFound << 4 | (mission.AllMounted ? 64 : 0) | (mission.IsPowered ? 128 : 0) | (mission.IsAligned ? 256 : 0)
                | (mission.IsTransmitting ? 512 : 0) | (mission.Tripped >= 0 ? 1024 : 0);
            if (prompt != null && now == told) return prompt;
            told = now;
            var next = mission.NextToMount;
            return prompt = next != MissionPieceId.None ? "Montar " + SurpriseRules.TheNameOf(next)
                : !mission.AllMounted ? Missing()
                : !mission.IsPowered ? "Sin corriente"
                : mission.Tripped >= 0 ? "Sin línea: ha saltado un interruptor"
                : mission.IsTransmitting ? "Transmitiendo"
                : mission.IsAligned ? "Transmitir" : "Orienta la antena con los dos botones";
        }

        public string GetLockedPrompt() => mission != null ? Missing() : string.Empty;
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => GetLockedPrompt();

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (!IsAvailable || mission.IsTransmitting) return InteractionResult.Busy;
            if (mission.NextToMount != MissionPieceId.None) return InteractionResult.Ok;
            if (!mission.AllMounted) return InteractionResult.Locked;
            if (!mission.IsPowered) return InteractionResult.NoPower;
            return mission.IsAligned ? InteractionResult.Ok : InteractionResult.Locked;
        }

        protected override void ServerInteract(ulong clientId)
        {
            if (mission.NextToMount != MissionPieceId.None) mission.ServerMount(clientId);
            else mission.ServerTransmit(clientId);
        }
    }
}
