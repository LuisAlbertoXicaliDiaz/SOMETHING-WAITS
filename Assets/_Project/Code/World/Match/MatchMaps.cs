using UnityEngine;
using UnityEngine.SceneManagement;

namespace SomethingWaits.World
{
    public enum MatchMap : byte { Laboratorio = 0, Bosque = 1 }

    /// <summary>
    /// Los mapas que se pueden jugar (K-02): su escena y las palabras que cambian de uno a otro. El anfitrión elige
    /// (<see cref="MatchSetup.Map"/>) y carga la escena antes de abrir la partida; quien se une recibe la suya por la red.
    /// </summary>
    public static class MatchMaps
    {
        public const int Count = 2;
        public const string ForestScene = "Forest_01", LabScene = "Lab_01";

        private static int cachedHandle;
        private static MatchMap cached;
        private static bool known;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => known = false;

        /// <summary>El mapa de la escena abierta. Las escenas de pruebas cuentan como laboratorio.</summary>
        public static MatchMap Current
        {
            get
            {
                var scene = SceneManager.GetActiveScene();
                int handle = scene.GetHashCode();
                if (known && handle == cachedHandle) return cached;
                known = true;
                cachedHandle = handle;
                return cached = scene.name == ForestScene ? MatchMap.Bosque : MatchMap.Laboratorio;
            }
        }

        public static bool InForest => Current == MatchMap.Bosque;
        public static string SceneOf(MatchMap map) => map == MatchMap.Bosque ? ForestScene : LabScene;
        public static string NameOf(MatchMap map) => map == MatchMap.Bosque ? "Bosque" : "Laboratorio";
        public static string About(MatchMap map) => map == MatchMap.Bosque
            ? "Estación forestal: edificios sueltos y senderos a oscuras."
            : "Instalación bajo tierra: pasillos, sótano y planta alta.";

        /// <summary>Por dónde se sale. Los dos son masculinos: valen «el», «al» y «del».</summary>
        public static string Exit => InForest ? "teleférico" : "ascensor";
        public static string ExitCaps => InForest ? "TELEFÉRICO" : "ASCENSOR";
        public static string Installation => InForest ? "Instalación 02" : "Instalación 04";
    }
}
