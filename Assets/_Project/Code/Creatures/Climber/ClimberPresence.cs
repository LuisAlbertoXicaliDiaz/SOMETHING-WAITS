using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Climber
{
    /// <summary>Lo que se oye y se ve del Trepador en cada equipo: uñas por el techo, chasquidos, y polvo justo antes de caer.</summary>
    public sealed class ClimberPresence : MonoBehaviour
    {
        [SerializeField] private CreatureAgent agent;
        [SerializeField] private ClimberAnimator animator;
        [SerializeField] private ClimberBody body;
        [SerializeField] private AudioSource claws;
        [SerializeField] private AudioSource throat;
        [SerializeField] private AudioSource breath;
        [SerializeField] private ParticleSystem dust;

        private CreatureEar ear;
        private float nextClick, nextLook;
        private bool hung = true;

        private void Awake()
        {
            ClimberSounds.Prewarm();
            ear = new CreatureEar(0.35f);
            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
            agent.DuctNoise += OnDuctNoise;
            animator.Stepped += OnStepped;
            breath.clip = ClimberSounds.Breath;
            breath.loop = true;
            breath.volume = 0f;
            breath.Play();
        }

        private void Start() => body.Snap();

        private void OnDestroy()
        {
            agent.Acted -= OnActed;
            agent.DoorHit -= OnDoorHit;
            agent.DuctNoise -= OnDuctNoise;
            animator.Stepped -= OnStepped;
        }

        private void Update()
        {
            float dt = Time.deltaTime, clarity = ear.Update(throat.transform.position, dt);
            claws.volume = throat.volume = clarity;
            var state = agent.State;
            bool gone = agent.IsInDuct;
            breath.volume = Mathf.MoveTowards(breath.volume, gone ? 0f : (state is CreatureState.Listen or CreatureState.Stalk or CreatureState.Pounce ? 0.65f : 0.25f) * clarity, dt);
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.15f;
                animator.LookAt = state is CreatureState.Roam or CreatureState.Retreat or CreatureState.Duct ? null : Nearest();
            }
            if (!gone && Time.time >= nextClick && state is CreatureState.Listen or CreatureState.Investigate or CreatureState.Stalk)
            {
                nextClick = Time.time + (state == CreatureState.Stalk ? Random.Range(1.6f, 3.2f) : Random.Range(4f, 9f));
                throat.PlayOneShot(ClimberSounds.Clicks, state == CreatureState.Stalk ? 0.6f : 0.35f);
            }
            bool up = body.Hanging > 0.6f;
            if (up != hung && !gone)
            {
                claws.PlayOneShot(ClimberSounds.Grab, up ? 0.5f : 0.9f);
                if (up) dust.Emit(14);
            }
            hung = up;
        }

        private Vector3? Nearest()
        {
            Vector3? best = null;
            float near = 8f;
            foreach (var prey in PreyRegistry.All)
            {
                Vector3 to = prey.Eyes - transform.position;
                if (!prey.CanBeHunted || prey.IsHidden || Mathf.Abs(to.y) > 4f || new Vector2(to.x, to.z).magnitude >= near) continue;
                near = new Vector2(to.x, to.z).magnitude;
                best = prey.Eyes;
            }
            return best;
        }

        private void OnActed(CreatureAction action)
        {
            switch (action)
            {
                case CreatureAction.Coil:
                    throat.PlayOneShot(ClimberSounds.Rattle, 1f);
                    claws.PlayOneShot(ClimberSounds.Dust, 0.9f);
                    dust.Emit(45);
                    break;
                case CreatureAction.Screech: throat.PlayOneShot(ClimberSounds.Flee, 0.9f); break;
            }
        }

        private void OnDoorHit() => claws.PlayOneShot(ClimberSounds.Vent, 0.6f);

        private void OnDuctNoise(Vector3 at) => AudioSource.PlayClipAtPoint(ClimberSounds.Vent, at + Vector3.up * 2f, 0.8f);

        private void OnStepped(float speed)
        {
            claws.PlayOneShot(ClimberSounds.Claw, Mathf.Lerp(0.22f, 0.60f, speed / 4f));
            if (body.Hanging > 0.9f && Random.value < 0.35f) dust.Emit(2);
        }
    }
}
