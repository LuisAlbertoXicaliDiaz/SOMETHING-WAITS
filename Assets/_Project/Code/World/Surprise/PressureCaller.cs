using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Avisador de Criogenia: cada pulsación cambia la luz que hay junto a su válvula.</summary>
    public sealed class PressureCaller : NetworkInteractable
    {
        [SerializeField] private PressureMission mission;
        [SerializeField, Range(0, 2)] private int valve;
        [SerializeField] private Transform button;

        private Vector3 rest;
        private float pressedAt = -9f;
        private ValveSignal seen;
        private (ValveSignal, bool) told = ((ValveSignal)255, false);
        private string prompt;

        public int Valve => valve;
        public override bool IsAvailable => mission != null && mission.IsSpawned && mission.IsActiveMission && !mission.IsComplete;

        protected override void Awake()
        {
            base.Awake();
            if (button != null) rest = button.localPosition;
        }

        public override string GetPrompt()
        {
            if (!IsAvailable) return string.Empty;
            var now = (mission.SignalOf(valve), mission.IsPowered);
            if (prompt != null && now == told) return prompt;
            told = now;
            string room = PressureMission.RoomOf(valve);
            return prompt = !now.IsPowered ? "Sin corriente" : now.Item1 switch
            {
                ValveSignal.More => $"Avisar · {room}: ahora pide más",
                ValveSignal.Less => $"Avisar · {room}: ahora pide menos",
                ValveSignal.Hold => $"Avisar · {room}: ahora pide quieta",
                _ => $"Avisar · {room}",
            };
        }

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            !IsAvailable ? InteractionResult.Busy : mission.IsPowered ? InteractionResult.Ok : InteractionResult.NoPower;

        protected override void ServerInteract(ulong clientId) => mission.ServerSignal(valve);

        private void Update()
        {
            if (button == null || mission == null || !mission.IsSpawned) return;
            var now = mission.SignalOf(valve);
            if (now != seen) (seen, pressedAt) = (now, Time.time);
            float push = Mathf.Clamp01(1f - Mathf.Abs(Time.time - pressedAt - 0.09f) / 0.09f);
            button.localPosition = rest + Vector3.forward * (0.006f * push);
        }
    }
}
