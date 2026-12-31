using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Iconos de mando (Xbox, PlayStation) y teclado/ratón cargados desde Resources/UI/Prompts (Kenney Input Prompts, CC0).
    /// Usa <see cref="ControlInput"/> como única fuente de asignación de botones para no duplicar mapeos.
    /// </summary>
    internal static class InputPromptIcons
    {
        public const string ResourcesPrefix = "UI/Prompts/";

        private static readonly Dictionary<string, Texture2D> Cache = new();

        /// <summary>Solo para capturas automáticas: fuerza el conjunto de iconos sin necesitar mando físico.</summary>
        internal static ControlInput.DeviceKind? PreviewDevice { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { Cache.Clear(); Seen.Clear(); PreviewDevice = null; }

        /// <summary>Lo ya resuelto de una acción: averiguarlo cada vez creaba cadenas (nombre de la tecla).</summary>
        private struct Known
        {
            public string Path, Cap;
            public int Layout;
            public Texture2D Icon;
        }

        private static readonly Dictionary<(string, int), Known> Seen = new();

        /// <summary>Vale mientras no se cambien ni la tecla de la acción ni la distribución del mando.</summary>
        private static Known Look(string action, ControlInput.DeviceKind device)
        {
            var key = (action, (int)device);
            string path = KeyboardBindings.PathFor(action);
            int layout = GamepadLayouts.Current;
            if (Seen.TryGetValue(key, out var known) && ReferenceEquals(known.Path, path) && known.Layout == layout) return known;
            return Seen[key] = new Known { Path = path, Layout = layout, Icon = GetByName(ResourceNameFor(action, device)) };
        }

        /// <summary>
        /// Nombre del recurso PNG (sin extensión) para una acción y un dispositivo concretos.
        /// Deriva los botones de acción desde <see cref="ControlInput.PromptFor"/> para conservar una única fuente.
        /// </summary>
        public static string ResourceNameFor(string action, ControlInput.DeviceKind device)
        {
            if (string.IsNullOrEmpty(action)) return null;

            // Acciones de menú o movimiento que no están en la tabla de prompts de juego:
            switch (action)
            {
                case "Submit":
                    return device == ControlInput.DeviceKind.KeyboardMouse
                        ? "keyboard_enter_outline"
                        : FromGamepadButton(ControlInput.MenuButton(true, device), device);
                case "Cancel":
                    return device == ControlInput.DeviceKind.KeyboardMouse
                        ? "keyboard_escape_outline"
                        : FromGamepadButton(ControlInput.MenuButton(false, device), device);
                case "Move":
                case "Look":
                    if (device == ControlInput.DeviceKind.KeyboardMouse) return action == "Move" ? "keyboard_w_outline" : "mouse_move";
                    bool left = GamepadLayouts.ControlFor(action) == "leftStick"; // en la zurda se cambian
                    return (device == ControlInput.DeviceKind.PlayStation ? "playstation_stick_" : "xbox_stick_") + (left ? "l" : "r");
                case "Sprint":
                    return device == ControlInput.DeviceKind.KeyboardMouse ? FromKeyboardPrompt(ControlInput.PromptFor(action, device))
                        : FromGamepadButton(ControlInput.ButtonFor("SprintToggle", device), device);
                case "Navigate":
                    return device switch
                    {
                        ControlInput.DeviceKind.Xbox => "xbox_dpad",
                        ControlInput.DeviceKind.PlayStation => "playstation_dpad",
                        _ => "keyboard_w_outline",
                    };
                case "InventoryWheel":
                    return device == ControlInput.DeviceKind.KeyboardMouse
                        ? "mouse_scroll_vertical_outline"
                        : FromGamepadButton(ControlInput.ButtonFor("Next", device), device);
                case "TalkMenu": // en los menús la cruceta mueve el foco
                    return device == ControlInput.DeviceKind.KeyboardMouse ? FromKeyboardPrompt(ControlInput.PromptFor("Talk", device)) : FromGamepadButton(GamepadLayouts.LabelFor("buttonNorth", device == ControlInput.DeviceKind.PlayStation), device);
                case "Select1": return "keyboard_1_outline";
                case "Select2": return "keyboard_2_outline";
                case "Select3": return "keyboard_3_outline";
                case "Select4": return "keyboard_4_outline";
            }

            string prompt = ControlInput.PromptFor(action, device);
            return device == ControlInput.DeviceKind.KeyboardMouse
                ? FromKeyboardPrompt(prompt)
                : FromGamepadButton(prompt, device);
        }

        private static string FromGamepadButton(string label, ControlInput.DeviceKind device)
        {
            if (device == ControlInput.DeviceKind.PlayStation)
            {
                return label switch
                {
                    "X" => "playstation_button_cross_outline",
                    "○" => "playstation_button_circle_outline",
                    "□" => "playstation_button_square_outline",
                    "△" => "playstation_button_triangle_outline",
                    "L1" => "playstation_trigger_l1_outline",
                    "R1" => "playstation_trigger_r1_outline",
                    "L2" => "playstation_trigger_l2_outline",
                    "R2" => "playstation_trigger_r2_outline",
                    "L3" => "playstation_button_l3_outline",
                    "R3" => "playstation_stick_r",
                    "↓" => "playstation_dpad_down_outline",
                    "↑" => "playstation_dpad_up_outline",
                    "→" => "playstation_dpad_right_outline",
                    "←" => "playstation_dpad_left_outline",
                    "Options" => "playstation5_button_options_outline",
                    _ => null,
                };
            }

            return label switch
            {
                "A" => "xbox_button_a_outline",
                "B" => "xbox_button_b_outline",
                "X" => "xbox_button_x_outline",
                "Y" => "xbox_button_y_outline",
                "LB" => "xbox_lb_outline",
                "RB" => "xbox_rb_outline",
                "LT" => "xbox_lt_outline",
                "RT" => "xbox_rt_outline",
                "L3" => "xbox_stick_l_press",
                "R3" => "xbox_stick_r",
                "↓" => "xbox_dpad_down_outline",
                "↑" => "xbox_dpad_up_outline",
                "→" => "xbox_dpad_right_outline",
                "←" => "xbox_dpad_left_outline",
                "Menu" => "xbox_button_menu_outline",
                _ => null,
            };
        }

        private static string FromKeyboardPrompt(string label) => label switch
        {
            "W" => "keyboard_w_outline",
            "A" => "keyboard_a_outline",
            "S" => "keyboard_s_outline",
            "D" => "keyboard_d_outline",
            "Mayús" or "Mayús der." => "keyboard_shift_outline",
            "clic central" => "mouse_scroll_vertical_outline",
            "E" => "keyboard_e_outline",
            "C" => "keyboard_c_outline",
            "F" => "keyboard_f_outline",
            "R" => "keyboard_r_outline",
            "G" => "keyboard_g_outline",
            "Q" => "keyboard_q_outline",
            "H" => "keyboard_h_outline",
            "Esc" => "keyboard_escape_outline",
            "Enter" => "keyboard_enter_outline",
            "Clic" or "clic izquierdo" => "mouse_left_outline",
            "clic derecho" => "mouse_right_outline",
            "rueda ↑" => "mouse_scroll_up_outline",
            "rueda ↓" => "mouse_scroll_down_outline",
            _ => null,
        };

        public static Texture2D Get(string action, ControlInput.DeviceKind device) => string.IsNullOrEmpty(action) ? null : Look(action, device).Icon;

        public static Texture2D Get(string action) => Get(action, PreviewDevice ?? ControlInput.LastDevice);

        public static Texture2D GetByName(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName)) return null;
            if (Cache.TryGetValue(resourceName, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>(ResourcesPrefix + resourceName);
            Cache[resourceName] = tex;
            return tex;
        }

        /// <summary>Dibuja el icono del botón para la acción actual, con sombra discreta para leerse sobre el escenario.</summary>
        public static void Draw(Rect rect, string action, Color tint)
        {
            if (action == "Move" && (PreviewDevice ?? ControlInput.LastDevice) == ControlInput.DeviceKind.KeyboardMouse) action = KeyboardBindings.Forward;
            var tex = Get(action);
            if (tex != null)
            {
                DrawTexture(rect, tex, tint);
                return;
            }
            // Respaldo legible si la textura no estuviese disponible.
            // Teclas elegidas por la persona: el mismo dibujo de tecla, con su letra escrita encima.
            DrawTexture(rect, OptionIcons.BlankKey, tint);
            string cap = Cap(action);
            float size = rect.height * 0.42f / HudSkin.TS(1f);
            var style = HudSkin.Label(size, tint, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold);
            float wide = HudMeasure.Width(cap, style), room = rect.width * 0.60f;
            if (wide > room) style = HudSkin.Label(size * room / wide, tint, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold);
            HudSkin.Shadowed(rect, cap, style);
        }

        /// <summary>La letra de la tecla (o el botón) de una acción con el aparato que se está usando.</summary>
        private static string Cap(string action)
        {
            var device = ControlInput.LastDevice;
            var known = Look(action, device);
            if (known.Cap != null) return known.Cap;
            string label = action == "Submit" ? (ControlInput.IsGamepad ? ControlInput.MenuButton(true, device) : "Enter")
                : action == "Cancel" ? (ControlInput.IsGamepad ? ControlInput.MenuButton(false, device) : "Esc")
                : ControlInput.Prompt(action);
            known.Cap = CapOf(label);
            Seen[(action, (int)device)] = known;
            return known.Cap;
        }

        /// <summary>Lo que cabe escrito en una tecla pequeña.</summary>
        private static string CapOf(string label) => label switch
        {
            "Espacio" => "Esp", "Retroceso" => "Ret", "Bloq Mayús" => "Blq", "Ctrl der." => "Ctrl", "Insert" => "Ins", "Inicio" => "Ini",
            "Re Pág" => "RePg", "Av Pág" => "AvPg", "lateral 1" => "M4", "lateral 2" => "M5",
            _ => label != null && label.StartsWith("Núm ") ? "N" + label.Substring(4) : label,
        };

        public static void DrawTexture(Rect rect, Texture2D tex, Color tint)
        {
            if (tex == null || tint.a < HudSkin.Faint || Event.current.type != EventType.Repaint) return;
            var crisp = new Rect(Mathf.Round(rect.x), Mathf.Round(rect.y), Mathf.Round(rect.width), Mathf.Round(rect.height));
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.72f * tint.a);
            GUI.DrawTexture(new Rect(crisp.x + 1f, crisp.y + 1f, crisp.width, crisp.height), tex, ScaleMode.ScaleToFit);
            GUI.color = tint;
            GUI.DrawTexture(crisp, tex, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        /// <summary>
        /// Dibuja una pista inline: [icono] etiqueta, y devuelve el ancho total ocupado.
        /// </summary>
        public static float DrawHint(float x, float centerY, float iconSize, string action, string label, Color iconColor, Color textColor, float fontSize = 14f)
        {
            float gap = HudSkin.S(6f);
            Draw(new Rect(x, centerY - iconSize * 0.5f, iconSize, iconSize), action, iconColor);
            var style = HudSkin.Label(fontSize, textColor, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            float textW = HudMeasure.Width(label, style);
            HudSkin.Shadowed(new Rect(x + iconSize + gap, centerY - iconSize * 0.65f, textW + 4f, iconSize * 1.3f), label, style);
            return iconSize + gap + textW;
        }

        /// <summary>Mide el ancho de una pista inline sin dibujarla, para alinear bloques centrados o a la derecha.</summary>
        public static float MeasureHint(float iconSize, string label, float fontSize = 14f)
        {
            float gap = HudSkin.S(6f);
            var style = HudSkin.Label(fontSize, HudSkin.Text, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            return iconSize + gap + HudMeasure.Width(label, style);
        }
    }
}
