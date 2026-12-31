namespace SomethingWaits.World
{
    /// <summary>
    /// La curva de la calma: algo crece despacio mientras no pasa nada, se corta de golpe, el edificio calla unos segundos y suena un golpe cerca.
    /// Y vuelta a empezar. No depende de dónde está ninguna criatura ni avisa de nada: con peligro de verdad se retira. Lógica pura.
    /// </summary>
    internal sealed class Unease
    {
        /// <summary>Segundos: lo que tarda en crecer, y el silencio de después (mínimo y máximo).</summary>
        public const float ShortBuild = 60f, LongBuild = 100f, ShortHush = 4f, LongHush = 7f;

        private float build = ShortBuild, hush;

        /// <summary>0–1.</summary>
        public float Level { get; private set; }
        public bool IsHushed => hush > 0f;

        /// <param name="calm">Sin peligro cerca ni escena en marcha.</param>
        /// <param name="chance">0–1 al azar: cuánto durará lo siguiente.</param>
        /// <returns>True cuando acaba el silencio: ahora, el golpe.</returns>
        public bool Tick(float dt, bool calm, float chance)
        {
            if (!calm)
            {
                hush = 0f;
                Level = System.Math.Max(0f, Level - dt * 0.5f);
                return false;
            }
            if (hush > 0f)
            {
                Level = System.Math.Max(0f, Level - dt * 4f);
                hush -= dt;
                if (hush > 0f) return false;
                build = ShortBuild + (LongBuild - ShortBuild) * chance;
                return true;
            }
            Level += dt / build;
            if (Level < 1f) return false;
            Level = 1f;
            hush = ShortHush + (LongHush - ShortHush) * chance;
            return false;
        }
    }
}
