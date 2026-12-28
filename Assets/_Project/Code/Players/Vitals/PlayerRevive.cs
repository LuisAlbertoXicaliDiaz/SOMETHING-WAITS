using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Permite usar a un compañero derribado para reanimarlo. Hay que quedarse a su lado hasta terminar.</summary>
    [RequireComponent(typeof(PlayerVitals))]
    public sealed class PlayerRevive : NetworkInteractable
    {
        [Tooltip("Zona de detección (trigger): solo activa mientras está derribado.")]
        [SerializeField] private Collider zone;

        private AudioSource cloth;
        private bool sounded;
        private PlayerVitals vitals;
        private PlayerIdentity identity;

        protected override void Awake()
        {
            base.Awake();
            vitals = GetComponent<PlayerVitals>();
            identity = GetComponent<PlayerIdentity>();
            zone.enabled = false;
        }

        private void Update()
        {
            bool active = IsSpawned && vitals.Life == LifeState.Downed;
            if (zone.enabled != active) zone.enabled = active;
            Sound(active && vitals.IsBeingRevived && !vitals.WillRecover);
        }

        /// <summary>Tela y presión mientras lo atienden; una bocanada al levantarse. Lo oyen quienes están cerca.</summary>
        private void Sound(bool helping)
        {
            if (helping == sounded) return;
            sounded = helping;
            if (cloth == null)
            {
                cloth = gameObject.AddComponent<AudioSource>();
                cloth.playOnAwake = false;
                cloth.spatialBlend = 1f;
                cloth.rolloffMode = AudioRolloffMode.Linear;
                cloth.minDistance = 1f;
                cloth.maxDistance = 9f;
                cloth.loop = true;
                cloth.clip = ProceduralSounds.Bandage;
                cloth.volume = 0.5f;
            }
            if (helping)
            {
                cloth.Play();
                return;
            }
            cloth.Stop();
            if (IsSpawned && !vitals.IsDowned) cloth.PlayOneShot(ProceduralSounds.Gasp, 0.8f);
        }

        public PlayerVitals Vitals => vitals;
        public override bool IsAvailable => vitals.Life == LifeState.Downed;

        public override string GetPrompt() => vitals.IsBeingRevived ? "Reanimando... no te muevas" : $"Reanimar a {identity.DisplayName} ({vitals.BleedLeft:0} s)";

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (vitals.Life != LifeState.Downed || clientId == OwnerClientId) return InteractionResult.NotAllowed;
            return vitals.IsBeingRevived ? InteractionResult.Busy : InteractionResult.Ok;
        }

        protected override void ServerInteract(ulong clientId) => vitals.ServerBeginRevive(clientId);
    }
}
