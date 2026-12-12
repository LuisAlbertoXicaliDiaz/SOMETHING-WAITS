using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Sonido del Rastreador en cada equipo. Cada estado suena distinto: escuchándolo se sabe si ronda, rastrea o persigue.
    /// Son sonidos de presentación, no estímulos: no se oye a sí mismo.
    /// </summary>
    public sealed class TrackerVoice : MonoBehaviour
    {
        [SerializeField] private CreatureAgent agent;
        [SerializeField] private TrackerAnimator animator;
        [SerializeField] private AudioSource loop;
        [SerializeField] private AudioSource mouth;
        [SerializeField] private AudioSource feet;

        private CreatureState last;
        private float nextGrowl;

        private void Awake()
        {
            TrackerSounds.Prewarm();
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
            var state = agent.State;
            bool sniffing = state is CreatureState.Track or CreatureState.Search or CreatureState.Roam;
            var clip = sniffing ? TrackerSounds.Sniff : TrackerSounds.Breath;
            float volume = state switch
            {
                CreatureState.Track => 1f,
                CreatureState.Search => 0.95f,
                CreatureState.Roam => 0.7f,
                CreatureState.Chase => 1f,
                _ => 0.9f,
            };
            if (loop.clip != clip)
            {
                // Cambia de bucle solo cuando el anterior ya casi no se oye: sin chasquidos.
                loop.volume = Mathf.MoveTowards(loop.volume, 0f, Time.deltaTime * 4f);
                if (loop.volume > 0.01f && loop.isPlaying) return;
                loop.clip = clip;
                loop.loop = true;
                loop.Play();
            }
            loop.volume = Mathf.MoveTowards(loop.volume, volume, Time.deltaTime * 2f);
            loop.pitch = state == CreatureState.Chase ? 1.7f : state == CreatureState.Track ? 1.15f : 1f;

            if (state != last)
            {
                if (state == CreatureState.Investigate) Say(TrackerSounds.Growl, 1f, 1.1f);
                last = state;
            }
            // Rondando también gruñe de vez en cuando: se la oye antes de verla.
            if (state is CreatureState.Roam or CreatureState.Search && Time.time >= nextGrowl)
            {
                Say(TrackerSounds.Growl, 0.85f, Random.Range(0.72f, 0.9f));
                nextGrowl = Time.time + Random.Range(9f, 17f);
            }
            if (state == CreatureState.Chase && Time.time >= nextGrowl)
            {
                Say(TrackerSounds.Growl, 1f, Random.Range(0.9f, 1.25f));
                nextGrowl = Time.time + Random.Range(1.3f, 2.4f);
            }
        }

        private void Say(AudioClip clip, float volume, float pitch)
        {
            mouth.pitch = pitch;
            mouth.PlayOneShot(clip, volume);
        }

        private void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Screech) Say(TrackerSounds.Screech, 1f, Random.Range(0.94f, 1.04f));
            else if (action == CreatureAction.WindUp) Say(TrackerSounds.Hiss, 1f, 1f);
            else if (action == CreatureAction.Strike) Say(TrackerSounds.Hit, 1f, 1f);
        }

        private void OnDoorHit()
        {
            feet.pitch = Random.Range(0.9f, 1.1f);
            feet.PlayOneShot(TrackerSounds.Bang, 1f);
        }

        private void OnStepped(int leg, float speed)
        {
            float k = Mathf.Clamp01(speed / 4f);
            feet.pitch = Random.Range(0.92f, 1.08f);
            feet.PlayOneShot(TrackerSounds.Step, Mathf.Lerp(0.5f, 1f, k));
            feet.PlayOneShot(TrackerSounds.Claws, Mathf.Lerp(0.25f, 0.6f, k));
        }
    }
}
