using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Fuga de vapor intermitente (propuesta 001 §6). Estorba la vista unos segundos y silba. Solo presentación:
    /// cada equipo la ve a su ritmo, no hace daño y ninguna criatura la oye.
    /// </summary>
    public sealed class SteamVent : MonoBehaviour
    {
        [SerializeField] private ParticleSystem steam;
        [SerializeField] private AudioSource audioSource;
        [Header("Prototipo")]
        [SerializeField, Min(0.2f)] private float blowSeconds = 2.4f;
        [SerializeField] private Vector2 pauseSeconds = new Vector2(5f, 9f);

        private Vector3 cachedPos;
        private float next;

        public bool IsBlowing { get; private set; }
        public int Particles => steam.particleCount;

        private void Start()
        {
            cachedPos = transform.position;
            next = Time.time + Random.Range(0.5f, pauseSeconds.x);
        }

        private void Update()
        {
            float now = Time.time;
            if (now < next) return;
            IsBlowing = !IsBlowing;
            next = now + (IsBlowing ? blowSeconds : Random.Range(pauseSeconds.x, pauseSeconds.y));
            if (IsBlowing)
            {
                steam.Play();
                var cam = ActiveCameraCache.Get();
                if (cam == null || (cachedPos - cam.transform.position).sqrMagnitude <= 24f * 24f)
                    audioSource.PlayOneShot(ProceduralSounds.Steam, 0.5f * (1f - ThreatSense.Silence));
            }
            else steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
