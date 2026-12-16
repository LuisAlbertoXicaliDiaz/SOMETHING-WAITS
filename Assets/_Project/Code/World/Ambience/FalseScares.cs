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
        private Vector3 ratFrom, ratTo;
        private float ratT = -1f, ratLength;

        /// <summary>Último susto (pruebas): 0 vapor, 1 caída, 2 rata.</summary>
        public int Last { get; private set; } = -1;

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

        /// <summary>Una rata cruza por delante, de pared a pared, chillando.</summary>
        private bool Rat(Transform view)
        {
            if (rat == null || ratT >= 0f) return false;
            Vector3 forward = Flat(view.forward), right = Vector3.Cross(Vector3.up, forward);
            float ahead = Random.Range(2.4f, 4f), side = Random.value < 0.5f ? -1f : 1f;
            Vector3 mid = view.position + forward * ahead;
            if (Physics.Raycast(view.position, forward, ahead + 0.5f, Solid, QueryTriggerInteraction.Ignore)) return false;
            if (!Physics.Raycast(mid, Vector3.down, out var floor, 3f, Solid, QueryTriggerInteraction.Ignore)) return false;
            Vector3 ground = floor.point + Vector3.up * 0.03f;
            Vector3 from = Reach(ground, -right * side, 3f), to = Reach(ground, right * side, 3f);
            if (Vector3.Distance(from, to) < 1.5f) return false;
            ratFrom = from;
            ratTo = to;
            ratLength = Vector3.Distance(from, to);
            ratT = 0f;
            rat.gameObject.SetActive(true);
            rat.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            Play(ground, ProceduralSounds.Squeak, 0.8f, Random.Range(0.95f, 1.2f));
            return true;
        }

        /// <summary>Hasta dónde se puede ir a ras de suelo en esa dirección, sin atravesar nada.</summary>
        private static Vector3 Reach(Vector3 ground, Vector3 dir, float max)
        {
            Vector3 low = ground + Vector3.up * 0.08f;
            float d = Physics.Raycast(low, dir, out var hit, max, Solid, QueryTriggerInteraction.Ignore) ? hit.distance - 0.15f : max;
            return ground + dir * Mathf.Max(0f, d);
        }

        private void MoveRat()
        {
            if (ratT < 0f || rat == null) return;
            ratT += Time.deltaTime * ratSpeed / ratLength;
            float t = Mathf.Clamp01(ratT);
            Vector3 p = Vector3.Lerp(ratFrom, ratTo, t);
            p.y += Mathf.Abs(Mathf.Sin(t * ratLength * 9f)) * 0.012f; // trote
            rat.position = p;
            if (ratT < 1f) return;
            ratT = -1f;
            rat.gameObject.SetActive(false);
        }

        private void Play(Vector3 at, AudioClip clip, float volume, float pitch, float delay = 0f)
        {
            if (voice == null || clip == null) return;
            var source = Instantiate(voice, at, Quaternion.identity);
            source.gameObject.SetActive(true);
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.PlayDelayed(delay);
            Destroy(source.gameObject, clip.length / pitch + delay + 0.2f);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }
    }
}
