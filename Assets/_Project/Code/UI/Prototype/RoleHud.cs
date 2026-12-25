using System.Collections.Generic;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>La habilidad del personaje (botón, nombre, espera y una ficha plegable que dice qué hace), encima de la linterna, y dónde están los compañeros cuando la Comunicadora los sitúa.</summary>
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
            fold = -1f;
            does = null;
            toldSettings = null;
        }

        public static void Draw(PlayerRole me, Camera view)
        {
            if (me == null || me.Settings == null || !RoleTraits.Enabled || Event.current.type != EventType.Repaint) return;
            if (view != null) { DrawTeam(me, view); DrawWarned(view); }

            float active = me.ActiveLeft, wait = me.CooldownLeft;
            int uses = me.UsesLeft;
            bool medic = me.Look == PlayerLook.Medico, spent = uses == 0 && !medic, ready = !spent && wait <= 0f;
            float now = Time.unscaledTime;
            if (ready != wasReady) { wasReady = ready; fade.Wake(now, 4f); }
            float alpha = fade.Tick(now, Time.unscaledDeltaTime, urgent: active > 0f, restAlpha: HudSkin.CornerRest);

            int key = active > 0f ? 1000 + Mathf.CeilToInt(active) : spent ? 0 : ready ? 1 : 10 + Mathf.CeilToInt(wait);
            key = key * 16 + Mathf.Max(0, uses) + 1;
            if (key != statusKey)
            {
                statusKey = key;
                string rest = uses == 0 ? "Sin vendajes" : uses > 0 ? uses == 1 ? "Queda 1" : $"Quedan {uses}" : string.Empty;
                status = active > 0f ? $"Activa, {Mathf.CeilToInt(active)} s" : spent ? "Agotada" : ready ? rest.Length > 0 ? rest : "Lista" : $"{Mathf.CeilToInt(wait)} s";
            }

            if (fold < 0f) fold = GraphicsPreferences.ShowAbilityCard ? 1f : 0f; // al empezar, ya como se dejó
            fold = Mathf.MoveTowards(fold, GraphicsPreferences.ShowAbilityCard && !NoteHud.IsReading ? 1f : 0f, Time.unscaledDeltaTime / FoldSeconds);
            Describe(me);

            // El nombre y el estado van siempre; al abrir la ficha suben y debajo aparece la explicación.
            float gap = HudGauge.Gap, dial = HudGauge.Dial, w = HudGauge.Width, head = HudGauge.Head;
            float x = Screen.width - HudSkin.S(32f) - w, left = x - dial - gap, full = w + dial + gap;
            float bottom = Screen.height - HudSkin.S(32f) - FlashlightHud.Height - HudSkin.S(26f);
            float more = fold > 0f ? CardHeight(full) : 0f, open = Mathf.SmoothStep(0f, 1f, fold);
            var area = new Rect(left, bottom - head - more * open, full, head + more * open);
            HudSkin.CornerShade(new Rect(area.x, area.y, area.width, area.height + HudSkin.S(8f)), alpha); // hasta la sombra de la linterna, sin franja clara entre las dos

            var name = active > 0f ? HudSkin.Accent : ready ? HudSkin.Text : HudSkin.TextDim;
            name.a *= alpha;
            var state = active > 0f || ready ? HudSkin.Accent : HudSkin.TextDim;
            state.a *= alpha;
            // Las marcas del emblema se llenan con la espera y se vacían mientras está activa.
            float share = active > 0f ? Mathf.Clamp01(active / Mathf.Max(0.1f, Length(me))) : spent ? 0f : ready ? 1f : 1f - Mathf.Clamp01(wait / Mathf.Max(0.1f, me.Settings.Of(me.Look).Cooldown));
            Dial(new Rect(left, area.y + (head - dial) * 0.5f, dial, dial), AbilityIcons.Of(me.Look), share, ready || active > 0f, name, alpha);

            HudSkin.Shadowed(new Rect(x, area.y, w, head * 0.5f), RoleText.Ability(me.Look), HudSkin.Label(16f, name, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            float cap = HudSkin.TS(24f), row = area.y + head * 0.76f;
            InputPromptIcons.Draw(new Rect(x, row - cap * 0.5f, cap, cap), "Ability", name);
            HudSkin.Shadowed(new Rect(x + cap + HudSkin.S(7f), row - cap * 0.5f, w, cap), status, HudSkin.Label(14f, state, TextAnchor.MiddleLeft, HudSkin.Weight.Medium));
            var hint = HudSkin.TextDim;
            hint.a *= alpha;
            string says = GraphicsPreferences.ShowAbilityCard ? "Ocultar" : "Qué hace";
            InputPromptIcons.DrawHint(x + w - InputPromptIcons.MeasureHint(cap, says, 13f), row, cap, "AbilityInfo", says, hint, hint, 13f);

            if (open > 0.35f) Card(new Rect(left, area.y + head, full, more), alpha * Mathf.InverseLerp(0.35f, 1f, open));
        }

        // ---------------- Ficha: qué hace la habilidad ----------------

        private const float FoldSeconds = 0.22f;
        private const int Ticks = 24;
        private static float fold = -1f;
        private static RoleSettings toldSettings;
        private static PlayerLook toldLook;
        private static string does, always, against;
        private static (AbilityFact Fact, string Value)[] facts;

        /// <summary>Muestra u oculta la ficha con su botón; se recuerda para la próxima partida.</summary>
        public static void ReadToggle(PlayerRole me)
        {
            if (me == null || !RoleTraits.Enabled || !ControlInput.Pressed("AbilityInfo")) return;
            GraphicsPreferences.ShowAbilityCard = !GraphicsPreferences.ShowAbilityCard;
        }

        private static void Describe(PlayerRole me)
        {
            if (does != null && toldLook == me.Look && toldSettings == me.Settings) return;
            toldLook = me.Look;
            toldSettings = me.Settings;
            does = RoleText.Yours(me.Look, me.Settings);
            always = "Siempre: " + RoleText.YourPassive(me.Look, me.Settings);
            against = "En contra: " + RoleText.YourLimit(me.Look);
            facts = RoleText.Facts(me.Look, me.Settings);
        }

        private static GUIStyle Body(Color c) => HudSkin.Label(15f, c, TextAnchor.UpperLeft, HudSkin.Weight.Medium, wrap: true);
        private static GUIStyle Small(Color c) => HudSkin.Label(13.5f, c, TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);
        private static float Mark => HudSkin.TS(20f);
        private static float FactRow => HudSkin.TS(38f);
        private static float LineWidth(float w) => w - Mark - HudSkin.S(9f);

        private static float CardHeight(float w) =>
            HudSkin.S(14f) + HudSkin.MeasureHeight(does, Body(Color.white), w) + HudSkin.S(12f) + FactRow + HudSkin.S(12f)
            + HudSkin.MeasureHeight(always, Small(Color.white), LineWidth(w)) + HudSkin.S(7f) + HudSkin.MeasureHeight(against, Small(Color.white), LineWidth(w)) + HudSkin.S(6f);

        private static void Card(Rect r, float alpha)
        {
            Color Of(Color c) => new(c.r, c.g, c.b, alpha);
            float y = r.y + HudSkin.S(4f);
            HudSkin.FadeRect(new Rect(r.x, y, r.width, Mathf.Max(1f, HudSkin.S(1f))), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.55f * alpha));
            y = r.y + HudSkin.S(14f);
            var body = Body(Of(HudSkin.Text));
            float h = HudSkin.MeasureHeight(does, body, r.width);
            HudSkin.Shadowed(new Rect(r.x, y, r.width, h), does, body);
            y += h + HudSkin.S(12f);

            float column = r.width / 3f, icon = HudSkin.TS(28f);
            for (int i = 0; i < facts.Length; i++)
            {
                float at = r.x + column * i, tx = at + icon + HudSkin.S(7f);
                InputPromptIcons.DrawTexture(new Rect(at, y + (FactRow - icon) * 0.5f, icon, icon), AbilityIcons.Of(facts[i].Fact), Of(HudSkin.Accent));
                HudSkin.Shadowed(new Rect(tx, y, column, FactRow * 0.55f), facts[i].Value, HudSkin.Label(16f, Of(HudSkin.Text), TextAnchor.LowerLeft, HudSkin.Weight.SemiBold));
                HudSkin.Shadowed(new Rect(tx, y + FactRow * 0.55f, column, FactRow * 0.45f), RoleText.Name(facts[i].Fact), HudSkin.Label(11.5f, Of(HudSkin.TextDim), TextAnchor.UpperLeft, HudSkin.Weight.Regular));
            }
            y += FactRow + HudSkin.S(12f);
            y += Line(r, y, AbilityIcons.Always, always, Of(HudSkin.Accent), Of(HudSkin.Text)) + HudSkin.S(7f);
            Line(r, y, AbilityIcons.Against, against, Of(HudSkin.TextDim), Of(Color.Lerp(HudSkin.TextDim, HudSkin.Text, 0.4f)));
        }

        private static float Line(Rect r, float y, Texture2D icon, string text, Color mark, Color ink)
        {
            var style = Small(ink);
            float w = LineWidth(r.width), h = HudSkin.MeasureHeight(text, style, w);
            InputPromptIcons.DrawTexture(new Rect(r.x, y - HudSkin.S(1f), Mark, Mark), icon, mark);
            HudSkin.Shadowed(new Rect(r.xMax - w, y, w, h), text, style);
            return h;
        }

        /// <summary>Emblema: un dibujo dentro de una esfera de marcas encendidas en parte. En la partida dice cuánto falta para volver a usar la habilidad; en Opciones, cuánto hay puesto.</summary>
        internal static void Dial(Rect r, Texture2D icon, float share, bool lit, Color ink, float alpha, Color? tone = null, float fit = 0.54f)
        {
            var amber = tone ?? HudSkin.Accent;
            if (lit) HudSkin.GlowRect(new Rect(r.x - r.width * 0.45f, r.y - r.height * 0.45f, r.width * 1.9f, r.height * 1.9f), new Color(amber.r, amber.g, amber.b, 0.20f * alpha));
            float inset = r.width * 0.12f;
            var old = GUI.color;
            GUI.color = new Color(0.055f, 0.060f, 0.062f, 0.95f * alpha);
            GUI.DrawTexture(new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f), AbilityIcons.Disc);
            GUI.color = old;
            int full = Mathf.RoundToInt(share * Ticks);
            var before = GUI.matrix;
            float tickW = Mathf.Max(1.5f, r.width * 0.035f), tickH = r.height * 0.085f;
            for (int i = 0; i < Ticks; i++)
            {
                GUI.matrix = before;
                GUIUtility.RotateAroundPivot(360f * i / Ticks, r.center);
                HudSkin.Rect(new Rect(r.center.x - tickW * 0.5f, r.y, tickW, tickH), i < full ? new Color(amber.r, amber.g, amber.b, alpha) : new Color(0.60f, 0.62f, 0.59f, 0.28f * alpha));
            }
            GUI.matrix = before;
            float size = r.width * fit;
            InputPromptIcons.DrawTexture(new Rect(r.center.x - size * 0.5f, r.center.y - size * 0.5f, size, size), icon, ink);
        }

        private static float Length(PlayerRole me) => me.Look switch
        {
            PlayerLook.Explorador => me.Settings.QuietSeconds,
            PlayerLook.Vigia => me.Settings.LookoutSeconds,
            _ => me.Settings.CallSeconds,
        };

        private static readonly string[] metresText = new string[100];

        /// <summary>Con el ojo de venado en marcha: a cuántos metros está cada luz roja y, si cae fuera de la vista, por qué lado.</summary>
        private static void DrawWarned(Camera view)
        {
            float margin = HudSkin.S(90f), low = Screen.height - HudSkin.S(230f);
            foreach (var mark in WatchView.Marks)
            {
                Vector3 at = mark + Vector3.up * 2.4f, s = view.WorldToScreenPoint(at);
                bool ahead = s.z > 0f && s.x > 0f && s.x < Screen.width && s.y > 0f && s.y < Screen.height;
                if (s.z <= 0f) s = new Vector3(Screen.width - s.x, 0f, 1f);
                float x = Mathf.Clamp(s.x, margin, Screen.width - margin), y = Mathf.Clamp(Screen.height - s.y, margin, low);
                var c = HudSkin.Danger;
                if (!ahead)
                {
                    float size = HudSkin.S(15f);
                    HudSkin.GlowRect(new Rect(x - size * 2f, y - size * 2f, size * 4f, size * 4f), new Color(c.r, c.g, c.b, 0.5f));
                    var before = GUI.matrix;
                    GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
                    HudSkin.Rect(new Rect(x - size * 0.5f, y - size * 0.5f, size, size), c);
                    GUI.matrix = before;
                }
                int m = Mathf.Clamp(Mathf.RoundToInt(Vector3.Distance(view.transform.position, mark)), 0, metresText.Length - 1);
                HudSkin.Shadowed(new Rect(x - HudSkin.S(80f), y + HudSkin.S(ahead ? 0f : 12f), HudSkin.S(160f), HudSkin.TS(24f)), metresText[m] ??= $"{m} m", HudSkin.Label(16f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }
        }

        /// <summary>La Médica ve quién lleva heridas: un corazón sobre su cabeza, rojo si la próxima caída es la última.</summary>
        private static void DrawWounded(PlayerRole me, Camera view)
        {
            foreach (var other in PlayerRole.All)
            {
                var v = other.Vitals;
                if (other == me || v == null || v.IsDowned || v.Downs == 0) continue;
                Vector3 at = other.transform.position + Vector3.up * 2.25f, s = view.WorldToScreenPoint(at);
                float metres = Vector3.Distance(me.transform.position, other.transform.position);
                if (s.z <= 0f || metres > me.Settings.StabiliseRadius) continue;
                var c = v.IsLastChance ? HudSkin.Danger : HudSkin.Accent;
                bool reach = metres <= me.Settings.HealRadius; // a tiro de curarle
                c.a = reach ? 1f : 0.55f;
                float size = HudSkin.TS(reach ? 26f : 20f);
                var r = new Rect(s.x - size * 0.5f, Screen.height - s.y - size * 0.5f, size, size);
                HudSkin.GlowRect(new Rect(r.x - size * 0.6f, r.y - size * 0.6f, size * 2.2f, size * 2.2f), new Color(0f, 0f, 0f, 0.5f * c.a));
                InputPromptIcons.DrawTexture(r, ObjectiveIcons.Heart, c);
            }
        }

        private static void DrawTeam(PlayerRole me, Camera view)
        {
            bool call = PlayerRole.TeamCall;
            if (call) TeamSilhouettes.Request(me, view);
            if (me.Look == PlayerLook.Medico) DrawWounded(me, view);
            if (!call && me.Look != PlayerLook.Comunicador) return;
            foreach (var other in PlayerRole.All)
            {
                if (other == me || other.Vitals == null || other.Vitals.IsDowned) continue; // los caídos ya llevan su aviso
                Vector3 at = other.transform.position + Vector3.up * 1.95f;
                float metres = Vector3.Distance(view.transform.position, at);
                if (!call && metres > me.Settings.SenseTeamRadius) continue;
                Vector3 s = view.WorldToScreenPoint(at);
                float margin = HudSkin.S(90f);
                bool ahead = s.z > 0f && s.x > 0f && s.x < Screen.width && s.y > 0f && s.y < Screen.height;
                if (s.z <= 0f) s = new Vector3(Screen.width - s.x, 0f, 1f);
                float x = Mathf.Clamp(s.x, margin, Screen.width - margin), y = Mathf.Clamp(Screen.height - s.y, margin, Screen.height - HudSkin.S(230f));
                var c = HudSkin.Accent;
                c.a = call ? 0.95f : 0.55f;
                float dot = HudSkin.S(9f);
                bool outlined = call && ahead; // su silueta ya dice dónde está: el rombo queda para quien cae fuera de la vista
                if (!outlined)
                {
                    var before = GUI.matrix;
                    GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
                    HudSkin.Rect(new Rect(x - dot * 0.5f, y - dot * 0.5f, dot, dot), c);
                    GUI.matrix = before;
                }
                int m = Mathf.RoundToInt(metres);
                string name = other.DisplayName;
                if (!labels.TryGetValue(other, out var label) || label.metres != m || label.name != name)
                    labels[other] = label = (m, name, $"{name}, {m} m");
                HudSkin.Shadowed(new Rect(x - HudSkin.S(160f), outlined ? y - HudSkin.TS(24f) : y + HudSkin.S(9f), HudSkin.S(320f), HudSkin.TS(22f)), label.text, HudSkin.Label(13.5f, c, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            }
        }
    }
}
