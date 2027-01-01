using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Sonidos de las misiones sorpresa: solo grabaciones, ninguno hecho por código (usuario, 2026-12-31). Cada uno tiene su archivo propio y,
    /// mientras no esté, otra grabación que ya está en el juego. Basta con añadir el archivo a Resources/Audio para que lo use.
    /// </summary>
    public static class SurpriseSounds
    {
        public static readonly string[] Valve = { "valvula_giro", "escopeta_cierra" };
        public static readonly string[] Burst = { "vapor_revienta", "capo_cerrar" };
        public static readonly string[] Signal = { "avisador_pulso", "cargador_pinzas" };
        public static readonly string[] Fit = { "pieza_encaja", "cargador_pinzas" };
        public static readonly string[] Ready = { "cargador_listo" };
        public static readonly string[] Static = { "radio_ruido" };
        public static readonly string[] Morse = { "radio_telegrafo" };
        public static readonly string[] Antenna = { "antena_zumbido", "cargador_zumbido" };
        public static readonly string[] Trip = { "interruptor_salta", "capo_cerrar" };
        public static readonly string[] Sparks = { "chispas" };
        public static readonly string[] Lever = { "interruptor_sube", "escopeta_cierra" };
        public static readonly string[] Unclamp = { "montar_trinquete" };
        public static readonly string[] Heart = { "capsula_latido" };
        public static readonly string[] Drop = { "capsula_suelo", "capo_cerrar" };
        public static readonly string[] Dock = { "capsula_base", "capo_cerrar" };

        /// <summary>El suyo, el de reserva o nada.</summary>
        public static AudioClip Get(string[] names)
        {
            foreach (string n in names) if (SoundFiles.Find(n) is { } clip) return clip;
            return null;
        }

        public static void Play(AudioSource source, string[] names, float volume = 1f)
        {
            if (source != null && source.isActiveAndEnabled && Get(names) is { } clip) source.PlayOneShot(clip, volume);
        }

        /// <summary>Enciende o apaga un sonido continuo.</summary>
        public static void Loop(AudioSource source, string[] names, bool on, float volume = 1f)
        {
            if (source == null) return;
            if (!on)
            {
                if (source.isPlaying) source.Stop();
                return;
            }
            source.volume = volume;
            if (source.isPlaying || !source.isActiveAndEnabled || Get(names) is not { } clip) return;
            source.clip = clip;
            source.loop = true;
            source.Play();
        }
    }
}
