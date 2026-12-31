using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>
    /// Cómo se presenta El Huésped en cada equipo: postura y sonido según el estado replicado.
    /// La nana es la pista para los jugadores: mientras suena, no sabe que estáis; cuando calla, os ha oído.
    /// </summary>
    public sealed class GuestPresence : MonoBehaviour
    {
        [SerializeField] private CreatureAgent agent;
        [SerializeField] private GuestAnimator animator;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioSource mouth;
        [SerializeField] private AudioSource feet;

        private CreatureEar ear;
        private CreatureState shown;
        private float since, grabbedAt = -10f, nextShriek;

        private void Awake()
        {
            GuestSounds.Prewarm();
            ear = new CreatureEar(0.40f);
            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
            animator.Stepped += OnStepped;
        }

        private void OnDestroy()
        {
            agent.Acted -= OnActed;
            agent.DoorHit -= OnDoorHit;
            animator.Stepped -= OnStepped;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            var state = agent.State;
            if (state != shown)
            {
                if (state == CreatureState.Listen && shown == CreatureState.Roam) mouth.PlayOneShot(GuestSounds.Noticed, 0.35f);
                if (state == CreatureState.Retreat) mouth.PlayOneShot(GuestSounds.Gone, 0.5f);
                if (state == CreatureState.Chase) nextShriek = Time.time + Random.Range(2.5f, 4f); // primero la risa
                shown = state;
                since = 0f;
            }
            since += dt;
            if (state == CreatureState.Chase && Time.time >= nextShriek)
            {
                nextShriek = Time.time + Random.Range(4.5f, 8f);
                mouth.PlayOneShot(GuestSounds.Shriek, 0.85f);
            }
            ShowPose(state);
            mouth.volume = feet.volume = ear.Update(voice.transform.position, dt);

            var clip = state switch
            {
                CreatureState.Roam or CreatureState.Retreat => GuestSounds.Lullaby,
                CreatureState.Search or CreatureState.Inspect or CreatureState.Investigate => GuestSounds.Murmur,
                CreatureState.Chase or CreatureState.Attack or CreatureState.Recover => GuestSounds.Wheeze,
                _ => null, // escuchando o mirándote: silencio
            };
            float volume = ear.Clarity * (clip == GuestSounds.Wheeze ? 0.42f : clip == GuestSounds.Murmur ? 0.34f : clip != null ? 0.40f : 0f);
            if (clip != null && voice.clip != clip)
            {
                voice.volume = Mathf.MoveTowards(voice.volume, 0f, dt * 2.5f);
                if (voice.volume > 0.01f && voice.isPlaying) return;
                voice.clip = clip;
                voice.loop = true;
                voice.Play();
            }
            // Calla de golpe; vuelve poco a poco.
            voice.volume = Mathf.MoveTowards(voice.volume, volume, dt * (volume < voice.volume ? 3f : 0.35f));
            voice.pitch = Mathf.Lerp(voice.pitch, state == CreatureState.Chase ? 1.12f : 1f, dt * 2f);
        }

        private void ShowPose(CreatureState state)
        {
            animator.State = state;
            bool eager = state is CreatureState.Stalk or CreatureState.Alert or CreatureState.Chase or CreatureState.Attack;
            animator.Side = 0;
            animator.PeekTarget = 0f;
            animator.LookAt = eager ? Nearest() : state is CreatureState.Search or CreatureState.Inspect ? Sweep(35f, 1.1f) : state == CreatureState.Roam ? Sweep(22f, 0.45f) : null;
            animator.TiltTarget = state is CreatureState.Stalk or CreatureState.Inspect ? 1f : 0f;
            animator.ListenTarget = state is CreatureState.Listen or CreatureState.Inspect ? 1f : 0f;
            animator.SmileTarget = state switch
            {
                CreatureState.Stalk => Mathf.Clamp01(since / 2.2f) * 0.55f,
                CreatureState.Alert => 0.8f,
                CreatureState.Chase => 0.45f + 0.15f * Mathf.Sin(Time.time * 6f),
                CreatureState.Attack => 1f,
                CreatureState.Recover => 0.6f,
                _ => 0f,
            };
            // Al perseguir castañetea; al agarrar, muerde del todo.
            animator.GnashTarget = state == CreatureState.Attack || Time.time - grabbedAt < 0.9f ? 1f : state == CreatureState.Chase ? 0.55f : 0f;
            animator.ReachTarget = state == CreatureState.Attack || Time.time - grabbedAt < 0.5f ? 1f : state == CreatureState.Chase ? 0.22f : 0f;
        }

        private Vector3 Sweep(float degrees, float rate) =>
            transform.position + Quaternion.Euler(0f, degrees * Mathf.Sin(Time.time * rate), 0f) * transform.forward * 4f + Vector3.up * 1.5f;

        /// <summary>A quién mira, para el dibujo: el cuerpo más cercano que tenga delante. No interviene en lo que decide.</summary>
        private Vector3? Nearest()
        {
            Vector3? eyes = null;
            float best = 14f;
            foreach (var prey in PreyRegistry.All)
            {
                if (!prey.CanBeHunted && !prey.IsHidden) continue;
                float k = Vector3.Distance(prey.Eyes, transform.position);
                if (k >= best) continue;
                best = k;
                eyes = prey.Eyes;
            }
            return eyes;
        }

        private void OnActed(CreatureAction action)
        {
            animator.OnActed(action);
            switch (action)
            {
                case CreatureAction.Screech: mouth.PlayOneShot(GuestSounds.Calling, 1f); break;
                case CreatureAction.WindUp: mouth.PlayOneShot(GuestSounds.Grab, 1f); break;
                case CreatureAction.Strike:
                    grabbedAt = Time.time;
                    mouth.PlayOneShot(GuestSounds.Roar, 0.8f);
                    break;
            }
        }

        private void OnDoorHit()
        {
            animator.HitDoor();
            feet.pitch = Random.Range(0.85f, 1.05f);
            feet.PlayOneShot(GuestSounds.Nails, 0.7f);
        }

        private void OnStepped(float speed)
        {
            feet.pitch = Random.Range(0.90f, 1.06f);
            feet.PlayOneShot(GuestSounds.Step, Mathf.Lerp(0.20f, 0.45f, speed / 4.5f));
            feet.PlayOneShot(GuestSounds.Cloth, 0.22f);
        }
    }
}
