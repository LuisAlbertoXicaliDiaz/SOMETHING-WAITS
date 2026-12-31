using System.Threading.Tasks;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Música local por capas: fondo grave casi siempre, cuerdas cuando el peligro se acerca y pulso al ser perseguido.
    /// De vez en cuando calla del todo: el silencio también asusta. No es un estímulo ni revela dónde está nada.
    /// </summary>
    public sealed class TensionMusic : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float droneVolume = 0.30f;
        [SerializeField, Range(0f, 1f)] private float menuThemeVolume = 0.46f;
        [SerializeField, Range(0f, 1f)] private float stringsVolume = 0.17f;
        [SerializeField, Range(0f, 1f)] private float pulseVolume = 0.34f;
        [SerializeField, Range(0f, 1f)] private float noteVolume = 0.16f;
        [SerializeField] private Vector2 noteEverySeconds = new Vector2(14f, 34f);
        [SerializeField] private Vector2 silenceEverySeconds = new Vector2(70f, 130f);
        [SerializeField] private Vector2 silenceSeconds = new Vector2(8f, 15f);

        /// <summary>Sube las capas de partida (usuario, 2026-12-30: «el volumen es bajo y la tensión no se siente»). El golpe de aviso ya sonaba fuerte.</summary>
        private const float Louder = 1.5f;

        private static readonly double[] Notes = { 82.4, 87.3, 116.5, 123.5, 164.8 };
        private static AudioClip drone, strings, pulse, swell, menuTheme;
        private static AudioClip[] notes;

        [Tooltip("Capa grabada que entra cuando el peligro se acerca.")]
        [SerializeField, Range(0f, 1f)] private float dreadVolume = 0.55f;
        private AudioClip alarm;
        private AudioSource menuSource, dreadSource, droneSource, stringsSource, pulseSource, accents;
        private float threat, nextNote, nextSilence, silentUntil;
        private bool alarmed;

        /// <summary>Tensión que está sonando, 0–1 (pruebas).</summary>
        public float Intensity => threat;
        public bool IsReady { get; private set; }

        private async void Start()
        {
            if (drone == null || strings == null || pulse == null || swell == null || menuTheme == null || notes == null || notes.Length != Notes.Length || notes[0] == null)
            {
                var render = Task.Run(() => (d: ScoreSynth.Drone(), s: ScoreSynth.Strings(), p: ScoreSynth.Pulse(), w: ScoreSynth.Swell(),
                    m: ScoreSynth.MenuTheme(), n: System.Array.ConvertAll(Notes, hz => ScoreSynth.Note(hz))));
                var r = await render;
                if (this == null) return; // se cerró la escena mientras tanto
                drone = Clip("musica_fondo", r.d);
                strings = Clip("musica_cuerdas", r.s);
                pulse = Clip("musica_pulso", r.p);
                swell = Clip("musica_oleada", r.w);
                menuTheme = Clip("musica_menu", r.m);
                notes = new AudioClip[r.n.Length];
                for (int i = 0; i < notes.Length; i++) notes[i] = Clip("musica_nota_" + i, r.n[i]);
            }
            menuSource = Layer(menuTheme);
            droneSource = Layer(drone);
            stringsSource = Layer(strings);
            pulseSource = Layer(pulse);
            accents = Layer(null);
            dreadSource = Layer(SoundFiles.Get("ambiente_tension"));
            alarm = SoundFiles.Get("golpe_caza");
            nextNote = Time.time + Random.Range(noteEverySeconds.x, noteEverySeconds.y) * 0.5f;
            nextSilence = Time.time + Random.Range(silenceEverySeconds.x, silenceEverySeconds.y);
            IsReady = true;
        }

        private static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length / 2, 2, ScoreSynth.Rate, false);
            clip.hideFlags = HideFlags.HideAndDontSave;
            clip.SetData(data, 0);
            return clip;
        }

        private AudioSource Layer(AudioClip clip)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.priority = 8;
            a.ignoreListenerVolume = true; // la música tiene su propio volumen (AudioMix)
            a.volume = 0f;
            a.loop = clip != null;
            a.clip = clip;
            if (clip != null) a.Play();
            return a;
        }

        private void Update()
        {
            if (!IsReady) return;
            accents.volume = AudioMix.MusicGain;
            float dt = Time.deltaTime, mix = ThreatSense.IsScaring ? 0f : 1f, level = ThreatSense.Level;
            bool inMenu = Unity.Netcode.NetworkManager.Singleton == null || !Unity.Netcode.NetworkManager.Singleton.IsListening;
            if (inMenu)
            {
                Fade(menuSource, menuThemeVolume * mix, dt * 0.25f);
                Fade(droneSource, 0f, dt * 0.4f);
                Fade(stringsSource, 0f, dt * 0.4f);
                Fade(pulseSource, 0f, dt * 0.4f);
                Fade(dreadSource, 0f, dt * 0.4f);
                return;
            }
            Fade(menuSource, 0f, dt * 0.35f);
            threat = Mathf.MoveTowards(threat, level, dt * (level > threat ? 0.45f : 0.09f)); // sube rápido, tarda en irse

            bool calm = threat < 0.12f;
            if (calm && Time.time >= nextSilence)
            {
                silentUntil = Time.time + Random.Range(silenceSeconds.x, silenceSeconds.y);
                nextSilence = silentUntil + Random.Range(silenceEverySeconds.x, silenceEverySeconds.y);
            }
            bool silent = calm && Time.time < silentUntil;

            // Sala, cinemáticas y final: como estaba, para no tapar las voces.
            float more = TeamLobby.IsOpen || IntroSequence.IsPlaying || EscapeSequence.IsPlaying ? 1f : Louder;
            Fade(droneSource, silent ? 0f : droneVolume * more * Mathf.Lerp(0.75f, 1.15f, threat) * mix, dt * 0.12f);
            Fade(stringsSource, stringsVolume * more * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.60f, threat)) * mix, dt * 0.16f);
            Fade(pulseSource, pulseVolume * more * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.85f, threat)) * mix, dt * 0.5f);

            Fade(dreadSource, dreadVolume * more * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.75f, threat)) * mix, dt * 0.25f);

            if (threat > 0.5f && !alarmed)
            {
                if (swell != null) accents.PlayOneShot(swell, 0.42f * mix);
                if (alarm != null) accents.PlayOneShot(alarm, 0.9f * mix);
            }
            if (threat > 0.5f) alarmed = true;
            else if (threat < 0.15f) alarmed = false;

            if (Time.time < nextNote) return;
            nextNote = Time.time + Random.Range(noteEverySeconds.x, noteEverySeconds.y);
            if (!silent && threat < 0.4f && notes != null && notes.Length > 0)
            {
                var note = notes[Random.Range(0, notes.Length)];
                if (note != null) accents.PlayOneShot(note, noteVolume * more * Random.Range(0.5f, 1f) * mix);
            }
        }

        private readonly System.Collections.Generic.Dictionary<AudioSource, float> levels = new();

        /// <summary>La mezcla cambia despacio; el volumen que elige la persona, al momento.</summary>
        private void Fade(AudioSource a, float target, float step)
        {
            levels.TryGetValue(a, out float level);
            levels[a] = level = Mathf.MoveTowards(level, target, ThreatSense.IsScaring ? 1f : step);
            a.volume = level * AudioMix.MusicGain;
        }
    }
}
