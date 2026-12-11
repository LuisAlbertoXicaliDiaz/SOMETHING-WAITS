using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    public enum GeneratorState : byte
    {
        Off = 0,
        Starting = 1,
        Running = 2,
    }

    /// <summary>
    /// Generador: apagado → arrancando (unos segundos) → en marcha. Da energía solo en marcha.
    /// El arranque lo cronometra el host. El combustible llegará con el inventario/misión.
    /// </summary>
    public sealed class NetworkGenerator : NetworkInteractable, IPowerSource
    {
        [SerializeField, Min(0f)] private float startupSeconds = 3f;
        [SerializeField] private AudioSource humSource;

        private readonly NetworkVariable<GeneratorState> state = new(GeneratorState.Off, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private float runningAt;

        public event Action<bool> PowerChanged;
        public GeneratorState State => state.Value;
        public bool IsPowered => state.Value == GeneratorState.Running;
        public float StartupSeconds => startupSeconds;

        public override void OnNetworkSpawn()
        {
            state.OnValueChanged += OnStateChanged;
            ApplyHum();
            PowerChanged?.Invoke(IsPowered);
        }

        public override void OnNetworkDespawn() => state.OnValueChanged -= OnStateChanged;

        private void OnStateChanged(GeneratorState previous, GeneratorState current)
        {
            if (current == GeneratorState.Starting) PlaySound(ProceduralSounds.GeneratorStart);
            else if (current == GeneratorState.Off) PlaySound(ProceduralSounds.Thunk);
            ApplyHum();
            if ((previous == GeneratorState.Running) != (current == GeneratorState.Running)) PowerChanged?.Invoke(IsPowered);
        }

        private void ApplyHum()
        {
            if (humSource == null) return;
            if (state.Value == GeneratorState.Running)
            {
                if (humSource.clip == null) humSource.clip = ProceduralSounds.GeneratorHum;
                humSource.loop = true;
                if (!humSource.isPlaying) humSource.Play();
            }
            else if (humSource.isPlaying) humSource.Stop();
        }

        private void Update()
        {
            if (IsServer && state.Value == GeneratorState.Starting && Time.time >= runningAt)
                state.Value = GeneratorState.Running;
        }

        public override string GetPrompt() => state.Value switch
        {
            GeneratorState.Off => "Arrancar generador",
            GeneratorState.Starting => "Arrancando...",
            _ => "Apagar generador",
        };

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            state.Value == GeneratorState.Starting ? InteractionResult.Busy : InteractionResult.Ok;

        protected override void ServerInteract(ulong clientId)
        {
            if (state.Value == GeneratorState.Off)
            {
                runningAt = Time.time + startupSeconds;
                state.Value = startupSeconds <= 0f ? GeneratorState.Running : GeneratorState.Starting;
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, clientId);
            }
            else
            {
                state.Value = GeneratorState.Off;
            }
        }
    }
}
