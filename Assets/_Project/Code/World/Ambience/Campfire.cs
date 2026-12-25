using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Hoguera encendida: la luz tiembla y se mueve con las llamas, y crepita de cerca. Las llamas las anima su sombreador.
    /// Solo presentación, en cada equipo; no quema ni es un estímulo.
    /// </summary>
    public sealed class Campfire : MonoBehaviour
    {
        [SerializeField] private Light glow;
        [SerializeField] private ParticleSystem[] particles = new ParticleSystem[0];
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;
        [Tooltip("La luz solo calcula sombras si se está así de cerca: son seis caras de atlas.")]
        [SerializeField, Min(0f)] private float shadowDistance = 16f;
        [SerializeField, Min(1f)] private float hearDistance = 15f;
        [SerializeField, Min(1f)] private float particleDistance = 38f;

        private AudioSource crackle;
        private Vector3 home;
        private float intensity, seed, nextCheck;
        private bool particlesOn = true;

        /// <summary>¿Se oye ahora mismo? (pruebas)</summary>
        public bool IsAudible => crackle != null && crackle.isPlaying;
        public Light Glow => glow;

        private void Awake()
        {
            seed = transform.position.x * 1.7f + transform.position.z * 0.9f;
            if (glow != null)
            {
                intensity = glow.intensity;
                home = glow.transform.localPosition;
            }
            crackle = gameObject.AddComponent<AudioSource>();
            crackle.clip = SoundFiles.Get("bosque_hoguera");
            crackle.loop = true;
            crackle.playOnAwake = false;
            crackle.spatialBlend = 1f;
            crackle.rolloffMode = AudioRolloffMode.Linear;
            crackle.minDistance = 1.2f;
            crackle.maxDistance = hearDistance;
            crackle.dopplerLevel = 0f;
        }

        private void Update()
        {
            float now = Time.time;
            if (now >= nextCheck)
            {
                nextCheck = now + 0.25f;
                Near();
            }
            crackle.volume = volume * (1f - ThreatSense.Silence);
            if (glow == null) return;
            bool calm = AccessibilityPreferences.ReduceFlicker;
            float slow = Mathf.PerlinNoise(now * (calm ? 0.5f : 2.1f), seed), fast = calm ? 0.5f : Mathf.PerlinNoise(now * 9f, seed + 31f);
            glow.intensity = intensity * (0.72f + 0.38f * slow + 0.24f * (fast - 0.5f));
            float reach = calm ? 0.02f : 0.07f; // las sombras bailan con la llama
            glow.transform.localPosition = home + new Vector3(Mathf.PerlinNoise(now * 2.6f, seed + 7f) - 0.5f, (Mathf.PerlinNoise(now * 3.1f, seed + 13f) - 0.5f) * 0.7f, Mathf.PerlinNoise(now * 2.3f, seed + 19f) - 0.5f) * (reach * 2f);
        }

        private void Near()
        {
            var cam = ActiveCameraCache.Get();
            if (cam == null) return;
            float d = (cam.transform.position - transform.position).sqrMagnitude;
            if (glow != null) glow.shadows = d < shadowDistance * shadowDistance && EffectsQuality.Level >= 1 ? LightShadows.Soft : LightShadows.None;
            // Parar, nunca pausar: una fuente en pausa sigue ocupando una voz.
            bool heard = d < hearDistance * hearDistance * 1.2f;
            if (heard && !crackle.isPlaying) crackle.Play();
            else if (!heard && crackle.isPlaying) crackle.Stop();
            bool show = d < particleDistance * particleDistance;
            if (show == particlesOn) return;
            particlesOn = show;
            foreach (var p in particles)
                if (show) p.Play();
                else p.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
