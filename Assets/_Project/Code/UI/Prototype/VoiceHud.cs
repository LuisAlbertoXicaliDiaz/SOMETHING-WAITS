using SomethingWaits.Players;
using SomethingWaits.Voice;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Quién habla: un micrófono junto a su nombre, solo mientras se le oye. Sin nadie hablando no hay nada en pantalla.</summary>
    internal static class VoiceHud
    {
        /// <summary>En partida: lista corta en el borde derecho. A quien no se oye desde aquí no se le nombra.</summary>
        /// <returns>Dónde sigue la columna.</returns>
        public static float Draw(float under = 0f)
        {
            float y = Mathf.Max(Screen.height * 0.34f, under);
            var speaking = VoiceChat.Speaking;
            for (int i = 0; i < speaking.Count; i++) Row(ref y, HudNames.Of(speaking[i]) ?? "Compañero", HudSkin.Text, HudSkin.Accent);
            if (VoiceChat.IsMeSpeaking) Row(ref y, VoiceChat.MicrophoneFailed ? "Tu micrófono no funciona" : "Tú", HudSkin.TextDim, VoiceChat.MicrophoneFailed ? HudSkin.Danger : HudSkin.TextDim);
            else if (VoiceChat.IsTryingInVain) Row(ref y, "La voz no está conectada", HudSkin.TextDim, HudSkin.Danger);
            return y;
        }

        private static void Row(ref float y, string name, Color ink, Color tone)
        {
            float h = HudSkin.TS(28f), icon = HudSkin.TS(20f), right = Screen.width - HudSkin.S(32f);
            var style = HudSkin.Label(15f, ink, TextAnchor.MiddleRight, HudSkin.Weight.Medium);
            float wide = HudMeasure.Width(name, style) + HudSkin.S(4f);
            HudSkin.Shadowed(new Rect(right - icon - HudSkin.S(8f) - wide, y, wide, h), name, style);
            InputPromptIcons.DrawTexture(new Rect(right - icon, y + (h - icon) * 0.5f, icon, icon), OptionIcons.Microphone, tone);
            y += h;
        }

        /// <summary>En la sala: el micrófono, a la izquierda del nombre escrito sobre la ficha.</summary>
        public static void Beside(Rect name, string text, PlayerAppearance who, float alpha)
        {
            if (Event.current.type != EventType.Repaint || !IsHeard(who)) return;
            float wide = Mathf.Min(name.width, HudMeasure.Width(text, HudSkin.Label(18f, CaseFile.InkBlue, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold))), icon = Mathf.Round(name.height * 0.85f);
            var tint = CaseFile.InkBlue;
            GUI.DrawTexture(new Rect(Mathf.Round(name.center.x - wide * 0.5f - icon - HudSkin.S(3f)), Mathf.Round(name.center.y - icon * 0.5f), icon, icon), OptionIcons.Microphone,
                ScaleMode.ScaleToFit, true, 0f, new Color(tint.r, tint.g, tint.b, alpha), 0f, 0f);
        }

        private static bool IsHeard(PlayerAppearance who)
        {
            if (who.IsOwner) return VoiceChat.IsMeSpeaking;
            var speaking = VoiceChat.Speaking;
            for (int i = 0; i < speaking.Count; i++) if (speaking[i].gameObject == who.gameObject) return true;
            return false;
        }

        /// <summary>En la sala: con qué se habla, o por qué no se puede. Con el micrófono abierto no hace falta decir nada.</summary>
        public static void LobbyHint(Rect line, float alpha)
        {
            if (Event.current.type != EventType.Repaint) return;
            string problem = VoiceChat.State == Net.VoiceLineState.Unavailable ? "Sin voz en esta sala" : VoiceChat.MicrophoneFailed ? "Tu micrófono no funciona" : null;
            var dim = new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, alpha);
            if (problem != null)
            {
                HudSkin.Shadowed(line, problem, HudSkin.Label(15f, dim, TextAnchor.MiddleRight, HudSkin.Weight.Medium));
                return;
            }
            if (VoiceChat.State != Net.VoiceLineState.On || VoicePreferences.OpenMicrophone) return;
            float icon = HudSkin.TS(26f);
            var tone = VoiceChat.IsSending ? HudSkin.Accent : HudSkin.Text;
            bool keyboard = (InputPromptIcons.PreviewDevice ?? ControlInput.LastDevice) == ControlInput.DeviceKind.KeyboardMouse;
            InputPromptIcons.DrawHint(line.xMax - InputPromptIcons.MeasureHint(icon, "Hablar", 15f), line.center.y, icon, keyboard ? "Talk" : "TalkMenu", "Hablar",
                new Color(tone.r, tone.g, tone.b, alpha), VoiceChat.IsSending ? new Color(tone.r, tone.g, tone.b, alpha) : dim, 15f);
        }
    }
}
