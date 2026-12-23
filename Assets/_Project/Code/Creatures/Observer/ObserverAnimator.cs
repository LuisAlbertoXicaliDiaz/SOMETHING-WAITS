using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Observer
{
    /// <summary>Huesos del Observador. Detrás de estos van los de cada ojo. El orden es el del modelo generado.</summary>
    public enum ObserverBone
    {
        Hips, Spine, Chest, Neck, Head, FaceLeft, FaceRight,
        LeftUpperArm, LeftForearm, LeftHand, LeftFingers,
        RightUpperArm, RightForearm, RightHand, RightFingers,
        LeftThigh, LeftShin, LeftFoot,
        RightThigh, RightShin, RightFoot,
    }

    /// <summary>
    /// Animación del Observador. Mientras lo miran el cuerpo no se mueve: se queda en el gesto que tenía a medias.
    /// Solo los ojos siguen a quien mira, cada uno por su cuenta. Entre mirada y mirada cambia de postura.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ObserverAnimator : MonoBehaviour, IPuppetAnimator
    {
        private const int Eyes = (int)ObserverBone.RightFoot + 1;
        private const float CrawlHipsY = 0.48f, CrawlHipsZ = -0.38f;
        private const float CrawlHipsPitch = 84f, CrawlSpinePitch = 85f, CrawlChestPitch = 84f;
        private const float CrawlNeckPitch = 62f, CrawlHeadPitch = 8f;
        private const float CrawlHandX = 0.24f, CrawlHandY = 0.08f, CrawlHandZ = 0.34f;
        private const float CrawlFootX = 0.16f, CrawlFootY = 0.07f, CrawlFootZ = -0.84f;
        private const float CrawlStride = 1.05f, CrawlStepReach = 0.20f, CrawlStepLift = 0.065f;

        private const float StepSlow = 1.15f, StepFast = 1.75f; // metros por zancada completa

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private Transform root;
        [SerializeField] private Transform[] bones;

        private BoneRig rig;
        private CreatureBodyPose bodyPose;
        private Quaternion[] eyeRest;
        private Vector3 lastPosition;
        private float phase, walk, near, open, tilt, crawl, pace;
        private int gesture;
        private Quaternion stillHead = Quaternion.identity;
        private CreatureState? forced;
        private Camera viewer;
        private float nextViewer;

        /// <summary>Apoya un pie: velocidad en m/s.</summary>
        public event System.Action<float> Stepped;

        public Transform Bone(ObserverBone bone) => bones[(int)bone];
        public CreatureState State => forced ?? (agent != null ? agent.State : CreatureState.Roam);
        /// <summary>La están quemando: tiembla (lo pone la presentación).</summary>
        public bool Burning { get; set; }
        /// <summary>0 lejos de cualquiera, 1 encima.</summary>
        public float Closeness { get; set; }

        private void Awake()
        {
            rig = new BoneRig(root, bones);
            bodyPose = GetComponentInParent<CreatureBodyPose>();
            eyeRest = new Quaternion[bones.Length];
            for (int i = Eyes; i < bones.Length; i++) eyeRest[i] = bones[i].localRotation;
        }

        /// <summary>Capturas: enseña un estado sin criatura en red.</summary>
        public void Show(CreatureState state, float closeness, int pose)
        {
            forced = state;
            Closeness = near = closeness;
            gesture = pose;
            open = OpenFor(state);
            lastPosition = root.position;
        }

        /// <summary>Copia sin agente de la cinemática final.</summary>
        public void Puppet(CreatureState state, Vector3 look)
        {
            if (forced != state) Show(state, 1f, 0);
        }

        public void PuppetSlam() { }

        /// <summary>0 cerrada, 1 abierta del todo: las dos mitades de la cara se separan como postigos.</summary>
        public void OpenFace(float amount)
        {
            float a = Mathf.SmoothStep(0f, 1f, amount) * 96f;
            Transform head = Bone(ObserverBone.Head);
            Bone(ObserverBone.FaceLeft).rotation = head.rotation * Quaternion.Euler(0f, -a, 0f);
            Bone(ObserverBone.FaceRight).rotation = head.rotation * Quaternion.Euler(0f, a, 0f);
        }

        private float OpenFor(CreatureState state) => state switch
        {
            CreatureState.Attack or CreatureState.Recover => 1f,
            CreatureState.Stalk => Mathf.Clamp01((near - 0.80f) * 2.5f) * 0.5f,
            _ => 0f,
        };

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var state = State;
            float speed = (root.position - lastPosition).magnitude / dt;
            lastPosition = root.position;
            if (speed > 12f) speed = 0f;
            LookWithEyes();
            if (state == CreatureState.Frozen)
            {
                if (Burning) Bone(ObserverBone.Head).localRotation = stillHead * Quaternion.Euler(Mathf.Sin(Time.time * 71f) * 0.6f, Mathf.Sin(Time.time * 93f) * 0.8f, 0f);
                return;
            }

            if (bodyPose == null) bodyPose = GetComponentInParent<CreatureBodyPose>();
            crawl = bodyPose != null ? Mathf.SmoothStep(0f, 1f, bodyPose.Amount) : 0f;

            near = Mathf.MoveTowards(near, Closeness, dt * 1.5f);
            open = Mathf.MoveTowards(open, OpenFor(state), dt * (state == CreatureState.Attack ? 3.2f : 1.2f));
            walk = Mathf.MoveTowards(walk, speed > 0.15f ? 1f : 0f, dt * 6f);
            float before = phase;
            float strideLen = Mathf.Lerp(Mathf.Lerp(StepSlow, StepFast, speed / 5f), CrawlStride, crawl);
            phase = Mathf.Repeat(phase + speed / strideLen * dt, 1f);
            if (walk > 0.5f && (phase < before || (before < 0.5f && phase >= 0.5f)))
            {
                // Cada dos pasos cambia lo que hacen los brazos: al volver a mirar, nunca está igual. Depende del sitio para que todos vean lo mismo.
                if (phase < before) gesture = Mathf.Abs(Mathf.RoundToInt(root.position.x) * 31 + Mathf.RoundToInt(root.position.z) * 17) % 4;
                Stepped?.Invoke(speed);
            }
            tilt = Mathf.MoveTowards(tilt, gesture switch { 0 => 18f, 1 => -24f, 2 => 4f, _ => 32f }, dt * 90f);
            Pose(state, speed);
            OpenFace(open);
            stillHead = Bone(ObserverBone.Head).localRotation;
        }

        private void Pose(CreatureState state, float speed)
        {
            bool fleeing = state == CreatureState.Retreat, strike = state is CreatureState.Attack or CreatureState.Recover;
            pace = Mathf.Clamp01(speed / 5f);
            float step = Mathf.Sin(phase * Mathf.PI * 2f) * walk, hurry = Mathf.InverseLerp(2f, 4.6f, speed) * (1f - crawl);
            float bend = 10f + 26f * near * walk + 22f * hurry + (fleeing ? 14f : 0f);

            Vector3 standHips = rig.Rest(0) + new Vector3(step * 0.03f, -0.03f - Mathf.Max(0.12f * near, rig.Sink((int)ObserverBone.LeftThigh, Mathf.Lerp(StepSlow, StepFast, pace) * 0.29f)) * walk + 0.025f * Mathf.Abs(step), 0f);
            Vector3 crawlHips = new(step * 0.025f, CrawlHipsY + Mathf.Abs(step) * 0.02f, CrawlHipsZ);
            rig.Place((int)ObserverBone.Hips, Vector3.Lerp(standHips, crawlHips, crawl), Quaternion.Slerp(Quaternion.Euler(bend * 0.3f, step * 9f, step * 3f), Quaternion.Euler(CrawlHipsPitch, step * 6f, step * -4f), crawl));
            float quick = strike ? 2f : 1f;
            rig.Swing((int)ObserverBone.Spine, Quaternion.Slerp(Quaternion.Euler(bend * 0.7f, step * 3f, -step * 2f), Quaternion.Euler(CrawlSpinePitch, step * 2f, 0f), crawl), 4.5f * quick, 0.75f);
            rig.Swing((int)ObserverBone.Chest, Quaternion.Slerp(Quaternion.Euler(bend * 1.15f, -step * 10f, -step * 4f), Quaternion.Euler(CrawlChestPitch, -step * 7f, step * 3f), crawl), 3.8f * quick, 0.62f);
            // La cabeza va siempre al frente, adelantada y ladeada.
            rig.Swing((int)ObserverBone.Neck, Quaternion.Slerp(Quaternion.Euler(bend * 0.9f + 12f, -step * 4f, tilt * 0.4f), Quaternion.Euler(CrawlNeckPitch, -step * 3f, tilt * 0.25f), crawl), 3.4f * quick, 0.55f);
            rig.Swing((int)ObserverBone.Head, Quaternion.Slerp(Quaternion.Euler(fleeing ? 26f : 3f, 0f, tilt * (strike ? 0.2f : 1f)), Quaternion.Euler(CrawlHeadPitch, 0f, tilt * 0.45f), crawl), 3.2f * quick, 0.45f);

            Leg(ObserverBone.LeftThigh, -1f, phase, hurry);
            Leg(ObserverBone.RightThigh, 1f, phase + 0.5f, hurry);
            Arm(ObserverBone.LeftUpperArm, -1f, step, phase + 0.5f, fleeing, strike);
            Arm(ObserverBone.RightUpperArm, 1f, -step, phase, fleeing, strike);
        }

        private void Arm(ObserverBone upper, float side, float swing, float crawlPhase, bool fleeing, bool strike)
        {
            int i = (int)upper;
            Vector3 shoulder = rig.Local(i), head = rig.Local((int)ObserverBone.Head);
            Vector3 hang = shoulder + new Vector3(side * 0.07f, -0.86f, 0.10f + swing * 0.22f);
            Vector3 front = shoulder + new Vector3(side * -0.03f, 0.10f + side * 0.10f, 0.80f);
            Vector3 cover = head + new Vector3(side * 0.07f, 0.10f, 0.24f);
            Vector3 spread = shoulder + new Vector3(side * 0.62f, 0.12f, 0.44f);

            Vector3 target = hang;
            float raised = 0f;
            if (strike) { target = front; raised = 1f; }
            else if (fleeing) { target = cover; raised = 1f; }
            else
            {
                bool right = side > 0f;
                switch (gesture)
                {
                    case 1: if (right) { target = front; raised = 1f; } break;
                    case 2: target = cover; raised = 1f; break;
                    case 3: if (!right) { target = spread; raised = 1f; } break;
                }
                // Cerca, los dos brazos buscan hacia delante.
                float grab = Mathf.SmoothStep(0f, 1f, (near - 0.55f) / 0.35f);
                target = Vector3.Lerp(target, Vector3.Lerp(spread, front, 0.6f), grab);
                raised = Mathf.Max(raised, grab);
            }

            bool covers = target == cover;
            float p = Mathf.Repeat(crawlPhase, 1f);
            float along = p < 0.58f ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, p / 0.58f) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, (p - 0.58f) / 0.42f);
            float lift = p < 0.58f ? 0f : Mathf.Sin((p - 0.58f) / 0.42f * Mathf.PI) * CrawlStepLift;
            Vector3 crawlTarget = new(side * CrawlHandX, CrawlHandY + lift * walk, CrawlHandZ + along * walk);
            Vector3 pole = Vector3.Lerp(new Vector3(side * 0.6f, -0.5f, -0.6f), new Vector3(side * 0.32f, 0.30f, -1f), crawl);

            // Los brazos cambian de gesto con peso, no de golpe; al atacar salen disparados.
            target = rig.Reach(i, target, strike ? 6f : Mathf.Lerp(1.8f, 3.4f, raised), Mathf.Lerp(0.40f, 0.72f, raised));
            rig.Solve(i, Vector3.Lerp(target, crawlTarget, crawl), pole);
            var down = Quaternion.Euler(-4f, side * -12f, side * 5f);
            var up = covers ? Quaternion.Euler(-172f, side * 24f, 0f) : Quaternion.Euler(-96f, side * -10f, side * 10f);
            var standHand = Quaternion.Slerp(down, up, raised);
            var crawlHand = Quaternion.Euler(-84f + lift * 240f * walk, side * -6f, 0f);
            var hand = Quaternion.Slerp(standHand, crawlHand, crawl);
            hand = rig.Swing(i + 2, hand, strike ? 7f : 3.5f, 0.6f);
            rig.Rotate(i + 3, hand * Quaternion.Euler(Mathf.Lerp(covers ? 8f : -14f, -6f, crawl), 0f, 0f));
        }

        private void Leg(ObserverBone upper, float side, float p, float hurry)
        {
            p = Mathf.Repeat(p, 1f);
            // Lo que avanza el cuerpo mientras el pie está apoyado: no resbala.
            float stride = Mathf.Lerp(StepSlow, StepFast, pace) * 0.58f * 0.5f;
            float roll = p < 0.58f ? Mathf.Lerp(-14f, 30f, p / 0.58f) : Mathf.Lerp(30f, -14f, (p - 0.58f) / 0.42f);
            float along = p < 0.58f ? Mathf.Lerp(stride, -stride, p / 0.58f) : Mathf.Lerp(-stride, stride, (p - 0.58f) / 0.42f);
            float lift = p < 0.58f ? 0f : Mathf.Sin((p - 0.58f) / 0.42f * Mathf.PI) * (0.10f + 0.06f * hurry);
            Vector3 standFoot = rig.Rest((int)upper + 2) + new Vector3(0f, lift + Mathf.Max(0f, roll) * 0.0024f, along) * walk;

            float cAlong = p < 0.58f ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, p / 0.58f) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, (p - 0.58f) / 0.42f);
            float cLift = p < 0.58f ? 0f : Mathf.Sin((p - 0.58f) / 0.42f * Mathf.PI) * CrawlStepLift;
            Vector3 crawlFoot = new(side * CrawlFootX, CrawlFootY + cLift * walk, CrawlFootZ + cAlong * walk);

            Vector3 pole = Vector3.Lerp(new Vector3(side * 0.25f, 0f, 1f), new Vector3(side * 0.18f, -0.28f, 1f), crawl);
            rig.Solve((int)upper, Vector3.Lerp(standFoot, crawlFoot, crawl), pole);
            rig.Rotate((int)upper + 2, Quaternion.Slerp(Quaternion.Euler((lift * 120f + roll) * walk, side * 6f, 0f), Quaternion.Euler(74f, side * 5f, 0f), crawl));
        }

        /// <summary>Cada ojo busca la cámara de este equipo con su propio retraso.</summary>
        private void LookWithEyes()
        {
            if (viewer == null || !viewer.isActiveAndEnabled)
            {
                if (Time.time < nextViewer) return;
                nextViewer = Time.time + 0.5f;
                viewer = SomethingWaits.World.ActiveCameraCache.Get();
                if (viewer == null) return;
            }
            for (int i = Eyes; i < bones.Length; i++)
            {
                var eye = bones[i];
                Quaternion straight = eye.parent.rotation * eyeRest[i];
                Quaternion look = Quaternion.LookRotation(viewer.transform.position - eye.position);
                eye.rotation = Quaternion.Slerp(eye.rotation, Quaternion.RotateTowards(straight, look, 34f), 1f - Mathf.Exp(-(3f + i % 5 * 2.5f) * Time.deltaTime));
            }
        }
    }
}
