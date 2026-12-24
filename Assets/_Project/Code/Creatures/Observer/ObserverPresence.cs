using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Observer
{
    /// <summary>
    /// Sonido y gesto del Observador en cada equipo. Cruje al moverse y calla en cuanto alguien lo mira;
    /// bajo la luz crepita, que es la señal de que está funcionando.
    /// </summary>
    public sealed class ObserverPresence : MonoBehaviour
    {
        [SerializeField] private CreatureAgent agent;
        [SerializeField] private ObserverAnimator animator;
        [SerializeField] private AudioSource joints;
        [SerializeField] private AudioSource skin;
        [SerializeField] private AudioSource mouth;

        private CreatureEar ear;
        private CreatureState shown;
        private float nextStare, nextLit;
        private Vector3 lastPosition;

        private void Awake()
        {
            ObserverSounds.Prewarm();
            ear = new CreatureEar(0.40f);
            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
            animator.Stepped += OnStepped;
            joints.clip = ObserverSounds.Creak;
            skin.clip = ObserverSounds.Sizzle;
            joints.loop = skin.loop = true;
            joints.volume = skin.volume = 0f;
            joints.Play();
            skin.Play();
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
            float clarity = mouth.volume = ear.Update(mouth.transform.position, dt);
            float speed = dt > 0f ? (transform.position - lastPosition).magnitude / dt : 0f;
            lastPosition = transform.position;
            if (state != shown)
            {
                if (state == CreatureState.Frozen && Time.time >= nextStare)
                {
                    nextStare = Time.time + 12f;
                    mouth.PlayOneShot(ObserverSounds.Stare, 0.7f);
                }
                shown = state;
            }
            if (Time.time >= nextLit)
            {
                nextLit = Time.time + 0.1f;
                animator.Burning = state == CreatureState.Frozen && IsLit();
                animator.Closeness = 1f - Mathf.InverseLerp(1.6f, 11f, NearestDistance());
            }
            bool moving = state != CreatureState.Frozen && speed > 0.2f;
            joints.volume = Mathf.MoveTowards(joints.volume, moving ? 0.5f * clarity : 0f, dt * (moving ? 1.2f : 14f));
            joints.pitch = Mathf.Lerp(0.85f, 1.35f, speed / 4.5f);
            skin.volume = Mathf.MoveTowards(skin.volume, animator.Burning ? 0.5f * clarity : 0f, dt * 2f);
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, (a.y - b.y) * 2.5f, a.z - b.z).magnitude;

        private float NearestDistance()
        {
            float best = 99f;
            foreach (var prey in PreyRegistry.All) if (prey.CanBeHunted) best = Mathf.Min(best, Flat(prey.Feet, transform.position));
            return best;
        }

        /// <summary>Solo para el dibujo y el sonido; lo que cuenta lo mide el host.</summary>
        private bool IsLit()
        {
            Vector3 body = transform.position + Vector3.up * 0.9f;
            foreach (var prey in PreyRegistry.All)
                if (prey.TryGetBeam(out var origin, out var direction, out float half) && Vector3.Distance(origin, body) <= ((ObserverDefinition)agent.Definition).BurnDistance && Vector3.Angle(direction, body - origin) <= half * 0.7f) return true;
            return false;
        }

        private void OnActed(CreatureAction action)
        {
            switch (action)
            {
                case CreatureAction.Screech: mouth.PlayOneShot(ObserverSounds.Flee, 1f); break;
                case CreatureAction.WindUp: mouth.PlayOneShot(ObserverSounds.Rip, 1f); break;
                case CreatureAction.Strike: mouth.PlayOneShot(ObserverSounds.Roar, 0.8f); break;
                case CreatureAction.Smother: mouth.PlayOneShot(ObserverSounds.Surge, 0.6f); break;
                case CreatureAction.Coil: mouth.PlayOneShot(ObserverSounds.Surge, 1f); break; // deja de importarle que lo miren sin luz
            }
        }

        private void OnDoorHit() => mouth.PlayOneShot(ObserverSounds.Door, 0.7f);

        private void OnStepped(float speed)
        {
            mouth.PlayOneShot(ObserverSounds.Step, Mathf.Lerp(0.18f, 0.5f, speed / 4.5f));
        }
    }
}
