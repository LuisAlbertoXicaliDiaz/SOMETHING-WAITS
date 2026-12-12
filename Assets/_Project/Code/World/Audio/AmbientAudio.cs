using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Ambiente sonoro local: zumbido grave continuo y golpes metálicos lejanos. No son estímulos.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AmbientAudio : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float volume = 0.13f;
        [SerializeField] private Vector2 distantEverySeconds = new Vector2(18f, 45f);

        private AudioSource source;
        private float nextDistant;

        private void Start()
        {
            ProceduralSounds.Prewarm();
            source = GetComponent<AudioSource>();
            source.clip = ProceduralSounds.Ambience;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = volume;
            source.Play();
            Schedule();
        }

        private void Update()
        {
            if (Time.time < nextDistant) return;
            source.PlayOneShot(ProceduralSounds.DistantClang, Random.Range(0.10f, 0.28f));
            Schedule();
        }

        private void Schedule() => nextDistant = Time.time + Random.Range(distantEverySeconds.x, distantEverySeconds.y);
    }
}
