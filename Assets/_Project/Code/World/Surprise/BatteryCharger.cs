using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cargador de la garita: carga la batería de la camioneta cuando ha vuelto la luz.
    /// Zumba mientras carga (atrae criaturas) y avisa cuando está lista.
    /// </summary>
    public sealed class BatteryCharger : NetworkInteractable, ILockPromptProvider
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color OffColor = new(0.06f, 0.06f, 0.07f, 1f);
        private static readonly Color ChargingColor = new(2.4f, 0.18f, 0.12f, 1f);
        private static readonly Color ReadyColor = new(0.25f, 2.8f, 0.72f, 1f);

        [SerializeField] private TruckRepair repair;
        [SerializeField] private GameObject batteryVisual;
        [SerializeField] private GameObject looseClamps;
        [SerializeField] private GameObject attachedClamps;
        [SerializeField] private Transform needle;
        [SerializeField] private Renderer indicator;
        [SerializeField] private Light statusLight;
        [SerializeField] private AudioSource humSource;

        private MaterialPropertyBlock block;
        private float nextNoise;
        private bool announcedReady;

        public override bool IsAvailable =>
            repair != null && repair.IsActiveMission && repair.ChargeState != TruckChargeState.Charged && !repair.IsMounted(MissionPieceId.Battery);

        public override string GetPrompt()
        {
            if (repair == null) return string.Empty;
            return repair.ChargeState switch
            {
                TruckChargeState.Charging => repair.ChargeProgress >= 1f ? "Coger la batería cargada" : "Cargando",
                TruckChargeState.None when !repair.Has(MissionPieceId.Battery) => "Hace falta una batería",
                TruckChargeState.None when !repair.IsPowered => "Sin corriente",
                TruckChargeState.None => "Poner la batería a cargar",
                _ => string.Empty,
            };
        }

        public string GetLockedPrompt() => "Hace falta una batería";
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => GetLockedPrompt();

        protected override InteractionResult ServerCanInteract(ulong clientId)
        {
            if (repair == null || !repair.IsActiveMission || repair.ChargeState == TruckChargeState.Charged) return InteractionResult.Busy;
            if (repair.ChargeState == TruckChargeState.None)
            {
                if (!repair.Has(MissionPieceId.Battery)) return InteractionResult.Locked;
                if (!repair.IsPowered) return InteractionResult.NoPower;
                return InteractionResult.Ok;
            }
            return repair.ChargeProgress >= 1f ? InteractionResult.Ok : InteractionResult.Busy;
        }

        protected override void ServerInteract(ulong clientId)
        {
            if (repair.ChargeState == TruckChargeState.None)
            {
                if (!repair.ServerBeginCharge()) return;
                announcedReady = false;
                nextNoise = Time.time + repair.ChargerNoiseInterval;
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, clientId, repair.ChargerNoiseScale);
                ClampsRpc();
            }
            else if (repair.ChargeState == TruckChargeState.Charging && repair.ChargeProgress >= 1f)
            {
                if (!repair.ServerTakeCharged()) return;
                TakenRpc();
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ClampsRpc()
        {
            PlaySound(SoundFiles.Get("cargador_pinzas"));
            SoundSubtitles.ReportSpatial("Pinzas del cargador", transform.position, audioSource != null ? audioSource.maxDistance : 14f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void TakenRpc()
        {
            PlaySound(SoundFiles.Get("pieza_coger"));
            PlayerFeedback.ShowInfo("Batería cargada", NoticeTopic.Errand);
        }

        private void Update()
        {
            if (!IsSpawned || repair == null) return;
            var state = repair.ChargeState;
            float progress = state == TruckChargeState.Charging ? repair.ChargeProgress : 0f;
            bool onCharger = state == TruckChargeState.Charging;
            bool charging = onCharger && progress < 1f;
            bool ready = onCharger && progress >= 1f;

            if (ready && !announcedReady)
            {
                announcedReady = true;
                PlaySound(SoundFiles.Get("cargador_listo"));
                SoundSubtitles.ReportSpatial("Cargador listo", transform.position, audioSource != null ? audioSource.maxDistance : 16f);
            }
            else if (!onCharger) announcedReady = false;

            if (IsServer && charging && Time.time >= nextNoise)
            {
                nextNoise = Time.time + repair.ChargerNoiseInterval;
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, Stimulus.NoSource, repair.ChargerNoiseScale);
            }

            if (batteryVisual != null && batteryVisual.activeSelf != onCharger) batteryVisual.SetActive(onCharger);
            if (attachedClamps != null && attachedClamps.activeSelf != onCharger) attachedClamps.SetActive(onCharger);
            if (looseClamps != null && looseClamps.activeSelf == onCharger) looseClamps.SetActive(!onCharger);
            if (needle != null) needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(50f, -40f, progress));

            if (indicator != null)
            {
                block ??= new MaterialPropertyBlock();
                var color = charging ? ChargingColor : ready ? ReadyColor : OffColor;
                indicator.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                block.SetColor(EmissionColorId, color);
                indicator.SetPropertyBlock(block);
            }
            if (statusLight != null)
            {
                statusLight.enabled = charging || ready;
                if (statusLight.enabled) statusLight.color = charging ? new Color(1f, 0.2f, 0.14f) : new Color(0.25f, 1f, 0.45f);
            }
            if (humSource != null)
            {
                if (charging)
                {
                    if (humSource.clip == null) humSource.clip = SoundFiles.Get("cargador_zumbido");
                    humSource.loop = true;
                    if (humSource.clip != null && !humSource.isPlaying) humSource.Play();
                }
                else if (humSource.isPlaying) humSource.Stop();
            }
        }
    }
}
