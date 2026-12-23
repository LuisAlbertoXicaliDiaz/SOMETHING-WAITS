using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>
    /// Animación del Cabrío: anda encorvado sobre patas de cabra, come en cuclillas, bala echándose atrás y embiste con los cuernos por delante.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class GoatAnimator : MonoBehaviour, IPuppetAnimator
    {
        private const int Spine = (int)GoatBone.Spine, Chest = (int)GoatBone.Chest, Neck = (int)GoatBone.Neck, Head = (int)GoatBone.Head;
        private const float CrawlHipsY = 0.48f, CrawlHipsZ = -0.36f;
        private const float CrawlHipsPitch = 78f, CrawlSpinePitch = 82f, CrawlChestPitch = 80f;
        private const float CrawlNeckPitch = 56f, CrawlHeadPitch = 20f;
        private const float CrawlHandX = 0.24f, CrawlHandY = 0.09f, CrawlHandZ = 0.34f;
        private const float CrawlHoofX = 0.20f, CrawlHoofY = 0.03f, CrawlHoofZ = -0.82f, CrawlCannonPitch = 66f;
        private const float CrawlStride = 0.90f, CrawlStepReach = 0.18f, CrawlStepLift = 0.06f;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private Transform root;
        [SerializeField] private Transform[] bones;

        private BoneRig rig;
        private CreatureBodyPose bodyPose;
        private Vector3 lastPosition, velocity;
        private Vector3[] hoofs;
        private float lastYaw, turn, phase, move, feed, coil, charge, duck, mouth, stun, nextLook, bleat = 9f, strike = 9f, crash = 9f, doorHit = 9f, crawl;
        private Quaternion gaze = Quaternion.identity;

        /// <summary>Pezuña (0 izquierda, 1 derecha) que toca el suelo, y la velocidad a la que va.</summary>
        public event System.Action<int, float> Stepped;
        /// <summary>Rasca el suelo antes de embestir.</summary>
        public event System.Action Scraped;
        public Vector3? LookAt { get; set; }
        /// <summary>Capturas: estado sin criatura en red.</summary>
        public CreatureState? Shown { get; set; }
        public Transform Bone(GoatBone bone) => bones[(int)bone];

        private void Awake()
        {
            rig = new BoneRig(root, bones);
            bodyPose = GetComponentInParent<CreatureBodyPose>();
            hoofs = new[] { new Vector3(-0.205f, 0.03f, 0.07f), new Vector3(0.205f, 0.03f, 0.07f) };
            lastPosition = root.position;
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

        /// <summary>Público para capturas y sonido.</summary>
        public void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Screech) bleat = 0f;
            if (action == CreatureAction.Strike) strike = 0f;
            if (action == CreatureAction.Crash) crash = 0f;
        }

        /// <summary>Balido suelto, sin alarma.</summary>
        public void Bleat() => bleat = 0.35f;

        public void OpenJaw(float amount) => Bone(GoatBone.Jaw).rotation = Bone(GoatBone.Head).rotation * Quaternion.Euler(amount * 40f, amount * 3f, 0f);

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
            bleat += dt;
            strike += dt;
            crash += dt;
            doorHit += dt;

            if (bodyPose == null) bodyPose = GetComponentInParent<CreatureBodyPose>();
            crawl = bodyPose != null ? Mathf.SmoothStep(0f, 1f, bodyPose.Amount) : 0f;

            float speed = velocity.magnitude, pace = speed + Mathf.Abs(turn) * 0.005f;
            move = Mathf.MoveTowards(move, pace > 0.15f ? 1f : 0f, dt * 5f);
            feed = Mathf.MoveTowards(feed, state == CreatureState.Feed ? 1f : 0f, dt * (state == CreatureState.Feed ? 0.9f : 3f));
            float before = coil;
            coil = Mathf.MoveTowards(coil, state == CreatureState.Attack ? 1f : 0f, dt * (state == CreatureState.Attack ? 1.25f : 5f));
            if ((before < 0.45f && coil >= 0.45f) || (before < 0.85f && coil >= 0.85f)) Scraped?.Invoke();
            charge = Mathf.MoveTowards(charge, state == CreatureState.Pounce ? 1f : 0f, dt * (state == CreatureState.Pounce ? 8f : 2.5f));
            stun = crash < 3.4f ? Mathf.SmoothStep(0f, 1f, crash / 0.12f) * Mathf.SmoothStep(1f, 0f, (crash - 2.7f) / 0.7f) : 0f;
            if (Time.time >= nextLook)
            {
                // Con los cuernos no cabe de pie por una puerta: agacha la cabeza antes de llegar.
                nextLook = Time.time + 0.1f;
                low = Mathf.Min(Headroom.Around(root.position, 0.35f, 3f, root), Headroom.Above(root.position + root.forward * 0.9f, 3f, root)) < 2.55f;
            }
            duck = Mathf.MoveTowards(duck, low ? 1f : 0f, dt * 3.5f);

            float stride = Mathf.Lerp(Mathf.Lerp(0.85f, 2.9f, Mathf.InverseLerp(0.8f, 8.5f, speed)), CrawlStride, crawl), was = phase;
            phase = Mathf.Repeat(phase + pace / stride * dt, 1f);
            if (move > 0.5f)
                for (int i = 0; i < 2; i++)
                    if (Mathf.Repeat(phase + i * 0.5f, 1f) < Mathf.Repeat(was + i * 0.5f, 1f)) Stepped?.Invoke(i, speed);
            Pose(state, stride, dt);
        }

        private bool low;

        private void Pose(CreatureState state, float stride, float dt)
        {
            float free = 1f - crawl;
            float time = Time.time, wave = Mathf.Sin(phase * Mathf.PI * 2f) * move, beat = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)) * move, speed = velocity.magnitude;
            float run = Mathf.InverseLerp(2f, 4f, speed) * (1f - charge) * free, breathe = Mathf.Sin(time * Mathf.Lerp(1.5f, 4f, Mathf.Max(run, coil)));
            float cry = (bleat < 1.5f ? Mathf.SmoothStep(0f, 1f, bleat / 0.25f) * Mathf.SmoothStep(1f, 0f, (bleat - 1.05f) / 0.4f) : 0f) * free;
            float gore = (strike < 1.2f ? Mathf.Clamp01(strike / 0.10f) * Mathf.SmoothStep(1f, 0f, (strike - 0.35f) / 0.7f) : 0f) * free;
            float bang = (doorHit < 0.45f ? Mathf.Sin(Mathf.Clamp01(doorHit / 0.45f) * Mathf.PI) : 0f) * free, ram = Mathf.Max(charge * (1f - gore), Mathf.Max(coil, bang)) * free;
            float scrape = (coil > 0.2f && charge < 0.5f ? coil : 0f) * free, reel = stun * Mathf.Sin(time * 5.1f) * free;
            float chew = feed * Mathf.PerlinNoise(time * 2.3f, 4f) * free, tug = feed * Mathf.Max(0f, Mathf.Sin(time * 1.7f) * Mathf.Sin(time * 0.43f) - 0.35f) * free;

            Vector3 standHips = rig.Rest(0) + new Vector3(wave * 0.035f + reel * 0.09f,
                -0.035f + beat * 0.035f + breathe * 0.006f - 0.50f * feed - 0.15f * scrape - 0.10f * charge - 0.06f * duck - 0.07f * run + 0.04f * cry - 0.26f * stun,
                -0.03f - 0.05f * run - 0.16f * feed - 0.14f * scrape - 0.12f * charge - 0.10f * stun);
            Vector3 crawlHips = new(wave * 0.025f, CrawlHipsY + beat * 0.02f + breathe * 0.004f, CrawlHipsZ);
            var standHipsRot = Quaternion.Euler(8f + 12f * feed + 14f * scrape + 24f * charge + 6f * duck - 8f * cry - 12f * gore + 8f * stun, wave * 7f, wave * -4f + reel * 5f);
            rig.Place(0, Vector3.Lerp(standHips, crawlHips, crawl), Quaternion.Slerp(standHipsRot, Quaternion.Euler(CrawlHipsPitch, wave * 6f, wave * -4f), crawl));
            var standSpine = Quaternion.Euler(17f + 22f * feed + 22f * scrape + 32f * charge + 10f * duck + 15f * run - 20f * cry - 34f * gore + 10f * stun, wave * 2f, wave * 2f + reel * 7f);
            float blow = Mathf.Max(gore, Mathf.Max(charge, bang));
            rig.Swing(Spine, Quaternion.Slerp(standSpine, Quaternion.Euler(CrawlSpinePitch, wave * 2f, 0f), crawl), Mathf.Lerp(4f, 9f, blow), 0.78f);
            var standChest = Quaternion.Euler(25f + breathe * 1.5f + 34f * feed + 30f * scrape + 40f * charge + 17f * duck + 20f * run - 38f * cry - 52f * gore + 12f * stun - 9f * tug, wave * -8f + turn * 0.04f, wave * 3f + reel * 9f);
            var chest = Quaternion.Slerp(standChest, Quaternion.Euler(CrawlChestPitch + breathe * 1.2f, -wave * 6f, wave * 3f), crawl);
            chest = rig.Swing(Chest, chest, Mathf.Lerp(3.4f, 9f, blow), 0.66f);

            // ---- Cabeza: en el conducto baja el cuello y echa los cuernos atrás para pasar por debajo del techo ----
            var want = Quaternion.Euler(6f + Mathf.Sin(time * 0.5f) * 4f, Mathf.Sin(time * 0.37f) * 24f, Mathf.Sin(time * 0.29f) * 5f);
            if (LookAt.HasValue)
            {
                Vector3 to = root.InverseTransformPoint(LookAt.Value) - rig.Local(Head);
                // Ladea la cabeza para mirar con un ojo, como hacen las cabras.
                if (to.z > -0.4f && to.sqrMagnitude > 0.05f) want = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(to), 70f) * Quaternion.Euler(0f, 14f, 13f);
            }
            gaze = Quaternion.Slerp(gaze, want, 1f - Mathf.Exp(-5f * dt));
            var standHead = Quaternion.Slerp(gaze, Quaternion.Euler(74f + 10f * chew - 22f * tug, Mathf.Sin(time * 1.9f) * 9f + tug * Mathf.Sin(time * 19f) * 14f, Mathf.Sin(time * 1.3f) * 8f), feed * free);
            standHead = Quaternion.Slerp(standHead, Quaternion.Euler(70f, Mathf.Sin(time * 9f) * 5f * scrape, 0f), ram);
            standHead = Quaternion.Slerp(standHead, Quaternion.Euler(-34f + Mathf.Sin(time * 52f) * 2.5f, Mathf.Sin(time * 47f) * 3f, 6f), Mathf.Max(cry * 0.85f, gore));
            standHead = Quaternion.Slerp(standHead, Quaternion.Euler(48f + Mathf.Sin(time * 6.3f) * 12f, Mathf.Sin(time * 7.7f) * 26f, Mathf.Sin(time * 5.9f) * 22f), stun * free);
            standHead = Quaternion.Slerp(standHead, Quaternion.Euler(34f, 0f, 0f) * standHead, duck * (1f - ram) * (1f - feed) * free);
            var crawlHead = Quaternion.Euler(CrawlHeadPitch + Mathf.Sin(time * 0.5f) * 3f, Mathf.Sin(time * 0.37f) * 12f, Mathf.Sin(time * 0.29f) * 4f);
            var head = Quaternion.Slerp(standHead, crawlHead, crawl);
            // El cuello baja con la cabeza: al embestir o gatear la lleva por delante del pecho, no encima.
            float bow = Mathf.Max(ram, Mathf.Max(feed * free, Mathf.Max(duck * 0.45f * free, stun * 0.6f * free))) * (1f - cry) * (1f - gore);
            var standNeck = Quaternion.Slerp(Quaternion.Slerp(Quaternion.Euler(10f, 0f, 0f), standHead, 0.35f), Quaternion.Euler(64f, 0f, 0f), bow);
            // Los cuernos pesan: la cabeza se bambolea con cada pezuña y tarda en pararse.
            head = Quaternion.Euler(beat * 5f * (1f - charge), 0f, wave * 4f * (1f - charge)) * head;
            float alive = Mathf.Max(blow, Mathf.Max(cry, stun * free));
            rig.Swing(Neck, Quaternion.Slerp(standNeck, Quaternion.Euler(CrawlNeckPitch, 0f, 0f), crawl), Mathf.Lerp(3.2f, 8f, alive), 0.58f);
            rig.Swing(Head, head, Mathf.Lerp(3f, 9f, alive), 0.48f);
            float target = Mathf.Max(cry * (0.75f + 0.25f * Mathf.Sin(time * 58f)), Mathf.Max(gore * 0.9f, Mathf.Max(charge * 0.35f, Mathf.Max(chew * 0.45f, 0.03f + 0.03f * breathe + 0.12f * stun + 0.10f * run))));
            mouth = Mathf.MoveTowards(mouth, target, dt * 9f);
            OpenJaw(mouth);

            for (int i = 0; i < 2; i++)
            {
                Leg(i, stride, scrape);
                Arm(i, chest, wave, run, cry, gore, scrape, tug, time);
            }
        }

        private void Arm(int i, Quaternion chest, float wave, float run, float cry, float gore, float scrape, float tug, float time)
        {
            int b = (int)(i == 0 ? GoatBone.LeftUpperArm : GoatBone.RightUpperArm);
            float s = i == 0 ? -1f : 1f, swing = wave * s;
            Vector3 shoulder = rig.Local(b);
            Vector3 hang = shoulder + new Vector3(s * (0.20f + 0.16f * run), -0.70f + 0.20f * run, 0.10f + swing * (0.16f + 0.20f * run) + 0.26f * run);
            Vector3 eat = new(s * 0.10f + 0.02f * Mathf.Sin(time * 2f + i), 0.10f + (0.30f + 0.06f * Mathf.Sin(time * 3f)) * Mathf.Clamp01(tug * 2f), 0.50f + 0.05f * Mathf.Sin(time * 1.4f + i * 2f));
            Vector3 back = shoulder + new Vector3(s * 0.34f, -0.30f, -0.58f + swing * 0.12f), wide = shoulder + new Vector3(s * 0.66f, -0.10f + 0.03f * Mathf.Sin(time * 31f), 0.22f), floor = new(s * 0.36f, 0.06f, 0.55f);
            Vector3 standHand = Vector3.Lerp(hang, eat, feed * (1f - crawl));
            standHand = Vector3.Lerp(standHand, back, Mathf.Max(charge, scrape * 0.9f) * (1f - crawl));
            standHand = Vector3.Lerp(standHand, wide, Mathf.Max(cry, gore));
            standHand = Vector3.Lerp(standHand, floor, stun * (1f - crawl));

            float p = Mathf.Repeat(phase + (i == 0 ? 0.5f : 0f), 1f);
            float along = p < 0.62f ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, p / 0.62f) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, (p - 0.62f) / 0.38f);
            float lift = p < 0.62f ? 0f : Mathf.Sin((p - 0.62f) / 0.38f * Mathf.PI) * CrawlStepLift;
            standHand = rig.Reach(b, standHand, Mathf.Lerp(2f, 6f, Mathf.Max(Mathf.Max(charge, scrape), Mathf.Max(cry, gore))), 0.5f);
            Vector3 crawlHand = new(s * CrawlHandX, CrawlHandY + lift * move, CrawlHandZ + along * move);

            rig.Solve(b, Vector3.Lerp(standHand, crawlHand, crawl), Vector3.Lerp(new Vector3(s * 0.8f, 0.15f, -0.8f), new Vector3(s * 0.35f, 0.22f, -1f), crawl));
            var follow = Quaternion.FromToRotation(rig.Rest(b + 2) - rig.Rest(b + 1), rig.Local(b + 2) - rig.Local(b + 1));
            var standRot = follow * Quaternion.Euler(-12f * (1f - stun) + 6f * Mathf.Sin(time * 1.1f + i), 0f, 0f);
            var crawlRot = Quaternion.Euler(-76f + lift * 220f * move, s * -6f, 0f);
            rig.Rotate(b + 2, Quaternion.Slerp(standRot, crawlRot, crawl));
        }

        private void Leg(int i, float stride, float scrape)
        {
            int b = (int)(i == 0 ? GoatBone.LeftThigh : GoatBone.RightThigh);
            float s = i == 0 ? -1f : 1f, p = Mathf.Repeat(phase + i * 0.5f, 1f), duty = Mathf.Lerp(0.62f, 0.38f, Mathf.InverseLerp(1.5f, 7f, velocity.magnitude)), reach = stride * duty * 0.5f, along, lift = 0f, pitch;
            if (p < duty)
            {
                float t = p / duty;
                along = Mathf.Lerp(reach, -reach, t);
                pitch = Mathf.Lerp(-16f, 30f, t * t);
            }
            else
            {
                float t = (p - duty) / (1f - duty), fold = Mathf.Sin(t * Mathf.PI);
                along = Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0f, 1f, t));
                lift = fold * Mathf.Lerp(0.13f, 0.34f, Mathf.InverseLerp(1.5f, 8f, velocity.magnitude));
                pitch = Mathf.Lerp(30f, -16f, t) + fold * 38f;
            }
            float speed = velocity.magnitude;
            Vector3 dir = speed > 0.1f ? velocity / speed : Vector3.forward, hoof = hoofs[i] + new Vector3(s * (0.10f * feed + 0.05f * scrape + 0.10f * stun), 0f, s * 0.06f * (1f - move));
            hoof += (dir * along * Mathf.Clamp01(speed * 2f) + Vector3.up * lift) * move;
            pitch *= move;
            if (i == 1 && scrape > 0f)
            {
                // Rasca con la derecha: dos tirones hacia atrás.
                float k = Mathf.Repeat(Time.time * 2.5f, 1f), pull = k < 0.35f ? k / 0.35f : 1f - (k - 0.35f) / 0.65f;
                hoof += new Vector3(0f, (k < 0.35f ? Mathf.Sin(k / 0.35f * Mathf.PI) * 0.10f : 0f), Mathf.Lerp(-0.30f, 0.16f, pull)) * scrape;
                pitch += Mathf.Lerp(30f, 0f, pull) * scrape;
            }
            pitch += 26f * feed + 10f * stun;

            float cAlong = p < 0.62f ? Mathf.Lerp(CrawlStepReach, -CrawlStepReach, p / 0.62f) : Mathf.Lerp(-CrawlStepReach, CrawlStepReach, (p - 0.62f) / 0.38f);
            float cLift = p < 0.62f ? 0f : Mathf.Sin((p - 0.62f) / 0.38f * Mathf.PI) * CrawlStepLift;
            Vector3 crawlHoof = new(s * CrawlHoofX, CrawlHoofY + cLift * move, CrawlHoofZ + cAlong * move);
            hoof = Vector3.Lerp(hoof, crawlHoof, crawl);
            pitch = Mathf.Lerp(pitch, CrawlCannonPitch, crawl);

            // La caña gira sobre la pezuña; el corvejón sale de ahí y el resto lo resuelve la cinemática.
            var cannon = Quaternion.Euler(pitch, s * 7f, 0f);
            Vector3 hock = hoof + cannon * (rig.Rest(b + 2) - hoofs[i]);
            rig.Solve(b, hock, Vector3.Lerp(new Vector3(s * (0.22f + 0.5f * feed), 0f, 1f), new Vector3(s * 0.18f, -0.22f, 1f), crawl));
            rig.Rotate(b + 2, cannon);
        }
    }
}
