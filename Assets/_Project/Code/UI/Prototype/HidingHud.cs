using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Vista desde dentro de un escondite, y abajo un solo bloque como los demás del HUD: que estás escondido y cómo salir.
    /// Con la linterna encendida se vuelve rojo y avisa de que se ve la luz, sin decir quién la ve (usuario, 2026-12-23).
    /// </summary>
    internal static class HidingHud
    {
        private static readonly Color Solid = new Color(0.004f, 0.005f, 0.006f, 0.985f);
        private static readonly Color SolidEdge = new Color(0.055f, 0.075f, 0.075f, 0.95f);
        private static float breathePhase;
        private static float alarm; // 0 = escondido, 1 = con la linterna encendida
        /// <summary>Alto de pantalla que ocupa el aviso de la linterna, desde abajo. 0 = no se ve.</summary>
        internal static float WarningHeight { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => breathePhase = WarningHeight = alarm = 0f;

        public static void Draw(HidingSpot spot, float depth, bool flashlightOn)
        {
            WarningHeight = 0f;
            float shut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 1f, depth));
            if (spot == null || shut <= 0f) return;

            var dark = Solid;
            var edge = SolidEdge;
            dark.a *= shut;
            edge.a *= shut;
            float w = Screen.width, h = Screen.height;
            float threat = ThreatSense.Level;
            if (Event.current.type == EventType.Repaint)
                breathePhase += Time.unscaledDeltaTime * Mathf.Lerp(1.5f, 4.2f, threat);
            float breathe = Mathf.Sin(breathePhase) * h * Mathf.Lerp(0.004f, 0.011f, threat) * AccessibilityPreferences.MotionScale;

            if (spot.Kind == HidingKind.Locker)
            {
                const int slats = 6;
                float top = h * 0.13f + breathe, span = h * 0.70f, pitch = span / slats, gap = pitch * 0.60f, side = w * 0.16f;
                HudSkin.Rect(new Rect(0, 0, w, top), dark);
                HudSkin.Rect(new Rect(0, top, side, span), dark);
                HudSkin.Rect(new Rect(w - side, top, side, span), dark);
                for (int i = 0; i < slats; i++)
                {
                    float y = top + i * pitch;
                    HudSkin.Rect(new Rect(side, y + gap, w - side * 2f, pitch - gap + 1f), dark);
                    HudSkin.Rect(new Rect(side, y + gap, w - side * 2f, HudSkin.S(3)), edge);
                }
                HudSkin.Rect(new Rect(0, top + span, w, h), dark);
            }
            else if (spot.Kind == HidingKind.Bin) Slit(w, h, h * 0.33f + breathe, h * 0.27f, dark, edge);
            else Slit(w, h, h * 0.40f + breathe, h * 0.42f, dark, edge);

            if (depth < 0.98f) return;

            if (Event.current.type == EventType.Repaint) alarm = Mathf.MoveTowards(alarm, flashlightOn ? 1f : 0f, Time.unscaledDeltaTime / 0.18f);
            Block(flashlightOn);
        }

        private const string Seen = "Pueden ver tu luz desde fuera";

        /// <summary>Emblema, estado y botones, centrados abajo. El peligro nunca se atenúa.</summary>
        private static void Block(bool lightOn)
        {
            float dial = HudSkin.TS(58f), gap = HudSkin.S(16f), key = HudSkin.TS(26f), between = HudSkin.S(22f), line = HudSkin.TS(26f);
            string title = lightOn ? "Linterna encendida" : "Escondido";
            float beat = AccessibilityPreferences.ReduceCameraMotion ? 1f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            Color tone = Color.Lerp(HudSkin.Accent, HudSkin.Danger, alarm), ink = Color.Lerp(HudSkin.Text, HudSkin.Danger, alarm);
            var head = HudSkin.Label(18f, ink, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold);
            var note = HudSkin.Label(16f, HudSkin.Text, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            float off = lightOn ? InputPromptIcons.MeasureHint(key, "Apagar", 15f) + between : 0f, keys = off + InputPromptIcons.MeasureHint(key, "Salir", 15f);
            float words = Mathf.Max(keys, HudSkin.MeasureWidth(title, head));
            if (lightOn) words = Mathf.Max(words, HudSkin.MeasureWidth(Seen, note));
            float wide = dial + gap + words, tall = Mathf.Max(dial, line * (lightOn ? 3f : 2f) + HudSkin.S(6f));
            var area = new Rect((Screen.width - wide) * 0.5f, Screen.height - HudGauge.Margin - tall, wide, tall);
            if (lightOn) WarningHeight = Screen.height - area.y + HudSkin.S(10f);

            if (alarm > 0f)
                HudSkin.GlowRect(new Rect(area.x - wide * 0.35f, area.y - tall * 0.8f, wide * 1.7f, tall * 2.6f), HudGauge.Of(HudSkin.Danger, alarm * Mathf.Lerp(0.16f, 0.28f, beat)));
            RoleHud.Dial(new Rect(area.x, area.center.y - dial * 0.5f, dial, dial), lightOn ? ProceduralUiIcons.TorchOn : AbilityIcons.Hidden, lightOn ? 1f : 0f, lightOn,
                lightOn ? HudGauge.Of(HudSkin.Danger, Mathf.Lerp(0.75f, 1f, beat)) : HudSkin.Text, 1f, tone);

            float x = area.x + dial + gap, y = area.center.y - (line * (lightOn ? 3f : 2f) + HudSkin.S(6f)) * 0.5f;
            HudSkin.Shadowed(new Rect(x, y, words + 4f, line), title, head);
            y += line;
            if (lightOn)
            {
                HudSkin.Shadowed(new Rect(x, y, words + 4f, line), Seen, note);
                y += line;
            }
            y += HudSkin.S(6f) + line * 0.5f;
            if (lightOn) x += InputPromptIcons.DrawHint(x, y, key, "Flashlight", "Apagar", HudSkin.Accent, HudSkin.Text, 15f) + between;
            InputPromptIcons.DrawHint(x, y, key, "Interact", "Salir", HudSkin.Text, HudSkin.TextDim, 15f);
        }

        private static void Slit(float w, float h, float y, float height, Color dark, Color edge)
        {
            HudSkin.Rect(new Rect(0, 0, w, y), dark);
            HudSkin.Rect(new Rect(0, y - HudSkin.S(4), w, HudSkin.S(4)), edge);
            HudSkin.Rect(new Rect(0, y + height, w, h), dark);
            HudSkin.Rect(new Rect(0, y + height, w, HudSkin.S(4)), edge);
        }
    }
}
