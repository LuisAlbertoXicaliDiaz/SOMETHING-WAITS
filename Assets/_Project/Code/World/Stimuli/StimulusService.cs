using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Servicio central de estímulos. Solo el host registra estímulos (los clientes no pueden emitir:
    /// las llamadas fuera del host se ignoran). Las acciones de juego lo llaman en el host tras validar.
    /// Las criaturas lo escuchan a través de sus sentidos (Fase 2): reciben el lugar y la intensidad, nunca al autor.
    /// </summary>
    public sealed class StimulusService : MonoBehaviour
    {
        [SerializeField] private StimulusSettings settings;

        private StimulusLog log;

        public static StimulusService Instance { get; private set; }

        /// <summary>Solo host: estímulo registrado.</summary>
        public static event Action<Stimulus> Emitted;

        public StimulusSettings Settings => settings;
        public StimulusLog Log => log;
        /// <summary>Regla de percepción vigente (sustituible; por defecto solo distancia, provisional).</summary>
        public IStimulusAttenuation Attenuation { get; set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            log = new StimulusLog(settings != null ? settings.LogCapacity : 256);
            Attenuation = new LinearDistanceAttenuation(settings != null ? settings.RangePerIntensityPoint : 0.6f);
        }

        private void Start()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnServerStarted += ServerClear;
        }

        private void OnDestroy()
        {
            if (NetworkManager.Singleton != null) NetworkManager.Singleton.OnServerStarted -= ServerClear;
            if (Instance == this) Instance = null;
        }

        private static bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        /// <summary>Intensidad configurada para un tipo de estímulo.</summary>
        public float IntensityOf(StimulusType type) => settings != null ? settings.IntensityOf(type) : 0f;

        /// <summary>
        /// Registra un estímulo con la intensidad configurada. Solo tiene efecto en el host.
        /// <paramref name="sourceClientId"/>: jugador responsable o <see cref="Stimulus.NoSource"/>.
        /// <paramref name="scale"/>: parte de esa intensidad (restos pisados con más o menos cuidado).
        /// </summary>
        public static bool TryEmit(StimulusType type, Vector3 position, ulong sourceClientId = Stimulus.NoSource, float scale = 1f)
        {
            var service = Instance;
            if (service == null || !IsHost) return false;
            var s = service.log.Add(type, service.IntensityOf(type) * scale, position, sourceClientId, Time.timeAsDouble);
            Emitted?.Invoke(s);
            return true;
        }

        /// <summary>Solo host: un ruido que se oye hasta <paramref name="metres"/>, sin importar lo que valga su tipo en la tabla.</summary>
        public static bool TryEmitAudible(StimulusType type, Vector3 position, float metres, ulong sourceClientId = Stimulus.NoSource)
        {
            var service = Instance;
            if (service == null) return false;
            float whole = service.IntensityOf(type), perPoint = service.settings != null ? service.settings.RangePerIntensityPoint : 0.6f;
            return whole > 0f && perPoint > 0f && TryEmit(type, position, sourceClientId, metres / perPoint / whole);
        }

        /// <summary>Solo host: vacía el registro (inicio de partida).</summary>
        public void ServerClear() => log?.Clear();
    }
}
