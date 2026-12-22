using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Latido del jugador local: más rápido y fuerte cuanto más cerca está el peligro. No es un estímulo.</summary>
    public sealed class HeartbeatAudio : MonoBehaviour
    {
        private AudioSource source;
        private float smooth, next;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        private void Update()
        {
            smooth = Mathf.MoveTowards(smooth, ThreatSense.Level, Time.deltaTime * (ThreatSense.Level > smooth ? 0.8f : 0.25f));
            if (smooth < 0.08f || Time.time < next) return;
            source.PlayOneShot(ProceduralSounds.Heartbeat, Mathf.Lerp(0.15f, 0.8f, smooth));
            if (smooth >= 0.25f) SoundSubtitles.ReportLocal("Latido acelerado", 1.8f);
            next = Time.time + Mathf.Lerp(1.15f, 0.46f, smooth);
        }
    }
}
