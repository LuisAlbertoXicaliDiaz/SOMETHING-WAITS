using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Swine
{
    /// <summary>
    /// El Carnicero anda a cuatro patas con el hocico en el suelo, bamboleando la tripa. Cuando ha encontrado a alguien se pone de pie,
    /// hueso a hueso, y sigue andando sobre dos con la pezuña por delante. La postura de reposo del modelo es la de cuatro patas.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class SwineAnimator : MonoBehaviour, IPuppetAnimator
    {
        private const int Spine = (int)SwineBone.Spine, Chest = (int)SwineBone.Chest, Neck = (int)SwineBone.Neck, Head = (int)SwineBone.Head;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private Transform root;
        [SerializeField] private Transform[] bones;

        private BoneRig rig;
        private CreatureBodyPose bodyPose;
        private Vector3 lastPosition, velocity;
        private float lastYaw, turn, phase, move, up, sniff, feed, hunt, duck, mouth, crawl, fall, nextLook;
        private float squeal = 9f, windUp = 9f, strike = 9f, doorHit = 9f, grunt = 9f;
        private bool low;
        private Vector3 jawRest;
        private Quaternion gaze = Quaternion.identity;

        /// <summary>Extremidad que toca el suelo (0 pie izq., 1 mano izq., 2 pie der., 3 pezuña) y la velocidad.</summary>
        public event System.Action<int, float> Stepped;
        public Vector3? LookAt { get; set; }
        /// <summary>Capturas y copias: estado sin criatura en red.</summary>
        public CreatureState? Shown { get; set; }
        /// <summary>0 a cuatro patas, 1 de pie.</summary>
        public float Upright => up;
        public Transform Bone(SwineBone bone) => bones[(int)bone];

        private void Awake()
        {
            rig = new BoneRig(root, bones);
            jawRest = Bone(SwineBone.Jaw).localPosition;
            bodyPose = GetComponentInParent<CreatureBodyPose>();
            lastPosition = root.position;
            lastYaw = root.eulerAngles.y;
            if (agent == null) return; // copia de la cinemática
            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
        }

        private void OnDestroy()
        {
            if (agent == null) return;
            agent.Acted -= OnActed;
            agent.DoorHit -= OnDoorHit;
        }

        private void OnDoorHit() => doorHit = 0f;

        public void Puppet(CreatureState state, Vector3 look)
        {
            Shown = state;
            LookAt = look;
            up = 1f; // en la cinemática final ya llega de pie
        }

        public void PuppetSlam() => OnDoorHit();

        public void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Screech) squeal = 0f;
            if (action == CreatureAction.WindUp) windUp = 0f;
            if (action == CreatureAction.Strike) { strike = 0f; windUp = 9f; }
        }

        /// <summary>Gruñido suelto: un tirón de cabeza.</summary>
        public void Grunt() => grunt = 0f;

        /// <summary>Se desencaja: baja y sale hacia delante a la vez que gira. Solo girando se metería en el cuello.</summary>
        public void OpenJaw(float amount)
        {
            Bone(SwineBone.Jaw).localPosition = jawRest + new Vector3(0f, -0.042f, 0.036f) * amount;
            Bone(SwineBone.Jaw).rotation = Bone(SwineBone.Head).rotation * Quaternion.Euler(amount * 27f, amount * 3f, 0f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var state = Shown ?? (agent != null ? agent.State : CreatureState.Roam);
            Vector3 delta = root.position - lastPosition;
            lastPosition = root.position;
            if (delta.magnitude > 2f) delta = Vector3.zero;
            Vector3 local = root.InverseTransformDirection(delta / dt);
            local.y = 0f;
            velocity = Vector3.Lerp(velocity, local, 1f - Mathf.Exp(-12f * dt));
            float yaw = root.eulerAngles.y;
            turn = Mathf.Lerp(turn, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -200f, 200f), 1f - Mathf.Exp(-8f * dt));
            lastYaw = yaw;
            squeal += dt;
            windUp += dt;
            strike += dt;
            doorHit += dt;
            grunt += dt;

            if (bodyPose == null) bodyPose = GetComponentInParent<CreatureBodyPose>();
            crawl = bodyPose != null ? Mathf.SmoothStep(0f, 1f, bodyPose.Amount) : 0f;
            // Con un dardo se le doblan las patas y cae sobre la tripa; de pie, primero se viene abajo a cuatro patas.
            fall = bodyPose != null ? Mathf.SmoothStep(0f, 1f, bodyPose.StunAmount) : 0f;
            bool stands = fall < 0.05f && (state is CreatureState.Alert or CreatureState.Chase or CreatureState.Attack || state == CreatureState.Recover && up > 0.3f);
            up = Mathf.MoveTowards(up, stands && crawl < 0.2f ? 1f : 0f, dt * (crawl > 0.2f ? 4f : fall > 0.05f ? 1.8f : stands ? 0.85f : 0.7f));
            sniff = Mathf.MoveTowards(sniff, state is CreatureState.Roam or CreatureState.Search or CreatureState.Investigate or CreatureState.Inspect or CreatureState.Retreat ? 1f : 0f, dt * 1.5f);
            feed = Mathf.MoveTowards(feed, state == CreatureState.Feed ? 1f : 0f, dt * 1.5f);
            hunt = Mathf.MoveTowards(hunt, state is CreatureState.Chase or CreatureState.Attack ? 1f : 0f, dt * 2f);
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.1f;
                low = Mathf.Min(Headroom.Around(root.position, 0.35f, 3f, root), Headroom.Above(root.position + root.forward * 0.9f, 3f, root)) < 2.45f;
            }
            duck = Mathf.MoveTowards(duck, low ? 1f : 0f, dt * 3.5f);

            float speed = velocity.magnitude, pace = speed + Mathf.Abs(turn) * 0.005f, s = Mathf.SmoothStep(0f, 1f, up);
            move = Mathf.MoveTowards(move, pace > 0.15f ? 1f : 0f, dt * 5f);
            float stride = Mathf.Lerp(Mathf.Lerp(0.95f, 1.35f, Mathf.InverseLerp(1f, 3f, speed)), Mathf.Lerp(1.05f, 2.05f, Mathf.InverseLerp(1f, 4.2f, speed)), s);
            stride = Mathf.Lerp(stride, 0.8f, crawl);
            float before = phase;
            phase = Mathf.Repeat(phase + pace / stride * dt, 1f);
            if (move > 0.5f)
                for (int leg = 0; leg < 4; leg++)
                {
                    if (up > 0.5f && (leg & 1) == 1) continue; // de pie, las manos no pisan
                    float a = Mathf.Repeat(before + leg * 0.25f, 1f), b = Mathf.Repeat(phase + leg * 0.25f, 1f);
                    if (b < a && a - b > 0.5f) Stepped?.Invoke(leg, speed);
                }
            Pose(s, stride, dt);
        }

        /// <summary>Sale de golpe y vuelve: la cabeza da tirones a destiempo, como si no fuera suya.</summary>
        private static float Tic(float time, float offset)
        {
            float cell = Mathf.Floor(time * 0.8f + offset), at = time * 0.8f + offset - cell, k = Mathf.PerlinNoise(cell * 0.73f, offset + 3.1f);
            return k > 0.56f && at < 0.16f ? Mathf.Sin(at / 0.16f * Mathf.PI) * (k > 0.66f ? 1f : -1f) : 0f;
        }

        private void Pose(float s, float stride, float dt)
        {
            float time = Time.time, wave = Mathf.Sin(phase * Mathf.PI * 2f) * move, beat = Mathf.Cos(phase * Mathf.PI * 4f) * move, q = 1f - s, free = 1f - crawl;
            float breathe = Mathf.Sin(time * Mathf.Lerp(1.5f, 4.2f, hunt)), roll = Mathf.Sin(phase * Mathf.PI * 2f + 0.8f) * move;
            float cry = squeal < 2f ? Mathf.SmoothStep(0f, 1f, (squeal - 0.25f) / 0.3f) * Mathf.SmoothStep(1f, 0f, (squeal - 1.45f) / 0.5f) : 0f;
            float raise = windUp < 1.4f ? Mathf.SmoothStep(0f, 1f, windUp / 0.45f) : 0f;
            float smash = strike < 1.1f ? Mathf.Clamp01(strike / 0.10f) * Mathf.SmoothStep(1f, 0f, (strike - 0.35f) / 0.7f) : 0f;
            float bang = doorHit < 0.45f ? Mathf.Sin(Mathf.Clamp01(doorHit / 0.45f) * Mathf.PI) : 0f, jerk = grunt < 0.35f ? Mathf.Sin(grunt / 0.35f * Mathf.PI) : 0f;
            // Al levantarse el cuerpo no sube recto: se vence a un lado y se recompone.
            float rising = Mathf.Sin(s * Mathf.PI), t1 = Tic(time, 0f), t2 = Tic(time, 40f), root1 = feed * q * free;

            // ---- Tronco ----
            Vector3 four = rig.Rest(0) + new Vector3(wave * 0.030f, beat * 0.014f + breathe * 0.006f - 0.03f * sniff - 0.38f * Mathf.Max(crawl, fall * 0.9f), 0f);
            Vector3 two = new Vector3(wave * 0.055f + rising * 0.08f, 1.00f + beat * 0.030f + breathe * 0.006f - 0.10f * duck - 0.05f * hunt - 0.05f * smash, -0.12f - 0.04f * hunt + 0.10f * smash);
            rig.Place(0, Vector3.Lerp(four, two, s), Quaternion.Slerp(Quaternion.Euler(-3f * crawl, wave * 5f, roll * 4f), Quaternion.Euler(-72f, 0f, 0f) * Quaternion.Euler(0f, roll * 5f, wave * 6f), s));
            float bend = 14f * hunt + 24f * duck + 40f * smash - 16f * raise - 13f * cry + 16f * bang;
            var spine = Quaternion.Slerp(Quaternion.Euler(breathe * 1.2f + 6f * root1, -wave * 2f, roll * -2f), Quaternion.Euler(-76f + bend * 0.5f + breathe, wave * -3f, roll * 3f + rising * 14f), s);
            rig.Swing(Spine, spine, Mathf.Lerp(3.2f, 6f, smash), 0.62f);
            var chest = Quaternion.Slerp(Quaternion.Euler(4f * sniff + 10f * root1 + breathe * 1.6f, -wave * 5f + turn * 0.03f, roll * -5f), Quaternion.Euler(-66f + bend + breathe * 2f, wave * -9f + 18f * raise - 22f * smash, roll * 4f - rising * 18f), s);
            // De pie, la tripa le cae hacia fuera y tiembla al pisar. El pecho conserva su tamaño.
            float belly = 1f + s * (0.13f + 0.012f * breathe + 0.018f * beat);
            bones[Spine].localScale = Vector3.one * belly;
            bones[Chest].localScale = Vector3.one / belly;
            chest = rig.Swing(Chest, chest, Mathf.Lerp(2.8f, 8f, Mathf.Max(smash, bang)), 0.56f);

            // ---- Cabeza ----
            var want = Quaternion.Euler(0f, Mathf.Sin(time * 0.6f) * 16f, 0f);
            if (LookAt.HasValue)
            {
                Vector3 to = root.InverseTransformPoint(LookAt.Value) - rig.Local(Head);
                if (to.z > -0.4f && to.sqrMagnitude > 0.05f) want = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(to), 65f);
            }
            gaze = Quaternion.Slerp(gaze, want, 1f - Mathf.Exp(-4f * dt));
            float sweep = Mathf.Sin(time * 1.7f) * 20f + Mathf.Sin(time * 0.61f) * 10f, snuffle = Mathf.Sin(time * 15f) * 2.6f + Mathf.Sin(time * 4.3f) * 4f;
            bool looking = LookAt.HasValue;
            float nose = sniff * (looking ? 0.35f : 1f);
            var headFour = Quaternion.Slerp(gaze, Quaternion.Euler(34f + snuffle, sweep, sweep * 0.3f), nose);
            headFour = Quaternion.Slerp(headFour, Quaternion.Euler(52f + Mathf.Sin(time * 8f) * 9f, Mathf.Sin(time * 2.9f) * 15f, Mathf.Sin(time * 6.1f) * 12f), root1);
            headFour = Quaternion.Slerp(headFour, Quaternion.Euler(4f, sweep * 0.3f, 0f), crawl);
            // De pie ladea la careta, como si le pesara.
            var headTwo = gaze * Quaternion.Euler(6f + 8f * hunt - 26f * cry - 10f * raise + 18f * smash, 0f, 13f + Mathf.Sin(time * 0.8f) * 9f + Mathf.Sin(time * 49f) * 3f * cry);
            var head = Quaternion.Slerp(headFour, headTwo, s) * Quaternion.Euler(t1 * 9f - jerk * 12f + beat * 2.5f, t2 * 16f, t1 * 20f + wave * 3f);
            // Aturdido, la careta se queda tirada de lado contra el suelo.
            head = Quaternion.Slerp(head, Quaternion.Euler(16f + breathe * 2f, 10f, 34f), fall);
            var neck = Quaternion.Slerp(Quaternion.Euler(24f * nose + 34f * root1 + 28f * crawl - jerk * 6f, sweep * 0.3f * nose, 0f), Quaternion.Euler(-34f + bend * 0.4f - 10f * cry, 0f, 5f), s);
            neck = Quaternion.Slerp(neck, Quaternion.Euler(44f + breathe * 2f, 0f, 8f), fall);
            rig.Swing(Neck, neck, Mathf.Lerp(3f, 7f, Mathf.Max(smash, jerk)), 0.55f);
            rig.Swing(Head, head, Mathf.Lerp(2.9f, 9f, Mathf.Max(Mathf.Abs(t1) + Mathf.Abs(t2), Mathf.Max(smash, jerk))), 0.42f);
            float open = Mathf.Max(cry * (0.85f + 0.15f * Mathf.Sin(time * 63f)), Mathf.Max(smash * 0.9f, Mathf.Max(hunt * (0.22f + 0.10f * breathe), Mathf.Max(root1 * 0.35f * Mathf.Abs(Mathf.Sin(time * 5f)), 0.05f + jerk * 0.30f))));
            mouth = Mathf.MoveTowards(mouth, open, dt * 8f);
            OpenJaw(mouth);

            for (int i = 0; i < 2; i++)
            {
                Leg(i, s, stride);
                Arm(i, s, stride, wave, raise, smash, bang, cry, time);
            }
        }

        /// <summary>Paso: cuánto va adelante o atrás, cuánto se levanta y cuánto rueda el pie.</summary>
        private static void Step(float p, float duty, float reach, float height, out float along, out float lift, out float tip)
        {
            if (p < duty)
            {
                float t = p / duty;
                along = Mathf.Lerp(reach, -reach, t);
                lift = 0f;
                tip = Mathf.Lerp(0f, 26f, Mathf.Clamp01((t - 0.65f) / 0.35f));
                return;
            }
            float u = (p - duty) / (1f - duty), e = u * u * (3f - 2f * u);
            along = Mathf.Lerp(-reach, reach, e);
            lift = Mathf.Sin(u * Mathf.PI) * height;
            tip = Mathf.Lerp(36f, -10f, e);
        }

        private Vector3 Travel(Vector3 stand)
        {
            float speed = velocity.magnitude, spin = Mathf.Clamp(turn / 120f, -1f, 1f) * (1f - Mathf.Clamp01(speed));
            return (speed > 0.15f ? velocity / speed : Vector3.forward) * Mathf.Clamp01(speed / 0.6f) + new Vector3(stand.z, 0f, -stand.x) * (spin * 1.2f);
        }

        private void Leg(int i, float s, float stride)
        {
            int b = (int)(i == 0 ? SwineBone.LeftThigh : SwineBone.RightThigh);
            float side = i == 0 ? -1f : 1f, duty = Mathf.Lerp(0.68f, 0.58f, s);
            Step(Mathf.Repeat(phase + i * 0.5f, 1f), duty, stride * duty * 0.5f, Mathf.Lerp(0.09f, 0.15f, s) * (1f - 0.4f * crawl), out float along, out float lift, out float tip);
            // La pierna derecha no es suya: la arrastra.
            if (i == 1) lift *= 0.55f;
            Vector3 four = rig.Rest(b + 2), two = new Vector3(side * 0.20f, four.y, -0.12f + side * 0.03f * (1f - move)), stand = Vector3.Lerp(four, two, s);
            stand.x += side * 0.03f * crawl;
            Vector3 foot = stand + (Travel(stand) * along + Vector3.up * lift) * move;
            foot.y = Mathf.Max(four.y - 0.07f * crawl, foot.y) + Mathf.Max(0f, Mathf.Sin(tip * Mathf.Deg2Rad)) * 0.10f * move;
            rig.Solve(b, foot, Vector3.Lerp(new Vector3(side * 0.55f, 0f, 1f), new Vector3(side * 0.28f, 0f, 1f), s));
            rig.Rotate(b + 2, Quaternion.Euler(tip * move, side * Mathf.Lerp(4f, 12f, s), 0f));
        }

        private void Arm(int i, float s, float stride, float wave, float raise, float smash, float bang, float cry, float time)
        {
            int b = (int)(i == 0 ? SwineBone.LeftUpperArm : SwineBone.RightUpperArm);
            float side = i == 0 ? -1f : 1f;
            Step(Mathf.Repeat(phase + 0.25f + i * 0.5f, 1f), 0.68f, stride * 0.34f, 0.09f * (1f - 0.4f * crawl), out float along, out float lift, out float tip);
            Vector3 stand = rig.Rest(b + 2);
            Vector3 four = stand + (Travel(stand) * along + Vector3.up * lift) * move;
            four.y = Mathf.Max(stand.y - 0.05f * crawl, four.y) + Mathf.Max(0f, Mathf.Sin(tip * Mathf.Deg2Rad)) * 0.07f * move;

            Vector3 shoulder = rig.Local(b);
            Vector3 two = shoulder + new Vector3(side * 0.20f, -0.76f, 0.12f + wave * side * 0.16f);
            // Persiguiendo alarga la mano humana; la pezuña la lleva lista.
            Vector3 grab = i == 0 ? shoulder + new Vector3(0.10f + 0.04f * Mathf.Sin(time * 3.1f), -0.16f + 0.05f * Mathf.Sin(time * 4.7f), 0.74f) : shoulder + new Vector3(0.22f, -0.42f, 0.42f);
            two = Vector3.Lerp(two, grab, hunt * 0.85f);
            two = Vector3.Lerp(two, shoulder + new Vector3(side * 0.52f, -0.42f + 0.03f * Mathf.Sin(time * 37f), 0.24f), cry);
            float hoof = i == 1 ? 1f : 0.45f;
            two = Vector3.Lerp(two, shoulder + new Vector3(side * 0.20f, 0.62f, 0.02f), raise * hoof);
            two = Vector3.Lerp(two, shoulder + new Vector3(-side * 0.20f, -0.40f, 0.70f), smash * hoof);
            two = Vector3.Lerp(two, shoulder + new Vector3(-side * 0.06f, 0f, 0.80f), bang);
            two = rig.Reach(b, two, Mathf.Lerp(2.4f, 9f, Mathf.Max(smash, bang)), 0.55f);

            Vector3 hand = Vector3.Lerp(four, two, s);
            rig.Solve(b, hand, Vector3.Lerp(new Vector3(side * 0.55f, 0f, -1f), new Vector3(side * 0.8f, -0.25f, -0.6f), s));
            Vector3 along2 = (rig.Local(b + 2) - rig.Local(b + 1)).normalized;
            var hang = Quaternion.LookRotation(along2, new Vector3(0f, 1f, 0.6f)) * Quaternion.Euler(12f + 6f * Mathf.Sin(time * 1.3f + i), 0f, 0f);
            rig.Rotate(b + 2, Quaternion.Slerp(Quaternion.Euler(tip * move, side * -4f, 0f), hang, s));
        }
    }
}
