using SomethingWaits.Net;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sustos que no hacen daño: una tubería que revienta, algo que cae a la espalda, una rata que cruza.
    /// Cada equipo tiene los suyos (no se replican ni son estímulos: las criaturas no los oyen).
    /// Solo con calma alrededor, nunca durante la cinemática ni con una criatura cerca, y muy de vez en cuando.
    /// </summary>
    public sealed class FalseScares : MonoBehaviour
    {
        [SerializeField] private Vector2 everySeconds = new(75f, 150f);
        [Tooltip("Ninguno en los primeros segundos de la partida.")]
        [SerializeField, Min(0f)] private float firstAfterSeconds = 50f;
        [SerializeField] private ParticleSystem steam;
        [SerializeField] private Transform rat;
        [SerializeField] private AudioSource voice;
        [SerializeField, Min(0.1f)] private float ratSpeed = 3.4f;

        private const int Solid = ~((1 << 1) | (1 << 2));
        private readonly Camera[] cameras = new Camera[8];
        private float next;
        private readonly RatRun run = new();
        private RatBody ratBody;
        private AudioSource claws, ratVoice;
        private Camera watcher;
        private float nextSqueak;

        /// <summary>Último susto (pruebas): 0 vapor, 1 caída, 2 rata.</summary>
        public int Last { get; private set; } = -1;

        private void Awake()
        {
            if (rat == null) return;
            // La figura de la escena solo presta el material; el cuerpo articulado se monta aquí.
            var old = rat.GetComponent<MeshRenderer>();
            foreach (var c in rat.GetComponentsInChildren<Collider>(true)) c.enabled = false; // no debe tapar sus propios rayos
            if (old == null || old.sharedMaterial == null) return;
            old.enabled = false;
            ratBody = new RatBody(rat, old.sharedMaterial);
        }

        private void OnDestroy() => ratBody?.Dispose();

        private void Start()
        {
            next = Time.time + firstAfterSeconds + Random.Range(0f, everySeconds.x * 0.5f);
            if (rat != null) rat.gameObject.SetActive(false);
        }

        private void Update()
        {
            MoveRat();
            if (Time.time < next) return;
            if (!Calm(out var view))
            {
                next = Time.time + 6f; // se reintenta en un rato
                return;
            }
            next = Time.time + Random.Range(everySeconds.x, everySeconds.y);
            int first = Random.Range(0, 3);
            for (int k = 0; k < 3; k++)
                if (TryScare((first + k) % 3, view)) return;
        }

        private bool Calm(out Transform view)
        {
            view = null;
            if (IntroSequence.IsPlaying || ThreatSense.IsScaring || ThreatSense.Level > 0.08f) return false;
            var nm = NetworkManager.Singleton;
            var body = nm != null ? nm.LocalClient?.PlayerObject : null;
            if (body == null || (body.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDead))) return false;
            int n = Camera.allCamerasCount <= cameras.Length ? Camera.GetAllCameras(cameras) : 0;
            for (int i = 0; i < n; i++)
            {
                if (cameras[i].targetTexture != null && n > 1) continue;
                if (view == null || cameras[i].depth > view.GetComponent<Camera>().depth) view = cameras[i].transform;
            }
            return view != null;
        }

        /// <summary>Dispara uno concreto si el sitio lo permite (público para pruebas).</summary>
        public bool TryScare(int kind, Transform view)
        {
            bool done = kind switch { 0 => Steam(view), 1 => Fall(view), _ => Rat(view) };
            if (done) Last = kind;
            return done;
        }

        /// <summary>Una tubería revienta a un lado, a pocos metros: chorro de vapor y silbido fuerte.</summary>
        private bool Steam(Transform view)
        {
            if (steam == null) return false;
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 dir = Quaternion.Euler(0f, side * Random.Range(35f, 75f), 0f) * Flat(view.forward);
            Vector3 eye = view.position;
            if (!Physics.Raycast(eye, dir, out var hit, 6f, Solid, QueryTriggerInteraction.Ignore) || hit.distance < 1.6f) return false;
            Vector3 at = hit.point + hit.normal * 0.08f;
            at.y = Mathf.Max(at.y, eye.y + 0.4f); // arriba, donde van las tuberías
            steam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(hit.normal + Vector3.down * 0.3f));
            steam.Play();
            Invoke(nameof(StopSteam), 1.6f);
            Play(at, ProceduralSounds.Steam, 1f, Random.Range(1.05f, 1.25f));
            Play(at, ProceduralSounds.MetalPanelHit, 0.7f, 1.3f);
            return true;
        }

        private void StopSteam() => steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        /// <summary>Algo metálico cae justo detrás: solo sonido, para que haya que darse la vuelta.</summary>
        private bool Fall(Transform view)
        {
            Vector3 back = -Flat(view.forward);
            float distance = Random.Range(2.2f, 4.5f);
            if (Physics.Raycast(view.position, back, out var wall, distance, Solid, QueryTriggerInteraction.Ignore)) distance = wall.distance - 0.3f;
            if (distance < 1.2f) return false;
            Vector3 at = view.position + back * distance;
            if (!Physics.Raycast(at, Vector3.down, out var floor, 3f, Solid, QueryTriggerInteraction.Ignore)) return false;
            at = floor.point + Vector3.up * 0.1f;
            Play(at, ProceduralSounds.MetalPanelHit, 0.9f, Random.Range(0.9f, 1.1f));
            Play(at, ProceduralSounds.CanRattle, 0.8f, 1f, 0.18f);
            return true;
        }

        /// <summary>Una rata sale de donde no se la ve, pasa por delante corriendo y se esconde.</summary>
        private bool Rat(Transform view)
        {
            if (ratBody == null || !view.TryGetComponent(out Camera eye) || !run.TryStart(eye, ratSpeed)) return false;
            watcher = eye;
            nextSqueak = 0f;
            rat.SetPositionAndRotation(run.Position, run.Rotation);
            rat.gameObject.SetActive(true);
            return true;
        }

        private void MoveRat()
        {
            if (!run.Running) return;
            if (watcher == null || !watcher.isActiveAndEnabled) watcher = Calm(out var view) ? view.GetComponent<Camera>() : null;
            float moved = run.Tick(watcher, Time.deltaTime);
            rat.SetPositionAndRotation(run.Position, run.Rotation);
            ratBody.Animate(moved, Time.deltaTime);
            if (ratVoice != null) ratVoice.transform.position = run.Position; // el chillido va con ella
            if (!run.Running)
            {
                rat.gameObject.SetActive(false);
                return;
            }
            if (ratBody.Stepped) Scratch();
            if (!run.Seen || Time.time < nextSqueak) return;
            nextSqueak = Time.time + Random.Range(1.6f, 3f);
            ratVoice = Play(run.Position, ProceduralSounds.RatSqueak(Random.Range(0, ProceduralSounds.RatSqueaks)), 0.75f, Random.Range(0.94f, 1.08f));
        }

        private void Scratch()
        {
            if (voice == null) return;
            if (claws == null)
            {
                claws = Instantiate(voice, transform);
                claws.gameObject.SetActive(true);
            }
            claws.transform.position = run.Position;
            claws.pitch = Random.Range(0.85f, 1.2f);
            claws.PlayOneShot(ProceduralSounds.RatClaws, Random.Range(0.14f, 0.26f));
        }

        private AudioSource Play(Vector3 at, AudioClip clip, float volume, float pitch, float delay = 0f)
        {
            if (voice == null || clip == null) return null;
            var source = Instantiate(voice, at, Quaternion.identity);
            source.gameObject.SetActive(true);
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.PlayDelayed(delay);
            Destroy(source.gameObject, clip.length / pitch + delay + 0.2f);
            return source;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }
    }
}
