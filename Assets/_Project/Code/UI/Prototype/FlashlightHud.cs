using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>La linterna, en la esquina inferior derecha: las marcas del emblema son la carga. Debajo de la habilidad y alineada con ella.</summary>
    internal static class FlashlightHud
    {
        private static HudAutoFade fade;
        private static bool lastOn;
        private static int lastSpare = -1, lastPercent = -1, lastTenths = -1;
        private static float lastCharge = -1f;
        private static string percent = string.Empty, changing = string.Empty, spareText = string.Empty;

        /// <summary>Lo que ocupa hacia arriba desde el margen; la habilidad va encima.</summary>
        public static float Height => HudGauge.Head;

        public static void Reset()
        {
            fade.Reset(1f);
            lastSpare = lastPercent = lastTenths = -1;
            lastCharge = -1f;
            Wake(4.5f);
        }

        public static void Wake(float seconds) => fade.Wake(Time.unscaledTime, seconds);

        public static void Draw(PlayerFlashlight torch, int spare, bool playing)
        {
            float charge = torch.Charge01;
            bool changingNow = torch.IsRecharging, critical = torch.IsCritical, low = torch.IsLow;
            if (torch.IsOn != lastOn || spare != lastSpare || changingNow || (lastCharge >= 0f && Mathf.Abs(charge - lastCharge) >= 0.05f) || lastCharge < 0f)
            {
                if (spare != lastSpare) spareText = $"×{spare}";
                lastOn = torch.IsOn;
                lastSpare = spare;
                lastCharge = charge;
                Wake(4.5f);
            }
            float alpha = Event.current.type == EventType.Repaint
                ? fade.Tick(Time.unscaledTime, Time.unscaledDeltaTime, urgent: low || critical || changingNow, restAlpha: HudSkin.CornerRest) : fade.Alpha;
            if (!playing) alpha *= 0.55f;

            var area = new Rect(Screen.width - HudGauge.Margin - HudGauge.Full, Screen.height - HudGauge.Margin - Height, HudGauge.Full, Height);
            HudSkin.CornerShade(area, alpha);
            var danger = HudSkin.Danger;
            if (critical) HudSkin.GlowRect(new Rect(area.x - HudSkin.S(36f), area.y - HudSkin.S(22f), area.width + HudSkin.S(72f), area.height + HudSkin.S(44f)), new Color(danger.r, danger.g, danger.b, 0.20f * alpha));

            var tone = critical ? danger : HudSkin.Accent;
            var ink = critical ? danger : low ? HudSkin.Accent : torch.IsOn ? HudSkin.Text : Color.Lerp(HudSkin.TextDim, HudSkin.Text, 0.45f);
            float full = torch.Settings.RechargeSeconds, share = changingNow ? 1f - Mathf.Clamp01(torch.RechargeRemaining / Mathf.Max(0.1f, full)) : charge;
            float dial = HudGauge.Dial;
            RoleHud.Dial(new Rect(area.x, area.y + (area.height - dial) * 0.5f, dial, dial), torch.IsOn ? ProceduralUiIcons.TorchOn : ProceduralUiIcons.TorchOff,
                share, torch.IsOn || changingNow, HudGauge.Of(ink, alpha), alpha, tone);

            string title, value;
            if (changingNow)
            {
                int tenths = Mathf.Max(0, Mathf.RoundToInt(torch.RechargeRemaining * 10f));
                if (tenths != lastTenths) { lastTenths = tenths; changing = $"{tenths * 0.1f:0.0} s"; }
                (title, value) = ("Cambiando batería", changing);
            }
            else
            {
                int now = Mathf.Clamp(Mathf.RoundToInt(charge * 100f), 0, 100);
                if (now != lastPercent) { lastPercent = now; percent = $"{now} %"; }
                (title, value) = (charge <= 0f ? "Sin batería" : critical ? "Batería crítica" : low ? "Batería baja" : torch.IsOn ? "Linterna" : "Linterna apagada", percent);
            }
            float x = area.x + dial + HudGauge.Gap, w = HudGauge.Width, row = area.y + area.height * 0.76f, cap = HudSkin.TS(24f);
            var top = new Rect(x, area.y, w, area.height * 0.5f);
            HudSkin.Shadowed(top, title, HudSkin.Label(16f, HudGauge.Of(ink, alpha), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            HudSkin.Shadowed(top, value, HudSkin.Label(16f, HudGauge.Of(ink, alpha), TextAnchor.MiddleRight, HudSkin.Weight.SemiBold));

            var dim = HudGauge.Of(HudSkin.TextDim, alpha);
            InputPromptIcons.DrawHint(x, row, cap, "Flashlight", torch.IsOn ? "Apagar" : "Encender", HudGauge.Of(HudSkin.Text, alpha), dim, 13f);

            // Baterías de repuesto: solo se ofrece el botón si queda alguna.
            var has = HudGauge.Of(spare > 0 ? HudSkin.Text : HudSkin.TextMuted, alpha);
            var count = HudSkin.Label(14f, has, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold);
            float cw = HudSkin.MeasureWidth(spareText, count) + 2f, at = x + w - cw;
            HudSkin.Shadowed(new Rect(at, row - cap * 0.5f, cw, cap), spareText, count);
            at -= cap + HudSkin.S(2f);
            InputPromptIcons.DrawTexture(new Rect(at, row - cap * 0.5f, cap, cap), ProceduralUiIcons.Battery, has);
            if (spare > 0) InputPromptIcons.Draw(new Rect(at - cap - HudSkin.S(5f), row - cap * 0.5f, cap, cap), "Battery", HudGauge.Of(low ? HudSkin.Accent : HudSkin.Text, alpha));
        }
    }
}
