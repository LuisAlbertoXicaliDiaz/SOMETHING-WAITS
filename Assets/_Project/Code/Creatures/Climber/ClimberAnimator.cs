using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Climber
{
    /// <summary>
    /// Animación del Trepador, en el espacio del cuerpo: la misma sirve en el suelo y boca abajo en el techo.
    /// Anda a tirones, con los codos y las rodillas por encima del tronco, y la cabeza se le da la vuelta para mirarte.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ClimberAnimator : MonoBehaviour, IPuppetAnimator
    {
        private const float CrawlDrop = 0.52f;
        private const float CrawlHandY = 0.04f, CrawlFootY = 0.06f;
        private const float CrawlHandSpread = 0.06f, CrawlFootSpread = 0.04f, CrawlFootBack = 0.24f;
        private const float CrawlStride = 0.62f, CrawlLiftScale = 0.5f;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private ClimberBody body;
        [SerializeField] private Transform root;
        [SerializeField] private Transform[] bones;

        private BoneRig rig;
        private CreatureBodyPose bodyPose;
        private Vector3 lastPosition, velocity;
        private float lastYaw, turn, phase, move, hug, coil, fall, stun, mouth, strike = 9f, screech = 9f, look, crawl;
        private Quaternion gaze = Quaternion.identity;

        /// <summary>Una mano o un pie se apoya, con esta velocidad.</summary>
        public event System.Action<float> Stepped;
        /// <summary>A quién mira (null = al frente).</summary>
        public Vector3? LookAt { get; set; }
        public Transform Bone(ClimberBone bone) => bones[(int)bone];
        public Transform Root => root;

        private void Awake()
        {
            rig = new BoneRig(root, bones);
            bodyPose = GetComponentInParent<CreatureBodyPose>();
            lastPosition = root.position;
            if (agent != null) agent.Acted += OnActed;
        }

        private void OnDestroy()
        {
            if (agent != null) agent.Acted -= OnActed;
        }

        private CreatureState puppet;
        private bool Falling => body != null && body.Falling;

        /// <summary>Copia sin agente de la cinemática final: siempre a ras de suelo.</summary>
        public void Puppet(CreatureState state, Vector3 look)
        {
            puppet = state;
            LookAt = look;
        }

        public void PuppetSlam() => OnActed(CreatureAction.Strike);

        /// <summary>Público para capturas.</summary>
        public void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Strike) strike = 0f;
            if (action == CreatureAction.Screech) screech = 0f;
        }

        /// <summary>La boca se abre hacia los lados. 0 cerrada, 1 del todo.</summary>
        public void OpenMouth(float amount)
        {
            float a = amount * 46f;
            var head = Bone(ClimberBone.Head).rotation;
            Bone(ClimberBone.CheekLeft).rotation = head * Quaternion.Euler(amount * 12f, -a, amount * -9f);
            Bone(ClimberBone.CheekRight).rotation = head * Quaternion.Euler(amount * 12f, a, amount * 9f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var state = body == null ? puppet : body.Shown ?? agent.State;
            Vector3 delta = root.position - lastPosition;
            lastPosition = root.position;
            if (delta.magnitude > 2f) delta = Vector3.zero;
            Vector3 local = root.InverseTransformDirection(delta / dt);
            local.y = 0f;
            velocity = Vector3.Lerp(velocity, Falling ? Vector3.zero : local, 1f - Mathf.Exp(-12f * dt));
            float yaw = transform.eulerAngles.y;
            turn = Mathf.Lerp(turn, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -220f, 220f), 1f - Mathf.Exp(-8f * dt));
            lastYaw = yaw;
            strike += dt;
            screech += dt;

            if (bodyPose == null) bodyPose = GetComponentInParent<CreatureBodyPose>();
            crawl = bodyPose != null ? Mathf.SmoothStep(0f, 1f, bodyPose.Amount) : 0f;

            float speed = velocity.magnitude, pace = speed + Mathf.Abs(turn) * 0.005f;
            move = Mathf.MoveTowards(move, pace > 0.15f ? 1f : 0f, dt * 6f);
            hug = Mathf.MoveTowards(hug, body != null && body.Hanging > 0.5f ? 1f : 0f, dt * 2f);
            coil = Mathf.MoveTowards(coil, state == CreatureState.Pounce && !Falling && crawl < 0.2f ? 1f : 0f, dt * (Falling ? 8f : 1.4f));
            fall = Mathf.MoveTowards(fall, Falling && crawl < 0.2f ? 1f : 0f, dt * (Falling ? 8f : 4f));
            stun = Mathf.MoveTowards(stun, state == CreatureState.Recover ? 1f : 0f, dt * 2.5f);
            float stride = Mathf.Lerp(Mathf.Lerp(0.55f, 1.15f, speed / 4f), CrawlStride, crawl), before = phase;
            // A tirones: cada paso sale disparado y se queda un instante parado.
            phase = Mathf.Repeat(phase + pace / stride * dt, 1f);
            if (move > 0.5f && Mathf.FloorToInt(before * 4f) != Mathf.FloorToInt(phase * 4f)) Stepped?.Invoke(speed);
            Pose(state, stride, dt);
        }

        private void Pose(CreatureState state, float stride, float dt)
        {
            float time = Time.time, wave = Mathf.Sin(phase * Mathf.PI * 2f) * move, breathe = Mathf.Sin(time * 2.1f);
            float tremble = coil * Mathf.Sin(time * 63f) * 0.004f + stun * Mathf.Sin(time * 31f) * 0.006f;
            float cry = screech < 1.1f ? Mathf.Sin(Mathf.Clamp01(screech / 1.1f) * Mathf.PI) : 0f;
            float lean = Mathf.Clamp(turn * 0.06f, -14f, 14f);

            // ---- Tronco: pegado a la superficie cuando cuelga o repta por el suelo del conducto ----
            float drop = -0.27f * hug * (1f - coil) + 0.06f * coil - 0.42f * stun * (1f - crawl * 0.7f) + 0.10f * fall - CrawlDrop * crawl;
            Vector3 hips = rig.Rest(0) + new Vector3(wave * 0.030f, drop + breathe * 0.005f + tremble + Mathf.Abs(wave) * 0.018f, -0.05f * coil);
            rig.Place((int)ClimberBone.Hips, hips, Quaternion.Euler((-6f * coil + 16f * stun - 20f * fall) * (1f - crawl) + 4f * crawl, wave * 11f - lean, wave * -5f));
            float quick = Mathf.Max(fall, Mathf.Max(cry, strike < 0.5f ? 1f : 0f));
            rig.Swing((int)ClimberBone.Spine, Quaternion.Euler(breathe * 0.8f + (6f * coil - 10f * stun) * (1f - crawl), -wave * 4f, wave * 3f), 6f + 4f * quick, 0.75f);
            rig.Swing((int)ClimberBone.Chest, Quaternion.Euler(breathe * 1.4f + (-10f * coil + 10f * stun + 14f * fall) * (1f - crawl) - 4f * crawl, -wave * 12f + lean, wave * 6f), 5f + 5f * quick, 0.66f);

            // ---- Cabeza ----
            Quaternion want = Quaternion.Euler(6f * stun, Mathf.Sin(time * 0.5f) * 24f + Mathf.Sin(time * 1.31f) * 12f, Mathf.Sin(time * 0.37f) * 16f);
            if (LookAt.HasValue)
            {
                Vector3 to = root.InverseTransformPoint(LookAt.Value) - rig.Local((int)ClimberBone.Head);
                if (to.sqrMagnitude > 0.01f)
                {
                    // Boca abajo, "hacia abajo" es hacia atrás para el cuello: la cabeza se le vuelca del todo.
                    want = Quaternion.FromToRotation(Vector3.forward, to.normalized);
                    want = Quaternion.RotateTowards(Quaternion.identity, want, 125f) * Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.6f) * 10f + 26f * coil);
                }
            }
            look = Mathf.MoveTowards(look, 1f, dt);
            gaze = Quaternion.Slerp(gaze, want, 1f - Mathf.Exp(-(LookAt.HasValue ? 7f : 3f) * dt));
            float snap = Twitch(time) * (1f - coil);
            var head = gaze * Quaternion.Euler(snap * 10f + cry * -18f, snap * 18f + stun * Mathf.Sin(time * 17f) * 22f, snap * 16f + Mathf.Sin(time * 83f) * cry * 5f);
            rig.Swing((int)ClimberBone.Neck, Quaternion.Slerp(Quaternion.identity, head, 0.42f), 5f + 5f * quick, 0.6f);
            rig.Swing((int)ClimberBone.Head, head, 5f + 6f * Mathf.Max(quick, Mathf.Abs(snap)), 0.5f);
            mouth = Mathf.MoveTowards(mouth, Mathf.Max(cry, state switch
            {
                CreatureState.Pounce => Falling ? 1f : 0.35f + 0.10f * Mathf.Sin(time * 23f),
                CreatureState.Stalk => 0.10f + 0.06f * Mathf.Sin(time * 5f),
                CreatureState.Recover => strike < 0.5f ? 1f : 0.30f,
                _ => 0.02f + 0.02f * breathe,
            }), dt * 6f);
            OpenMouth(mouth);

            // ---- Patas: trasera izq., delantera izq., trasera der., delantera der. ----
            Limb(ClimberBone.LeftThigh, 0, -1f, false, stride);
            Limb(ClimberBone.LeftUpperArm, 1, -1f, true, stride);
            Limb(ClimberBone.RightThigh, 2, 1f, false, stride);
            Limb(ClimberBone.RightUpperArm, 3, 1f, true, stride);
        }

        private void Limb(ClimberBone upper, int leg, float side, bool front, float stride)
        {
            int i = (int)upper;
            float p = Mathf.Repeat(phase + leg * 0.25f, 1f), along, lift = 0f;
            const float duty = 0.70f;
            float reach = stride * duty * 0.5f;
            if (p < duty) along = Mathf.Lerp(reach, -reach, p / duty);
            else
            {
                float t = (p - duty) / (1f - duty), s = 1f - Mathf.Pow(1f - t, 3f); // el paso sale disparado
                along = Mathf.Lerp(-reach, reach, s);
                lift = Mathf.Sin(t * Mathf.PI) * 0.19f * Mathf.Lerp(1f, CrawlLiftScale, crawl);
            }
            float speed = velocity.magnitude, spin = Mathf.Clamp(turn / 120f, -1f, 1f) * (1f - Mathf.Clamp01(speed));
            Vector3 stand = rig.Rest(i + 2), dir = speed > 0.1f ? velocity / speed : Vector3.forward;
            stand.x += side * (0.10f * hug + 0.06f * stun * (1f - crawl) + (front ? CrawlHandSpread : CrawlFootSpread) * crawl);
            stand.z += front ? 0.04f * hug + 0.06f * crawl : 0.16f * hug - CrawlFootBack * crawl;
            stand.y = Mathf.Lerp(stand.y, front ? CrawlHandY : CrawlFootY, crawl);
            Vector3 foot = stand + ((dir * Mathf.Clamp01(speed / 0.5f) + new Vector3(stand.z, 0f, -stand.x) * spin) * along + Vector3.up * lift) * move;
            if (front)
            {
                // A punto de soltarse, los brazos ya cuelgan hacia ti; al caer, van por delante.
                Vector3 shoulder = rig.Local(i);
                foot = Vector3.Lerp(foot, shoulder + new Vector3(side * 0.18f, 0.56f + 0.03f * Mathf.Sin(Time.time * 9f + side), 0.34f), coil * 0.9f);
                foot = Vector3.Lerp(foot, shoulder + new Vector3(side * 0.10f, -0.16f, 0.90f), fall);
                float grab = (strike < 0.45f ? 1f - strike / 0.45f : 0f) * (1f - crawl);
                foot = Vector3.Lerp(foot, new Vector3(side * 0.16f, 0.52f, 1.10f), grab);
                foot.x += side * 0.14f * stun * (1f - crawl);
            }
            else foot = Vector3.Lerp(foot, rig.Local(i) + new Vector3(side * 0.46f, -0.40f, -0.50f), fall);
            Vector3 pole = front
                ? Vector3.Lerp(new Vector3(side * 0.9f, 0.55f, -0.35f), new Vector3(side * 0.72f, 0.35f, -0.55f), crawl)
                : Vector3.Lerp(new Vector3(side * 0.55f, 1f, 0.15f), new Vector3(side * 0.38f, 0.85f, -0.25f), crawl);
            rig.Solve(i, foot, pole);
            float curl = front ? Mathf.Max(coil * 70f, fall * 35f) : 0f;
            rig.Rotate(i + 2, Quaternion.Euler(lift * 185f * move - curl, side * (front ? 8f + 14f * hug : 12f + 26f * hug), 0f));
        }

        /// <summary>Sacudidas secas, como si le faltaran fotogramas.</summary>
        private static float Twitch(float time)
        {
            float roll = Mathf.Repeat(Mathf.Sin(Mathf.Floor(time * 9f) * 12.9898f) * 43758.5453f, 1f);
            return roll > 0.90f ? (roll - 0.95f) * 18f : 0f;
        }
    }
}
