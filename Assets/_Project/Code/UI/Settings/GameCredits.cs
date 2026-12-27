namespace SomethingWaits.UI
{
    /// <summary>
    /// Créditos del juego (Opciones → Créditos). Deben coincidir con Docs/AUDIO_SOURCES.md y Docs/UI_SOURCES.md.
    /// Las obras CC BY obligan a citar autor, título, enlace, licencia y cambios: no quitar esas entradas mientras se usen.
    /// </summary>
    internal static class GameCredits
    {
        public readonly struct Entry
        {
            public readonly string What, Who, About, License, Link;
            public Entry(string what, string who, string about, string license = null, string link = null) { What = what; Who = who; About = about; License = license; Link = link; }
        }

        public static readonly (string Title, Entry[] Entries)[] Groups =
        {
            ("El juego", new[]
            {
                new Entry("Creación y dirección", "Luis Diaz", "La idea, las criaturas, el laboratorio y cada decisión de Something Waits."),
                new Entry("Pruebas", "Luis Diaz", "Partidas de prueba, solo y en equipo, en cada versión."),
                new Entry("Desarrollo", "Luis Diaz", "Código, modelos, interfaz y montaje del sonido."),
            }),
            ("Sonido", new[]
            {
                new Entry("Footsteps on Different Surfaces", "congusbongus", "Los pasos sobre charcos. Adaptados para el juego.", "CC BY 3.0", "opengameart.org/content/footsteps-on-different-surfaces\ncreativecommons.org/licenses/by/3.0"),
                new Entry("75 CC0 breaking / falling / hit sfx", "rubberduck", "Cristales pisados y latas.", "CC0", "opengameart.org/content/75-cc0-breaking-falling-hit-sfx"),
                new Entry("27 metal audio samples", "blacklodgegames", "Latas que ruedan y delatan.", "CC0", "opengameart.org/content/27-metal-audio-samples-sfx"),
                new Entry("BigSoundBank", "Joseph Sardin", "La voz de The Goat: cabras, caballos y golpes, transformados.", "CC0", "bigsoundbank.com"),
                new Entry("Freesound", "craigsmith, CmdRobot, mrrap4food, qubodup, simcotter, betchkal, Paresh, lauramellis, Bidone y otros", "La voz de The Hound: perros, lobos, un tigre y un león, transformados.", "CC0", "freesound.org"),
                new Entry("Jumpscare Sound Effects", "99Sounds", "Golpes de los sustos, mezclados con otras capas.", "Licencia de 99Sounds", "99sounds.org/license"),
                new Entry("Ambientes de terror", "FreeSoundEffects", "El aire del laboratorio y su tensión."),
                new Entry("Sonidos de terror 8D", "sonidosKMD", "Capas de gritos, rugidos, risas y ecos lejanos."),
            }),
            ("Letra e iconos", new[]
            {
                new Entry("Special Elite", "Astigmatic", "La letra de máquina de escribir de títulos y notas.", "Apache 2.0", "fonts.google.com/specimen/Special+Elite"),
                new Entry("IBM Plex Mono", "IBM", "La letra de los paneles y las pantallas.", "SIL OFL 1.1", "fonts.google.com/specimen/IBM+Plex+Mono"),
                new Entry("Input Prompts", "Kenney", "Dibujos de teclas, ratón y botones del mando.", "CC0", "kenney.nl/assets/input-prompts"),
            }),
            ("Modelos y programas", new[]
            {
                new Entry("MakeHuman y MPFB", "Comunidad MakeHuman", "La base de los personajes y de sus manos.", "Recursos CC0", "static.makehumancommunity.org"),
                new Entry("Blender", "Blender Foundation", "Personajes, criaturas y animaciones.", null, "blender.org"),
                new Entry("Unity 6 y Netcode", "Unity Technologies", "Motor del juego y partidas en red.", null, "unity.com"),
            }),
        };
    }
}
