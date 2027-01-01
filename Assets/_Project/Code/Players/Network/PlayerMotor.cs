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
    public sealed partial class PlayerMotor : NetworkBehaviour, IStealthMovement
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

        // Meterse en un escondite o salir: el cuerpo y la vista recorren el camino, no saltan.
        private Vector3 glideFrom, glideTo, eyeFrom;
        private float glideClock, glideSeconds, yawFrom, pitchFrom;
        private bool gliding;
        private float bobPhase, bobAmount, strideRoll;

        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private float pitch;
        private float currentHeight;
        private float lowered; // 1 = derribado, ojos a ras de suelo
        private const float DownedEyeHeight = 0.42f;
        private CrouchToggleModel crouchToggle;
        private JumpModel jump;
        private PlayerInteractor interactor;
        private float stepOffset, landing, landingDepth; // la vista se hunde un poco al caer
        private const float LandingSeconds = 0.30f;
        private bool wasExhausted;
        private AudioSource breathAudio;

        // Agachado: lo escribe el propietario, lo leen todos (visual del resto).
        private readonly NetworkVariable<bool> crouching = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Inclinación de la mirada (centésimas de grado): la escribe el propietario, como el movimiento (T-22).
        // Sirve para que los demás vean hacia dónde apunta su cabeza y su linterna.
        private readonly NetworkVariable<short> aimPitch = new NetworkVariable<short>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Saltos dados: lo escribe el propietario al despegar. Los demás animan el salto y el host espera el ruido de la caída.
        private readonly NetworkVariable<byte> leaps = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Cuenta de saltos (da la vuelta en 255). Cambia al despegar.</summary>
        public byte Leaps => leaps.Value;
        /// <summary>En el aire por un salto. Solo lo sabe el propietario.</summary>
        public bool IsJumping => jump.InAir;
        /// <summary>Velocidad vertical (m/s). Solo la sabe el propietario.</summary>
        public float VerticalSpeed => jump.InAir ? verticalVelocity : 0f;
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
            interactor = GetComponent<PlayerInteractor>();
            stepOffset = controller.stepOffset;
            currentHeight = settings.StandingHeight;
            ApplyHeight(currentHeight);
        }

        public override void OnNetworkSpawn()
        {
            // Solo el propietario simula; los demás reciben la posición por NetworkTransform.
            controller.enabled = IsOwner;
            crouchToggle.Clear();
            wasExhausted = false;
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
            // Durante el susto la vista no se mueve: la cara se coloca respecto a los ojos y, si bajaran al suelo, se hundiría con ellos.
            if (vitals != null && vitals.TryGetKnock(out float fell, out float rises, out _)) target = rises > 0.95f && fell > 0.10f ? 1f : 0f;
            UpdateKnock(Time.deltaTime);
            if (!ThreatSense.IsScaring && !Mathf.Approximately(lowered, target))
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
            bool menuOpen = ControlInput.GameplayBlocked || ControlInput.PausePressed || (input != null && !input.InputEnabled);
            if (menuOpen && crouchToggle.IsLatched) crouchToggle.Clear();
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
            var traits = RoleTraits.Of(this);

            if (vitals != null && vitals.IsDead) frame = default; // ya no hay nadie que mover
            if (vitals != null && vitals.IsDarted)
            {
                // Dormido por un dardo: no se mueve ni se levanta, y la vista pesa.
                frame.Move = Vector2.zero;
                frame.SprintHeld = false;
                frame.Look *= 0.25f;
            }
            if (gliding)
            {
                Mode = MovementMode.Idle;
                stamina.Tick(deltaTime, false, 1f, traits.StaminaRecovery);
                Glide(deltaTime);
                return;
            }
            if (ThreatSense.IsScaring) return; // lo tiene encima: ni se mueve, ni mira, ni se agacha hasta que acabe (sí sale del escondite)
            ApplyLook(frame.LookFromStick ? PlayerPreferences.ProcessStickLook(frame.Look, deltaTime) : frame.Look, frame.LookFromStick);
            if (inside != null)
            {
                // Escondido: solo puede mirar por la rendija.
                crouchToggle.Clear();
                horizontalVelocity = Vector3.zero;
                stamina.Tick(deltaTime, false, 1f, traits.StaminaRecovery);
                Mode = MovementMode.Idle;
                if (!crouching.Value) crouching.Value = true; // respira bajo y no llama la atención
                cameraPivot.position = inside.View.position;
                return;
            }
            bool isDowned = vitals != null && vitals.IsDowned;
            if (isDowned)
            {
                // Derribado: solo puede arrastrarse.
                crouchToggle.Clear();
                frame.Move *= vitals.Settings.CrawlFactor;
                frame.SprintHeld = false;
                frame.CrouchHeld = true;
            }

            // Con la cápsula en brazos: despacio, sin correr, saltar ni agacharse.
            bool burdened = !isDowned && TransferMission.IsCarrying(OwnerClientId);
            if (burdened)
            {
                crouchToggle.Clear();
                frame.SprintHeld = frame.CrouchHeld = frame.CrouchPressed = frame.JumpPressed = frame.InteractMayJump = false;
            }

            bool canStand = !crouching.Value || CanStandUp();
            bool wantsJump = frame.JumpPressed || (frame.InteractPressed && frame.InteractMayJump && (interactor == null || interactor.Target == null));
            // Agachado con un toque, saltar levanta: el siguiente ya salta.
            if (wantsJump && !isDowned && crouchToggle.IsLatched && canStand)
            {
                crouchToggle.Clear();
                wantsJump = false;
            }
            bool crouchDesired = isDowned
                ? true
                : crouchToggle.Resolve(
                    PlayerPreferences.CrouchToggle,
                    frame.CrouchPressed,
                    frame.CrouchHeld,
                    frame.SprintHeld,
                    blockedOrMenu: false,
                    isDownedOrDead: false,
                    isHidden: false,
                    canStandUp: canStand);
            bool wantsCrouch = crouchDesired || (crouching.Value && !canStand);
            if (wantsCrouch != crouching.Value) crouching.Value = wantsCrouch;

            var intent = new MovementIntent
            {
                MoveMagnitude = Mathf.Clamp01(frame.Move.magnitude),
                SprintHeld = frame.SprintHeld,
                CrouchActive = crouching.Value,
            };
            bool god = PlayerVitals.GodMode && IsServer && IsOwner;
            bool canSprint = stamina.CanSprint || traits.StaminaDrain <= 0f || god;
            Mode = MovementModel.ResolveMode(intent, canSprint);
            stamina.Tick(deltaTime, Mode == MovementMode.Run && traits.StaminaDrain > 0f && !god, traits.StaminaDrain, traits.StaminaRecovery);
            if (stamina.IsExhausted && !wasExhausted) PlayExhaustedGasp();
            wasExhausted = stamina.IsExhausted;

            Vector3 wishDir = transform.right * frame.Move.x + transform.forward * frame.Move.y;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
            float speedScale = god ? Mathf.Max(traits.Speed, 1.6f) : traits.Speed;
            float pace = MovementModel.TargetSpeed(Mode, settings) * speedScale;
            if (burdened) pace = Mathf.Min(pace, TransferMission.CarrySpeed);
            Vector3 targetVelocity = wishDir * pace;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, (knockedNow ? KnockBrake : settings.Acceleration * (jump.InAir ? settings.AirControl : 1f)) * deltaTime);

            bool grounded = controller.isGrounded && verticalVelocity <= 0f;
            bool free = settings.JumpHeight > 0f && !isDowned && !crouching.Value && !(vitals != null && (vitals.IsDead || vitals.IsDarted)) && (!stamina.IsExhausted || god);
            float fall = -verticalVelocity;
            if (grounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += settings.Gravity * deltaTime;
            if (jump.Tick(deltaTime, wantsJump, grounded, free, settings.JumpRestSeconds, out bool landed))
            {
                verticalVelocity = JumpModel.LaunchSpeed(settings.JumpHeight, settings.Gravity);
                controller.stepOffset = 0.02f; // en el aire no se suben escalones: si no, el salto llegaría más alto de lo que es
                if (!god && traits.StaminaDrain > 0f) stamina.Spend(settings.JumpStamina * traits.StaminaDrain);
                leaps.Value++;
            }
            if (landed)
            {
                controller.stepOffset = stepOffset;
                landing = LandingSeconds;
                landingDepth = Mathf.Clamp(fall * 0.014f, 0.03f, 0.13f);
            }
            landing = Mathf.Max(0f, landing - deltaTime);

            UpdateHeight(deltaTime);
            var hit = controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * deltaTime);
            if ((hit & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f; // da con la cabeza en el techo
            Bob(deltaTime);
        }

        /// <summary>El host manda ir hasta ahí en este tiempo. Solo el propietario.</summary>
        public void GlideOwner(Vector3 position, float seconds)
        {
            if (!IsOwner) return;
            crouchToggle.Clear(); // aunque lo saquen a rastras antes de acabar de entrar
            glideFrom = transform.position;
            glideTo = position;
            eyeFrom = cameraPivot.position;
            yawFrom = transform.eulerAngles.y;
            pitchFrom = pitch;
            glideClock = 0f;
            glideSeconds = Mathf.Max(0.05f, seconds);
            gliding = true;
            StopJump();
            controller.enabled = false;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        /// <summary>
        /// Entrar: mira el escondite, se mete y se da la vuelta. Salir: asoma hacia delante y se incorpora.
        /// El cuerpo (que ven los demás) y la vista propia siguen el mismo recorrido.
        /// </summary>
        private void Glide(float dt)
        {
            glideClock += dt;
            float t = Mathf.Clamp01(glideClock / glideSeconds), go = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inside != null ? 0.16f : 0f, 0.95f, t));
            var spot = inside != null ? inside : hiding != null ? hiding.Moving : null;
            var kind = spot != null ? spot.Kind : HidingKind.Locker;
            Vector3 hop = Vector3.up * (kind == HidingKind.Bin ? Mathf.Sin(go * Mathf.PI) * 0.62f : 0f);
            transform.position = Vector3.Lerp(glideFrom, glideTo, go) + hop;

            float roll = 0f;
            if (inside != null)
            {
                float front = inside.View.eulerAngles.y, facing = front + 180f;
                float look = Mathf.SmoothStep(0f, 1f, t / 0.28f), turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.40f, 1f, t));
                float yaw = Mathf.LerpAngle(yawFrom, facing, look) + 180f * turn;
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                pitch = Mathf.Lerp(pitchFrom, kind == HidingKind.Locker ? 4f : 32f, look) * (1f - turn);
                roll = Mathf.Sin(turn * Mathf.PI) * (kind == HidingKind.Bed ? 38f : 7f) * AccessibilityPreferences.MotionScale;
                if (t > 0.35f && !crouching.Value && kind != HidingKind.Locker) crouching.Value = true;
                cameraPivot.position = Vector3.Lerp(eyeFrom, inside.View.position, go) + hop * 0.5f;
            }
            else
            {
                crouching.Value = false;
                ApplyHeight(Mathf.Lerp(currentHeight, settings.StandingHeight, go));
                Vector3 eye = transform.TransformPoint(new Vector3(0f, cameraPivot.localPosition.y, 0f));
                cameraPivot.position = Vector3.Lerp(eyeFrom, eye, go) + hop * 0.3f;
                pitch = Mathf.Lerp(pitchFrom, 0f, go);
            }
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, roll);
            if (t < 1f) return;

            gliding = false;
            transform.position = glideTo;
            if (inside != null) return;
            controller.enabled = true;
            cameraPivot.localPosition = new Vector3(0f, cameraPivot.localPosition.y, 0f);
            ApplyHeight(currentHeight);
        }

        /// <summary>
        /// Teletransporte del propietario (aparición, corrección del host). Sin interpolación en remotos.
        /// </summary>
        public void TeleportOwner(Vector3 position)
        {
            if (!IsOwner) return;
            crouchToggle.Clear();
            gliding = false;
            StopJump();
            controller.enabled = false;
            transform.position = position;
            controller.enabled = inside == null;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            if (networkTransform.IsSpawned) networkTransform.Teleport(position, transform.rotation, transform.localScale);
        }

        private void StopJump()
        {
            jump.Clear();
            landing = 0f;
            controller.stepOffset = stepOffset;
        }

        private void UpdateHiding()
        {
            var spot = hiding != null ? hiding.Spot : null;
            if (spot == inside) return;
            inside = spot;
            controller.enabled = spot == null && !gliding;
            if (spot != null || gliding) return;
            cameraPivot.localPosition = new Vector3(0f, cameraPivot.localPosition.y, 0f);
            ApplyHeight(currentHeight);
        }

        /// <summary>Vaivén leve de la vista al andar y al correr: peso, no mareo. Solo el propietario.</summary>
        private void Bob(float dt)
        {
            float motion = AccessibilityPreferences.MotionScale;
            float speed = controller.isGrounded ? horizontalVelocity.magnitude : 0f;
            bobAmount = Mathf.Lerp(bobAmount, Mathf.Clamp01(speed / 5.2f), 1f - Mathf.Exp(-8f * dt));
            bobPhase += speed * dt * 2.15f;
            float side = Mathf.Sin(bobPhase) * 0.022f * bobAmount * motion, up = -Mathf.Abs(Mathf.Cos(bobPhase)) * 0.030f * bobAmount * motion;
            if (landing > 0f)
            {
                float t = 1f - landing / LandingSeconds;
                up -= Mathf.Sin(Mathf.Pow(t, 0.6f) * Mathf.PI) * landingDepth * motion; // baja deprisa y vuelve despacio
            }
            // La altura de los ojos la recalcula ApplyHeight en cada paso: aquí solo se desplaza.
            ApplyHeight(currentHeight);
            cameraPivot.localPosition = new Vector3(side, cameraPivot.localPosition.y + up, 0f);
            float lean = -transform.InverseTransformDirection(horizontalVelocity).x * 0.28f;
            strideRoll = Mathf.Lerp(strideRoll, (lean + Mathf.Sin(bobPhase) * 0.45f * bobAmount) * motion, 1f - Mathf.Exp(-9f * dt));
            cameraPivot.localRotation = View;
        }

        private void PlayExhaustedGasp()
        {
            if (breathAudio == null)
            {
                breathAudio = gameObject.AddComponent<AudioSource>();
                breathAudio.playOnAwake = false;
                breathAudio.spatialBlend = 0f;
            }
            breathAudio.PlayOneShot(ProceduralSounds.Gasp, 0.38f);
        }

        /// <summary>Grados por unidad de ratón, con la preferencia de esta persona.</summary>
        public float LookSensitivity => settings.LookSensitivity * PlayerPreferences.LookMultiplier;

        private IHeldItem held;

        private void ApplyLook(Vector2 look, bool alreadyDegrees = false)
        {
            if (look == Vector2.zero) return;
            float sens = alreadyDegrees ? 1f : LookSensitivity;
            if (IsOwner && (held ??= GetComponent<IHeldItem>()) != null && held.IsAiming) sens *= PlayerPreferences.AimLook;
            float lookY = !alreadyDegrees && PlayerPreferences.InvertMouseY ? -look.y : look.y;
            if (!alreadyDegrees) lookY *= PlayerPreferences.LookVertical;
            transform.Rotate(0f, look.x * sens, 0f, Space.Self);
            float limit = inside != null ? HiddenPitch : settings.MaxPitch;
            pitch = Mathf.Clamp(pitch - lookY * sens, -limit, limit);
            if (inside != null)
            {
                float front = inside.View.eulerAngles.y;
                float off = Mathf.Clamp(Mathf.DeltaAngle(front, transform.eulerAngles.y), -HiddenYaw, HiddenYaw);
                transform.rotation = Quaternion.Euler(0f, front + off, 0f);
            }
            if (cameraPivot != null) cameraPivot.localRotation = View;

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
