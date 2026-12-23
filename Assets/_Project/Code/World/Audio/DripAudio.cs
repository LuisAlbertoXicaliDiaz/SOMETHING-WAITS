using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Gotera: señala de oído dónde hay agua. No es un estímulo.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class DripAudio : MonoBehaviour
    {
        private const float RippleSeconds = 0.9f, RippleRadius = 0.34f;

        [Tooltip("Gota que cae y onda que deja (opcional).")]
        [SerializeField] private Transform drop;
        [SerializeField] private Transform ripple;

        private AudioSource source;
        private Vector3 cachedPos;
        private float next, fallFrom, fell = -1f, rippled = -1f, nextDistCheck;
        private bool isFar;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            cachedPos = transform.position;
            if (drop == null) return;
            fallFrom = drop.localPosition.y;
            drop.gameObject.SetActive(false);
            if (ripple != null) ripple.gameObject.SetActive(false);
        }

        private void Update()
        {
            float now = Time.time;
            if (now >= nextDistCheck)
            {
                nextDistCheck = now + 0.4f;
                var cam = ActiveCameraCache.Get();
                bool farNow = cam != null && (cachedPos - cam.transform.position).sqrMagnitude > 24f * 24f;
                if (farNow && !isFar)
                {
                    fell = rippled = -1f;
                    if (drop != null) drop.gameObject.SetActive(false);
                    if (ripple != null) ripple.gameObject.SetActive(false);
                }
                isFar = farNow;
            }
            if (isFar) return;

            Animate();
            if (now < next) return;
            next = now + Random.Range(1.1f, 2.8f);
            if (drop == null)
            {
                Land();
                return;
            }
            fell = now;
            drop.gameObject.SetActive(true);
        }

        private void Animate()
        {
            if (fell >= 0f)
            {
                float t = Time.time - fell, y = fallFrom - 4.9f * t * t;
                Vector3 at = drop.localPosition;
                drop.localPosition = new Vector3(at.x, Mathf.Max(0f, y), at.z);
                if (y <= 0f)
                {
                    fell = -1f;
                    drop.gameObject.SetActive(false);
                    Land();
                }
            }
            if (rippled < 0f || ripple == null) return;
            float k = (Time.time - rippled) / RippleSeconds;
            ripple.gameObject.SetActive(k < 1f);
            if (k >= 1f) rippled = -1f;
            else ripple.localScale = new Vector3(1f, 1f - k, 1f) * Mathf.Max(0.01f, RippleRadius * Mathf.Sqrt(k));
        }

        private void Land()
        {
            rippled = Time.time;
            source.pitch = Random.Range(0.85f, 1.2f);
            source.PlayOneShot(ProceduralSounds.Drip, Random.Range(0.5f, 1f) * (1f - ThreatSense.Silence));
        }
    }
}
