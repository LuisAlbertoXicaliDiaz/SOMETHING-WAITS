using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Superficie que se puede golpear (panel metálico, tubería). Produce un estímulo de
    /// "Golpear estructura" en el host. Sirve para probar el sistema de estímulos.
    /// </summary>
    public sealed class NetworkNoiseMaker : NetworkInteractable
    {
        [SerializeField] private string prompt = "Golpear panel";
        [SerializeField] private StimulusType stimulus = StimulusType.StructureHit;

        public StimulusType Stimulus => stimulus;

        public override string GetPrompt() => prompt;

        protected override void ServerInteract(ulong clientId)
        {
            StimulusService.TryEmit(stimulus, transform.position, clientId);
            PlayHitRpc();
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.Everyone)]
        private void PlayHitRpc() => PlaySound(ProceduralSounds.Thunk, 1f);
    }
}
