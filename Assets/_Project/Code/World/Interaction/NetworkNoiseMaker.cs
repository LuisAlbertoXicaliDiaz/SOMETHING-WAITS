using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Superficie metálica que se puede golpear como señuelo sonoro (C-05): el host valida y emite un estímulo
    /// físico <see cref="StimulusType.StructureHit"/> perceptible por sensores de criaturas cercanas, y replica
    /// a todos los jugadores el estruendo metálico y la vibración de la chapa.
    /// </summary>
    public sealed class NetworkNoiseMaker : NetworkInteractable
    {
        private const float VibrateSeconds = 0.45f;

        [SerializeField] private string prompt = "Golpear panel";
        [SerializeField] private StimulusType stimulus = StimulusType.StructureHit;

        private Transform visualPlate;
        private Vector3 plateRestLocalPos;
        private Quaternion plateRestLocalRot;
        private float vibrateRemaining;

        public StimulusType Stimulus => stimulus;
        public int HitCount { get; private set; }
        public bool IsVibrating => vibrateRemaining > 0f;

        protected override void Awake()
        {
            base.Awake();
            var plate = transform.Find("Plate");
            if (plate == null && transform.childCount > 0) plate = transform.GetChild(0);
            visualPlate = plate;
            if (visualPlate != null)
            {
                plateRestLocalPos = visualPlate.localPosition;
                plateRestLocalRot = visualPlate.localRotation;
            }
        }

        public override string GetPrompt() => prompt;

        protected override void ServerInteract(ulong clientId)
        {
            StimulusService.TryEmit(stimulus, transform.position, clientId);
            PlayHitRpc();
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.Everyone)]
        private void PlayHitRpc()
        {
            HitCount++;
            vibrateRemaining = VibrateSeconds;
            if (audioSource != null)
            {
                audioSource.pitch = Random.Range(0.95f, 1.05f);
                audioSource.maxDistance = Mathf.Max(audioSource.maxDistance, 28f);
            }
            PlaySound(ProceduralSounds.MetalPanelHit, 1f);
        }

        private void Update()
        {
            if (vibrateRemaining <= 0f || visualPlate == null) return;
            vibrateRemaining = Mathf.Max(0f, vibrateRemaining - Time.deltaTime);
            if (vibrateRemaining <= 0f)
            {
                visualPlate.localPosition = plateRestLocalPos;
                visualPlate.localRotation = plateRestLocalRot;
                return;
            }
            float t = 1f - vibrateRemaining / VibrateSeconds;
            float env = Mathf.Exp(-t * 7.5f);
            float dent = Mathf.Sin(t * 62f) * 0.016f * env;
            float wobble = Mathf.Sin(t * 88f) * 2.4f * env;
            visualPlate.localPosition = plateRestLocalPos + new Vector3(0f, 0f, dent);
            visualPlate.localRotation = plateRestLocalRot * Quaternion.Euler(wobble, wobble * 0.6f, 0f);
        }
    }
}
