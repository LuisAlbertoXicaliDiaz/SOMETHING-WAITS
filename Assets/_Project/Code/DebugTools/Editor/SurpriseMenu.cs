using SomethingWaits.World;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Elegir qué misión sorpresa toca al probar en el editor. Al azar es lo normal.</summary>
    internal static class SurpriseMenu
    {
        private const string Key = "SomethingWaits.ForcedSurprise", Root = "SOMETHING WAITS/Misión sorpresa/";

        [MenuItem(Root + "Al azar")] private static void Any() => Set(SurpriseKind.None);
        [MenuItem(Root + "La camioneta no arranca")] private static void Truck() => Set(SurpriseKind.Truck);
        [MenuItem(Root + "Pedir auxilio")] private static void Distress() => Set(SurpriseKind.Distress);
        [MenuItem(Root + "Presión en Criogenia")] private static void Pressure() => Set(SurpriseKind.Pressure);
        [MenuItem(Root + "El traslado")] private static void Transfer() => Set(SurpriseKind.Transfer);

        [MenuItem(Root + "Al azar", true)] private static bool AnyOn() => Check("Al azar", SurpriseKind.None);
        [MenuItem(Root + "La camioneta no arranca", true)] private static bool TruckOn() => Check("La camioneta no arranca", SurpriseKind.Truck);
        [MenuItem(Root + "Pedir auxilio", true)] private static bool DistressOn() => Check("Pedir auxilio", SurpriseKind.Distress);
        [MenuItem(Root + "Presión en Criogenia", true)] private static bool PressureOn() => Check("Presión en Criogenia", SurpriseKind.Pressure);
        [MenuItem(Root + "El traslado", true)] private static bool TransferOn() => Check("El traslado", SurpriseKind.Transfer);

        private static void Set(SurpriseKind kind)
        {
            EditorPrefs.SetInt(Key, (int)kind);
            SurpriseMission.ForcedKind = kind;
        }

        private static bool Check(string item, SurpriseKind kind)
        {
            Menu.SetChecked(Root + item, (SurpriseKind)EditorPrefs.GetInt(Key, (int)SurpriseKind.None) == kind);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply() => SurpriseMission.ForcedKind = (SurpriseKind)EditorPrefs.GetInt(Key, (int)SurpriseKind.None);
    }
}
