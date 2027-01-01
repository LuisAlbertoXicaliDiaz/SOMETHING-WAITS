using SomethingWaits.Net;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Linterna del jugador. Solo funciona si lleva el objeto "Linterna" en el inventario.
    /// El host decide si está encendida, cuánta batería queda y el cambio de batería (3 s);
    /// cada equipo solo dibuja la luz a partir de ese estado (ADR-0009, propuesta).
    /// El propietario pide encender/apagar con F, y solo con F.
    /// </summary>
    public sealed class PlayerFlashlight : NetworkBehaviour, IRechargeable, IHandEquipment, IRemembered
    {
        private const float ChargeSyncInterval = 0.25f;

        [SerializeField] private FlashlightSettings settings;
        [SerializeField] private Light beam;
        [SerializeField] private AudioSource audioSource;

        private readonly NetworkVariable<bool> isOn = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> charge = new(1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> equipped = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<float> rechargeRemaining = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private FlashlightModel model;
        private float syncTimer;
        private float lastToggleTime = float.NegativeInfinity;
        private float pendingRecharge;
        private float flickerSeed;
        private float nearFactor = -1f;

        public FlashlightSettings Settings => settings;
        public bool IsOn => isOn.Value;
        public bool IsEquipped => equipped.Value;
        public bool IsRecharging => rechargeRemaining.Value > 0f;
        public float RechargeRemaining => rechargeRemaining.Value;
        public float Charge01 => IsServer && model != null ? model.Charge : charge.Value;
        public bool IsLow => Charge01 < settings.LowThreshold;
        public bool IsCritical => Charge01 < settings.CriticalThreshold;
        public Light Beam => beam;
        /// <summary>Potencia visible 0–1 según la batería (incluye atenuación y parpadeo).</summary>
        public float Power01 { get; private set; } = 1f;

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
                rechargeRemaining.Value = 0f;
            }
            ApplyShadowQuality();
            EffectsQuality.Changed += ApplyShadowQuality;
            isOn.OnValueChanged += OnToggled;
            ApplyLight();
        }

        public override void OnNetworkDespawn()
        {
            isOn.OnValueChanged -= OnToggled;
            EffectsQuality.Changed -= ApplyShadowQuality;
        }

        /// <summary>
        /// Todas con sombras para que la luz no atraviese paredes. Las ajenas, duras (más baratas);
        /// la propia, blanda salvo con efectos bajos.
        /// </summary>
        private void ApplyShadowQuality()
        {
            if (beam != null) beam.shadows = IsOwner && EffectsQuality.Level >= 1 ? LightShadows.Soft : LightShadows.Hard;
        }

        private void OnToggled(bool previous, bool current)
        {
            if (audioSource != null) audioSource.PlayOneShot(ProceduralSounds.Click, 0.7f);
            ApplyLight();
        }

        private void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner && Cursor.lockState == CursorLockMode.Locked && !ControlInput.GameplayBlocked && ControlInput.Pressed("Flashlight")) RequestToggle();

            if (IsServer) ServerTick(Time.deltaTime);
            ApplyLight();
        }

        private void ServerTick(float dt)
        {
            if (rechargeRemaining.Value > 0f)
            {
                float left = Mathf.Max(0f, rechargeRemaining.Value - dt);
                if (left <= 0f)
                {
                    model.Recharge(pendingRecharge);
                    pendingRecharge = 0f;
                    charge.Value = model.Charge;
                }
                rechargeRemaining.Value = left;
            }

            if (isOn.Value && HandsFull) isOn.Value = false;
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
            bool on = (isOn.Value || equipped.Value && IntroCamera.TorchesLit) && Charge01 > 0f;
            beam.enabled = on;
            if (!on)
            {
                nearFactor = -1f; // al encender se adapta al instante
                return;
            }

            float factor = FlashlightModel.IntensityFactor(Charge01, settings.LowThreshold, settings.DimmedIntensityFactor);
            if (IsCritical)
            {
                if (AccessibilityPreferences.ReduceFlicker)
                {
                    // Oscilación lenta para seguir avisando de batería crítica sin destellos rápidos.
                    factor *= Mathf.Lerp(0.38f, 0.88f, 0.5f + 0.5f * Mathf.Sin(Time.time * 2.1f + flickerSeed));
                }
                else
                {
                    // Parpadeo local (solo presentación): caídas breves e irregulares.
                    float n = Mathf.PerlinNoise(Time.time * 9f, flickerSeed);
                    if (n < 0.32f) factor *= 0.15f;
                }
            }
            factor *= Dread.TorchFactor(beam.transform.position, flickerSeed);
            Power01 = factor;
            beam.intensity = settings.Intensity * factor * NearFactor();
        }

        /// <summary>
        /// La luz cae con el cuadrado de la distancia: con potencia para ver lejos, lo cercano se quemaría.
        /// Se reduce al apuntar de cerca, como hace el ojo al adaptarse. No afecta a la batería ni al cono lógico.
        /// </summary>
        private float NearFactor()
        {
            float distance = settings.FullPowerDistance;
            var t = beam.transform;
            if (Physics.Raycast(t.position, t.forward, out var hit, distance, ~0, QueryTriggerInteraction.Ignore)) distance = hit.distance;
            float target = Mathf.Max(0.06f, Mathf.Min(Mathf.Pow(Mathf.Clamp01(distance / settings.FullPowerDistance), 1.5f), BodyFactor()));
            nearFactor = nearFactor < 0f ? target : Mathf.Lerp(nearFactor, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            return nearFactor;
        }

        private const float BodyLight = 5f, BodyRadius = 0.2f, ArmReach = 0.35f, NearBody = 1.3f, FarBody = 3f; // lo más que recibe un cuerpo cercano; más, y sale blanco

        /// <summary>
        /// Un compañero al lado, fuera del centro del haz, no lo ve el rayo de arriba: recibía la potencia de alumbrar lejos y salía quemado
        /// (usuario, 2026-12-31). Cuenta lo cerca que está y lo que le llega del cono.
        /// </summary>
        private float BodyFactor()
        {
            var t = beam.transform;
            float least = 1f, inner = Mathf.Cos(settings.InnerSpotAngle * 0.5f * Mathf.Deg2Rad), outer = Mathf.Cos(settings.SpotAngle * 0.5f * Mathf.Deg2Rad);
            foreach (var mate in PlayerAppearance.All)
            {
                if (mate == null || mate.gameObject == gameObject) continue;
                for (float up = 0.6f; up < 1.7f; up += 0.45f)
                {
                    Vector3 to = mate.transform.position + Vector3.up * up - t.position;
                    // Lo primero que alcanza el haz es el brazo o el costado de ese lado, no el centro del cuerpo.
                    Vector3 axis = t.forward * Mathf.Max(0f, Vector3.Dot(to, t.forward));
                    to = Vector3.MoveTowards(to, axis, ArmReach);
                    float far = to.magnitude;
                    if (far > FarBody || far < 0.05f) continue;
                    float cone = Mathf.Clamp01((Vector3.Dot(t.forward, to / far) - outer) / (inner - outer));
                    if (cone <= 0f) continue;
                    float skin = Mathf.Max(0.2f, far - BodyRadius), factor = BodyLight * skin * skin / (settings.Intensity * cone * cone);
                    factor = Mathf.Lerp(factor, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(NearBody, FarBody, far))); // con alguien delante a unos metros se sigue viendo el fondo
                    // Al otro lado de una pared no le llega.
                    if (factor < least && !(Physics.Raycast(t.position, to / far, out var hit, far - 0.4f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<PlayerAppearance>() == null)) least = factor;
                }
            }
            return least;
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
            var result = ServerUse();
            if (EquipmentText.Describe(result) != null) FeedbackRpc(result, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void FeedbackRpc(EquipmentUseResult result, RpcParams rpcParams) => PlayerFeedback.ShowLocal(EquipmentText.Describe(result));

        /// <summary>Solo host: encender/apagar con todas las comprobaciones.</summary>
        public EquipmentUseResult ServerUse()
        {
            if (!IsServer) return EquipmentUseResult.Busy;
            if (!equipped.Value) return EquipmentUseResult.NotEquipped;
            if (IsRecharging || HandsFull) return EquipmentUseResult.Busy;
            if (Time.time - lastToggleTime < settings.ToggleCooldownSeconds) return EquipmentUseResult.Ok; // pulsación repetida: se ignora
            if (!isOn.Value && model.IsEmpty) return EquipmentUseResult.Empty;
            lastToggleTime = Time.time;
            isOn.Value = !isOn.Value;
            return EquipmentUseResult.Ok;
        }

        /// <summary>Solo host: fija la carga (pruebas, misiones).</summary>
        public void ServerSetCharge(float value)
        {
            if (!IsServer) return;
            model.SetCharge(value);
            charge.Value = model.Charge;
        }

        // ---------------- Volver tras un corte (T-21) ----------------

        private struct Memory { public float Charge; }

        /// <summary>Con un cambio de batería a medias, la nueva cuenta: ya la había gastado.</summary>
        void IRemembered.ServerRemember(PlayerRecord record) =>
            record.Put(new Memory { Charge = Mathf.Clamp01(model.Charge + (IsRecharging ? pendingRecharge : 0f)) });

        /// <summary>Vuelve apagada.</summary>
        void IRemembered.ServerRestore(PlayerRecord record)
        {
            if (record.TryGet(out Memory was)) ServerSetCharge(was.Charge);
        }

        // ---------------- IHandEquipment ----------------

        public void ServerSetEquipped(bool value)
        {
            if (!IsServer || equipped.Value == value) return;
            equipped.Value = value;
            if (value) return;
            // Sin el objeto: se apaga y se cancela un cambio de batería en curso (la batería ya se gastó).
            isOn.Value = false;
            rechargeRemaining.Value = 0f;
            pendingRecharge = 0f;
        }

        // ---------------- IRechargeable ----------------

        /// <summary>Lleva la cápsula de «El traslado»: la linterna va guardada.</summary>
        private bool HandsFull => IsSpawned && TransferMission.IsCarrying(OwnerClientId);

        public bool ServerCanRecharge => IsServer && equipped.Value && !HandsFull && !IsRecharging && model.Charge < 0.99f;

        public bool ServerBeginRecharge(float amount01)
        {
            if (!ServerCanRecharge) return false;
            isOn.Value = false; // se apaga para cambiar la batería
            pendingRecharge = amount01;
            rechargeRemaining.Value = Mathf.Max(0.01f, settings.RechargeSeconds);
            return true;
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
