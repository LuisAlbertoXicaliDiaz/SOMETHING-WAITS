using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Gotera: señala de oído dónde hay agua. No es un estímulo.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class DripAudio : MonoBehaviour
    {
        private AudioSource source;
        private float next;

        private void Awake() => source = GetComponent<AudioSource>();

        private void Update()
        {
            if (Time.time < next) return;
            source.pitch = Random.Range(0.85f, 1.2f);
            source.PlayOneShot(ProceduralSounds.Drip, Random.Range(0.5f, 1f));
            next = Time.time + Random.Range(0.7f, 2.6f);
        }
    }
}
