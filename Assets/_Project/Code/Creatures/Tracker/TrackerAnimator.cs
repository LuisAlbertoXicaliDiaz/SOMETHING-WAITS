using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>Huesos del Rastreador. El orden es el del modelo generado: no cambiarlo sin regenerar los assets.</summary>
    public enum TrackerBone
    {
        Hips, Spine, Chest, Neck, Neck2, Head, Jaw,
        LeftUpperArm, LeftForearm, LeftHand,
        RightUpperArm, RightForearm, RightHand,
        LeftThigh, LeftShin, LeftFoot,
        RightThigh, RightShin, RightFoot,
    }

    /// <summary>
    /// Animación procedural, calculada en cada equipo con lo replicado (posición, estado y acciones).
    /// Las cuatro patas se apoyan mientras el cuerpo avanza. Trabaja en el espacio de la raíz, así que sirve
    /// igual en suelo, pared o techo.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class TrackerAnimator : MonoBehaviour, IPuppetAnimator
    {
        private const float CrawlCrouch = 0.36f;
        private const float CrawlBodyPitch = 6f, CrawlNeckPitch = 20f, CrawlHeadCounterPitch = -24f;
        private const float CrawlFootSpread = 0.08f, CrawlHandDrop = 0.07f, CrawlFootDrop = 0.10f;
        private const float CrawlStride = 0.85f, CrawlLiftScale = 0.55f;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private Transform root;
        [SerializeField] private Transform[] bones;

        private CreatureBodyPose bodyPose;
        private Vector3[] rest;
        private Vector3 lastPosition, velocity;
        private Quaternion lastRotation;
        private float phase, move, turn, run, crawl;
        private float upright, low, coil, pry;   // de pie, acechando, encogido para saltar, husmeando un escondite
        private float leap = 9f;
        private float sniff, tall, hunt;          // posturas, suavizadas
        private float screech = 9f, windUp = 9f, strike = 9f, doorHit = 9f; // segundos desde cada gesto
        private CreatureState state;

        /// <summary>Una pata acaba de apoyarse (0–3) con esta velocidad.</summary>
        public event System.Action<int, float> Stepped;
        public Transform Bone(TrackerBone bone) => bones[(int)bone];
        public float Speed => new Vector2(velocity.x, velocity.z).magnitude;

        private void Awake()
        {
            bodyPose = GetComponentInParent<CreatureBodyPose>();
            rest = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++) rest[i] = root.InverseTransformPoint(bones[i].position);
            lastPosition = root.position;
            lastRotation = root.rotation;
            if (agent == null) return;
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

        /// <summary>Gesto puntual. Público para la prueba de escalada y las capturas.</summary>
        public void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Screech) screech = 0f;
            else if (action == CreatureAction.WindUp) windUp = 0f;
            else if (action == CreatureAction.Leap) leap = 0f;
            else if (action == CreatureAction.Strike)
            {
                strike = 0f;
                windUp = 9f;
            }
        }

        /// <summary>Estado a mostrar cuando no hay agente (prueba de escalada, capturas).</summary>
        public void ShowState(CreatureState value) => state = value;

        /// <summary>Copia sin agente de la cinemática final.</summary>
        public void Puppet(CreatureState value, Vector3 look) => state = value;

        public void PuppetSlam() => OnDoorHit();

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (agent != null && agent.IsSpawned) state = agent.State;

            Vector3 delta = root.position - lastPosition;
            lastPosition = root.position;
            if (delta.magnitude > 2f) delta = Vector3.zero;
            Vector3 local = root.InverseTransformDirection(delta / dt);
            local.y = 0f;
            velocity = Vector3.Lerp(velocity, local, 1f - Mathf.Exp(-12f * dt));
            float yaw = Mathf.DeltaAngle(0f, (Quaternion.Inverse(lastRotation) * root.rotation).eulerAngles.y) / dt;
            lastRotation = root.rotation;
            turn = Mathf.Lerp(turn, Mathf.Clamp(yaw, -220f, 220f), 1f - Mathf.Exp(-8f * dt));

            screech += dt;
            windUp += dt;
            strike += dt;
            doorHit += dt;
            leap += dt;

            if (bodyPose == null) bodyPose = GetComponentInParent<CreatureBodyPose>();
            crawl = bodyPose != null ? Mathf.SmoothStep(0f, 1f, bodyPose.Amount) : 0f;

            float pace = Speed + Mathf.Abs(turn) * 0.006f; // al girar en el sitio también da pasos
            move = Mathf.MoveTowards(move, pace > 0.2f ? 1f : 0f, dt * 5f);
            run = Mathf.Lerp(run, Mathf.InverseLerp(3.1f, 4.4f, Speed) * (1f - crawl), 1f - Mathf.Exp(-5f * dt));

            bool sniffing = state is CreatureState.Track or CreatureState.Search;
            bool hunting = state is CreatureState.Chase or CreatureState.Attack or CreatureState.Recover;
            sniff = Mathf.MoveTowards(sniff, sniffing ? 1f : state == CreatureState.Roam ? 0.35f : 0f, dt * 1.8f);
            tall = Mathf.MoveTowards(tall, state == CreatureState.Investigate && crawl < 0.2f ? 0.4f : 0f, dt * 3.5f);
            upright = Mathf.MoveTowards(upright, crawl < 0.2f && (state == CreatureState.Alert || (state == CreatureState.Inspect && Speed < 0.3f)) ? (state == CreatureState.Alert ? 1f : 0.8f) : 0f, dt * (state == CreatureState.Inspect ? 0.9f : 2.4f));
            low = Mathf.MoveTowards(low, state == CreatureState.Stalk ? 1f : 0f, dt * 2f);
            coil = Mathf.MoveTowards(coil, state == CreatureState.Pounce && leap > 1f && crawl < 0.2f ? 1f : 0f, dt * (leap < 1f ? 9f : 4f));
            pry = Mathf.MoveTowards(pry, state == CreatureState.Inspect && Speed < 0.3f && crawl < 0.2f ? 1f : 0f, dt * 1.2f);
            hunt = Mathf.MoveTowards(hunt, hunting ? 1f : 0f, dt * 4f);

            float stride = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(0.95f, 1.35f, Mathf.InverseLerp(1f, 3f, Speed)), 2.15f, run), CrawlStride, crawl);
            float before = phase;
            phase = Mathf.Repeat(phase + pace / stride * dt, 1f);
            if (move > 0.5f) ReportSteps(before, phase);
            Pose(stride);
        }

        // Orden de patas: trasera izq., delantera izq., trasera der., delantera der.
        private float Offset(int leg)
        {
            float walk = leg * 0.25f;
            float gallop = leg switch { 0 => 0f, 2 => 0.12f, 1 => 0.52f, _ => 0.64f };
            return Mathf.Lerp(walk, gallop, run);
        }

        private void ReportSteps(float from, float to)
        {
            for (int leg = 0; leg < 4; leg++)
            {
                float a = Mathf.Repeat(from + Offset(leg), 1f), b = Mathf.Repeat(to + Offset(leg), 1f);
                if (b < a && a - b > 0.5f) Stepped?.Invoke(leg, Speed);
            }
        }

        private void Pose(float stride)
        {
            float time = Time.time, breathe = Mathf.Sin(time * Mathf.Lerp(1.6f, 4.5f, hunt));
            float wave = Mathf.Sin(phase * Mathf.PI * 2f);
            float gallop = run * move;

            // Gestos.
            float free = 1f - crawl;
            float cry = Pulse(screech, 0.12f, 0.75f, 0.35f);
            float rear = (windUp < 1f ? Mathf.SmoothStep(0f, 1f, windUp / 0.34f) : 0f) * free;
            float lunge = (strike < 0.9f ? Mathf.Sin(Mathf.Clamp01(strike / 0.16f) * Mathf.PI * 0.5f) * (1f - Mathf.SmoothStep(0f, 1f, (strike - 0.28f) / 0.5f)) : 0f) * free;
            float bang = (doorHit < 0.45f ? Mathf.Sin(Mathf.Clamp01(doorHit / 0.45f) * Mathf.PI) : 0f) * free;
            float up = Mathf.SmoothStep(0f, 1f, upright) * free, fly = (leap < 0.7f ? Mathf.Sin(Mathf.Clamp01(leap / 0.7f) * Mathf.PI) : 0f) * free;
            float jerk = Twitch(time, 0f) * (1f - hunt) * (1f - low), jerk2 = Twitch(time, 40f) * (1f - hunt) * (1f - low);
            float tremble = cry * Mathf.Sin(time * 71f) * 1.4f;

            // ---- Tronco ----
            float baseCrouch = 0.10f * sniff + 0.12f * hunt * (1f - gallop * 0.5f) - 0.05f * tall + 0.27f * low + 0.30f * coil - 0.05f * up - 0.22f * fly;
            float crouch = Mathf.Lerp(baseCrouch, CrawlCrouch, crawl);
            float bob = Mathf.Cos(phase * Mathf.PI * 4f) * 0.014f * move * (1f - run) + Mathf.Sin(phase * Mathf.PI * 2f + 0.6f) * 0.075f * gallop;
            Vector3 hips = rest[0] + new Vector3(wave * 0.018f * move * (1f - run), -crouch + bob + breathe * 0.004f - 0.10f * rear, -0.10f * rear + 0.34f * lunge + 0.16f * bang - 0.16f * coil + 0.10f * up);
            float pitch = (4f * sniff - 13f * tall - 24f * rear - 13f * lunge - 8f * bang + wave * 9f * gallop - 60f * up + 8f * coil - 16f * fly) * free + CrawlBodyPitch * crawl;
            float sway = wave * 5f * move * (1f - run * 0.6f), lean = Mathf.Clamp(turn * 0.05f, -9f, 9f);
            Set(TrackerBone.Hips, hips, Quaternion.Euler(pitch * 0.5f, sway - lean, -lean * 0.4f));
            Rotate(TrackerBone.Spine, Quaternion.Euler(pitch * 0.9f + breathe * 0.5f - wave * 7f * gallop, -sway * 0.2f, 0f));
            Rotate(TrackerBone.Chest, Quaternion.Euler(pitch + 5f * sniff * free + breathe * 0.8f + tremble * 0.3f, -sway + lean, lean * 0.4f));

            // ---- Cuello y cabeza: el hocico barre el suelo al rastrear; en conductos baja el cuello y mira al frente ----
            float search = Mathf.Sin(time * 2.1f) * 16f * sniff + Mathf.Sin(time * 0.7f + 1f) * 10f * (1f - hunt) * (1f - tall);
            float look = (search + lean * 2.4f) * (1f - low) * (1f - up) * Mathf.Lerp(1f, 0.35f, crawl) + jerk * 17f;
            float neck = (34f * sniff - 15f * tall - 12f * hunt - 20f * rear - 16f * lunge - 9f * cry + wave * 3f * move + pitch * 0.4f * (1f - up) - 34f * up + 22f * low + 14f * coil + 26f * pry) * free + CrawlNeckPitch * crawl;
            Rotate(TrackerBone.Neck, Quaternion.Euler(neck + tremble, look * 0.35f, 0f));
            Rotate(TrackerBone.Neck2, Quaternion.Euler(neck * 1.25f + 8f * sniff * free + tremble, look * 0.7f, 0f));
            float headPitch = (40f * sniff + 10f * tall + 8f * hunt - 4f * rear + 12f * lunge - 14f * cry - 14f * low * (1f - coil) + 12f * pry) * free + CrawlHeadCounterPitch * crawl + jerk2 * 8f + Mathf.Sin(time * 13f) * 2.2f * sniff + tremble * 1.5f;
            float tilt = Mathf.Sin(time * 0.43f) * 9f * (1f - hunt) * (1f - sniff) * (1f - up) + jerk2 * 20f + (24f + 10f * Mathf.Sin(time * 0.8f)) * pry;
            var head = Quaternion.Euler(headPitch, look, tilt + tremble);
            Rotate(TrackerBone.Head, head);
            float jaw = 2f + 3f * Mathf.Max(0f, breathe) + 34f * cry + 12f * hunt + 24f * rear + 16f * fly + 10f * up + 30f * Mathf.Clamp01(1f - strike / 0.2f);
            Rotate(TrackerBone.Jaw, head * Quaternion.Euler(jaw, 0f, 0f));

            // ---- Patas ----
            Vector3 dir = Speed > 0.15f ? velocity / Speed : Vector3.forward;
            Limb(TrackerBone.LeftThigh, 0, -1f, false, stride, dir, 0f, 0f, 0f);
            Limb(TrackerBone.RightThigh, 2, 1f, false, stride, dir, 0f, 0f, 0f);
            Limb(TrackerBone.LeftUpperArm, 1, -1f, true, stride, dir, rear * 0.35f, lunge * 0.4f, bang);
            Limb(TrackerBone.RightUpperArm, 3, 1f, true, stride, dir, rear, lunge, bang * 0.3f);
        }

        private void Limb(TrackerBone upper, int leg, float side, bool front, float stride, Vector3 dir, float rear, float lunge, float bang)
        {
            float p = Mathf.Repeat(phase + Offset(leg), 1f);
            float duty = Mathf.Lerp(0.66f, 0.38f, run), reach = stride * duty * 0.5f;
            float along, lift = 0f, roll;
            if (p < duty)
            {
                float t = p / duty;
                along = Mathf.Lerp(reach, -reach, t);
                roll = Mathf.Lerp(0f, 24f, Mathf.Clamp01((t - 0.7f) / 0.3f));
            }
            else
            {
                float t = (p - duty) / (1f - duty), s = t * t * (3f - 2f * t);
                along = Mathf.Lerp(-reach, reach, s);
                lift = Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(0.11f, 0.24f, run) * Mathf.Lerp(1f, CrawlLiftScale, crawl);
                roll = Mathf.Lerp(34f, -10f, s);
            }
            // Al girar sobre sí misma las patas siguen el arco, no la recta.
            Vector3 stand = rest[(int)upper + 2];
            float spin = Mathf.Clamp(turn / 120f, -1f, 1f) * (1f - Mathf.Clamp01(Speed));
            Vector3 travel = dir * Mathf.Clamp01(Speed / 0.6f) + new Vector3(stand.z, 0f, -stand.x) * spin * 1.2f;
            Vector3 foot = stand + (travel * along + Vector3.up * lift) * move;
            foot.x += side * (0.05f * hunt + 0.10f * low + 0.07f * coil + CrawlFootSpread * crawl);
            foot.y = Mathf.Max(0.04f, foot.y - (front ? CrawlHandDrop : CrawlFootDrop) * crawl);
            foot.y += Mathf.Max(0f, Mathf.Sin(roll * Mathf.Deg2Rad)) * 0.09f * move;
            float tip = roll * move;

            if (front)
            {
                // De pie, los brazos cuelgan; husmeando, las manos se apoyan en la puerta del escondite.
                float up = Mathf.SmoothStep(0f, 1f, upright) * (1f - crawl), fly = (leap < 0.7f ? Mathf.Sin(Mathf.Clamp01(leap / 0.7f) * Mathf.PI) : 0f) * (1f - crawl);
                Vector3 hang = root.InverseTransformPoint(bones[(int)upper].position) + new Vector3(side * 0.12f, -0.82f + 0.02f * Mathf.Sin(Time.time * 2.3f + side), 0.16f);
                hang = Vector3.Lerp(hang, new Vector3(side * 0.24f, 1.42f + 0.05f * side * Mathf.Sin(Time.time * 0.9f), 0.62f), pry);
                foot = Vector3.Lerp(foot, hang, up);
                foot = Vector3.Lerp(foot, new Vector3(side * 0.22f, 0.78f, 1.12f), fly);
                tip = Mathf.Lerp(tip, Mathf.Lerp(62f, -38f, pry), up);
                foot = Vector3.Lerp(foot, new Vector3(side * 0.36f, 0.98f, 0.52f), rear);
                foot = Vector3.Lerp(foot, new Vector3(-side * 0.05f, 1.15f, 1.42f), lunge);
                foot = Vector3.Lerp(foot, new Vector3(side * 0.12f, 1.05f, 0.95f), bang);
                tip = Mathf.Lerp(Mathf.Lerp(tip, -50f, rear), 30f, Mathf.Max(lunge, 0f));
            }
            // Los codos doblan hacia atrás; las rodillas, hacia delante.
            Solve((int)upper, foot, front ? new Vector3(side * 0.35f, 0f, -1f) : new Vector3(side * 0.30f, 0f, 1f));
            bones[(int)upper + 2].rotation = root.rotation * Quaternion.Euler(tip, side * 5f, 0f);
        }

        /// <summary>Sacudidas secas y a destiempo, como si le faltaran fotogramas.</summary>
        private static float Twitch(float time, float seed)
        {
            float beat = Mathf.Floor(time * 10f), roll = Mathf.Repeat(Mathf.Sin(beat * 12.9898f + seed) * 43758.5453f, 1f);
            return roll > 0.86f ? (roll - 0.93f) * 14f : 0f;
        }

        private static float Pulse(float t, float attack, float hold, float release) =>
            t < attack ? t / attack : t < attack + hold ? 1f : Mathf.Clamp01(1f - (t - attack - hold) / release);

        // ---------------- Utilidades ----------------

        private void Set(TrackerBone bone, Vector3 localPosition, Quaternion localRotation)
        {
            bones[(int)bone].SetPositionAndRotation(root.TransformPoint(localPosition), root.rotation * localRotation);
        }

        private void Rotate(TrackerBone bone, Quaternion localRotation) => bones[(int)bone].rotation = root.rotation * localRotation;

        /// <summary>Cinemática inversa de dos huesos en el espacio de la raíz. Parte del pliegue que ya tiene el modelo en reposo.</summary>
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
            Aim(i, upperRest, mid - origin, restBend, bend);
            Aim(i + 1, lowerRest, origin + dir * d - mid, restBend, bend);
        }

        private void Aim(int bone, Vector3 restDir, Vector3 newDir, Vector3 restBend, Vector3 newBend) =>
            bones[bone].rotation = root.rotation * Quaternion.LookRotation(newDir, newBend) * Quaternion.Inverse(Quaternion.LookRotation(restDir, restBend));
    }
}
