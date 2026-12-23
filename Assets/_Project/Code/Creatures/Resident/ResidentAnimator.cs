using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>
    /// Animación del Residente: pesado, encorvado, apoyado en el puño grande como en un bastón. El brazo consumido va pegado al pecho.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ResidentAnimator : MonoBehaviour, IPuppetAnimator
    {
        private const int Chest = (int)ResidentBone.Chest, Head = (int)ResidentBone.Head, Left = (int)ResidentBone.LeftUpperArm, Right = (int)ResidentBone.RightUpperArm;
        private const float CrawlHipsY = 0.44f, CrawlHipsZ = -0.34f;
        private const float CrawlHipsPitch = 78f, CrawlSpinePitch = 80f, CrawlChestPitch = 76f;
        private const float CrawlNeckPitch = 40f, CrawlHeadPitch = 8f;
        private const float CrawlRightHandX = 0.34f, CrawlRightHandY = 0.10f, CrawlRightHandZ = 0.56f;
        private const float CrawlLeftHandX = -0.32f, CrawlLeftHandY = 0.08f, CrawlLeftHandZ = 0.38f;
        private const float CrawlFootX = 0.22f, CrawlFootY = 0.07f, CrawlFootZ = -0.76f;
        private const float CrawlStride = 0.85f, CrawlStepReach = 0.18f, CrawlStepLift = 0.06f;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private Transform root;
        [SerializeField] private Transform[] bones;
        [Tooltip("La cabeza partida abierta del todo: media cabeza gira por la grieta como una puerta.")]
        [SerializeField] private Quaternion door = Quaternion.identity;

        private BoneRig rig;
        private CreatureBodyPose bodyPose;
        private Vector3 lastPosition, velocity, fistAt;
        private float lastYaw, turn, phase, move, hunt, dormant, mouth, roar = 9f, windUp = 9f, strike = 9f, doorHit = 9f, crawl;
        private Quaternion gaze = Quaternion.identity;

        /// <summary>Apoyo en el suelo: 0 y 1 los pies, 2 el puño.</summary>
        public event System.Action<int, float> Stepped;
        public Vector3? LookAt { get; set; }
        /// <summary>Capturas: estado sin criatura en red.</summary>
        public CreatureState? Shown { get; set; }
        public Transform Bone(ResidentBone bone) => bones[(int)bone];

        private void Awake()
        {
            rig = new BoneRig(root, bones);
            bodyPose = GetComponentInParent<CreatureBodyPose>();
            lastPosition = root.position;
            fistAt = rig.Rest(Right + 2);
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

        /// <summary>Copia sin agente de la cinemática final.</summary>
        public void Puppet(CreatureState state, Vector3 look)
        {
            Shown = state;
            LookAt = look;
        }

        public void PuppetSlam() => OnDoorHit();

        /// <summary>Público para capturas.</summary>
        public void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Screech) roar = 0f;
            if (action == CreatureAction.WindUp) windUp = 0f;
            if (action == CreatureAction.Strike) { strike = 0f; windUp = 9f; }
        }

        /// <summary>0 cerrada por la grieta, 1 abierta del todo.</summary>
        public void OpenJaw(float amount) => Bone(ResidentBone.Jaw).rotation = Bone(ResidentBone.Head).rotation * Quaternion.SlerpUnclamped(Quaternion.identity, door, amount);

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
            velocity = Vector3.Lerp(velocity, local, 1f - Mathf.Exp(-9f * dt));
            float yaw = root.eulerAngles.y;
            turn = Mathf.Lerp(turn, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -160f, 160f), 1f - Mathf.Exp(-7f * dt));
            lastYaw = yaw;
            roar += dt;
            windUp += dt;
            strike += dt;
            doorHit += dt;

            if (bodyPose == null) bodyPose = GetComponentInParent<CreatureBodyPose>();
            crawl = bodyPose != null ? Mathf.SmoothStep(0f, 1f, bodyPose.Amount) : 0f;

            float speed = velocity.magnitude, pace = speed + Mathf.Abs(turn) * 0.006f;
            move = Mathf.MoveTowards(move, pace > 0.15f ? 1f : 0f, dt * 4f);
            hunt = Mathf.MoveTowards(hunt, state is CreatureState.Chase or CreatureState.Attack or CreatureState.Alert ? 1f : 0f, dt * 2f);
            dormant = Mathf.MoveTowards(dormant, state == CreatureState.Listen ? 1f : 0f, dt * (state == CreatureState.Listen ? 0.7f : 2.2f));
            float stride = Mathf.Lerp(Mathf.Lerp(0.95f, 1.95f, Mathf.InverseLerp(0.8f, 4.2f, speed)), CrawlStride, crawl), before = phase;
            phase = Mathf.Repeat(phase + pace / stride * dt, 1f);
            if (move > 0.5f)
                for (int i = 0; i < 3; i++)
                {
                    float offset = i == 0 ? 0.36f : i == 1 ? 0.86f : 0.10f, a = Mathf.Repeat(before + offset, 1f), b = Mathf.Repeat(phase + offset, 1f);
                    if (b < a) Stepped?.Invoke(i, speed);
                }
            Pose(state, stride, dt);
        }

        private void Pose(CreatureState state, float stride, float dt)
        {
            float free = 1f - crawl;
            float time = Time.time, wave = Mathf.Sin(phase * Mathf.PI * 2f) * move, beat = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)) * move;
            float breathe = Mathf.Sin(time * Mathf.Lerp(1.1f, 3.2f, hunt)), cry = roar < 1.5f ? Mathf.SmoothStep(0f, 1f, roar / 0.22f) * Mathf.SmoothStep(1f, 0f, (roar - 1.0f) / 0.5f) : 0f;
            // Golpe: sube despacio, se queda un instante arriba y cae de golpe. Después, el puño clavado.
            float raise = (windUp < 2.5f ? Mathf.SmoothStep(0f, 1f, windUp / 0.62f) : 0f) * free;
            float slam = (strike < 3f ? Mathf.Clamp01(strike / 0.09f) * (1f - Mathf.SmoothStep(0f, 1f, (strike - (state == CreatureState.Recover ? 1.7f : 0.5f)) / 0.6f)) : 0f) * free;
            float stuck = slam * (strike > 0.4f ? Mathf.Sin(time * 26f) * 0.5f * Mathf.PerlinNoise(time * 3f, 2f) : 0f);
            float bang = (doorHit < 0.5f ? Mathf.Sin(Mathf.Clamp01(doorHit / 0.5f) * Mathf.PI) : 0f) * free;
            float sway = turn * 0.05f;

            Vector3 standHips = rig.Rest(0) + new Vector3(wave * 0.055f, -0.055f + beat * 0.030f + breathe * 0.006f - 0.10f * dormant - 0.20f * slam + 0.05f * raise, 0.04f * hunt - 0.06f * raise + 0.14f * slam);
            Vector3 crawlHips = new(wave * 0.03f, CrawlHipsY + beat * 0.02f + breathe * 0.004f, CrawlHipsZ);
            var standHipsRot = Quaternion.Euler(6f + 4f * hunt + 5f * dormant - 9f * raise + 16f * slam, wave * 9f - sway, wave * -5f);
            rig.Place(0, Vector3.Lerp(standHips, crawlHips, crawl), Quaternion.Slerp(standHipsRot, Quaternion.Euler(CrawlHipsPitch, wave * 6f, wave * -4f), crawl));
            var standSpine = Quaternion.Euler(11f + 4f * hunt + 8f * dormant - 15f * raise + 30f * slam - 8f * cry, wave * 3f + 12f * raise, wave * 2f + 4f * raise);
            // Es enorme: todo le llega tarde y sigue de largo, salvo cuando el puño ya cae.
            float blow = Mathf.Max(slam, bang);
            rig.Swing((int)ResidentBone.Spine, Quaternion.Slerp(standSpine, Quaternion.Euler(CrawlSpinePitch, wave * 2f, 0f), crawl), Mathf.Lerp(3.2f, 9f, blow), 0.8f);
            var standChest = Quaternion.Euler(15f + breathe * 1.6f + 5f * hunt + 13f * dormant - 24f * raise + 42f * slam - 14f * cry + 10f * bang, wave * -7f + 20f * raise - 14f * slam + stuck * 4f, wave * 4f + 6f * raise - 5f * slam);
            var chest = Quaternion.Slerp(standChest, Quaternion.Euler(CrawlChestPitch + breathe * 1.2f, -wave * 6f, wave * 3f), crawl);
            chest = rig.Swing(Chest, chest, Mathf.Lerp(2.6f, 8f, blow), 0.66f);

            // ---- Cabeza: cuelga por delante del pecho y mira al frente en el conducto ----
            Quaternion want = Quaternion.Euler(8f + 22f * dormant * free, Mathf.Sin(time * 0.31f) * 18f * (1f - dormant), 7f + Mathf.Sin(time * 0.23f) * 6f);
            if (LookAt.HasValue)
            {
                Vector3 to = root.InverseTransformPoint(LookAt.Value) - rig.Local(Head);
                if (to.z > -0.4f && to.sqrMagnitude > 0.05f) want = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(to), 62f) * Quaternion.Euler(0f, 0f, 9f);
            }
            gaze = Quaternion.Slerp(gaze, want, 1f - Mathf.Exp(-3.5f * dt));
            float tic = Twitch(time);
            var standHead = gaze * Quaternion.Euler(-16f * cry + tic * 7f, tic * 12f + Mathf.Sin(time * 41f) * cry * 3f, tic * 9f);
            var crawlHead = Quaternion.Euler(CrawlHeadPitch + tic * 5f, Mathf.Sin(time * 0.31f) * 10f + tic * 8f, 5f);
            var head = Quaternion.Slerp(standHead, crawlHead, crawl);
            rig.Swing((int)ResidentBone.Neck, Quaternion.Slerp(Quaternion.Slerp(chest, head, 0.5f), Quaternion.Euler(CrawlNeckPitch, 0f, 0f), crawl), Mathf.Lerp(2.6f, 6f, Mathf.Max(blow, cry)), 0.55f);
            rig.Swing(Head, head, Mathf.Lerp(2.8f, 7f, Mathf.Max(Mathf.Max(blow, cry), Mathf.Abs(tic))), 0.50f);
            mouth = Mathf.MoveTowards(mouth, Mathf.Max(cry, state is CreatureState.Attack ? 0.75f : state == CreatureState.Chase ? 0.62f + 0.14f * breathe : 0.30f + 0.08f * breathe), dt * 5f);
            OpenJaw(mouth);

            // ---- Piernas ----
            Leg((int)ResidentBone.LeftThigh, 0f, -1f, stride);
            Leg((int)ResidentBone.RightThigh, 0.5f, 1f, stride);

            // ---- Brazo grande: bastón de pie; apoyado en el suelo al gatear ----
            float p = Mathf.Repeat(phase + 0.74f, 1f), along, up = 0f;
            const float duty = 0.66f;
            float reach = stride * duty * 0.5f;
            if (p < duty) along = Mathf.Lerp(reach, -reach, p / duty);
            else
            {
                float t = (p - duty) / (1f - duty);
                along = Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0f, 1f, t));
                up = Mathf.Sin(t * Mathf.PI) * 0.16f;
            }
            Vector3 dir = velocity.sqrMagnitude > 0.01f ? velocity.normalized : Vector3.forward, shoulder = rig.Local(Right);
            Vector3 planted = rig.Rest(Right + 2) + new Vector3(-0.02f, -0.01f, 0.30f) + (dir * along * Mathf.Clamp01(velocity.magnitude * 2f) + Vector3.up * up) * move;
            Vector3 raised = shoulder + new Vector3(0.10f, 1.05f, -0.22f + 0.04f * Mathf.Sin(time * 34f) * raise);
            Vector3 down = new(0.10f + stuck * 0.02f, 0.30f + stuck * 0.02f, 1.28f);
            Vector3 standRightHand = Vector3.Lerp(planted, raised, raise);
            if (slam > 0f) standRightHand = Vector3.Lerp(strike < 0.12f ? raised : planted, down, slam);
            standRightHand = Vector3.Lerp(standRightHand, shoulder + new Vector3(-0.05f, 0.10f, 0.95f), bang);

            float pr = Mathf.Repeat(phase, 1f);
            float rAlong = pr < 0.64f ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, pr / 0.64f) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, (pr - 0.64f) / 0.36f);
            float rLift = pr < 0.64f ? 0f : Mathf.Sin((pr - 0.64f) / 0.36f * Mathf.PI) * CrawlStepLift;
            Vector3 crawlRightHand = new(CrawlRightHandX, CrawlRightHandY + rLift * move, CrawlRightHandZ + rAlong * move);

            rig.Solve(Right, Vector3.Lerp(standRightHand, crawlRightHand, crawl), Vector3.Lerp(new Vector3(0.9f, 0.15f, -0.45f), new Vector3(0.12f, 0.45f, -1f), crawl));
            Vector3 was = rig.Rest(Right + 2) - rig.Rest(Right + 1), now = rig.Local(Right + 2) - rig.Local(Right + 1);
            var follow = Quaternion.FromToRotation(was, now);
            float freeHand = Mathf.Clamp01(raise + slam + bang + up * 4f * move);
            rig.Rotate(Right + 2, Quaternion.Slerp(Quaternion.Slerp(Quaternion.Euler(0f, wave * 6f, 0f), follow, freeHand), Quaternion.Euler(0f, 0f, 0f), crawl));

            // ---- Brazo consumido: en el pecho de pie; apoyado en el suelo al gatear ----
            Vector3 hold = rig.Local(Chest) + chest * (new Vector3(-0.145f + 0.004f * Mathf.Sin(time * 17f), 1.345f + 0.004f * Mathf.Sin(time * 23f), 0.295f) - rig.Rest(Chest));
            Vector3 fling = rig.Local(Left) + new Vector3(-0.52f, 0.12f, 0.34f);
            float open = Mathf.Max(cry, Mathf.Max(raise, slam)) * 0.85f * free;
            Vector3 standLeftHand = Vector3.Lerp(hold, fling, open);

            float pl = Mathf.Repeat(phase + 0.5f, 1f);
            float lAlong = pl < 0.64f ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, pl / 0.64f) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, (pl - 0.64f) / 0.36f);
            float lLift = pl < 0.64f ? 0f : Mathf.Sin((pl - 0.64f) / 0.36f * Mathf.PI) * CrawlStepLift;
            Vector3 crawlLeftHand = new(CrawlLeftHandX, CrawlLeftHandY + lLift * move, CrawlLeftHandZ + lAlong * move);

            standLeftHand = rig.Reach(Left, standLeftHand, Mathf.Lerp(3f, 5f, open), 0.6f);
            rig.Solve(Left, Vector3.Lerp(standLeftHand, crawlLeftHand, crawl), Vector3.Lerp(chest * new Vector3(-0.9f, -0.45f, -0.35f), new Vector3(-0.18f, 0.40f, -1f), crawl));
            var restHand = Quaternion.LookRotation(new Vector3(-0.06f, -0.18f, 0.06f), new Vector3(-0.6f, 0.2f, 0.75f));
            var onChest = chest * Quaternion.LookRotation(new Vector3(0.80f, 0.42f, 0.10f), new Vector3(-0.15f, 0.15f, 1f)) * Quaternion.Inverse(restHand);
            var loose = Quaternion.FromToRotation(rig.Rest(Left + 2) - rig.Rest(Left + 1), rig.Local(Left + 2) - rig.Local(Left + 1));
            rig.Rotate(Left + 2, Quaternion.Slerp(Quaternion.Slerp(onChest, loose, open), Quaternion.Euler(-76f, 8f, 0f), crawl));
        }

        private void Leg(int i, float offset, float side, float stride)
        {
            float p = Mathf.Repeat(phase + offset, 1f), along, lift = 0f, roll = 0f;
            const float duty = 0.64f;
            float reach = stride * duty * 0.5f;
            if (p < duty)
            {
                along = Mathf.Lerp(reach, -reach, p / duty);
                roll = Mathf.Lerp(-14f, 26f, p / duty);
            }
            else
            {
                float t = (p - duty) / (1f - duty);
                along = Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0f, 1f, t));
                lift = Mathf.Sin(t * Mathf.PI) * 0.11f;
                roll = Mathf.Lerp(26f, -14f, t);
            }
            float speed = velocity.magnitude;
            Vector3 dir = speed > 0.1f ? velocity / speed : Vector3.forward, foot = rig.Rest(i + 2) + new Vector3(side * 0.02f, 0f, side * -0.05f);
            Vector3 standFoot = foot + (dir * along * Mathf.Clamp01(speed * 2f) + Vector3.up * (lift + Mathf.Max(0f, roll) * 0.0012f)) * move;

            float cAlong = p < duty ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, p / duty) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, Mathf.SmoothStep(0f, 1f, (p - duty) / (1f - duty)));
            float cLift = p < duty ? 0f : Mathf.Sin((p - duty) / (1f - duty) * Mathf.PI) * CrawlStepLift;
            Vector3 crawlFoot = new(side * CrawlFootX, CrawlFootY + cLift * move, CrawlFootZ + cAlong * move);

            rig.Solve(i, Vector3.Lerp(standFoot, crawlFoot, crawl), Vector3.Lerp(new Vector3(side * 0.35f, 0f, 1f), new Vector3(side * 0.18f, -0.28f, 1f), crawl));
            rig.Rotate(i + 2, Quaternion.Slerp(Quaternion.Euler(roll * move, side * 14f, 0f), Quaternion.Euler(70f, side * 8f, 0f), crawl));
        }

        private static float Twitch(float time)
        {
            float roll = Mathf.Repeat(Mathf.Sin(Mathf.Floor(time * 7f) * 78.233f) * 43758.5453f, 1f);
            return roll > 0.93f ? (roll - 0.965f) * 22f : 0f;
        }
    }
}
