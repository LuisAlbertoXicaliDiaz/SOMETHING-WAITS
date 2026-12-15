using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>
    /// Audio espacial 3D y mirada del Cabrío en cada equipo: pezuñas audibles desde lejos que se intensifican al acercarse,
    /// masticado, aviso de carga y gruñidos demoníacos no humanos a distancia (C-03).
    /// </summary>
    public sealed class GoatPresence : MonoBehaviour
    {
        [SerializeField] private CreatureAgent agent;
        [SerializeField] private GoatAnimator animator;
        [SerializeField] private AudioSource feet;
        [SerializeField] private AudioSource throat;
        [SerializeField] private AudioSource chewing;

        private CreatureEar ear;
        private float nextLook, nextCall;

        public AudioSource FeetAudio => feet;
        public AudioSource ThroatAudio => throat;
        public int HoofStepCount { get; private set; }
        public int DemonicCallCount { get; private set; }
        public float LastClarity { get; private set; }

        private void Awake()
        {
            GoatSounds.Prewarm();
            ear = new CreatureEar(0.35f);
            ConfigureSpatial3D(feet, minDistance: 2.0f, maxDistance: 40f);
            ConfigureSpatial3D(throat, minDistance: 2.5f, maxDistance: 48f);
            ConfigureSpatial3D(chewing, minDistance: 1.2f, maxDistance: 14f);

            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
            animator.Stepped += OnStepped;
            animator.Scraped += OnScraped;
            chewing.clip = GoatSounds.Chew;
            chewing.loop = true;
            chewing.volume = 0f;
            chewing.Play();
            nextCall = Time.time + Random.Range(8f, 16f);
        }

        private static void ConfigureSpatial3D(AudioSource source, float minDistance, float maxDistance)
        {
            if (source == null) return;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = minDistance;
            source.maxDistance = Mathf.Max(source.maxDistance, maxDistance);
            source.dopplerLevel = 0f;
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
            LastClarity = clarity;
            feet.volume = throat.volume = clarity;
            var state = agent.State;
            chewing.volume = Mathf.MoveTowards(chewing.volume, state == CreatureState.Feed ? clarity : 0f, Time.deltaTime * 2f);
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.2f;
                animator.LookAt = state is CreatureState.Investigate or CreatureState.Alert or CreatureState.Chase or CreatureState.Search or CreatureState.Inspect ? Nearest() : null;
            }
            if (Time.time < nextCall) return;
            var interval = agent.Definition is GoatDefinition gd ? gd.DemonicCallInterval : new Vector2(16f, 30f);
            nextCall = Time.time + Random.Range(interval.x, interval.y);
            if (state is not (CreatureState.Roam or CreatureState.Search or CreatureState.Retreat or CreatureState.Inspect)) return;
            animator.Bleat();
            // Siempre un balido grabado (grave y con eco); el gruñido sintético solo si no hubiera grabaciones.
            var clip = GoatSounds.RecordedBleat;
            if (clip == null) clip = GoatSounds.DemonicGrowl;
            throat.pitch = Random.Range(0.93f, 1.03f);
            throat.PlayOneShot(clip, 0.95f);
            DemonicCallCount++;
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
                    throat.pitch = 1f;
                    throat.PlayOneShot(GoatSounds.Warning != null ? GoatSounds.Warning : GoatSounds.DemonicGrowl, 1f);
                    DemonicCallCount++;
                    break;
                case CreatureAction.Coil:
                    throat.pitch = 0.95f;
                    throat.PlayOneShot(GoatSounds.RecordedSnort, 1f);
                    break;
                case CreatureAction.Leap:
                    throat.pitch = 0.88f;
                    var roar = GoatSounds.RecordedBleat;
                    throat.PlayOneShot(roar != null ? roar : GoatSounds.DemonicGrowl, 1f);
                    DemonicCallCount++;
                    break;
                case CreatureAction.Strike: feet.PlayOneShot(GoatSounds.Ram, 0.9f); break;
                case CreatureAction.Crash: feet.PlayOneShot(GoatSounds.Ram, 1f); break;
            }
        }

        private void OnScraped() => feet.PlayOneShot(GoatSounds.Scrape, 1f);
        private void OnDoorHit() => feet.PlayOneShot(GoatSounds.DoorRam, 0.8f);

        private void OnStepped(int hoof, float speed)
        {
            HoofStepCount++;
            bool heavy = speed >= 4.2f || agent.State is CreatureState.Pounce or CreatureState.Retreat;
            feet.pitch = (hoof == 0 ? 0.96f : 1.04f) + Random.Range(-0.04f, 0.04f);
            var clip = heavy ? GoatSounds.HoofHeavy : GoatSounds.Hoof;
            feet.PlayOneShot(clip, Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(speed / 6.5f)));
        }
    }
}
