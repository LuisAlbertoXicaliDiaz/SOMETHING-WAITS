using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.World
{
    /// <summary>
    /// Distribuciones de botones del mando, elegibles en Opciones → Controles. Cambian solo las asignaciones del mando
    /// (teclado y ratón no se tocan) y se guardan entre partidas. Los iconos y textos de la pantalla salen de aquí,
    /// así que siempre muestran el botón que de verdad hace cada cosa.
    /// </summary>
    public static class GamepadLayouts
    {
        private const string PrefKey = "sw.padLayout";

        public readonly struct Layout
        {
            public readonly string Name, Description;
            public readonly IReadOnlyDictionary<string, string> Controls;
            public Layout(string name, string description, Dictionary<string, string> controls) { Name = name; Description = description; Controls = controls; }
        }

        /// <summary>Clásica: la de siempre. Las demás parten de ella y cambian lo que se indica.</summary>
        private static readonly Dictionary<string, string> Classic = new()
        {
            ["Move"] = "leftStick", ["Look"] = "rightStick", ["SprintToggle"] = "leftStickPress",
            ["Interact"] = "buttonSouth", ["Crouch"] = "buttonEast", ["Battery"] = "buttonWest", ["Flashlight"] = "buttonNorth",
            ["UseSelected"] = "rightTrigger", ["Aim"] = "leftTrigger", ["Previous"] = "leftShoulder", ["Next"] = "rightShoulder",
            ["SpectatorPrevious"] = "leftShoulder", ["SpectatorNext"] = "rightShoulder", ["Drop"] = "dpad/down", ["Ability"] = "dpad/up", ["AbilityInfo"] = "dpad/right", ["Talk"] = "dpad/left", ["Phrases"] = "rightStickPress", ["Pause"] = "start",
        };

        public static readonly Layout[] All =
        {
            new("Clásica", "A interactúa, B se agacha, X cambia la batería e Y enciende la linterna. Gatillos para usar y apuntar.", Classic),
            new("Táctica", "Agacharse en R3, como en muchos shooters. B enciende la linterna e Y suelta el objeto.", With(new()
            {
                ["Crouch"] = "rightStickPress", ["Flashlight"] = "buttonEast", ["Drop"] = "buttonNorth", ["Phrases"] = "dpad/down",
            })),
            new("Gatillos invertidos", "Usar y apuntar en los botones superiores (RB/LB); cambiar de objeto en los gatillos (LT/RT).", With(new()
            {
                ["UseSelected"] = "rightShoulder", ["Aim"] = "leftShoulder", ["Previous"] = "leftTrigger", ["Next"] = "rightTrigger",
                ["SpectatorPrevious"] = "leftTrigger", ["SpectatorNext"] = "rightTrigger",
            })),
            new("Zurda", "Sticks intercambiados: te mueves con el derecho y miras con el izquierdo. Gatillos y botones superiores, también al revés.", With(new()
            {
                ["Move"] = "rightStick", ["Look"] = "leftStick", ["SprintToggle"] = "rightStickPress", ["Phrases"] = "leftStickPress",
                ["UseSelected"] = "leftTrigger", ["Aim"] = "rightTrigger", ["Previous"] = "rightShoulder", ["Next"] = "leftShoulder",
                ["SpectatorPrevious"] = "rightShoulder", ["SpectatorNext"] = "leftShoulder",
            })),
        };

        private static Dictionary<string, string> With(Dictionary<string, string> changes)
        {
            var map = new Dictionary<string, string>(Classic);
            foreach (var kv in changes) map[kv.Key] = kv.Value;
            return map;
        }

        private static int current = -1;

        public static int Current
        {
            get
            {
                if (current < 0) current = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, All.Length - 1);
                return current;
            }
            set
            {
                int next = Mathf.Clamp(value, 0, All.Length - 1);
                if (next == Current) return;
                current = next;
                PlayerPrefs.SetInt(PrefKey, next);
                Apply();
            }
        }

        /// <summary>El control del mando que hace <paramref name="action"/> en la distribución elegida (p. ej. "buttonSouth"), o null.</summary>
        public static string ControlFor(string action) => All[Current].Controls.TryGetValue(action, out var c) ? c : null;

        /// <summary>Nombre corto del botón, como lo pone el mando.</summary>
        public static string LabelFor(string control, bool playStation) => control switch
        {
            "buttonSouth" => playStation ? "X" : "A",
            "buttonEast" => playStation ? "○" : "B",
            "buttonWest" => playStation ? "□" : "X",
            "buttonNorth" => playStation ? "△" : "Y",
            "leftShoulder" => playStation ? "L1" : "LB",
            "rightShoulder" => playStation ? "R1" : "RB",
            "leftTrigger" => playStation ? "L2" : "LT",
            "rightTrigger" => playStation ? "R2" : "RT",
            "leftStickPress" => "L3",
            "rightStickPress" => "R3",
            "dpad/down" => "↓",
            "dpad/up" => "↑",
            "dpad/right" => "→",
            "dpad/left" => "←",
            "start" => playStation ? "Options" : "Menu",
            _ => control,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyOnStart() => Apply();

        /// <summary>Pone en las acciones del jugador los botones de la distribución elegida. Solo cambia los enlaces del mando.</summary>
        public static void Apply(InputActionAsset asset = null) => Apply(asset, Current);

        public static void Apply(InputActionAsset asset, int layout)
        {
            var map = (asset != null ? asset : InputSystem.actions)?.FindActionMap("Player", false);
            if (map == null) return;
            foreach (var kv in All[Mathf.Clamp(layout, 0, All.Length - 1)].Controls)
            {
                var action = map.FindAction(kv.Key, false);
                if (action == null) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite || binding.isPartOfComposite || binding.path == null || !binding.path.StartsWith("<Gamepad>/")) continue;
                    string path = "<Gamepad>/" + kv.Value;
                    if (path == binding.path) action.RemoveBindingOverride(i);
                    else action.ApplyBindingOverride(i, path);
                    break;
                }
            }
        }
    }
}
