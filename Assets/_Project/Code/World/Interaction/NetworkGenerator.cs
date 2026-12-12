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
    /// El arranque lo cronometra el host. Opcionalmente necesita un fusible (lo instala Inventario con FuseSocket).
    /// </summary>
    public sealed class NetworkGenerator : NetworkInteractable, IPowerSource
    {
        [SerializeField, Min(0f)] private float startupSeconds = 3f;
        [SerializeField] private AudioSource humSource;
        [Tooltip("Necesita que alguien instale un fusible antes de arrancar (misión del laboratorio).")]
        [SerializeField] private bool requiresFuse;
        [Tooltip("Si es falso, una vez en marcha no se puede apagar (evita dejar a alguien encerrado sin energía).")]
        [SerializeField] private bool canTurnOff = true;
        [SerializeField] private GameObject fuseVisual;

        private readonly NetworkVariable<GeneratorState> state = new(GeneratorState.Off, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> fuseInstalled = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private float runningAt;
        private bool fuseJustInstalled;

        public event Action<bool> PowerChanged;
        public GeneratorState State => state.Value;
        public bool IsPowered => state.Value == GeneratorState.Running;
        public float StartupSeconds => startupSeconds;
        public bool HasFuse => !requiresFuse || fuseInstalled.Value;

        public override void OnNetworkSpawn()
        {
            state.OnValueChanged += OnStateChanged;
            fuseInstalled.OnValueChanged += OnFuseChanged;
            ApplyFuse();
            ApplyHum();
            PowerChanged?.Invoke(IsPowered);
        }

        public override void OnNetworkDespawn()
        {
            state.OnValueChanged -= OnStateChanged;
            fuseInstalled.OnValueChanged -= OnFuseChanged;
        }

        private void OnFuseChanged(bool previous, bool current)
        {
            PlaySound(ProceduralSounds.Thunk);
            ApplyFuse();
        }

        private void ApplyFuse()
        {
            if (fuseVisual != null) fuseVisual.SetActive(fuseInstalled.Value);
        }

        /// <summary>Solo host: instala el fusible. La misma interacción no arranca el generador.</summary>
        public void ServerInstallFuse()
        {
            if (!IsServer || fuseInstalled.Value) return;
            fuseInstalled.Value = true;
            fuseJustInstalled = true;
        }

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
            GeneratorState.Off => HasFuse ? "Arrancar generador" : "Colocar fusible",
            GeneratorState.Starting => "Arrancando...",
            _ => canTurnOff ? "Apagar generador" : "Generador en marcha",
        };

        protected override InteractionResult ServerCanInteract(ulong clientId) =>
            !HasFuse ? InteractionResult.MissingFuse
            : state.Value == GeneratorState.Starting || (state.Value == GeneratorState.Running && !canTurnOff) ? InteractionResult.Busy
            : InteractionResult.Ok;

        protected override void ServerInteract(ulong clientId)
        {
            if (fuseJustInstalled)
            {
                fuseJustInstalled = false;
                return;
            }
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
