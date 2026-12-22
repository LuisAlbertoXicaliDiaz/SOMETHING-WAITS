using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>Huesos de El Huésped. El orden es el del modelo generado: no cambiarlo sin regenerar los assets.</summary>
    public enum GuestBone
    {
        Hips, Spine, Chest, Neck, Neck2, Head, Jaw,
        LeftUpperArm, LeftForearm, LeftHand, LeftFingers,
        RightUpperArm, RightForearm, RightHand, RightFingers,
        LeftThigh, LeftShin, LeftFoot,
        RightThigh, RightShin, RightFoot,
    }

    /// <summary>
    /// Animación procedural de El Huésped. Casi no se mueve: lo que inquieta es que la cabeza sí, despacio y
    /// demasiado, y que a veces cambia de postura a tirones, como si faltaran fotogramas.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class GuestAnimator : MonoBehaviour, IPuppetAnimator
    {
        private const float CrawlHipsY = 0.46f, CrawlHipsZ = -0.34f;
        private const float CrawlHipsPitch = 82f, CrawlSpinePitch = 84f, CrawlChestPitch = 82f;
        private const float CrawlNeckPitch = 68f, CrawlNeck2Pitch = 46f, CrawlHeadPitch = 6f;
        private const float CrawlHandX = 0.22f, CrawlHandY = 0.08f, CrawlHandZ = 0.28f;
        private const float CrawlFootX = 0.15f, CrawlFootY = 0.07f, CrawlFootZ = -0.78f;
        private const float CrawlStride = 0.90f, CrawlStepReach = 0.18f, CrawlStepLift = 0.06f;

        [SerializeField] private Transform root;
        [SerializeField] private Transform[] bones;

        private CreatureBodyPose bodyPose;
        private Vector3[] rest;
        private Vector3 lastPosition;
        private float lean, tilt, smile, yaw, pitch, phase, walk, jerk, jerkUntil, nextJerk, hurry, reach, listen, crawl;

        /// <summary>Lado por el que se asoma: -1 izquierda, 1 derecha, 0 de pie.</summary>
        public int Side { get; set; }
        /// <summary>0 = escondido tras el marco; 1 = asomado del todo.</summary>
        public float PeekTarget { get; set; }
        /// <summary>Cuánto ladea la cabeza, 0–1.</summary>
        public float TiltTarget { get; set; }
        /// <summary>Cuánto abre la boca, 0–1.</summary>
        public float SmileTarget { get; set; }
        /// <summary>Levanta los brazos hacia delante para agarrar, 0–1.</summary>
        public float ReachTarget { get; set; }
        /// <summary>Se agacha y escucha con la cabeza vuelta, 0–1.</summary>
        public float ListenTarget { get; set; }
        /// <summary>Apoya un pie: velocidad en m/s.</summary>
        public event System.Action<float> Stepped;

        /// <summary>Lo que mira, en el mundo. Null = al frente.</summary>
        public Vector3? LookAt { get; set; }

        public Transform Bone(GuestBone bone) => bones[(int)bone];
        public float Peek => lean;

        private void Awake()
        {
            bodyPose = GetComponentInParent<CreatureBodyPose>();
            rest = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) rest[i] = root.InverseTransformPoint(bones[i].position);
        }

        /// <summary>Coloca la postura de golpe (al aparecer, y en las capturas).</summary>
        public void Snap()
        {
            lean = PeekTarget;
            tilt = TiltTarget;
            smile = SmileTarget;
            lastPosition = root.position;
            walk = 0f;
            Aim(1f);
        }

        /// <summary>Copia sin agente de la cinemática final.</summary>
        public void Puppet(CreatureState state, Vector3 look)
        {
            LookAt = look;
            ReachTarget = state == CreatureState.Chase ? 1f : 0f;
            SmileTarget = 0.7f;
            TiltTarget = state == CreatureState.Chase ? 0f : 0.6f;
        }

        public void PuppetSlam() { }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            lean = Mathf.MoveTowards(lean, PeekTarget, dt * (PeekTarget > lean ? 0.55f : 2.6f));
            tilt = Mathf.MoveTowards(tilt, TiltTarget, dt * 0.28f);
            smile = Mathf.MoveTowards(smile, SmileTarget, dt * 0.5f);
            reach = Mathf.MoveTowards(reach, ReachTarget, dt * (ReachTarget > reach ? 2.6f : 1.4f));
            listen = Mathf.MoveTowards(listen, ListenTarget, dt * 1.6f);
            Aim(1f - Mathf.Exp(-(3.5f + 5f * hurry) * dt));

            if (bodyPose == null) bodyPose = GetComponentInParent<CreatureBodyPose>();
            crawl = bodyPose != null ? Mathf.SmoothStep(0f, 1f, bodyPose.Amount) : 0f;

            float speed = (root.position - lastPosition).magnitude / dt;
            lastPosition = root.position;
            if (speed > 12f) speed = 0f;
            walk = Mathf.MoveTowards(walk, speed > 0.1f ? 1f : 0f, dt * 5f);
            hurry = Mathf.MoveTowards(hurry, Mathf.InverseLerp(2.0f, 4.6f, speed) * (1f - crawl), dt * 1.2f);
            float before = phase;
            float strideLen = Mathf.Lerp(Mathf.Lerp(1.25f, 2.3f, hurry), CrawlStride, crawl);
            phase = Mathf.Repeat(phase + speed / strideLen * dt, 1f);
            if (walk > 0.5f && (phase < before || (before < 0.5f && phase >= 0.5f))) Stepped?.Invoke(speed);

            if (Time.time > nextJerk)
            {
                nextJerk = Time.time + Random.Range(1.4f, 5f);
                jerkUntil = Time.time + Random.Range(0.06f, 0.16f);
                jerk = Random.value < 0.5f ? -1f : 1f;
            }
            Pose(Time.time < jerkUntil ? jerk : 0f);
        }

        private void Aim(float k)
        {
            Vector3 to = LookAt.HasValue ? root.InverseTransformPoint(LookAt.Value) - root.InverseTransformPoint(Bone(GuestBone.Head).position) : Vector3.forward;
            float wantedYaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -105f, 105f);
            float wantedPitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -35f, 35f);
            yaw = Mathf.Lerp(yaw, wantedYaw, k);
            pitch = Mathf.Lerp(pitch, wantedPitch, k);
        }

        private void Pose(float twitch)
        {
            float free = 1f - crawl;
            float l = (Side == 0 ? 0f : Mathf.SmoothStep(0f, 1f, lean)) * free, side = Side, up = 1f - l;
            float breath = Mathf.Sin(Time.time * 0.9f) * up;
            float step = Mathf.Sin(phase * Mathf.PI * 2f) * walk;

            // ---- Tronco: encorvado de pie; a cuatro patas dentro del conducto ----
            float bend = (24f * hurry + 14f * reach + 10f * listen) * free;
            Vector3 standHips = rest[0] + new Vector3(side * 0.10f * l + step * 0.025f * hurry, -0.035f - (0.03f + 0.05f * hurry) * Mathf.Abs(step) - 0.05f * hurry, 0f);
            Vector3 crawlHips = new(step * 0.022f, CrawlHipsY + Mathf.Abs(step) * 0.018f + breath * 0.004f, CrawlHipsZ);
            var standHipsRot = Quaternion.Euler(2f + bend * 0.25f, step * (5f + 9f * hurry), -side * 5f * l + step * 4f * hurry);
            var crawlHipsRot = Quaternion.Euler(CrawlHipsPitch, step * 6f, step * -4f);
            Set(GuestBone.Hips, Vector3.Lerp(standHips, crawlHips, crawl), Quaternion.Slerp(standHipsRot, crawlHipsRot, crawl));

            var standSpine = Quaternion.Euler(7f * up + 3f + bend * 0.6f, step * 2f, -side * 15f * l);
            Rotate(GuestBone.Spine, Quaternion.Slerp(standSpine, Quaternion.Euler(CrawlSpinePitch + breath * 0.6f, step * 2f, 0f), crawl));

            var standChest = Quaternion.Euler(13f * up + 4f + breath * 1.2f + bend, yaw * 0.10f - step * (4f + 12f * hurry), -side * 27f * l - step * 5f * hurry);
            Rotate(GuestBone.Chest, Quaternion.Slerp(standChest, Quaternion.Euler(CrawlChestPitch + breath * 1.0f, yaw * 0.10f - step * 7f, step * 3f), crawl));

            // Nunca tiene la cabeza recta; en el conducto la levanta para mirar al frente.
            float roll = (7f * up + tilt * 34f + listen * 26f + step * 9f * hurry) * (Side == 0 ? 1f : side * -0.55f) + twitch * 13f;
            var standNeck = Quaternion.Euler(26f * up + 6f + pitch * 0.2f, yaw * 0.30f, -side * 38f * l + roll * 0.35f);
            Rotate(GuestBone.Neck, Quaternion.Slerp(standNeck, Quaternion.Euler(CrawlNeckPitch + pitch * 0.15f, yaw * 0.25f, roll * 0.2f), crawl));
            var standNeck2 = Quaternion.Euler(20f * up + 4f + pitch * 0.5f, yaw * 0.62f, -side * 50f * l + roll * 0.7f);
            Rotate(GuestBone.Neck2, Quaternion.Slerp(standNeck2, Quaternion.Euler(CrawlNeck2Pitch + pitch * 0.35f, yaw * 0.50f, roll * 0.35f), crawl));
            var standHead = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(pitch + 4f + twitch * 5f, twitch * 9f, -side * 42f * l + roll);
            var crawlHead = Quaternion.Euler(0f, yaw * 0.75f, 0f) * Quaternion.Euler(CrawlHeadPitch + pitch * 0.4f + twitch * 4f, twitch * 7f, roll * 0.35f);
            var head = Quaternion.Slerp(standHead, crawlHead, crawl);
            Rotate(GuestBone.Head, head);
            Rotate(GuestBone.Jaw, head * Quaternion.Euler(2f + breath * 1.5f + 36f * smile, 0f, 0f));

            // ---- Brazos: cuelgan muertos de pie; al gatear alternan en el suelo con la pierna opuesta ----
            Arm(GuestBone.LeftUpperArm, -1f, l * (side < 0f ? 1f : 0f), step, phase + 0.5f, twitch);
            Arm(GuestBone.RightUpperArm, 1f, l * (side > 0f ? 1f : 0f), -step, phase, twitch);

            // ---- Piernas: pasos cortos de pie; rodillas y pies en el suelo al gatear ----
            Leg(GuestBone.LeftThigh, -1f, phase);
            Leg(GuestBone.RightThigh, 1f, phase + 0.5f);
        }

        private void Arm(GuestBone upper, float side, float grip, float swing, float crawlPhase, float twitch)
        {
            int i = (int)upper;
            Vector3 shoulder = root.InverseTransformPoint(bones[i].position);
            Vector3 hang = shoulder + new Vector3(side * 0.045f, -0.715f + side * 0.02f, 0.17f + swing * (0.08f + 0.16f * hurry));
            // Para agarrar: los dos brazos al frente, uno más alto que el otro, buscando la cara.
            hang = Vector3.Lerp(hang, shoulder + new Vector3(side * (0.06f - 0.12f * reach), 0.02f + side * 0.07f, 0.70f), Mathf.SmoothStep(0f, 1f, reach) * (1f - crawl));
            Vector3 jamb = new Vector3(side * 0.40f, 1.34f, 0.36f);
            Vector3 standTarget = Vector3.Lerp(hang, jamb, grip);
            Vector3 standPole = Vector3.Lerp(new Vector3(side * 0.4f, 0f, -1f), new Vector3(side * 0.2f, -1f, -0.3f), grip);

            float p = Mathf.Repeat(crawlPhase, 1f);
            float along = p < 0.62f ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, p / 0.62f) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, (p - 0.62f) / 0.38f);
            float lift = p < 0.62f ? 0f : Mathf.Sin((p - 0.62f) / 0.38f * Mathf.PI) * CrawlStepLift;
            Vector3 crawlTarget = new(side * CrawlHandX, CrawlHandY + lift * walk, CrawlHandZ + along * walk);
            Vector3 crawlPole = new(side * 0.35f, 0.25f, -1f);

            Solve(i, Vector3.Lerp(standTarget, crawlTarget, crawl), Vector3.Lerp(standPole, crawlPole, crawl));
            // Colgando, los dedos apuntan al suelo; al gatear, las palmas apoyan hacia delante.
            var down = Quaternion.Euler(-6f + twitch * 8f, side * -22f, side * 3f);
            var wrapped = Quaternion.Euler(-92f, 0f, 0f) * Quaternion.Euler(0f, 0f, side * 22f);
            var claw = Quaternion.Euler(-82f + 14f * Mathf.Sin(Time.time * 9f + side), side * -8f, side * 14f);
            var standHand = Quaternion.Slerp(Quaternion.Slerp(down, claw, reach * (1f - crawl)), wrapped, grip);
            var crawlHand = Quaternion.Euler(-82f + lift * 260f * walk, side * -6f, 0f);
            var hand = Quaternion.Slerp(standHand, crawlHand, crawl);
            bones[i + 2].rotation = root.rotation * hand;
            float drum = grip > 0.9f ? 7f * Mathf.Max(0f, Mathf.Sin(Time.time * 2.1f)) : 0f;
            float fingerCurl = Mathf.Lerp(-20f - 42f * grip + drum, -8f, crawl);
            bones[i + 3].rotation = root.rotation * hand * Quaternion.Euler(fingerCurl, 0f, 0f);
        }

        private void Leg(GuestBone upper, float side, float p)
        {
            p = Mathf.Repeat(p, 1f);
            Vector3 foot = rest[(int)upper + 2];
            float stride = 0.26f + 0.20f * hurry;
            float along = p < 0.62f ? Mathf.Lerp(stride, -stride, p / 0.62f) : Mathf.Lerp(-stride, stride, (p - 0.62f) / 0.38f);
            float lift = p < 0.62f ? 0f : Mathf.Sin((p - 0.62f) / 0.38f * Mathf.PI) * (0.045f + 0.06f * hurry);
            Vector3 standFoot = foot + new Vector3(0f, lift, along) * walk;

            float cAlong = p < 0.62f ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, p / 0.62f) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, (p - 0.62f) / 0.38f);
            float cLift = p < 0.62f ? 0f : Mathf.Sin((p - 0.62f) / 0.38f * Mathf.PI) * CrawlStepLift;
            Vector3 crawlFoot = new(side * CrawlFootX, CrawlFootY + cLift * walk, CrawlFootZ + cAlong * walk);

            Vector3 pole = Vector3.Lerp(new Vector3(side * 0.12f, 0f, 1f), new Vector3(side * 0.15f, -0.28f, 1f), crawl);
            Solve((int)upper, Vector3.Lerp(standFoot, crawlFoot, crawl), pole);
            bones[(int)upper + 2].rotation = root.rotation * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(72f, side * 5f, 0f), crawl);
        }

        // ---------------- Utilidades ----------------

        private void Set(GuestBone bone, Vector3 localPosition, Quaternion localRotation) =>
            bones[(int)bone].SetPositionAndRotation(root.TransformPoint(localPosition), root.rotation * localRotation);

        private void Rotate(GuestBone bone, Quaternion localRotation) => bones[(int)bone].rotation = root.rotation * localRotation;

        /// <summary>Cinemática inversa de dos huesos en el espacio de la raíz.</summary>
        private void Solve(int i, Vector3 target, Vector3 pole)
        {
            Vector3 origin = root.InverseTransformPoint(bones[i].position);
            Vector3 upperRest = rest[i + 1] - rest[i], lowerRest = rest[i + 2] - rest[i + 1];
            float a = upperRest.magnitude, b = lowerRest.magnitude;
            Vector3 to = target - origin;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.995f);
            Vector3 dir = to.normalized, bend = Vector3.ProjectOnPlane(pole, dir).normalized;
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            Vector3 mid = origin + dir * (a * cos) + bend * (a * Mathf.Sqrt(1f - cos * cos));
            Vector3 restBend = Vector3.ProjectOnPlane(upperRest, rest[i + 2] - rest[i]).normalized;
            Turn(i, upperRest, mid - origin, restBend, bend);
            Turn(i + 1, lowerRest, origin + dir * d - mid, restBend, bend);
        }

        private void Turn(int bone, Vector3 restDir, Vector3 newDir, Vector3 restBend, Vector3 newBend) =>
            bones[bone].rotation = root.rotation * Quaternion.LookRotation(newDir, newBend) * Quaternion.Inverse(Quaternion.LookRotation(restDir, restBend));
    }
}
