using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>La cápsula: se coge del suelo o de las manos de un compañero. La coloca <see cref="TransferMission"/>; aquí late y suena.</summary>
    public sealed class CapsuleBody : NetworkInteractable
    {
        [SerializeField] private TransferMission mission;
        [SerializeField] private GameObject body;
        [SerializeField] private Transform heart;
        [SerializeField] private Light glow;
        [SerializeField] private AudioSource heartSource;

        private const float Small = 0.92f, Big = 0.98f; // a tamaño 1 asoma por el vidrio
        private float phase = 1f;
        private bool outlined;
        private ulong Local => NetworkManager.LocalClientId;

        public override bool IsAvailable => mission != null && mission.IsSpawned && mission.IsActiveMission && mission.IsFree && !mission.IsComplete && mission.HolderId != Local;

        public override string GetPrompt() => !IsAvailable ? string.Empty : mission.State == CapsuleState.Carried ? "Pasarte la cápsula" : "Coger la cápsula";

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (mission == null || !mission.IsActiveMission || !mission.IsFree || mission.IsComplete || mission.HolderId == clientId) return InteractionResult.Busy;
            return mission.CanCarry(clientId) ? InteractionResult.Ok : InteractionResult.NotAllowed;
        }

        protected override void ServerInteract(ulong clientId) => mission.ServerTake(clientId);

        public void Show(bool on)
        {
            if (body != null && body.activeSelf != on) body.SetActive(on);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (outlined) return;
            outlined = true;
            // Solo en el suelo: en brazos taparía la vista a quien la lleva.
            OutlineRequests.Ask(body, () => IsAvailable && mission.State == CapsuleState.Resting);
        }

        public void Place(in Pose at) => transform.SetPositionAndRotation(at.position, at.rotation);
        public void Thump() => SurpriseSounds.Play(audioSource, SurpriseSounds.Drop);

        private void Update()
        {
            if (!IsSpawned || mission == null || !mission.IsActiveMission || heart == null) return;
            phase += Time.deltaTime / mission.BeatInterval;
            if (phase >= 1f)
            {
                phase = Mathf.Repeat(phase, 1f);
                if (mission.IsFree && !mission.IsComplete && heartSource != null)
                {
                    heartSource.maxDistance = mission.BeatRange;
                    SurpriseSounds.Play(heartSource, SurpriseSounds.Heart, 0.6f + 0.2f * mission.Beat);
                }
            }
            // Dos golpes seguidos y una pausa.
            float pulse = Mathf.Max(Bump(phase, 0.10f), 0.7f * Bump(phase, 0.32f));
            heart.localScale = Vector3.one * Mathf.Lerp(Small, Big, pulse);
            if (glow != null) glow.intensity = 0.25f + (0.45f + 0.35f * mission.Beat) * pulse;
        }

        private static float Bump(float t, float at) => Mathf.Clamp01(1f - Mathf.Abs(t - at) / 0.10f);
    }
}
