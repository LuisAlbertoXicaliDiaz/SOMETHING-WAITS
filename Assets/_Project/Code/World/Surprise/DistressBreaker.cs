using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Interruptor de la línea de la antena. Solo se puede tocar cuando ha saltado: entonces chispea y su piloto se enciende.</summary>
    public sealed class DistressBreaker : NetworkInteractable
    {
        [SerializeField] private DistressMission mission;
        [SerializeField, Range(0, 2)] private int index;
        [SerializeField] private Transform lever;
        [SerializeField] private Renderer pilot;
        [SerializeField] private Material pilotOn;
        [SerializeField] private Light pilotLight;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private AudioSource sparkSource;

        private static readonly List<DistressBreaker> All = new();
        private Material pilotOff;
        private bool wasTripped;
        private float nextSpark;

        public int Index => index;
        public bool IsTripped => mission != null && mission.IsSpawned && mission.IsActiveMission && mission.Tripped == index;
        public override bool IsAvailable => IsTripped;
        public override string GetPrompt() => IsTripped ? "Subir el interruptor" : string.Empty;

        public static DistressBreaker At(DistressMission of, int index)
        {
            foreach (var b in All) if (b.mission == of && b.index == index) return b;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        protected override void Awake()
        {
            base.Awake();
            if (pilot != null) pilotOff = pilot.sharedMaterial;
        }

        public override void OnNetworkSpawn() { base.OnNetworkSpawn(); All.Add(this); }
        public override void OnNetworkDespawn() { All.Remove(this); base.OnNetworkDespawn(); }

        protected override InteractionResult ServerCanInteract(ulong clientId) => IsTripped ? InteractionResult.Ok : InteractionResult.Busy;

        protected override void ServerInteract(ulong clientId)
        {
            if (mission.ServerReset(index)) StimulusService.TryEmit(StimulusType.Switch, transform.position, clientId);
        }

        private void Update()
        {
            if (!IsSpawned) return;
            bool now = IsTripped;
            if (now != wasTripped)
            {
                wasTripped = now;
                if (pilot != null) pilot.sharedMaterial = now ? pilotOn : pilotOff;
                if (pilotLight != null) pilotLight.enabled = now;
                SurpriseSounds.Play(audioSource, now ? SurpriseSounds.Trip : SurpriseSounds.Lever);
                if (now) SoundSubtitles.ReportSpatial("Salta un interruptor", transform.position, audioSource != null ? audioSource.maxDistance : 20f);
                SurpriseSounds.Loop(sparkSource, SurpriseSounds.Sparks, now, 0.8f);
                nextSpark = Time.time;
            }
            if (lever != null)
            {
                var to = Quaternion.Euler(now ? -100f : 0f, 0f, 0f);
                if (Quaternion.Angle(lever.localRotation, to) > 0.1f) lever.localRotation = Quaternion.RotateTowards(lever.localRotation, to, 700f * Time.deltaTime);
            }
            if (!now || Time.time < nextSpark) return;
            nextSpark = Time.time + Random.Range(0.35f, 1.3f);
            if (sparks != null) sparks.Emit(Random.Range(6, 16));
        }
    }
}
