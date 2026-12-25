using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Swine
{
    /// <summary>
    /// Lo que se oye del Carnicero y a quién mira, en cada equipo: el hocico rastreando, gruñidos, la cadena que arrastra,
    /// un chillido al ponerse de pie y la respiración detrás de la careta mientras persigue.
    /// </summary>
    public sealed class SwinePresence : MonoBehaviour
    {
        [SerializeField] private CreatureAgent agent;
        [SerializeField] private SwineAnimator animator;
        [SerializeField] private AudioSource feet;
        [SerializeField] private AudioSource throat;
        [SerializeField] private AudioSource nose;
        [SerializeField] private AudioSource breath;

        private CreatureEar ear;
        private float nextLook, nextGrunt, nextCall, nextSqueal;
        private AudioClip rooting, sniffing;
        private int gruntsLeft;

        public int GruntCount { get; private set; }
        public int SquealCount { get; private set; }

        private void Awake()
        {
            ear = new CreatureEar(0.35f);
            foreach (var (source, near, far) in new[] { (feet, 1.8f, 32f), (throat, 2.6f, 50f), (nose, 1.4f, 18f), (breath, 1.6f, 22f) })
            {
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = near;
                source.maxDistance = Mathf.Max(source.maxDistance, far);
                source.dopplerLevel = 0f;
            }
            rooting = SwineSounds.Rooting;
            sniffing = SwineSounds.Sniffing;
            Loop(nose, sniffing);
            Loop(breath, SwineSounds.Panting);
            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
            animator.Stepped += OnStepped;
            nextGrunt = Time.time + Random.Range(1f, 3f);
            nextCall = Time.time + Random.Range(6f, 12f);
        }

        private static void Loop(AudioSource source, AudioClip clip)
        {
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            if (clip != null) source.time = Random.Range(0f, clip.length * 0.9f);
            source.Play();
        }

        private void OnDestroy()
        {
            agent.Acted -= OnActed;
            agent.DoorHit -= OnDoorHit;
            animator.Stepped -= OnStepped;
        }

        private void Update()
        {
            float clarity = ear.Update(throat.transform.position, Time.deltaTime), now = Time.time;
            feet.volume = throat.volume = clarity;
            var state = agent.State;
            bool rootingNow = state == CreatureState.Feed, onFours = animator.Upright < 0.4f, stunned = agent.TryGetStun(out _, out _, out _);
            var loop = rootingNow ? rooting : sniffing;
            if (nose.clip != loop && nose.volume < 0.02f) Loop(nose, loop);
            nose.volume = Mathf.MoveTowards(nose.volume, onFours && !stunned && nose.clip == loop ? clarity * 0.9f : 0f, Time.deltaTime * 2.5f);
            breath.volume = Mathf.MoveTowards(breath.volume, !onFours && !stunned ? clarity : 0f, Time.deltaTime * 2f);

            if (now >= nextLook)
            {
                nextLook = now + 0.2f;
                animator.LookAt = state is CreatureState.Investigate or CreatureState.Alert or CreatureState.Chase or CreatureState.Attack or CreatureState.Inspect ? Nearest() : null;
            }
            if (stunned) return;
            if (now >= nextGrunt)
            {
                // En rachas, como un cerdo: dos o tres seguidos y un rato callado.
                bool more = gruntsLeft > 0;
                gruntsLeft = more ? gruntsLeft - 1 : Random.Range(1, 3);
                nextGrunt = now + (more ? Random.Range(1.3f, 2.2f) : Random.Range(2.6f, state == CreatureState.Chase ? 3.4f : 6f));
                GruntCount++;
                animator.Grunt();
                throat.pitch = Random.Range(0.92f, 1.05f);
                throat.PlayOneShot(Random.value < 0.65f ? SwineSounds.Grunt : SwineSounds.Snort, onFours ? 0.75f : 1f);
            }
            if (state == CreatureState.Chase && now >= nextSqueal)
            {
                nextSqueal = now + Random.Range(5f, 9f);
                Squeal(SwineSounds.Squeal, Random.Range(0.92f, 1.03f));
            }
            if (now < nextCall) return;
            var interval = agent.Definition is SwineDefinition d ? d.CallInterval : new Vector2(12f, 24f);
            nextCall = now + Random.Range(interval.x, interval.y);
            if (state is CreatureState.Roam or CreatureState.Search or CreatureState.Retreat or CreatureState.Feed) Squeal(SwineSounds.Far, Random.Range(0.9f, 1.05f));
        }

        private void Squeal(AudioClip clip, float pitch)
        {
            SquealCount++;
            throat.pitch = pitch;
            throat.PlayOneShot(clip, 1f);
        }

        private Vector3? Nearest()
        {
            Vector3? best = null;
            float near = 14f;
            foreach (var prey in PreyRegistry.All)
            {
                float away = Vector3.Distance(prey.Eyes, transform.position);
                if (!prey.CanBeHunted || prey.IsHidden || away >= near) continue;
                near = away;
                best = prey.Eyes;
            }
            return best;
        }

        private void OnActed(CreatureAction action)
        {
            switch (action)
            {
                case CreatureAction.Screech:
                    nextSqueal = Time.time + 8f;
                    nextGrunt = Time.time + 6f; // hasta que acaba el chillido
                    Squeal(SwineSounds.Rise, 1f);
                    feet.PlayOneShot(SwineSounds.Chain, 1f);
                    break;
                case CreatureAction.WindUp:
                    throat.pitch = 0.85f;
                    throat.PlayOneShot(SwineSounds.Snort, 1f);
                    break;
                case CreatureAction.Strike: feet.PlayOneShot(SwineSounds.Blow, 1f); break;
            }
        }

        private void OnDoorHit() => feet.PlayOneShot(SwineSounds.Blow, 0.9f);

        private void OnStepped(int limb, float speed)
        {
            feet.pitch = (limb == 3 ? 1.12f : 0.95f) + Random.Range(-0.05f, 0.05f);
            feet.PlayOneShot(SwineSounds.Step, Mathf.Lerp(0.40f, 1f, Mathf.Clamp01(speed / 4f)));
            if (limb == 0 && Random.value < 0.75f) feet.PlayOneShot(SwineSounds.Chain, Mathf.Lerp(0.25f, 0.6f, Mathf.Clamp01(speed / 4f)));
        }
    }
}
