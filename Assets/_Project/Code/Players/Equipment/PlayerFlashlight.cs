using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.Players
{
    public enum FlashlightFeedback : byte
    {
        Empty = 1,
    }

    /// <summary>
    /// Linterna del jugador. El host decide si está encendida y cuánta batería queda (lo que cuenta
    /// para el juego); cada equipo solo dibuja la luz a partir de ese estado (ADR-0009, propuesta).
    /// El propietario pide encender/apagar con F.
    /// </summary>
    public sealed class PlayerFlashlight : NetworkBehaviour, IRechargeable
    {
        private const float ChargeSyncInterval = 0.25f;

        [SerializeField] private FlashlightSettings settings;
        [SerializeField] private Light beam;
        [SerializeField] private AudioSource audioSource;

        private readonly NetworkVariable<bool> isOn = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> charge = new(1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private FlashlightModel model;
        private float syncTimer;
        private float lastToggleTime = float.NegativeInfinity;
        private float flickerSeed;

        public FlashlightSettings Settings => settings;
        public bool IsOn => isOn.Value;
        public float Charge01 => IsServer && model != null ? model.Charge : charge.Value;
        public bool IsLow => Charge01 < settings.LowThreshold;
        public bool IsCritical => Charge01 < settings.CriticalThreshold;
        public Light Beam => beam;

        private void Awake()
        {
            model = new FlashlightModel(settings.DurationSeconds);
            flickerSeed = Random.value * 100f;
            if (beam != null)
            {
                beam.type = LightType.Spot;
                beam.range = settings.Range;
                beam.spotAngle = settings.SpotAngle;
                beam.innerSpotAngle = settings.InnerSpotAngle;
                beam.color = settings.Color;
                beam.enabled = false;
            }
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                model.SetCharge(1f);
                charge.Value = 1f;
                isOn.Value = false;
            }
            // Sombras solo en la linterna propia (coste de render con varios jugadores).
            if (beam != null) beam.shadows = IsOwner ? LightShadows.Soft : LightShadows.None;
            isOn.OnValueChanged += OnToggled;
            ApplyLight();
        }

        public override void OnNetworkDespawn() => isOn.OnValueChanged -= OnToggled;

        private void OnToggled(bool previous, bool current)
        {
            if (audioSource != null) audioSource.PlayOneShot(ProceduralSounds.Click, 0.7f);
            ApplyLight();
        }

        private void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner && Cursor.lockState == CursorLockMode.Locked)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.fKey.wasPressedThisFrame) RequestToggle();
            }

            if (IsServer) ServerTick(Time.deltaTime);
            ApplyLight();
        }

        private void ServerTick(float dt)
        {
            model.Tick(dt, isOn.Value);
            if (isOn.Value && model.IsEmpty) isOn.Value = false;

            syncTimer += dt;
            bool crossedEmpty = model.IsEmpty != (charge.Value <= 0f);
            if (crossedEmpty || (syncTimer >= ChargeSyncInterval && !Mathf.Approximately(charge.Value, model.Charge)))
            {
                charge.Value = model.Charge;
                syncTimer = 0f;
            }
        }

        private void ApplyLight()
        {
            if (beam == null) return;
            bool on = isOn.Value && Charge01 > 0f;
            beam.enabled = on;
            if (!on) return;

            float factor = FlashlightModel.IntensityFactor(Charge01, settings.LowThreshold, settings.DimmedIntensityFactor);
            if (IsCritical)
            {
                // Parpadeo local (solo presentación): caídas breves e irregulares.
                float n = Mathf.PerlinNoise(Time.time * 9f, flickerSeed);
                if (n < 0.32f) factor *= 0.15f;
            }
            beam.intensity = settings.Intensity * factor;
        }

        // ---------------- Solicitudes ----------------

        /// <summary>Pide al host encender o apagar. No cambia nada localmente.</summary>
        public void RequestToggle()
        {
            if (IsSpawned) ToggleRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ToggleRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
            if (!ServerToggle()) FeedbackRpc(FlashlightFeedback.Empty, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void FeedbackRpc(FlashlightFeedback feedback, RpcParams rpcParams)
        {
            if (feedback == FlashlightFeedback.Empty) PlayerFeedback.ShowLocal("Sin batería: pulsa R para cambiarla");
        }

        /// <summary>Solo host. Devuelve false si se intentó encender sin batería.</summary>
        public bool ServerToggle()
        {
            if (!IsServer) return false;
            if (Time.time - lastToggleTime < settings.ToggleCooldownSeconds) return true;
            if (!isOn.Value && model.IsEmpty) return false;
            lastToggleTime = Time.time;
            isOn.Value = !isOn.Value;
            return true;
        }

        /// <summary>Solo host: fija la carga (pruebas, misiones).</summary>
        public void ServerSetCharge(float value)
        {
            if (!IsServer) return;
            model.SetCharge(value);
            charge.Value = model.Charge;
        }

        // ---------------- IRechargeable ----------------

        public bool ServerCanRecharge => IsServer && model.Charge < 0.99f;

        public void ServerRecharge(float amount01)
        {
            if (!IsServer) return;
            model.Recharge(amount01);
            charge.Value = model.Charge;
        }

        // ---------------- Luz lógica ----------------

        /// <summary>
        /// Cono de luz lógico, igual en todos los equipos (origen, dirección, alcance, ángulo).
        /// Lo consultará el futuro LightService (ADR-0009, propuesta) para las criaturas.
        /// </summary>
        public bool TryGetLightCone(out Vector3 origin, out Vector3 direction, out float range, out float angle)
        {
            origin = beam != null ? beam.transform.position : transform.position;
            direction = beam != null ? beam.transform.forward : transform.forward;
            range = settings.Range;
            angle = settings.SpotAngle;
            return isOn.Value && Charge01 > 0f;
        }
    }
}
