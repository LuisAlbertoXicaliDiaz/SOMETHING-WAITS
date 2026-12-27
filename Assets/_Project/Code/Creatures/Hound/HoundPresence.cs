using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// Lo que se ve y se oye de Dogdi en cada equipo. Acechando, nada: solo dos ojos. El host dice si los tiene abiertos y cuándo aúlla a lo lejos,
    /// para que todos vean y oigan lo mismo.
    /// </summary>
    public sealed class HoundPresence : NetworkBehaviour
    {
        /// <summary>Con alguien más cerca que esto no aúlla: sería decirle dónde está.</summary>
        public const float FarHowlDistance = 24f;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private HoundAnimator animator;
        [SerializeField] private AudioSource feet;
        [SerializeField] private AudioSource throat;
        [SerializeField] private AudioSource breath;
        [SerializeField] private AudioSource far;
        [Tooltip("Cada cuánto aúlla si no hay nadie cerca (s).")]
        [SerializeField] private Vector2 farHowlEvery = new(45f, 90f);

        private readonly NetworkVariable<bool> eyesOpen = new(true);
        private CreatureEar ear;
        private CreatureState before = CreatureState.Stalk;
        private float nextLook, nextVoice, nextClaws, nextFarHowl, struckAt = -9f, woundUpAt = -9f;

        public bool EyesOpen => eyesOpen.Value;
        public int VoiceCount { get; private set; }
        public int ClawCount { get; private set; }
        /// <summary>Algo suyo está sonando ahora mismo (pruebas).</summary>
        public bool IsAudible => feet.isPlaying || throat.isPlaying || far.isPlaying || breath.volume > 0.01f;

        private void Awake()
        {
            ear = new CreatureEar(0.4f);
            foreach (var (source, near, reach) in new[] { (feet, 1.6f, 28f), (throat, 4f, 60f), (breath, 1.6f, 20f), (far, 14f, 130f) })
            {
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = near;
                source.maxDistance = reach;
                source.dopplerLevel = 0f;
            }
            far.priority = 60;
            throat.priority = 20;
            breath.clip = HoundSounds.Panting;
            breath.loop = true;
            breath.volume = 0f;
            agent.Acted += OnActed;
            animator.Stepped += OnStepped;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) nextFarHowl = Time.time + 3f; // al volver la luz, el edificio se entera de que está suelto
            animator.EyesOpen = eyesOpen.Value;
            breath.Play();
        }

        public override void OnDestroy()
        {
            agent.Acted -= OnActed;
            animator.Stepped -= OnStepped;
            base.OnDestroy();
        }

        private void Update()
        {
            if (!IsSpawned) return;
            float now = Time.time, dt = Time.deltaTime, clarity = ear.Update(animator.Head.position, dt);
            if (IsServer) ServerUpdate(now);
            animator.EyesOpen = eyesOpen.Value;
            feet.volume = throat.volume = clarity;

            var state = agent.State;
            bool stunned = agent.TryGetStun(out _, out _, out _), runs = state is CreatureState.Chase or CreatureState.Attack or CreatureState.Pounce;
            breath.volume = Mathf.MoveTowards(breath.volume, stunned || !runs ? 0f : clarity, dt * 2.5f);
            // Quien se acerca mientras suena el aullido lejano deja de oírlo: de cerca, silencio.
            far.volume = Mathf.MoveTowards(far.volume, NearestTo(transform.position) < FarHowlDistance * 0.6f ? 0f : 1f, dt * 0.8f);

            if (now >= nextLook)
            {
                nextLook = now + 0.15f;
                animator.LookAt = state is CreatureState.Retreat or CreatureState.Recover or CreatureState.Feed ? null : Nearest();
            }
            if (state != before)
            {
                if (state == CreatureState.Retreat) Leave(now);
                if (state == CreatureState.Chase) nextVoice = now + 0.8f;
                before = state;
            }
            if (stunned) return;
            if (state == CreatureState.Chase && now >= nextVoice)
            {
                nextVoice = now + Random.Range(0.9f, 1.7f);
                Say(Random.value < 0.6f ? HoundSounds.Rage : HoundSounds.Bark, Random.Range(0.92f, 1.04f));
            }
            if (state == CreatureState.Retreat && now >= nextClaws) Scratch(now, 0.9f);
        }

        private void ServerUpdate(float now)
        {
            if (agent.Brain is not HoundBrain brain) return;
            if (eyesOpen.Value != brain.EyesOpen) eyesOpen.Value = brain.EyesOpen;
            if (now < nextFarHowl) return;
            nextFarHowl = now + 4f; // ahora no puede: vuelve a mirar enseguida
            if (agent.State != CreatureState.Stalk || NearestTo(transform.position) < FarHowlDistance) return;
            nextFarHowl = now + Random.Range(farHowlEvery.x, farHowlEvery.y);
            FarHowlRpc((byte)Random.Range(0, 4));
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void FarHowlRpc(byte pick)
        {
            VoiceCount++;
            far.pitch = 1f;
            far.PlayOneShot(HoundSounds.Far(pick));
        }

        /// <summary>Se va a lo oscuro. Si venía de atacar y no ha mordido, se queja: es la luz, o que la presa se le escapa.</summary>
        private void Leave(float now)
        {
            bool fighting = before is CreatureState.Alert or CreatureState.Pounce or CreatureState.Chase or CreatureState.Attack;
            if (fighting && now - struckAt > 1.5f)
            {
                throat.Stop();
                Say(HoundSounds.Whine, Random.Range(0.94f, 1.05f));
            }
            Scratch(now, 1f);
        }

        private void Scratch(float now, float loudness)
        {
            ClawCount++;
            nextClaws = now + Random.Range(1f, 1.5f);
            feet.pitch = Random.Range(0.94f, 1.08f);
            feet.PlayOneShot(HoundSounds.Claws, loudness);
        }

        private void Say(AudioClip clip, float pitch)
        {
            VoiceCount++;
            throat.pitch = pitch;
            throat.PlayOneShot(clip, 1f);
        }

        private void OnActed(CreatureAction action)
        {
            switch (action)
            {
                case CreatureAction.Screech: Say(HoundSounds.Attack, 1f); break;
                case CreatureAction.WindUp:
                    woundUpAt = Time.time;
                    Say(HoundSounds.Bite, 1f);
                    break;
                case CreatureAction.Strike:
                    struckAt = Time.time;
                    if (Time.time - woundUpAt > 0.8f) Say(HoundSounds.Snap, 1f);
                    break;
                case CreatureAction.Growl: Say(HoundSounds.Growl, Random.Range(0.92f, 1f)); break;
                case CreatureAction.Howl: Say(HoundSounds.Howl, 1f); break;
            }
        }

        private void OnStepped(int leg, float speed)
        {
            // Acechando se mueve sin ruido.
            if (agent.State == CreatureState.Stalk) return;
            feet.pitch = Random.Range(0.92f, 1.08f);
            feet.PlayOneShot(HoundSounds.Step, Mathf.Lerp(0.35f, 0.9f, Mathf.Clamp01(speed / 5.6f)));
        }

        private static float NearestTo(Vector3 at)
        {
            float near = float.PositiveInfinity;
            foreach (var prey in PreyRegistry.All) if (prey.CanBeHunted) near = Mathf.Min(near, Vector3.Distance(prey.Eyes, at));
            return near;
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
    }
}
