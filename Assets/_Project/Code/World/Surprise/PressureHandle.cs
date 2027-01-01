using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Medio volante de una válvula: un lado abre y el otro cierra. Sin volante, cualquiera de los dos sirve para ponerlo.</summary>
    public sealed class PressureHandle : NetworkInteractable, ILockPromptProvider
    {
        [SerializeField] private PressureMission mission;
        [SerializeField, Range(0, 2)] private int valve;
        [Tooltip("Marcado, abre; sin marcar, cierra.")]
        [SerializeField] private bool opens;

        private static readonly string[] Open = Texts("Abrir la válvula"), Close = Texts("Cerrar la válvula");
        private static string[] Texts(string what)
        {
            var all = new string[PressureModel.MaxPosition + 1];
            for (int i = 0; i < all.Length; i++) all[i] = $"{what} · {i} de {PressureModel.MaxPosition}";
            return all;
        }

        public int Valve => valve;
        public bool Opens => opens;
        public override bool IsAvailable => mission != null && mission.IsSpawned && mission.IsActiveMission && !mission.IsComplete;

        public override string GetPrompt()
        {
            if (!IsAvailable) return string.Empty;
            if (!mission.HasWheel(valve)) return mission.WheelsInHand > 0 ? "Colocar el volante" : "Le falta el volante";
            if (!mission.IsPowered) return "Sin presión: no hay corriente";
            return (opens ? Open : Close)[Mathf.Clamp(mission.PositionOf(valve), 0, PressureModel.MaxPosition)];
        }

        public string GetLockedPrompt() =>
            !mission.HasWheel(valve) ? "Le falta el volante" : opens ? "Ya está abierta del todo" : "Ya está cerrada";
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => GetLockedPrompt();

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (!IsAvailable) return InteractionResult.Busy;
            if (!mission.HasWheel(valve)) return mission.WheelsInHand > 0 ? InteractionResult.Ok : InteractionResult.Locked;
            if (!mission.IsPowered) return InteractionResult.NoPower;
            return mission.PositionOf(valve) == (opens ? PressureModel.MaxPosition : 0) ? InteractionResult.Locked : InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId)
        {
            if (!mission.HasWheel(valve)) mission.ServerMountWheel(valve, clientId);
            else mission.ServerTurn(valve, opens ? 1 : -1, clientId);
        }
    }
}
