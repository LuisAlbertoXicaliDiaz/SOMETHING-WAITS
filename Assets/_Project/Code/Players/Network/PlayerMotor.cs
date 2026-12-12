using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Movimiento en primera persona: caminar, correr, agacharse y resistencia.
    /// Autoridad: el PROPIETARIO mueve su personaje (NetworkTransform en modo Owner) y el host
    /// valida la velocidad con <see cref="ServerMovementGuard"/>. Ver Docs/TECHNICAL_DESIGN.md §4.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(NetworkTransform))]
    public sealed class PlayerMotor : NetworkBehaviour, IStealthMovement
    {
        [SerializeField] private MovementSettings settings;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Transform body;

        private CharacterController controller;
        private NetworkTransform networkTransform;
        private StaminaModel stamina;
        private PlayerVitals vitals;
        private PlayerHiding hiding;
        private HidingSpot inside;
        private const float HiddenYaw = 48f, HiddenPitch = 26f;

        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float pitch;
        private float currentHeight;
        private float lowered; // 1 = derribado, ojos a ras de suelo
        private const float DownedEyeHeight = 0.42f;

        // Agachado: lo escribe el propietario, lo leen todos (visual del resto).
        private readonly NetworkVariable<bool> crouching = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Inclinación de la mirada (centésimas de grado): la escribe el propietario, como el movimiento (T-22).
        // Sirve para que los demás vean hacia dónde apunta su cabeza y su linterna.
        private readonly NetworkVariable<short> aimPitch = new NetworkVariable<short>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public MovementSettings Settings => settings;
        /// <summary>Inclinación de la mirada en grados (positivo = hacia abajo), igual en todos los equipos.</summary>
        public float AimPitch => IsOwner ? pitch : aimPitch.Value / 100f;
        public MovementMode Mode { get; private set; }
        public float Stamina01 => stamina?.Value ?? 1f;
        public bool IsExhausted => stamina?.IsExhausted ?? false;
        public bool IsCrouching => crouching.Value;
        /// <summary>IStealthMovement: agachado cuenta como moverse con cuidado.</summary>
        public bool IsSneaking => crouching.Value;
        public float HorizontalSpeed => horizontalVelocity.magnitude;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            networkTransform = GetComponent<NetworkTransform>();
            vitals = GetComponent<PlayerVitals>();
            hiding = GetComponent<PlayerHiding>();
            stamina = new StaminaModel(settings.StaminaRunSeconds, settings.StaminaFullRecoverySeconds, settings.SprintResumeThreshold);
            currentHeight = settings.StandingHeight;
            ApplyHeight(currentHeight);
        }

        public override void OnNetworkSpawn()
        {
            // Solo el propietario simula; los demás reciben la posición por NetworkTransform.
            controller.enabled = IsOwner;
            crouching.OnValueChanged += OnCrouchChanged;
            ApplyHeight(crouching.Value ? settings.CrouchHeight : settings.StandingHeight);
        }

        public override void OnNetworkDespawn()
        {
            crouching.OnValueChanged -= OnCrouchChanged;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            float target = vitals != null && vitals.IsDowned ? 1f : 0f;
            if (!Mathf.Approximately(lowered, target))
            {
                lowered = Mathf.MoveTowards(lowered, target, Time.deltaTime * 2.2f);
                ApplyHeight(currentHeight);
            }
            if (!IsOwner)
            {
                ApplyRemotePitch(Time.deltaTime);
                return;
            }
            UpdateHiding();
            var frame = input != null ? input.Read() : default;
            Simulate(frame, Time.deltaTime);
        }

        /// <summary>
        /// Avanza un paso de simulación con una entrada dada. Público para pruebas automáticas.
        /// Solo tiene efecto en el propietario.
        /// </summary>
        public void Simulate(PlayerInputFrame frame, float deltaTime)
        {
            if (!IsOwner || deltaTime <= 0f) return;

            ApplyLook(frame.Look);
            if (inside != null)
            {
                // Escondido: solo puede mirar por la rendija.
                horizontalVelocity = Vector3.zero;
                stamina.Tick(deltaTime, false);
                Mode = MovementMode.Idle;
                if (!crouching.Value) crouching.Value = true; // respira bajo y no llama la atención
                cameraPivot.position = inside.View.position;
                return;
            }
            if (vitals != null && vitals.IsDowned)
            {
                // Derribado: solo puede arrastrarse.
                frame.Move *= vitals.Settings.CrawlFactor;
                frame.SprintHeld = false;
                frame.CrouchHeld = true;
            }

            bool wantsCrouch = frame.CrouchHeld || (crouching.Value && !CanStandUp());
            if (wantsCrouch != crouching.Value) crouching.Value = wantsCrouch;

            var intent = new MovementIntent
            {
                MoveMagnitude = Mathf.Clamp01(frame.Move.magnitude),
                SprintHeld = frame.SprintHeld,
                CrouchActive = crouching.Value,
            };
            Mode = MovementModel.ResolveMode(intent, stamina.CanSprint);
            stamina.Tick(deltaTime, Mode == MovementMode.Run);

            Vector3 wishDir = transform.right * frame.Move.x + transform.forward * frame.Move.y;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
            Vector3 targetVelocity = wishDir * MovementModel.TargetSpeed(Mode, settings);
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, settings.Acceleration * deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += settings.Gravity * deltaTime;

            UpdateHeight(deltaTime);
            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * deltaTime);
        }

        /// <summary>
        /// Teletransporte del propietario (aparición, corrección del host). Sin interpolación en remotos.
        /// </summary>
        public void TeleportOwner(Vector3 position)
        {
            if (!IsOwner) return;
            controller.enabled = false;
            transform.position = position;
            controller.enabled = inside == null;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            if (networkTransform.IsSpawned) networkTransform.Teleport(position, transform.rotation, transform.localScale);
        }

        private void UpdateHiding()
        {
            var spot = hiding != null ? hiding.Spot : null;
            if (spot == inside) return;
            bool entering = spot != null;
            inside = spot;
            // Al entrar mira hacia fuera; al salir conserva la mirada y recupera la altura de los ojos.
            controller.enabled = !entering;
            if (entering)
            {
                transform.rotation = Quaternion.Euler(0f, spot.View.eulerAngles.y, 0f);
                pitch = 0f;
                cameraPivot.localRotation = Quaternion.identity;
                return;
            }
            cameraPivot.localPosition = new Vector3(0f, cameraPivot.localPosition.y, 0f);
            ApplyHeight(currentHeight);
        }

        /// <summary>Grados por unidad de ratón, con la preferencia de esta persona.</summary>
        public float LookSensitivity => settings.LookSensitivity * PlayerPreferences.LookMultiplier;

        private void ApplyLook(Vector2 look)
        {
            if (look == Vector2.zero) return;
            float sens = LookSensitivity;
            transform.Rotate(0f, look.x * sens, 0f, Space.Self);
            float limit = inside != null ? HiddenPitch : settings.MaxPitch;
            pitch = Mathf.Clamp(pitch - look.y * sens, -limit, limit);
            if (inside != null)
            {
                float front = inside.View.eulerAngles.y;
                float off = Mathf.Clamp(Mathf.DeltaAngle(front, transform.eulerAngles.y), -HiddenYaw, HiddenYaw);
                transform.rotation = Quaternion.Euler(0f, front + off, 0f);
            }
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            if (IsSpawned && IsOwner)
            {
                short q = (short)Mathf.RoundToInt(pitch * 100f);
                if (Mathf.Abs(q - aimPitch.Value) >= 50) aimPitch.Value = q; // cambios de ≥0.5°
            }
        }

        private void ApplyRemotePitch(float deltaTime)
        {
            if (cameraPivot == null) return;
            var target = Quaternion.Euler(aimPitch.Value / 100f, 0f, 0f);
            cameraPivot.localRotation = Quaternion.Slerp(cameraPivot.localRotation, target, 1f - Mathf.Exp(-15f * deltaTime));
        }

        private bool CanStandUp()
        {
            float radius = controller.radius * 0.95f;
            Vector3 bottom = transform.position + Vector3.up * (currentHeight - radius);
            float extra = settings.StandingHeight - currentHeight;
            if (extra <= 0.01f) return true;
            return !Physics.SphereCast(bottom, radius, Vector3.up, out _, extra + 0.05f,
                ~0, QueryTriggerInteraction.Ignore);
        }

        private void UpdateHeight(float deltaTime)
        {
            float target = crouching.Value ? settings.CrouchHeight : settings.StandingHeight;
            float speed = Mathf.Abs(settings.StandingHeight - settings.CrouchHeight) / settings.CrouchTransitionSeconds;
            currentHeight = Mathf.MoveTowards(currentHeight, target, speed * deltaTime);
            ApplyHeight(currentHeight);
        }

        private void OnCrouchChanged(bool previous, bool current)
        {
            // Los remotos ajustan su visual de golpe; el propietario interpola en UpdateHeight.
            if (!IsOwner) ApplyHeight(current ? settings.CrouchHeight : settings.StandingHeight);
        }

        private void ApplyHeight(float height)
        {
            currentHeight = height;
            if (controller != null)
            {
                controller.height = height;
                controller.center = new Vector3(0f, height * 0.5f, 0f);
            }
            if (cameraPivot != null)
            {
                var p = cameraPivot.localPosition;
                cameraPivot.localPosition = new Vector3(p.x, Mathf.Lerp(height - settings.EyeOffsetFromTop, DownedEyeHeight, Mathf.SmoothStep(0f, 1f, lowered)), p.z);
            }
            if (body != null)
            {
                body.localScale = new Vector3(body.localScale.x, height * 0.5f, body.localScale.z);
                body.localPosition = new Vector3(0f, height * 0.5f, 0f);
            }
        }
    }
}
