using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>Lo que se oye del Cabrío en cada equipo, y a quién mira.</summary>
    public sealed class GoatPresence : MonoBehaviour
    {
        [SerializeField] private CreatureAgent agent;
        [SerializeField] private GoatAnimator animator;
        [SerializeField] private AudioSource feet;
        [SerializeField] private AudioSource throat;
        [SerializeField] private AudioSource chewing;

        private CreatureEar ear;
        private float nextLook, nextBleat;

        private void Awake()
        {
            GoatSounds.Prewarm();
            ear = new CreatureEar(0.35f);
            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
            animator.Stepped += OnStepped;
            animator.Scraped += OnScraped;
            chewing.clip = GoatSounds.Chew;
            chewing.loop = true;
            chewing.volume = 0f;
            chewing.Play();
            nextBleat = Time.time + Random.Range(10f, 20f);
        }

        private void OnDestroy()
        {
            agent.Acted -= OnActed;
            agent.DoorHit -= OnDoorHit;
            animator.Stepped -= OnStepped;
            animator.Scraped -= OnScraped;
        }

        private void Update()
        {
            float clarity = ear.Update(throat.transform.position, Time.deltaTime);
            feet.volume = throat.volume = clarity;
            var state = agent.State;
            chewing.volume = Mathf.MoveTowards(chewing.volume, state == CreatureState.Feed ? clarity : 0f, Time.deltaTime * 2f);
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.2f;
                animator.LookAt = state is CreatureState.Investigate or CreatureState.Alert or CreatureState.Chase or CreatureState.Search ? Nearest() : null;
            }
            if (Time.time < nextBleat) return;
            nextBleat = Time.time + Random.Range(16f, 34f);
            if (state is not (CreatureState.Roam or CreatureState.Search or CreatureState.Retreat)) return;
            animator.Bleat();
            throat.PlayOneShot(GoatSounds.Bleat, 0.8f);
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
                case CreatureAction.Screech: throat.PlayOneShot(GoatSounds.Warning, 1f); break;
                case CreatureAction.Coil: throat.PlayOneShot(GoatSounds.Snort, 1f); break;
                case CreatureAction.Strike: feet.PlayOneShot(GoatSounds.Crash, 0.7f); break;
                case CreatureAction.Crash: feet.PlayOneShot(GoatSounds.Crash, 1f); break;
            }
        }

        private void OnScraped() => feet.PlayOneShot(GoatSounds.Scrape, 1f);
        private void OnDoorHit() => feet.PlayOneShot(GoatSounds.Crash, 0.6f);
        private void OnStepped(int hoof, float speed) => feet.PlayOneShot(GoatSounds.Hoof, Mathf.Lerp(0.35f, 1f, speed / 7f));
    }
}
