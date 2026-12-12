using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Sonido del Rastreador en cada equipo. Solo se le oye de cerca, y a través de una pared llega apagado.
    /// Acechando no hace ruido. Son sonidos de presentación, no estímulos: no se oye a sí mismo.
    /// </summary>
    public sealed class TrackerVoice : MonoBehaviour
    {
        [SerializeField] private CreatureAgent agent;
        [SerializeField] private TrackerAnimator animator;
        [SerializeField] private AudioSource loop;
        [SerializeField] private AudioSource mouth;
        [SerializeField] private AudioSource feet;
        [Tooltip("Parte del sonido que pasa cuando hay algo sólido en medio (prototipo).")]
        [SerializeField, Range(0f, 1f)] private float throughWalls = 0.35f;

        private AudioListener ear;
        private float nextRattle, nextCheck, clear = 1f, clearTarget = 1f;

        /// <summary>1 = se oye sin nada en medio (pruebas).</summary>
        public float Clarity => clear;

        private void Awake()
        {
            TrackerSounds.Prewarm();
            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
            agent.DuctNoise += OnDuctNoise;
            animator.Stepped += OnStepped;
            nextRattle = Time.time + Random.Range(6f, 14f);
        }

        private void OnDestroy()
        {
            agent.Acted -= OnActed;
            agent.DoorHit -= OnDoorHit;
            agent.DuctNoise -= OnDuctNoise;
            animator.Stepped -= OnStepped;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateClarity(dt);
            var state = agent.State;
            bool sniffing = state is CreatureState.Track or CreatureState.Search or CreatureState.Roam or CreatureState.Inspect;
            var clip = sniffing ? TrackerSounds.Sniff : TrackerSounds.Breath;
            float volume = agent.IsInDuct ? 0f : clear * state switch
            {
                CreatureState.Inspect => 0.50f,
                CreatureState.Track => 0.38f,
                CreatureState.Search => 0.34f,
                CreatureState.Roam => 0.22f,
                CreatureState.Stalk => 0.07f, // casi nada: su silencio es el aviso
                CreatureState.Chase => 0.48f,
                _ => 0.32f,
            };
            if (loop.clip != clip)
            {
                // Cambia de bucle solo cuando el anterior ya casi no se oye: sin chasquidos.
                loop.volume = Mathf.MoveTowards(loop.volume, 0f, dt * 2f);
                if (loop.volume > 0.01f && loop.isPlaying) return;
                loop.clip = clip;
                loop.loop = true;
                loop.Play();
            }
            loop.volume = Mathf.MoveTowards(loop.volume, volume, dt * 0.8f);
            loop.pitch = Mathf.Lerp(loop.pitch, state == CreatureState.Chase ? 1.35f : state == CreatureState.Inspect ? 0.85f : 1f, dt * 3f);

            if (Time.time < nextRattle || agent.IsInDuct || state == CreatureState.Stalk) return;
            if (state == CreatureState.Chase)
            {
                Say(TrackerSounds.Growl, 0.40f, Random.Range(0.9f, 1.1f));
                nextRattle = Time.time + Random.Range(2.6f, 4.5f);
            }
            else
            {
                Say(TrackerSounds.Rattle, state == CreatureState.Roam ? 0.34f : 0.45f, Random.Range(0.82f, 1.02f));
                nextRattle = Time.time + Random.Range(11f, 24f);
            }
        }

        private void UpdateClarity(float dt)
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.2f;
                if (ear == null || !ear.isActiveAndEnabled) ear = FindAnyObjectByType<AudioListener>();
                if (ear != null)
                {
                    Vector3 from = loop.transform.position, to = ear.transform.position;
                    clearTarget = (to - from).sqrMagnitude < 400f && Physics.Linecast(Vector3.MoveTowards(from, to, 0.7f), Vector3.MoveTowards(to, from, 0.5f), ~0, QueryTriggerInteraction.Ignore) ? throughWalls : 1f;
                }
            }
            clear = Mathf.MoveTowards(clear, clearTarget, dt * 1.5f);
            mouth.volume = feet.volume = clear;
        }

        private void Say(AudioClip clip, float volume, float pitch)
        {
            mouth.pitch = pitch;
            mouth.PlayOneShot(clip, volume);
        }

        private void OnActed(CreatureAction action)
        {
            switch (action)
            {
                case CreatureAction.Screech: Say(TrackerSounds.Screech, 0.75f, Random.Range(0.94f, 1.04f)); break;
                case CreatureAction.WindUp: Say(TrackerSounds.Hiss, 0.45f, 0.9f); break;
                case CreatureAction.Coil: Say(TrackerSounds.Hiss, 0.50f, 0.7f); break;
                case CreatureAction.Leap: Say(TrackerSounds.Growl, 0.65f, 1.25f); break;
                case CreatureAction.Strike: Say(TrackerSounds.Hit, 0.7f, 1f); break;
                case CreatureAction.Smother: Say(TrackerSounds.Surge, 0.5f, 1f); break;
                case CreatureAction.EnterDuct:
                case CreatureAction.ExitDuct: feet.PlayOneShot(TrackerSounds.Duct, 0.55f); break;
            }
        }

        /// <summary>Se la oye reptar por la rejilla antes de que asome: es el margen para apartarse.</summary>
        private static void OnDuctNoise(Vector3 at)
        {
            var go = new GameObject("RuidoConducto");
            go.transform.position = at;
            var a = go.AddComponent<AudioSource>();
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 1.5f;
            a.maxDistance = 14f;
            a.PlayOneShot(TrackerSounds.Duct, 0.8f);
            Destroy(go, TrackerSounds.Duct.length + 0.2f);
        }

        private void OnDoorHit()
        {
            feet.pitch = Random.Range(0.9f, 1.05f);
            feet.PlayOneShot(TrackerSounds.Bang, 0.8f);
        }

        private void OnStepped(int leg, float speed)
        {
            if (agent.IsInDuct) return;
            float k = Mathf.Clamp01(speed / 4f), quiet = agent.State == CreatureState.Stalk ? 0.15f : 1f;
            feet.pitch = Random.Range(0.92f, 1.08f);
            feet.PlayOneShot(TrackerSounds.Step, Mathf.Lerp(0.20f, 0.50f, k) * quiet);
            feet.PlayOneShot(TrackerSounds.Claws, Mathf.Lerp(0.07f, 0.18f, k) * quiet);
        }
    }
}
