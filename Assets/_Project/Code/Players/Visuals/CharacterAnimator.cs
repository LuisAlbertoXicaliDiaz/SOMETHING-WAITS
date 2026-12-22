using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Huesos del personaje. El orden es el del modelo generado: no cambiarlo sin regenerar los assets.</summary>
    public enum CharacterBone
    {
        Hips, Spine, Chest, Neck, Head,
        LeftUpperArm, LeftLowerArm, LeftHand,
        RightUpperArm, RightLowerArm, RightHand,
        LeftUpperLeg, LeftLowerLeg, LeftFoot,
        RightUpperLeg, RightLowerLeg, RightFoot,
    }

    /// <summary>
    /// Animación del cuerpo, calculada en cada equipo a partir de lo que ya se replica (posición, agachado,
    /// mirada, linterna). Solo el gesto de usar lleva un aviso propio. Los pies se apoyan en el suelo mientras el cuerpo avanza, así que
    /// no patinan; las piernas y los brazos se resuelven con cinemática inversa de dos huesos.
    /// Cubre: reposo, caminar, correr, agacharse, moverse en cualquier dirección, apuntar, usar y cambiar la batería.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class CharacterAnimator : MonoBehaviour
    {
        private const float FootHeight = 0.10f;
        private const float GestureSeconds = 0.7f;
        private static readonly float[] Sides = { -1f, 1f };

        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerFlashlight flashlight;
        [SerializeField] private HandRig handRig;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private Transform[] bones;
        [SerializeField] private AudioSource feetAudio;

        private Vector3[] rest;       // posición en reposo respecto a la raíz
        private Vector3 lastPosition;
        private Vector3 velocity;     // local, suavizada
        private float phase;
        private float crouch;
        private float move;           // 0 quieto, 1 en marcha
        private float armed, carrying;
        private Vector3 carryAt;
        private float down;
        private float helping;        // de rodillas atendiendo a alguien
        private PlayerVitals patient;
        private PlayerHiding hiding;
        private Vector3 sway, swayVelocity, lastVelocity; // inercia del tronco al arrancar, frenar y girar
        private float lastYaw, turnRate, effort, turnStep;
        private float gestureTime = -1f;
        private int stepCount;

        /// <summary>Velocidad que percibe la animación (pruebas).</summary>
        public float Speed => new Vector2(velocity.x, velocity.z).magnitude;
        public Transform Bone(CharacterBone bone) => bones[(int)bone];

        private void Awake()
        {
            rest = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) rest[i] = transform.InverseTransformPoint(bones[i].position);
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;
            hiding = GetComponent<PlayerHiding>();
            if (interactor != null) interactor.RemoteUsed += PlayUse;
        }

        private void OnDestroy()
        {
            if (interactor != null) interactor.RemoteUsed -= PlayUse;
        }

        /// <summary>
        /// Cambia de cuerpo (técnico o técnica): deja los huesos en la nueva pose de reposo y anima a partir de ella.
        /// <paramref name="pose"/> va respecto a la raíz del jugador, en el orden de <see cref="CharacterBone"/>.
        /// </summary>
        public void SetRestPose(Vector3[] pose)
        {
            if (pose == null || bones == null || pose.Length != bones.Length) return;
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].rotation = transform.rotation;
                bones[i].position = transform.TransformPoint(pose[i]);
            }
            rest = (Vector3[])pose.Clone();
        }

        /// <summary>Una de las grabaciones «nombre1..n» al azar (Resources/Audio; procedencia en Docs/AUDIO_SOURCES.md); si falta, la sintética.</summary>
        private static AudioClip Recorded(string prefix, int count, AudioClip fallback)
        {
            var clip = SoundFiles.Get(prefix + Random.Range(1, count + 1));
            return clip != null ? clip : fallback;
        }

        /// <summary>Gesto breve de alargar la mano (interactuar).</summary>
        public void PlayUse() => gestureTime = 0f;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            if (delta.magnitude > 2f) delta = Vector3.zero; // teletransporte
            delta.y = 0f;
            velocity = Vector3.Lerp(velocity, transform.InverseTransformDirection(delta / dt), 1f - Mathf.Exp(-12f * dt));

            float speed = Speed;
            move = Mathf.MoveTowards(move, speed > 0.25f ? 1f : 0f, dt * 5f);
            crouch = Mathf.MoveTowards(crouch, motor.IsCrouching ? 1f : 0f, dt * 5f);
            bool fallen = vitals != null && vitals.IsDowned;
            FindPatient(fallen);
            helping = Mathf.MoveTowards(helping, patient != null ? 1f : 0f, dt * 3.5f);
            crouch = Mathf.Max(crouch, Mathf.SmoothStep(0f, 1f, helping));
            var spot = hiding != null ? hiding.Moving : null;
            bool crawling = spot != null && spot.Kind == HidingKind.Bed; // bajo la cama se entra cuerpo a tierra
            Inertia(dt, speed);
            down = Mathf.MoveTowards(down, fallen || crawling ? 1f : 0f, dt * (crawling ? 3.6f : fallen ? 2.6f : 1.4f));
            armed = Mathf.MoveTowards(armed, handRig.ShowsTorch && !fallen ? 1f : 0f, dt * 4f);
            carrying = Mathf.MoveTowards(carrying, handRig.ItemGrip != null && !fallen ? 1f : 0f, dt * 4f);

            float run = Mathf.InverseLerp(3.4f, 5f, speed);
            // Metros por ciclo completo (dos pasos). Con 1,45 m andando a 3,2 m/s daba 4,4 pasos por segundo: parecía arrastrar los pies.
            float stride = Mathf.Lerp(Mathf.Lerp(1.75f, 2.6f, run), 1.0f, crouch);
            float before = phase;
            phase = Mathf.Repeat(phase + speed / stride * dt, 1f);
            if (move > 0.5f && (phase < before || (before < 0.5f && phase >= 0.5f))) Footstep(speed, run);

            Pose(speed, run, stride);
            if (spot != null && !crawling) PoseEntering(spot, hiding.Depth);
            if (helping > 0f && patient != null) PoseHelping(Mathf.SmoothStep(0f, 1f, helping));
            if (down > 0f) PoseDowned(Mathf.SmoothStep(0f, 1f, down));
        }

        /// <summary>El tronco llega tarde a los cambios de marcha, y tras correr se jadea un rato.</summary>
        private void Inertia(float dt, float speed)
        {
            Vector3 change = Vector3.ClampMagnitude((velocity - lastVelocity) / dt, 16f);
            lastVelocity = velocity;
            float yaw = Mathf.Clamp(Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y) / dt, -260f, 260f);
            lastYaw = transform.eulerAngles.y;
            turnRate = Mathf.Lerp(turnRate, yaw, 1f - Mathf.Exp(-9f * dt));
            var target = new Vector3(Mathf.Clamp(change.z * 1.5f, -13f, 13f), Mathf.Clamp(-turnRate * 0.07f, -15f, 15f), Mathf.Clamp(-change.x * 1.2f - turnRate * 0.02f * speed, -10f, 10f));
            float step = Mathf.Min(dt, 1f / 30f);
            swayVelocity += ((target - sway) * 90f - swayVelocity * 13f) * step;
            sway += swayVelocity * step;
            effort = Mathf.MoveTowards(effort, speed > 4.2f ? 1f : 0f, dt * (speed > 4.2f ? 0.22f : 0.12f));
            // Girar parado también mueve los pies.
            turnStep = Mathf.MoveTowards(turnStep, speed < 0.3f && Mathf.Abs(turnRate) > 35f ? 1f : 0f, dt * 5f);
            if (turnStep > 0.1f) phase = Mathf.Repeat(phase + Mathf.Abs(turnRate) * 0.0042f * dt, 1f);
        }

        /// <summary>Tira de la puerta, se encoge al pasar y se queda pegado al fondo. Al salir, al revés.</summary>
        private void PoseEntering(HidingSpot spot, float depth)
        {
            float pull = Mathf.Sin(Mathf.Clamp01(depth / 0.45f) * Mathf.PI), tuck = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0.85f, depth));
            bool bin = spot.Kind == HidingKind.Bin;
            Vector3 handle = transform.InverseTransformPoint(spot.transform.TransformPoint(bin ? new Vector3(0.25f, 1.05f, -0.42f) : new Vector3(0.26f, 1.1f, -0.40f)));
            Vector3 chest = Local(CharacterBone.Chest);
            Vector3 right = Vector3.Lerp(Local(CharacterBone.RightHand), handle, pull), left = Local(CharacterBone.LeftHand);
            right = Vector3.Lerp(right, chest + new Vector3(0.10f, -0.06f, 0.24f), tuck * (1f - armed));
            left = Vector3.Lerp(left, chest + new Vector3(-0.10f, -0.02f, 0.24f), tuck);
            Solve(CharacterBone.RightUpperArm, right, new Vector3(0.7f, -0.8f, -0.55f));
            Solve(CharacterBone.LeftUpperArm, left, new Vector3(-0.7f, -0.55f, -0.8f));
            if (!bin) return;
            // Sube las rodillas para pasar por encima del borde.
            float climb = Mathf.Sin(Mathf.Clamp01(depth) * Mathf.PI);
            for (int i = 0; i < Sides.Length; i++)
            {
                float side = Sides[i];
                var leg = side < 0f ? CharacterBone.LeftUpperLeg : CharacterBone.RightUpperLeg;
                Solve(leg, Vector3.Lerp(Local(leg + 2), Local(CharacterBone.Hips) + new Vector3(side * 0.14f, -0.42f, 0.16f), climb), new Vector3(side * 0.2f, 0.1f, 1f));
            }
        }

        /// <summary>A quién está levantando, según lo que se replica.</summary>
        private void FindPatient(bool fallen)
        {
            patient = null;
            if (fallen || vitals == null || !vitals.IsSpawned) return;
            foreach (var body in PreyRegistry.All)
                if (body is PlayerVitals other && other != vitals && other.ReviverId == vitals.OwnerClientId) patient = other;
        }

        /// <summary>Compresiones por segundo al reanimar (unas 110 por minuto), compartidas por quien ayuda y quien está en el suelo.</summary>
        private const float PushRate = 1.85f;

        /// <summary>Fuerza de la compresión ahora mismo: sube rápido y se suelta más despacio.</summary>
        private static float Push(float time)
        {
            float t = Mathf.Repeat(time * PushRate, 1f);
            return t < 0.35f ? Mathf.SmoothStep(0f, 1f, t / 0.35f) : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.65f);
        }

        /// <summary>
        /// Con una rodilla en el suelo y el otro pie delante, el tronco sobre el herido y los brazos rectos:
        /// cada compresión baja todo el cuerpo y no solo los codos.
        /// </summary>
        private void PoseHelping(float k)
        {
            float push = Push(Time.time);
            Vector3 at = transform.InverseTransformPoint(patient.transform.position + Vector3.up * 0.22f);
            Vector3 flat = Vector3.ClampMagnitude(new Vector3(at.x, 0f, at.z), 0.62f);
            Vector3 toward = flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.forward;
            float yaw = Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg * 0.6f;
            Vector3 chest = flat + Vector3.up * (0.30f - 0.035f * push);

            // Cadera baja, sobre la rodilla apoyada, y algo hacia el herido al empujar.
            Vector3 hips = rest[0] + new Vector3(0.02f, -0.44f, -0.06f) + toward * (0.04f * push) + Vector3.down * (0.02f * push);
            Set(CharacterBone.Hips, Vector3.Lerp(Local(CharacterBone.Hips), hips, k), Blend(CharacterBone.Hips, Quaternion.Euler(14f + 4f * push, yaw * 0.5f, 0f), k));
            Rotate(CharacterBone.Spine, Blend(CharacterBone.Spine, Quaternion.Euler(30f + 6f * push, yaw * 0.8f, 0f), k));
            Rotate(CharacterBone.Chest, Blend(CharacterBone.Chest, Quaternion.Euler(44f + 10f * push, yaw, 0f), k));
            Rotate(CharacterBone.Neck, Blend(CharacterBone.Neck, Quaternion.Euler(30f, yaw, 0f), k));
            Rotate(CharacterBone.Head, Blend(CharacterBone.Head, Quaternion.Euler(42f - 6f * push, yaw, 0f), k));

            // Rodilla derecha en el suelo con el empeine detrás; pie izquierdo plantado delante.
            Vector3 hip = Local(CharacterBone.Hips);
            Vector3 back = new Vector3(hip.x + 0.11f, 0.09f, hip.z - 0.40f);
            Vector3 front = new Vector3(hip.x - 0.13f, FootHeight, hip.z + 0.36f);
            Solve(CharacterBone.RightUpperLeg, Vector3.Lerp(Local(CharacterBone.RightFoot), back, k), new Vector3(0.1f, -0.6f, 1f));
            bones[(int)CharacterBone.RightFoot].rotation = transform.rotation * Blend(CharacterBone.RightFoot, Quaternion.Euler(70f, 0f, 0f), k);
            Solve(CharacterBone.LeftUpperLeg, Vector3.Lerp(Local(CharacterBone.LeftFoot), front, k), new Vector3(-0.15f, 0.3f, 1f));
            bones[(int)CharacterBone.LeftFoot].rotation = transform.rotation * Blend(CharacterBone.LeftFoot, Quaternion.Euler(0f, -8f, 0f), k);

            // Manos una sobre otra en el pecho del herido: los brazos casi rectos.
            Solve(CharacterBone.LeftUpperArm, Vector3.Lerp(Local(CharacterBone.LeftHand), chest + new Vector3(-0.035f, 0.03f, 0f), k), new Vector3(-1f, -0.2f, -0.3f));
            Solve(CharacterBone.RightUpperArm, Vector3.Lerp(Local(CharacterBone.RightHand), chest + new Vector3(0.035f, 0f, 0f), k), new Vector3(1f, -0.2f, -0.3f));

            Quaternion Blend(CharacterBone bone, Quaternion target, float t) =>
                Quaternion.Slerp(Quaternion.Inverse(transform.rotation) * bones[(int)bone].rotation, target, t);
        }

        /// <summary>Boca abajo, apoyado en los antebrazos; al arrastrarse tira alternando los brazos.</summary>
        private void PoseDowned(float k)
        {
            float pull = Mathf.Sin(phase * Mathf.PI * 2f) * move, breathe = vitals != null && vitals.IsDead ? 0f : Mathf.Sin(Time.time * 2.6f) * 1.5f;
            // Mientras otro le reanima, cada compresión le hunde el pecho y le mueve la cabeza.
            if (vitals != null && vitals.IsBeingRevived && vitals.ReviverId != vitals.OwnerClientId) breathe += Push(Time.time) * 6f;
            Vector3 from = Local(CharacterBone.Hips);
            Set(CharacterBone.Hips, Vector3.Lerp(from, new Vector3(0f, 0.17f, -0.30f), k), Blend(CharacterBone.Hips, Quaternion.Euler(84f, pull * 7f, 0f), k));
            Rotate(CharacterBone.Spine, Blend(CharacterBone.Spine, Quaternion.Euler(76f, pull * 4f, 0f), k));
            Rotate(CharacterBone.Chest, Blend(CharacterBone.Chest, Quaternion.Euler(60f + breathe, -pull * 7f, 0f), k));
            Rotate(CharacterBone.Neck, Blend(CharacterBone.Neck, Quaternion.Euler(32f + breathe, 0f, 0f), k));
            Rotate(CharacterBone.Head, Blend(CharacterBone.Head, Quaternion.Euler(8f + breathe, pull * 5f, 0f), k));
            for (int i = 0; i < Sides.Length; i++)
            {
                float side = Sides[i];
                var leg = side < 0f ? CharacterBone.LeftUpperLeg : CharacterBone.RightUpperLeg;
                var arm = side < 0f ? CharacterBone.LeftUpperArm : CharacterBone.RightUpperArm;
                Vector3 foot = Vector3.Lerp(Local(leg + 2), new Vector3(side * 0.15f, 0.10f, -1.08f + side * pull * 0.14f), k);
                Solve(leg, foot, new Vector3(side * 0.9f, 0.35f, 0.1f));
                bones[(int)leg + 2].rotation = transform.rotation * Blend(leg + 2, Quaternion.Euler(78f, side * 12f, 0f), k);
                Vector3 hand = Vector3.Lerp(Local(arm + 2), new Vector3(side * 0.24f, 0.07f, 0.50f - side * pull * 0.16f), k);
                Solve(arm, hand, new Vector3(side * 1f, 0.15f, -0.5f));
            }

            Quaternion Blend(CharacterBone bone, Quaternion target, float t) =>
                Quaternion.Slerp(Quaternion.Inverse(transform.rotation) * bones[(int)bone].rotation, target, t);
        }

        private void Pose(float speed, float run, float stride)
        {
            float breathe = Mathf.Sin(Time.time * Mathf.Lerp(1.7f, 2.2f, effort) + transform.position.x) * (1f + effort * 2.4f);
            float idle = (1f - move) * (1f - crouch), shift = (Mathf.PerlinNoise(Time.time * 0.16f, transform.position.z) - 0.5f) * 2f * idle;
            float bob = Mathf.Cos(phase * Mathf.PI * 4f) * Mathf.Lerp(0.022f, 0.045f, run) * move;
            float wave = Mathf.Sin(phase * Mathf.PI * 2f);

            // ---- Cadera y tronco ----
            Vector3 dir = speed > 0.05f ? new Vector3(velocity.x, 0f, velocity.z) / speed : Vector3.forward;
            float drop = 0.60f * crouch + Mathf.Lerp(0.02f, 0.06f, run) * move + 0.012f;
            Vector3 hips = rest[0] + new Vector3(wave * 0.018f * move + shift * 0.035f, -drop - bob + breathe * 0.003f, -0.14f * crouch);
            // Los pies primero: la cadera baja lo justo para que el pie apoyado llegue al suelo con la pierna casi recta.
            var leftFoot = FootTarget(CharacterBone.LeftUpperLeg, phase, dir, stride, run, -1f, out float leftToe, out bool leftDown);
            var rightFoot = FootTarget(CharacterBone.RightUpperLeg, Mathf.Repeat(phase + 0.5f, 1f), dir, stride, run, 1f, out float rightToe, out bool rightDown);
            if (move > 0.01f && crouch < 0.99f)
            {
                float reachHeight = float.MaxValue;
                if (leftDown) reachHeight = Mathf.Min(reachHeight, PlantedHipHeight(hips, leftFoot, CharacterBone.LeftUpperLeg));
                if (rightDown) reachHeight = Mathf.Min(reachHeight, PlantedHipHeight(hips, rightFoot, CharacterBone.RightUpperLeg));
                if (reachHeight < hips.y) hips.y = Mathf.Lerp(hips.y, reachHeight, move * (1f - crouch));
            }
            float lean = Mathf.Lerp(3f, 13f, run) * move + 34f * crouch;
            float hipYaw = wave * Mathf.Lerp(5f, 9f, run) * move * Mathf.Abs(dir.z);
            Set(CharacterBone.Hips, hips, Quaternion.Euler(lean * 0.35f + sway.x * 0.4f, hipYaw + sway.y * 0.35f, -dir.x * 4f * move + sway.z * 0.5f - shift * 2.5f));

            float pitch = Mathf.Clamp(motor.AimPitch, -75f, 75f);
            Quaternion spine = Quaternion.Euler(lean * 0.6f + pitch * 0.12f + sway.x * 0.7f, -hipYaw * 0.3f + sway.y * 0.7f, sway.z * 0.8f + shift * 2f);
            Quaternion chest = Quaternion.Euler(lean * 0.75f + pitch * 0.28f + breathe * 0.8f + sway.x, -hipYaw + sway.y, sway.z);
            Rotate(CharacterBone.Spine, spine);
            Rotate(CharacterBone.Chest, chest);
            Rotate(CharacterBone.Neck, Quaternion.Euler(lean * 0.3f + pitch * 0.55f, 0f, 0f));
            Rotate(CharacterBone.Head, Quaternion.Euler(pitch * 0.85f - sway.x * 0.35f, -sway.y * 0.5f + (Mathf.PerlinNoise(Time.time * 0.22f, 7f + transform.position.x) - 0.5f) * 16f * idle, -sway.z * 0.4f));

            // ---- Piernas ----
            Leg(CharacterBone.LeftUpperLeg, leftFoot, leftToe, -1f);
            Leg(CharacterBone.RightUpperLeg, rightFoot, rightToe, 1f);

            // ---- Brazos ----
            float swing = wave * Mathf.Lerp(0.16f, 0.36f, run) * move; // al correr los brazos bombean más
            Vector3 left = ArmTarget(-1f, swing, run, breathe);
            Vector3 right = ArmTarget(1f, -swing, run, breathe);
            Vector3 grip = transform.InverseTransformPoint(handRig.Grip.position);
            right = Vector3.Lerp(right, grip, Mathf.SmoothStep(0f, 1f, armed));

            if (handRig.ItemGrip != null) carryAt = transform.InverseTransformPoint(handRig.ItemGrip.position);
            left = Vector3.Lerp(left, carryAt, Mathf.SmoothStep(0f, 1f, carrying));

            if (flashlight.IsRecharging)
            {
                // Cambio de batería: la mano izquierda trabaja sobre la linterna.
                float wiggle = Mathf.Sin(Time.time * 11f) * 0.025f;
                left = grip + new Vector3(-0.05f, -0.02f + wiggle, 0.02f);
            }
            else if (gestureTime >= 0f)
            {
                gestureTime += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(gestureTime / GestureSeconds) * Mathf.PI);
                Vector3 reach = transform.InverseTransformPoint(handRig.Pivot.position + handRig.Pivot.forward * 0.55f) + new Vector3(-0.10f, -0.12f, 0f);
                left = Vector3.Lerp(left, reach, k);
                if (gestureTime > GestureSeconds) gestureTime = -1f;
            }

            Solve(CharacterBone.LeftUpperArm, left, new Vector3(-0.7f, -0.55f, -0.8f));
            Solve(CharacterBone.RightUpperArm, right, new Vector3(0.7f, -0.8f, -0.55f));
            if (armed > 0f) GripTorch(Mathf.SmoothStep(0f, 1f, armed));
        }

        /// <summary>
        /// El puño esculpido rodea un mango que cruza la palma (perpendicular al antebrazo en reposo). Para que rodee de verdad
        /// la linterna, la muñeca gira hasta que ese mango quede a lo largo de la linterna y el puño se coloca sobre su eje.
        /// Sin esto la linterna salía por el dorso o atravesaba los dedos.
        /// </summary>
        private void GripTorch(float k)
        {
            Transform torch = handRig.Grip.parent;
            Vector3 along = transform.InverseTransformDirection(torch.forward);
            Vector3 handle = transform.InverseTransformPoint(torch.TransformPoint(0f, 0f, handRig.Grip.localPosition.z));
            Vector3 restDown = (rest[(int)CharacterBone.RightHand] - rest[(int)CharacterBone.RightLowerArm]).normalized;
            Vector3 restSide = Vector3.Cross(Vector3.forward, restDown).normalized;
            Vector3 restFront = Vector3.Cross(restDown, restSide).normalized;
            if (restFront.z < 0f) restFront = -restFront;
            // Dos pasadas: la muñeca se pone a un palmo del eje, del lado del que llega el antebrazo.
            for (int pass = 0; pass < 2; pass++)
            {
                Vector3 forearm = (Local(CharacterBone.RightHand) - Local(CharacterBone.RightLowerArm)).normalized;
                // La primera vez se busca que el antebrazo suba desde abajo hacia la linterna (muñeca casi recta);
                // la segunda, el puño se ajusta al antebrazo que ha salido.
                Vector3 down = Vector3.ProjectOnPlane(pass == 0 ? Vector3.up + forearm * 0.5f : forearm, along);
                if (down.sqrMagnitude < 1e-4f) down = Vector3.ProjectOnPlane(Vector3.down, along);
                down.Normalize();
                Vector3 wrist = Vector3.Lerp(Local(CharacterBone.RightHand), handle - down * FistReach, k);
                // Como en HandRig: la muñeca nunca tan cerca del hombro que el codo se pliegue hacia atrás.
                Vector3 shoulder = Local(CharacterBone.RightUpperArm);
                float need = LegLength((int)CharacterBone.RightUpperArm) * 0.80f;
                Vector2 flat = new Vector2(wrist.x - shoulder.x, wrist.z - shoulder.z);
                if ((wrist - shoulder).magnitude < need && flat.magnitude < need)
                    wrist.y = Mathf.Min(wrist.y, shoulder.y - Mathf.Sqrt(need * need - flat.sqrMagnitude));
                Solve(CharacterBone.RightUpperArm, wrist, new Vector3(0.7f, -0.8f, -0.55f));
                if (pass == 0) continue;
                var turn = Quaternion.LookRotation(along, -down) * Quaternion.Inverse(Quaternion.LookRotation(restFront, -restDown));
                var now = Quaternion.Inverse(transform.rotation) * bones[(int)CharacterBone.RightHand].rotation;
                bones[(int)CharacterBone.RightHand].rotation = transform.rotation * Quaternion.Slerp(now, turn, k);
            }
        }

        /// <summary>De la muñeca al centro del puño, donde pasa el mango (medido en el guante esculpido).</summary>
        private const float FistReach = 0.065f;

        private Vector3 ArmTarget(float side, float swing, float run, float breathe)
        {
            Vector3 shoulder = Local(side < 0f ? CharacterBone.LeftUpperArm : CharacterBone.RightUpperArm);
            float bend = Mathf.Max(run * move, crouch * 0.7f);
            return shoulder + new Vector3(
                side * Mathf.Lerp(0.07f, 0.02f, bend), // brazos más pegados al cuerpo: menos de muñeco
                Mathf.Lerp(-0.49f, -0.24f, bend) + breathe * 0.004f + Mathf.Abs(swing) * 0.16f,
                Mathf.Lerp(0.05f, 0.22f, bend) + swing);
        }

        /// <summary>Largo de una extremidad de dos huesos (pierna o brazo) en reposo.</summary>
        private float LegLength(int upper) => Vector3.Distance(rest[upper], rest[upper + 1]) + Vector3.Distance(rest[upper + 1], rest[upper + 2]);

        private float PlantedHipHeight(Vector3 hips, Vector3 foot, CharacterBone upper)
        {
            Vector3 root = hips + rest[(int)upper] - rest[0];
            float flat = new Vector2(foot.x - root.x, foot.z - root.z).magnitude, leg = LegLength((int)upper) * 0.975f;
            return flat < leg ? foot.y + Mathf.Sqrt(leg * leg - flat * flat) - (rest[(int)upper].y - rest[0].y) : float.MaxValue;
        }

        private void Leg(CharacterBone upper, Vector3 foot, float toe, float side)
        {
            Solve(upper, foot, new Vector3(side * (0.10f + 0.35f * crouch), 0.1f, 1f));
            bones[(int)upper + 2].rotation = transform.rotation * Quaternion.Euler(toe, side * Mathf.Lerp(6f, 14f, crouch), 0f);
        }

        /// <summary>Dónde va el tobillo en este momento del paso y cuánto rueda el pie; <paramref name="planted"/> si está apoyado.</summary>
        private Vector3 FootTarget(CharacterBone upper, float p, Vector3 dir, float stride, float run, float side, out float toe, out bool planted)
        {
            float duty = Mathf.Lerp(0.52f, 0.40f, run); // parte del ciclo con el pie apoyado
            planted = p < duty;
            // El pie apoyado recorre un 12 % menos de lo que avanza el cuerpo: no se nota y evita que la cadera suba y baje
            // diez centímetros en cada paso a la velocidad de andar del juego.
            float reach = stride * duty * 0.5f * 0.88f;
            float along, lift = 0f, roll;
            if (p < duty)
            {
                float t = p / duty;
                along = Mathf.Lerp(reach, -reach, t); // el pie queda fijo en el mundo
                roll = Mathf.Lerp(-14f, 0f, Mathf.Clamp01(t * 5f)) + Mathf.Lerp(0f, 32f, Mathf.Clamp01((t - 0.65f) / 0.35f));
            }
            else
            {
                float t = (p - duty) / (1f - duty), s = t * t * (3f - 2f * t);
                along = Mathf.Lerp(-reach, reach, s);
                lift = Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(0.13f, 0.26f, run) * Mathf.Lerp(1f, 0.6f, crouch);
                roll = Mathf.Lerp(42f, -14f, s);
            }

            // En marcha los pies pisan en dos carriles algo abiertos y la pierna que avanza describe un arco hacia fuera:
            // sin esto, vistos de perfil o de espaldas, los tobillos se cruzaban.
            float lane = side * (0.025f + 0.015f * run) * move;
            float arc = side * lift * 0.18f;
            Vector3 stand = rest[(int)upper + 2] + new Vector3(side * 0.035f * crouch + lane, 0f, side * -0.11f * crouch + 0.02f);
            // De lado el paso es más corto y ningún pie pasa al otro lado del cuerpo: antes, al ir de lado, se cruzaban.
            Vector3 step = dir * along;
            step.x *= 0.55f;
            Vector3 foot = stand + (step + Vector3.up * lift + Vector3.right * arc) * move + Vector3.up * (lift * 0.55f * turnStep * (1f - move));
            foot.x = side * Mathf.Max(side * foot.x, 0.055f);
            toe = roll * move * Mathf.Sign(dir.z + 0.01f);
            foot.y += Mathf.Max(0f, Mathf.Sin(toe * Mathf.Deg2Rad)) * 0.11f; // el talón sube al rodar sobre la punta
            return foot;
        }

        // ---------------- Utilidades ----------------

        private Vector3 Local(CharacterBone bone) => transform.InverseTransformPoint(bones[(int)bone].position);

        private void Set(CharacterBone bone, Vector3 localPosition, Quaternion localRotation)
        {
            bones[(int)bone].position = transform.TransformPoint(localPosition);
            bones[(int)bone].rotation = transform.rotation * localRotation;
        }

        private void Rotate(CharacterBone bone, Quaternion localRotation) => bones[(int)bone].rotation = transform.rotation * localRotation;

        /// <summary>
        /// Cinemática inversa de dos huesos (cadera-rodilla-tobillo u hombro-codo-muñeca) en el espacio de la raíz.
        /// <paramref name="pole"/> indica hacia dónde se dobla la articulación.
        /// </summary>
        private void Solve(CharacterBone upper, Vector3 target, Vector3 pole)
        {
            int i = (int)upper;
            Vector3 root = Local(upper);
            float a = Vector3.Distance(rest[i], rest[i + 1]), b = Vector3.Distance(rest[i + 1], rest[i + 2]);
            Vector3 to = target - root;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.995f);
            Vector3 dir = to.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(pole, dir).normalized;

            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            Vector3 mid = root + dir * (a * cos) + bend * (a * Mathf.Sqrt(1f - cos * cos));
            Vector3 end = root + dir * d;

            Vector3 hinge = Vector3.forward; // referencia de giro en reposo
            Aim(i, rest[i + 1] - rest[i], mid - root, hinge, bend);
            Aim(i + 1, rest[i + 2] - rest[i + 1], end - mid, hinge, bend);
            bones[i + 2].rotation = bones[i + 1].rotation;
        }

        private void Aim(int bone, Vector3 restDir, Vector3 newDir, Vector3 restPole, Vector3 newPole)
        {
            // Los codos doblan hacia atrás y las rodillas hacia delante: la referencia sigue al lado del pliegue.
            if (newPole.z < 0f) restPole = -restPole;
            var from = Quaternion.LookRotation(restDir, restPole);
            var to = Quaternion.LookRotation(newDir, newPole);
            bones[bone].rotation = transform.rotation * to * Quaternion.Inverse(from);
        }

        private void Footstep(float speed, float run)
        {
            stepCount++;
            if (feetAudio == null) return;
            float volume = Mathf.Lerp(Mathf.Lerp(0.16f, 0.30f, run), 0.04f, crouch) * Mathf.Clamp01(speed / 1.5f);
            feetAudio.pitch = 0.94f + 0.12f * Mathf.PerlinNoise(stepCount * 0.73f, 4f);
            feetAudio.PlayOneShot(ProceduralSounds.Footstep(stepCount * 5 + (stepCount >> 2)), volume);
            if (MetalCrawlway.Covers(transform.position)) feetAudio.PlayOneShot(ProceduralSounds.DuctStep, Mathf.Clamp01(0.10f + volume * 2f));
            if (ScentBreaker.Covers(transform.position)) feetAudio.PlayOneShot(Recorded("pisada_agua_", 4, ProceduralSounds.Splash), Mathf.Clamp01(0.10f + volume * 2.2f));
            var debris = NoisyGround.At(transform.position);
            if (debris != null) feetAudio.PlayOneShot(debris.Kind == DebrisKind.Glass ? Recorded("pisada_cristal_", 3, ProceduralSounds.GlassCrunch) : Recorded("lata_", 4, ProceduralSounds.CanRattle), Mathf.Clamp01(volume * 2.8f));
        }
    }
}
