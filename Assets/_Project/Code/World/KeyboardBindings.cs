using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.World
{
    /// <summary>
    /// Teclas y botones del ratón que cada persona puede cambiar en Opciones → Controles. Solo toca los enlaces de teclado y
    /// ratón (los del mando salen de <see cref="GamepadLayouts"/>) y se guarda en su equipo. Los avisos de pantalla leen de aquí.
    /// </summary>
    public static class KeyboardBindings
    {
        public const string Forward = "Move/up", Back = "Move/down", Left = "Move/left", Right = "Move/right";
        private const string Prefix = "sw.key.";

        /// <summary>Acción (o dirección de movimiento) y su tecla de siempre.</summary>
        private static readonly (string Id, string Path)[] Defaults =
        {
            (Forward, "<Keyboard>/w"), (Back, "<Keyboard>/s"), (Left, "<Keyboard>/a"), (Right, "<Keyboard>/d"),
            ("Sprint", "<Keyboard>/leftShift"), ("Crouch", "<Keyboard>/c"), ("Jump", "<Keyboard>/space"), ("Interact", "<Keyboard>/e"),
            ("Flashlight", "<Keyboard>/f"), ("Battery", "<Keyboard>/r"), ("UseSelected", "<Mouse>/leftButton"), ("Aim", "<Mouse>/rightButton"),
            ("Drop", "<Keyboard>/g"), ("Ability", "<Keyboard>/q"), ("AbilityInfo", "<Keyboard>/h"), ("Talk", "<Keyboard>/v"), ("Phrases", "<Keyboard>/t"),
        };

        /// <summary>Teclas con un uso fijo: menús, huecos del inventario, flechas (también mueven) y ayudas de desarrollo.</summary>
        private static readonly HashSet<string> Reserved = new()
        {
            "escape", "enter", "numpadEnter", "1", "2", "3", "4", "upArrow", "downArrow", "leftArrow", "rightArrow",
            "f1", "f2", "f3", "f4", "leftMeta", "rightMeta", "contextMenu", "printScreen",
        };

        private static Dictionary<string, string> current;

        public static IEnumerable<string> All { get { foreach (var d in Defaults) yield return d.Id; } }

        private static Dictionary<string, string> Map
        {
            get
            {
                if (current != null) return current;
                current = new Dictionary<string, string>();
                foreach (var (id, path) in Defaults) current[id] = PlayerPrefs.GetString(Prefix + id, path);
                return current;
            }
        }

        public static bool CanChange(string id) => id != null && Map.ContainsKey(id);
        public static string PathFor(string id) => id != null && Map.TryGetValue(id, out string path) ? path : null;
        public static bool IsReserved(string path) => string.IsNullOrEmpty(path) || Reserved.Contains(path.Substring(path.IndexOf('/') + 1));

        public static bool IsDefault(string id)
        {
            foreach (var d in Defaults) if (d.Id == id) return d.Path == PathFor(id);
            return true;
        }

        public static bool AreDefault
        {
            get { foreach (var d in Defaults) if (Map[d.Id] != d.Path) return false; return true; }
        }

        /// <summary>
        /// Asigna una tecla. Si otra acción ya la usaba, se intercambian: nunca queda una acción sin tecla ni dos con la misma.
        /// </summary>
        /// <param name="swapped">La acción que ha recibido la tecla anterior, o null.</param>
        public static bool Set(string id, string path, out string swapped)
        {
            swapped = null;
            if (!CanChange(id) || IsReserved(path)) return false;
            string before = Map[id];
            if (before == path) return true;
            foreach (var d in Defaults)
                if (d.Id != id && Map[d.Id] == path) swapped = d.Id;
            Store(id, path);
            if (swapped != null) Store(swapped, before);
            Apply();
            return true;
        }

        public static void ResetToDefaults()
        {
            foreach (var (id, path) in Defaults) Store(id, path);
            Apply();
        }

        private static void Store(string id, string path)
        {
            Map[id] = path;
            foreach (var d in Defaults)
                if (d.Id == id)
                {
                    if (d.Path == path) PlayerPrefs.DeleteKey(Prefix + id);
                    else PlayerPrefs.SetString(Prefix + id, path);
                }
        }

        /// <summary>La tecla o el botón del ratón que se acaba de pulsar, como ruta del Input System, o null.</summary>
        public static string PressedThisFrame()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
                foreach (var key in keyboard.allKeys)
                    if (key != null && key.wasPressedThisFrame) return "<Keyboard>/" + key.name;
            var mouse = Mouse.current;
            if (mouse == null) return null;
            if (mouse.leftButton.wasPressedThisFrame) return "<Mouse>/leftButton";
            if (mouse.rightButton.wasPressedThisFrame) return "<Mouse>/rightButton";
            if (mouse.middleButton.wasPressedThisFrame) return "<Mouse>/middleButton";
            if (mouse.forwardButton.wasPressedThisFrame) return "<Mouse>/forwardButton";
            return mouse.backButton.wasPressedThisFrame ? "<Mouse>/backButton" : null;
        }

        /// <summary>Nombre de la tecla de una acción para textos («pulsa E»).</summary>
        public static string LabelFor(string id) => NameOf(PathFor(id));

        public static string NameOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            string key = path.Substring(path.IndexOf('/') + 1);
            switch (key)
            {
                case "leftButton": return "Clic";
                case "rightButton": return "clic derecho";
                case "middleButton": return "clic central";
                case "forwardButton": return "lateral 1";
                case "backButton": return "lateral 2";
                case "leftShift": return "Mayús";
                case "rightShift": return "Mayús der.";
                case "leftCtrl": return "Ctrl";
                case "rightCtrl": return "Ctrl der.";
                case "leftAlt": return "Alt";
                case "rightAlt": return "Alt Gr";
                case "space": return "Espacio";
                case "tab": return "Tab";
                case "capsLock": return "Bloq Mayús";
                case "backspace": return "Retroceso";
                case "delete": return "Supr";
                case "insert": return "Insert";
                case "home": return "Inicio";
                case "end": return "Fin";
                case "pageUp": return "Re Pág";
                case "pageDown": return "Av Pág";
            }
            if (key.StartsWith("numpad")) return "Núm " + (key.Length == 7 ? key.Substring(6) : Printed(key) ?? key.Substring(6));
            if (key.Length == 1) return key.ToUpperInvariant();
            return Printed(key) ?? key.ToUpperInvariant();
        }

        /// <summary>Lo que pone en la tecla con la distribución de este teclado (la Ñ española, por ejemplo).</summary>
        private static string Printed(string key)
        {
            string shown = Keyboard.current?.TryGetChildControl<UnityEngine.InputSystem.Controls.KeyControl>(key)?.displayName;
            return string.IsNullOrEmpty(shown) ? null : shown.ToUpperInvariant();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyOnStart() => Apply();

        /// <summary>Pone en las acciones del jugador las teclas elegidas.</summary>
        public static void Apply(InputActionAsset asset = null)
        {
            var map = (asset != null ? asset : InputSystem.actions)?.FindActionMap("Player", false);
            if (map == null) return;
            foreach (var (id, _) in Defaults)
            {
                int slash = id.IndexOf('/');
                string part = slash < 0 ? null : id.Substring(slash + 1), path = Map[id];
                var action = map.FindAction(slash < 0 ? id : id.Substring(0, slash), false);
                if (action == null) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite || binding.path == null || binding.isPartOfComposite != (part != null)) continue;
                    if (part != null && binding.name != part) continue;
                    if (!binding.path.StartsWith("<Keyboard>/") && !binding.path.StartsWith("<Mouse>/")) continue;
                    if (path == binding.path) action.RemoveBindingOverride(i);
                    else action.ApplyBindingOverride(i, path);
                    break; // la primera; las flechas, que van detrás, siguen moviendo
                }
            }
        }
    }
}
