using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lo que recuerda este equipo (nombre y personaje). Los jugadores virtuales del editor comparten los ajustes guardados
    /// con el principal, así que cada uno usa su propia clave: si no, el nombre escrito en uno aparecía en los demás.
    /// </summary>
    public static class LocalProfile
    {
        private static string suffix;

        public static string Key(string name) => name + (suffix ??= Application.isEditor ? SuffixFor(Application.dataPath) : string.Empty);

        /// <summary>«…/Library/VP/mppm1234/Assets» → «@mppm1234». En el editor principal, vacío.</summary>
        public static string SuffixFor(string dataPath)
        {
            const string Mark = "/VP/";
            string path = dataPath.Replace('\\', '/');
            int at = path.IndexOf(Mark, System.StringComparison.Ordinal);
            if (at < 0) return string.Empty;
            int from = at + Mark.Length, to = path.IndexOf('/', from);
            return "@" + (to < 0 ? path[from..] : path[from..to]);
        }
    }
}
