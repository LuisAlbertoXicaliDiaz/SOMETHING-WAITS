using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Ambiente sonoro local: zumbido grave continuo, un aire que no es del todo aire y, lejos, golpes, aullidos y voces sin palabras. No son estímulos.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AmbientAudio : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float volume = 0.13f;
        [SerializeField] private Vector2 distantEverySeconds = new Vector2(16f, 38f);
        [SerializeField, Range(0f, 1f)] private float airVolume = 0.30f;

        private const int FarSounds = 8, Branches = 3;
        private AudioSource source, air, far;
        private float nextDistant, airLevel;
        private int lastFar = -1;
        private bool forest;

        private void Start()
        {
            ProceduralSounds.Prewarm();
            source = GetComponent<AudioSource>();
            source.clip = ProceduralSounds.Ambience;
            source.loop = true;
            source.spatialBlend = 0f;
            source.ignoreListenerVolume = true; // el ambiente tiene su propio volumen (AudioMix)
            forest = MatchMaps.InForest;
            if (forest) // fuera no hay zumbido de edificio: viento
            {
                volume *= 0.35f;
                airVolume *= 1.5f;
                for (int i = 1; i <= Branches; i++) SoundFiles.Get("bosque_rama_" + i);
            }
            source.volume = volume * AudioMix.AmbienceGain;
            source.Play();
            air = Extra();
            air.clip = SoundFiles.Get(forest ? "bosque_viento" : "ambiente_fondo");
            air.loop = true;
            air.volume = 0f;
            air.Play();
            far = Extra();
            for (int i = 1; i <= FarSounds; i++) SoundFiles.Get("lejos_" + i);
            Schedule();
        }

        private AudioSource Extra()
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.ignoreListenerVolume = true;
            return a;
        }

        private void Update()
        {
            // En el susto todo lo demás calla: el grito llega desde el silencio.
            // Y con algo muy cerca, el edificio entero contiene la respiración.
            float quiet = ThreatSense.IsScaring ? 0f : 1f - ThreatSense.Silence;
            float gain = AudioMix.AmbienceGain;
            source.volume = volume * quiet * gain;
            far.volume = quiet * gain;
            airLevel = Mathf.MoveTowards(airLevel, airVolume * 0.8f * quiet, quiet > 0f ? Time.deltaTime * 0.15f : 1f);
            air.volume = airLevel * gain;
            if (Time.time < nextDistant || quiet < 0.5f) return;
            if (forest && Random.value < 0.6f)
            {
                far.panStereo = Random.Range(-0.9f, 0.9f);
                far.pitch = Random.Range(0.85f, 1.15f);
                far.PlayOneShot(SoundFiles.Get("bosque_rama_" + Random.Range(1, Branches + 1)), Random.Range(0.15f, 0.5f));
            }
            else if (!forest && Random.value < 0.3f) source.PlayOneShot(ProceduralSounds.DistantClang, Random.Range(0.8f, 1.6f));
            else
            {
                // Nunca el mismo dos veces seguidas, y cada vez desde un lado.
                int pick = Random.Range(1, FarSounds);
                if (pick >= lastFar && lastFar > 0) pick++;
                lastFar = pick;
                far.panStereo = Random.Range(-0.85f, 0.85f);
                far.pitch = Random.Range(0.85f, 1.05f);
                var farClip = SoundFiles.Get("lejos_" + pick);
                if (farClip != null) far.PlayOneShot(farClip, Random.Range(0.22f, 0.45f));
            }
            Schedule();
        }

        private void Schedule() => nextDistant = Time.time + Random.Range(distantEverySeconds.x, distantEverySeconds.y);
    }
}
