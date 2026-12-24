using System.Collections.Generic;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>La habilidad del personaje (botón, nombre y espera), encima de la linterna, y dónde están los compañeros cuando la Comunicadora los sitúa.</summary>
    internal static class RoleHud
    {
        private static readonly Dictionary<PlayerRole, (int metres, string name, string text)> labels = new();
        private static HudAutoFade fade;
        private static string status = string.Empty;
        private static int statusKey = -1;
        private static bool wasReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            labels.Clear();
            status = string.Empty;
            statusKey = -1;
            wasReady = false;
            fade = default;
        }

        public static void Draw(PlayerRole me, Camera view)
        {
            if (me == null || me.Settings == null || !RoleTraits.Enabled || Event.current.type != EventType.Repaint) return;
            if (view != null) DrawTeam(me, view);

            float active = me.ActiveLeft, wait = me.CooldownLeft;
            int uses = me.UsesLeft;
            bool spent = uses == 0, ready = !spent && wait <= 0f;
            float now = Time.unscaledTime;
            if (ready != wasReady) { wasReady = ready; fade.Wake(now, 4f); }
            float alpha = fade.Tick(now, Time.unscaledDeltaTime, urgent: active > 0f, restAlpha: 0.45f);

            int key = active > 0f ? 1000 + Mathf.CeilToInt(active) : spent ? 0 : ready ? 1 : 10 + Mathf.CeilToInt(wait);
            key = key * 16 + Mathf.Max(0, uses) + 1;
            if (key != statusKey)
            {
                statusKey = key;
                string left = uses > 0 ? uses == 1 ? "Queda 1" : $"Quedan {uses}" : string.Empty;
                status = active > 0f ? $"Activa, {Mathf.CeilToInt(active)} s" : spent ? "Agotada" : ready ? left.Length > 0 ? left : "Lista" : $"{Mathf.CeilToInt(wait)} s";
            }

            float m = HudSkin.S(32f), icon = HudSkin.S(26f), w = HudSkin.TS(260f), h = HudSkin.TS(40f);
            var area = new Rect(Screen.width - m - w, Screen.height - m - HudSkin.TS(86f) - HudSkin.S(18f) - h, w, h);
            HudSkin.FadeRightRect(new Rect(area.x - HudSkin.S(24f), area.y - HudSkin.S(4f), area.width + HudSkin.S(34f), area.height + HudSkin.S(8f)), new Color(0.008f, 0.010f, 0.012f, 0.5f * alpha));
            var name = active > 0f ? HudSkin.Accent : ready ? HudSkin.Text : HudSkin.TextDim;
            name.a *= alpha;
            var state = active > 0f || ready ? HudSkin.Accent : HudSkin.TextDim;
            state.a *= alpha;
            InputPromptIcons.Draw(new Rect(area.x, area.center.y - icon * 0.5f, icon, icon), "Ability", name);
            float tx = area.x + icon + HudSkin.S(8f), tw = area.xMax - tx;
            HudSkin.Shadowed(new Rect(tx, area.y, tw, h * 0.52f), RoleText.Ability(me.Look), HudSkin.Label(14f, name, TextAnchor.LowerLeft, HudSkin.Weight.SemiBold));
            HudSkin.Shadowed(new Rect(tx, area.y + h * 0.52f, tw, h * 0.48f), status, HudSkin.Label(12.5f, state, TextAnchor.UpperLeft, HudSkin.Weight.Medium));
            // La espera, en una línea fina.
            float share = active > 0f ? Mathf.Clamp01(active / Mathf.Max(0.1f, Length(me))) : ready || spent ? 0f : 1f - Mathf.Clamp01(wait / Mathf.Max(0.1f, me.Settings.Of(me.Look).Cooldown));
            if (share > 0f) HudSkin.Rect(new Rect(tx, area.yMax + HudSkin.S(2f), HudSkin.TS(150f) * share, Mathf.Max(2f, HudSkin.S(2f))), state);
        }

        private static float Length(PlayerRole me) => me.Look == PlayerLook.Explorador ? me.Settings.QuietSeconds : me.Settings.CallSeconds;

        private static void DrawTeam(PlayerRole me, Camera view)
        {
            bool call = PlayerRole.TeamCall;
            if (!call && me.Look != PlayerLook.Comunicador) return;
            foreach (var other in PlayerRole.All)
            {
                if (other == me || other.Vitals == null || other.Vitals.IsDowned) continue; // los caídos ya llevan su aviso
                Vector3 at = other.transform.position + Vector3.up * 1.95f;
                float metres = Vector3.Distance(view.transform.position, at);
                if (!call && metres > me.Settings.SenseTeamRadius) continue;
                Vector3 s = view.WorldToScreenPoint(at);
                float margin = HudSkin.S(90f);
                if (s.z <= 0f) s = new Vector3(Screen.width - s.x, 0f, 1f);
                float x = Mathf.Clamp(s.x, margin, Screen.width - margin), y = Mathf.Clamp(Screen.height - s.y, margin, Screen.height - HudSkin.S(230f));
                var c = HudSkin.Accent;
                c.a = call ? 0.95f : 0.55f;
                float dot = HudSkin.S(9f);
                var before = GUI.matrix;
                GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
                HudSkin.Rect(new Rect(x - dot * 0.5f, y - dot * 0.5f, dot, dot), c);
                GUI.matrix = before;
                int m = Mathf.RoundToInt(metres);
                string name = other.DisplayName;
                if (!labels.TryGetValue(other, out var label) || label.metres != m || label.name != name)
                    labels[other] = label = (m, name, $"{name}, {m} m");
                HudSkin.Shadowed(new Rect(x - HudSkin.S(160f), y + HudSkin.S(9f), HudSkin.S(320f), HudSkin.TS(22f)), label.text, HudSkin.Label(13.5f, c, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }
        }
    }
}
