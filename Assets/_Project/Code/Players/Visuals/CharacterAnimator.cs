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
    /// Animación del cuerpo, resuelta en cada equipo a partir de lo que ya se replica (posición, agachado, mirada, linterna).
    /// Solo el gesto de usar lleva un aviso propio. Los movimientos están animados en Blender (<see cref="MotionSet"/>):
    /// aquí se eligen y se mezclan (.Motion), se clavan los pies al suelo (.Feet) y se deciden los gestos en reposo (.Gestures).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class CharacterAnimator : MonoBehaviour
    {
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
        private float phase;          // parte del paso: 0 pisa el izquierdo, 0,5 el derecho
        private float crouch;
        private float move;           // 0 quieto, 1 en marcha
        private float armed, carrying;
        private Vector3 carryAt;
        private float down;
        private float helping;        // de rodillas atendiendo a alguien
        private PlayerVitals patient;
        private PlayerHiding hiding;
        private Vector3 sway, swayVelocity, lastVelocity; // inercia del tronco al arrancar, frenar y girar
        private float lastYaw, turnRate, effort;
        private bool going;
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
            feetPlaced = false;
        }

        /// <summary>Una de las grabaciones «nombre1..n» al azar (Resources/Audio; procedencia en Docs/AUDIO_SOURCES.md); si falta, la sintética.</summary>
        private static AudioClip Recorded(string prefix, int count, AudioClip fallback)
        {
            var clip = SoundFiles.Get(prefix + Random.Range(1, count + 1));
            return clip != null ? clip : fallback;
        }

        /// <summary>Gesto breve de alargar la mano (interactuar).</summary>
        public void PlayUse() => gestureTime = 0f;

        /// <summary>De pie, sin correr ni hacer gestos: los brazos solo acompañan el paso.</summary>
        public bool ArmsJustSwing => Speed < 3.8f && crouch < 0.02f && down <= 0f && helping <= 0f && gestureTime < 0f && Doing == IdleGesture.None && !flashlight.IsRecharging;

        /// <summary>El brazo derecho está con la linterna (no cayendo, ni guardándola).</summary>
        public bool HoldsTorch => armed > 0f && handRig.ShowsTorch && !(vitals != null && vitals.IsDowned);

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            if (delta.magnitude > 2f) delta = Vector3.zero; // teletransporte
            delta.y = 0f;
            velocity = Vector3.Lerp(velocity, transform.InverseTransformDirection(delta / dt), 1f - Mathf.Exp(-12f * dt));

            if (motion == null) return;
            float speed = Speed;
            bool moving = speed > (walking ? 0.22f : 0.35f);
            move = Mathf.SmoothDamp(move, moving ? 1f : 0f, ref moveSpeed, moving ? 0.07f : 0.11f, 30f, dt);
            crouch = Mathf.Clamp01(Mathf.SmoothDamp(crouch, motor.IsCrouching ? 1f : 0f, ref crouchSpeed, 0.09f, 30f, dt));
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

            ChooseGait(speed, dt);
            if (moving && !walking) StartPhase();
            float before = phase;
            if (moving) phase = Mathf.Repeat(phase + speed / strideNow * dt, 1f);
            if (moving && walking && down < 0.5f && (phase < before || (before < 0.5f && phase >= 0.5f))) Footstep(speed, Mathf.InverseLerp(3.4f, 5f, speed));
            going = moving;

            UpdateGesture(dt, fallen || spot != null || helping > 0f);
            Pose(dt, speed, Mathf.SmoothStep(0f, 1f, down), Mathf.SmoothStep(0f, 1f, helping));
            if (spot != null && !crawling) PoseEntering(spot, hiding.Depth);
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
            Dangle(change, step);
            effort = Mathf.MoveTowards(effort, speed > 4.2f ? 1f : 0f, dt * (speed > 4.2f ? 0.22f : 0.12f));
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
        /// El puño esculpido rodea un mango que cruza la palma (perpendicular al antebrazo en reposo). Para que rodee de verdad
        /// la linterna, la muñeca gira hasta que ese mango quede a lo largo de la linterna y el puño se coloca sobre su eje.
        /// Sin esto la linterna salía por el dorso o atravesaba los dedos.
        /// </summary>
        private void GripTorch()
        {
            Vector3 along = transform.InverseTransformDirection(handRig.Body.forward);
            Vector3 handle = transform.InverseTransformPoint(handRig.BodyTorch);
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
                Vector3 wrist = handle - down * FistReach;
                // Como en HandRig: la muñeca nunca tan cerca del hombro que el codo se pliegue hacia atrás.
                Vector3 shoulder = Local(CharacterBone.RightUpperArm);
                float need = LegLength((int)CharacterBone.RightUpperArm) * HandRig.ArmOpen;
                Vector2 flat = new Vector2(wrist.x - shoulder.x, wrist.z - shoulder.z);
                if ((wrist - shoulder).magnitude < need && flat.magnitude < need)
                    wrist.y = Mathf.Min(wrist.y, shoulder.y - Mathf.Sqrt(need * need - flat.sqrMagnitude));
                Solve(CharacterBone.RightUpperArm, wrist, new Vector3(0.7f, -0.8f, -0.55f));
                if (pass == 0) continue;
                var turn = Quaternion.LookRotation(along, -down) * Quaternion.Inverse(Quaternion.LookRotation(restFront, -restDown));
                Rotate(CharacterBone.RightHand, turn);
            }
        }

        /// <summary>De la muñeca al centro del puño, donde pasa el mango (medido en el guante esculpido).</summary>
        private const float FistReach = 0.065f;

        /// <summary>Largo de una extremidad de dos huesos (pierna o brazo) en reposo.</summary>
        private float LegLength(int upper) => Vector3.Distance(rest[upper], rest[upper + 1]) + Vector3.Distance(rest[upper + 1], rest[upper + 2]);

        private float PlantedHipHeight(Vector3 hips, Vector3 foot, CharacterBone upper)
        {
            Vector3 root = hips + rest[(int)upper] - rest[0];
            float flat = new Vector2(foot.x - root.x, foot.z - root.z).magnitude, leg = LegLength((int)upper) * 0.975f;
            return flat < leg ? foot.y + Mathf.Sqrt(leg * leg - flat * flat) - (rest[(int)upper].y - rest[0].y) : float.MaxValue;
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

            // El eje de la bisagra es perpendicular a los dos huesos en cualquier postura: con el plano del pliegue como referencia,
            // un codo muy cerrado daba media vuelta de golpe.
            bool arm = upper == CharacterBone.LeftUpperArm || upper == CharacterBone.RightUpperArm;
            Vector3 restAxis = Vector3.Cross(rest[i + 2] - rest[i], arm ? Vector3.back : Vector3.forward), axis = Vector3.Cross(dir, bend);
            Aim(i, rest[i + 1] - rest[i], mid - root, restAxis, axis);
            Aim(i + 1, rest[i + 2] - rest[i + 1], end - mid, restAxis, axis);
            bones[i + 2].rotation = bones[i + 1].rotation;
        }

        private void Aim(int bone, Vector3 restDir, Vector3 newDir, Vector3 restAxis, Vector3 axis)
        {
            bones[bone].rotation = transform.rotation * Quaternion.LookRotation(newDir, axis) * Quaternion.Inverse(Quaternion.LookRotation(restDir, restAxis));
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
