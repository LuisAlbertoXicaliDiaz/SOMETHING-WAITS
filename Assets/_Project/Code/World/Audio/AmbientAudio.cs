using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Ambiente sonoro local: zumbido grave continuo, un aire que no es del todo aire y, lejos, golpes, aullidos y voces sin palabras.
    /// Encima, una inquietud que crece con la calma y se corta (<see cref="Unease"/>). No son estímulos ni delatan nada.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AmbientAudio : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float volume = 0.13f;
        [SerializeField] private Vector2 distantEverySeconds = new Vector2(16f, 38f);
        [SerializeField, Range(0f, 1f)] private float airVolume = 0.30f;

        // Van aquí y no en las escenas: el usuario pidió más volumen y más ambiente el 2026-12-30 (el fondo sonaba a unos -30 dB).
        private const float Louder = 2f, LouderForest = 1.3f, UneaseVolume = 0.32f, UneaseForest = 0.24f, FarLouder = 1.7f, Sooner = 0.7f;
        private const int FarSounds = 8, Branches = 3, NearSounds = 6;
        private readonly Unease unease = new();
        private AudioSource source, air, far, dread, near;
        private int lastNear = -1;
        private float hushed = 1f;
        private float nextDistant, airLevel;
        private int lastFar = -1;
        private bool forest;

        private void Start()
        {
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
            dread = Extra();
            dread.clip = SoundFiles.Get("inquietud_fondo");
            dread.loop = true;
            dread.volume = 0f;
            dread.Play();
            near = Extra();
            for (int i = 1; i <= NearSounds; i++) SoundFiles.Get("inquietud_cerca_" + i);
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
            // En la sala, las cinemáticas y el final mandan las voces y la radio: el fondo, como estaba.
            bool scene = TeamLobby.IsOpen || IntroSequence.IsPlaying || EscapeSequence.IsPlaying;
            if (unease.Tick(Time.deltaTime, !scene && !ThreatSense.IsScaring && ThreatSense.Level < 0.12f && quiet > 0.9f, Random.value)) Knock(gain);
            hushed = Mathf.MoveTowards(hushed, unease.IsHushed ? 0.12f : 1f, Time.deltaTime * (unease.IsHushed ? 3f : 0.35f));
            float more = scene ? 1f : forest ? LouderForest : Louder;
            source.volume = volume * more * quiet * hushed * gain;
            far.volume = quiet * hushed * gain;
            near.volume = quiet * gain;
            dread.volume = (forest ? UneaseForest : UneaseVolume) * unease.Level * unease.Level * quiet * gain;
            airLevel = Mathf.MoveTowards(airLevel, airVolume * 0.8f * more * quiet, quiet > 0f ? Time.deltaTime * 0.15f : 1f);
            air.volume = airLevel * hushed * gain;
            if (Time.time < nextDistant || quiet < 0.5f || unease.IsHushed) return;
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
                if (farClip != null) far.PlayOneShot(farClip, Random.Range(0.22f, 0.45f) * (scene ? 1f : FarLouder));
            }
            Schedule();
        }

        /// <summary>Tras el silencio, algo en la sala de al lado. En el bosque no hay tuberías: una rama.</summary>
        private void Knock(float gain)
        {
            if (gain <= 0f) return;
            int pick = Random.Range(1, NearSounds);
            if (pick >= lastNear && lastNear > 0) pick++;
            lastNear = pick;
            near.panStereo = Random.Range(0.45f, 0.95f) * (Random.value < 0.5f ? -1f : 1f);
            near.pitch = Random.Range(0.92f, 1.06f);
            var clip = SoundFiles.Get(forest ? "bosque_rama_" + Random.Range(1, Branches + 1) : "inquietud_cerca_" + pick);
            if (clip != null) near.PlayOneShot(clip, Random.Range(0.6f, 0.85f));
        }

        private void Schedule() => nextDistant = Time.time + Random.Range(distantEverySeconds.x, distantEverySeconds.y) * Sooner;
    }
}
