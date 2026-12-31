using System;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// Mueve a Dogdi con los movimientos de Blender: elige uno según lo que hace, lo funde con el anterior y ajusta el paso a la velocidad real.
    /// Encima solo pone dos cosas: hacia dónde mira la cabeza y si los ojos están abiertos.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class HoundAnimator : MonoBehaviour, IPuppetAnimator
    {
        private const float LidDegrees = 95f, HowlHoldFrom = 1.3f, HowlHoldTo = 1.9f, NearDistance = 8f;
        /// <summary>A un palmo de la cara, con menos brillo, se le ve el iris.</summary>
        public bool UpClose { get; set; }

        /// <summary>Muy rojo: con luz blanca, tanto brillo se vería amarillo.</summary>
        private static readonly Color EyeRed = new(1f, 0.03f, 0.015f), TeethRed = new Color(1f, 0.02f, 0.01f) * 2.2f;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        /// <summary>Cuándo pisa cada pata, en partes de una vuelta.</summary>
        private static readonly float[] TrotSteps = { 0f, 0.05f, 0.5f, 0.55f }, GallopSteps = { 0f, 0.12f, 0.48f, 0.60f };

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private Transform root;
        [SerializeField] private Transform[] bones;
        [SerializeField] private TextAsset motions;
        [SerializeField] private SkinnedMeshRenderer skin;
        [Tooltip("Brillo de los ojos abiertos. No alumbran: solo se ven.")]
        [SerializeField, Min(0f)] private float eyeGlow = 3.5f;

        private CreatureMotions library;
        private int[] slot;
        private Quaternion[] sampled, shown, from;
        private Vector3 shownHips, fromHips, lastPosition;
        private CreatureMotions.Motion now;
        private MaterialPropertyBlock block;
        private Transform neck, neck2, head, leftLid, rightLid;
        private Quaternion aim = Quaternion.identity;
        private float time, fade = 1f, fadeSeconds = 0.2f, speed, closed, actionLeft, sinceWindUp = 9f;
        private bool acting;

        /// <summary>Pata (0-3) y velocidad.</summary>
        public event Action<int, float> Stepped;
        public Vector3? LookAt { get; set; }
        public bool EyesOpen { get; set; } = true;
        /// <summary>Cuánto le brillan en rojo los dientes, de 0 a 1. Lo decide HoundSmile: solo a oscuras.</summary>
        public float SmileGlow { get; set; }
        /// <summary>0 cerrados, 1 abiertos.</summary>
        public float EyeOpenness => 1f - closed;
        public string Playing => now?.Name;
        public CreatureState? Shown { get; set; }
        public Transform Head => head;
        public CreatureMotions Library => library ??= CreatureMotions.Load(motions);

        private void Awake()
        {
            slot = Array.ConvertAll(Library.Bones, n => Array.FindIndex(bones, b => b.name == n));
            sampled = new Quaternion[slot.Length];
            shown = new Quaternion[slot.Length];
            from = new Quaternion[slot.Length];
            block = new MaterialPropertyBlock();
            (neck, neck2, head, leftLid, rightLid) = (Bone("Neck"), Bone("Neck2"), Bone("Head"), Bone("LeftLid"), Bone("RightLid"));
            lastPosition = root.position;
            now = Library["Sentado"];
            shownHips = now.Sample(0f, shown);
            if (agent != null) agent.Acted += OnActed;
        }

        private void OnDestroy()
        {
            if (agent != null) agent.Acted -= OnActed;
        }

        public Transform Bone(string name) => Array.Find(bones, b => b.name == name);

        public void Puppet(CreatureState state, Vector3 look)
        {
            Shown = state;
            LookAt = look;
        }

        public void PuppetSlam() => Act("Mordisco", 1f, 0.08f, 0.3f);

        /// <summary>Una postura concreta, sin fundido (el susto y las fotos).</summary>
        public void Hold(string motion, float at)
        {
            now = Library[motion];
            fade = 1f;
            shownHips = now.Sample(at, shown);
            aim = Quaternion.identity;
            closed = 0f;
            Write(0f);
        }

        public void OnActed(CreatureAction action)
        {
            switch (action)
            {
                case CreatureAction.Screech: Act("Ladrido", 0.7f, 0.07f); break;
                case CreatureAction.Leap: Act("Salto", 1.3f, 0.06f); break;
                case CreatureAction.WindUp:
                    sinceWindUp = 0f;
                    Act("Mordisco", 1f, 0.1f);
                    break;
                case CreatureAction.Strike:
                    if (sinceWindUp > 0.8f) Act("Mordisco", 0.66f, 0.05f, 0.34f); // muerde al final del salto
                    break;
                case CreatureAction.Growl: Act("Aviso", 3f, 0.3f); break;
                case CreatureAction.Howl: Act("Aullido", HowlSeconds, 0.35f); break;
            }
        }

        private float HowlSeconds => agent != null && agent.Definition is HoundDefinition d ? d.HowlSeconds : 4.5f;

        private void Act(string motion, float seconds, float blend, float at = 0f)
        {
            Play(motion, blend, at);
            acting = true;
            actionLeft = seconds;
        }

        private void Play(string motion, float blend, float at = 0f)
        {
            if (shown == null) return;
            Array.Copy(shown, from, shown.Length);
            fromHips = shownHips;
            fade = 0f;
            fadeSeconds = Mathf.Max(0.01f, blend);
            now = Library[motion];
            time = at;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 delta = root.position - lastPosition;
            lastPosition = root.position;
            delta.y = 0f;
            if (delta.magnitude > 2f) delta = Vector3.zero;
            speed = Mathf.Lerp(speed, delta.magnitude / dt, 1f - Mathf.Exp(-14f * dt));
            sinceWindUp += dt;

            var state = Shown ?? (agent != null ? agent.State : CreatureState.Stalk);
            Choose(state, dt);
            Advance(dt);

            shownHips = now.Sample(MotionTime, sampled);
            fade = Mathf.MoveTowards(fade, 1f, dt / fadeSeconds);
            float k = Mathf.SmoothStep(0f, 1f, fade);
            shownHips = Vector3.Lerp(fromHips, shownHips, k);
            for (int i = 0; i < shown.Length; i++) shown[i] = k < 1f ? Quaternion.Slerp(from[i], sampled[i], k) : sampled[i];
            closed = Mathf.MoveTowards(closed, EyesOpen ? 0f : 1f, dt * 7f);
            Write(state is CreatureState.Stalk ? 0.9f : state is CreatureState.Alert or CreatureState.Pounce or CreatureState.Chase or CreatureState.Attack ? 0.6f : 0f);
        }

        /// <summary>El aullido dura lo que manda la mente: se queda arriba, con la boca abierta, el tiempo que sobra.</summary>
        private float MotionTime
        {
            get
            {
                if (now.Name != "Aullido") return time;
                float hold = Mathf.Max(0.1f, HowlSeconds - (now.Seconds - (HowlHoldTo - HowlHoldFrom)));
                if (time <= HowlHoldFrom) return time;
                return time < HowlHoldFrom + hold ? Mathf.Lerp(HowlHoldFrom, HowlHoldTo, (time - HowlHoldFrom) / hold) : HowlHoldTo + time - HowlHoldFrom - hold;
            }
        }

        private void Choose(CreatureState state, float dt)
        {
            if (acting)
            {
                actionLeft -= dt;
                bool over = actionLeft <= 0f || state == CreatureState.Recover || state == CreatureState.Feed
                    || now.Name == "Salto" && actionLeft < 0.9f && state != CreatureState.Pounce
                    || now.Name == "Mordisco" && state == CreatureState.Retreat && time > 0.62f
                    || now.Name is "Aviso" or "Aullido" && speed > 0.6f;
                if (!over) return;
                acting = false;
            }
            string want;
            if (state == CreatureState.Recover) want = "Acecho";
            else if (speed > 0.35f) want = state == CreatureState.Retreat ? "Huida" : speed > 3.9f ? "Carrera" : "Trote";
            else if (state == CreatureState.Feed) want = "Comer";
            else if (state is CreatureState.Stalk && !(LookAt.HasValue && Near(LookAt.Value, Playing == "Acecho" ? NearDistance + 1.5f : NearDistance))) want = "Sentado";
            else want = "Acecho";
            if (now.Name == want) return;
            bool wasRunning = now.Metres > 0f, runs = Library[want].Metres > 0f;
            float phase = wasRunning && runs ? Mathf.Repeat(time / now.Seconds, 1f) * Library[want].Seconds : 0f;
            Play(want, want == "Sentado" ? 0.7f : runs ? 0.14f : 0.3f, phase);
        }

        private bool Near(Vector3 point, float distance) => (point - root.position).sqrMagnitude < distance * distance;

        private void Advance(float dt)
        {
            if (now.Metres <= 0f) { time += dt; return; }
            float before = Mathf.Repeat(time / now.Seconds, 1f), turn = Mathf.Min(speed / now.Metres * dt, 0.5f), after = before + turn;
            time += turn * now.Seconds;
            var steps = now.Name == "Trote" ? TrotSteps : GallopSteps;
            for (int i = 0; i < 4; i++)
                if (steps[i] >= before && steps[i] < after || steps[i] + 1f >= before && steps[i] + 1f < after) Stepped?.Invoke(i, speed);
        }

        private void Write(float look)
        {
            bones[0].localPosition = shownHips;
            for (int i = 0; i < slot.Length; i++) if (slot[i] >= 0) bones[slot[i]].localRotation = shown[i];

            var want = Quaternion.identity;
            if (LookAt.HasValue && look > 0f)
            {
                Vector3 to = LookAt.Value - head.position;
                if (Vector3.Dot(to, root.forward) > -0.2f * to.magnitude && to.sqrMagnitude > 0.05f)
                    want = Quaternion.Slerp(Quaternion.identity, Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(head.forward, to), 60f), look);
            }
            aim = Quaternion.Slerp(aim, want, 1f - Mathf.Exp(-7f * Time.deltaTime));
            neck.rotation = Quaternion.Slerp(Quaternion.identity, aim, 0.30f) * neck.rotation;
            neck2.rotation = Quaternion.Slerp(Quaternion.identity, aim, 0.35f) * neck2.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, aim, 0.35f) * head.rotation;

            leftLid.localRotation = rightLid.localRotation = Quaternion.Euler(LidDegrees * closed, 0f, 0f);
            block.SetColor(Emission, EyeRed * ((UpClose ? 1.5f : eyeGlow) * (1f - closed)));
            skin.SetPropertyBlock(block, 0);
            GlowTeeth(1f);
        }

        /// <summary>Qué parte del brillo llevan sus dientes de verdad. HoundEyeShine lo baja a cero para quien lo ve de lejos: allí ya está la sonrisa dibujada.</summary>
        public void GlowTeeth(float share)
        {
            block.SetColor(Emission, TeethRed * (UpClose ? 0f : share * SmileGlow * (1f - closed)));
            skin.SetPropertyBlock(block, 1);
        }
    }
}
