using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>La cinta a pantalla completa, para quien lo ha pedido delante del televisor. La partida sigue: lo cierra él o lo que se le eche encima.</summary>
    internal static class TapeHud
    {
        private static VhsPlayer shown;
        private static float openedAt;

        public static bool IsOpen => VhsPlayer.FullScreen != null;

        /// <summary>Lee los controles. Se llama una vez por fotograma mientras está abierta.</summary>
        public static void Tick()
        {
            if (Time.frameCount == VhsPlayer.OpenedFrame) return; // la misma pulsación que la ha abierto
            if (ControlInput.CancelPressed || ControlInput.MenuPressed("Pause") || ControlInput.MenuPressed("Interact")) VhsPlayer.CloseFullScreen();
        }

        /// <summary>El cuadro 4:3 más grande que cabe; lo que sobra queda negro.</summary>
        internal static Rect Picture(float w, float h)
        {
            float tall = Mathf.Min(h, w * 0.75f), wide = tall / 0.75f;
            return new Rect((w - wide) * 0.5f, (h - tall) * 0.5f, wide, tall);
        }

        public static void Draw()
        {
            var tv = VhsPlayer.FullScreen;
            if (tv != shown) { shown = tv; openedAt = Time.unscaledTime; }
            if (tv == null || Event.current.type != EventType.Repaint) return;
            float k = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - openedAt) / 0.25f);
            HudSkin.Rect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, k));
            if (tv.IsShowing && tv.Frame != null)
            {
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, k);
                GUI.DrawTexture(Picture(Screen.width, Screen.height), tv.Frame, ScaleMode.StretchToFill, false);
                GUI.color = old;
            }

            float icon = HudSkin.S(30f), m = HudSkin.S(36f), y = Screen.height - m - icon * 0.5f;
            const string close = "Dejar de ver";
            float wide = InputPromptIcons.MeasureHint(icon, close, 16f), x = Screen.width - m - wide;
            HudSkin.GlowRect(new Rect(x - m, y - icon * 1.6f, wide + m * 2f, icon * 3.2f), new Color(0f, 0f, 0f, 0.75f * k));
            InputPromptIcons.DrawHint(x, y, icon, "Interact", close, HudGauge.Of(HudSkin.Accent, k), HudGauge.Of(HudSkin.Text, k), 16f);
        }
    }
}
