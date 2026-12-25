using SomethingWaits.Creatures.Core;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Elegir qué criatura toca al probar en el editor. Al azar es lo normal.</summary>
    internal static class CreatureMenu
    {
        private const string Key = "SomethingWaits.ForcedCreature", Root = "SOMETHING WAITS/Criatura de la partida/";

        [MenuItem(Root + "Al azar")] private static void Any() => Set(string.Empty);
        [MenuItem(Root + "Rastreador")] private static void Tracker() => Set("rastreador");
        [MenuItem(Root + "El Huésped")] private static void Guest() => Set("huesped");
        [MenuItem(Root + "Observador")] private static void Observer() => Set("observador");
        [MenuItem(Root + "El Trepador")] private static void Climber() => Set("trepador");
        [MenuItem(Root + "El Residente")] private static void Resident() => Set("residente");
        [MenuItem(Root + "El Cabrío")] private static void Goat() => Set("cabrio");
        [MenuItem(Root + "El Carnicero (bosque)")] private static void Swine() => Set("carnicero");

        [MenuItem(Root + "Al azar", true)] private static bool AnyOn() => Check("Al azar", string.Empty);
        [MenuItem(Root + "Rastreador", true)] private static bool TrackerOn() => Check("Rastreador", "rastreador");
        [MenuItem(Root + "El Huésped", true)] private static bool GuestOn() => Check("El Huésped", "huesped");
        [MenuItem(Root + "Observador", true)] private static bool ObserverOn() => Check("Observador", "observador");
        [MenuItem(Root + "El Trepador", true)] private static bool ClimberOn() => Check("El Trepador", "trepador");
        [MenuItem(Root + "El Residente", true)] private static bool ResidentOn() => Check("El Residente", "residente");
        [MenuItem(Root + "El Cabrío", true)] private static bool GoatOn() => Check("El Cabrío", "cabrio");
        [MenuItem(Root + "El Carnicero (bosque)", true)] private static bool SwineOn() => Check("El Carnicero (bosque)", "carnicero");

        private static void Set(string id) => EditorPrefs.SetString(Key, id);

        private static bool Check(string item, string id)
        {
            Menu.SetChecked(Root + item, EditorPrefs.GetString(Key, string.Empty) == id);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            string id = EditorPrefs.GetString(Key, string.Empty);
            CreatureSpawner.ForcedId = id.Length > 0 ? id : null;
        }
    }
}
