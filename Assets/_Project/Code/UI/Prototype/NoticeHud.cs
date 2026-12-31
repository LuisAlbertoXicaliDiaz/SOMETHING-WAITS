using System;
using System.Collections.Generic;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Los avisos (lo que cuenta una habilidad, un encargo, un compañero o por qué algo no se puede), arriba a la derecha y con el dibujo de los
    /// demás bloques: emblema, título y renglones. Antes salían en mitad de la pantalla y estorbaban (usuario, 2026-12-31).
    /// </summary>
    internal static class NoticeHud
    {
        internal enum Kind : byte { Info, Refusal, Step }

        internal sealed class Notice
        {
            public string Whole, Title, Main;
            public string[] More;
            public Texture2D Icon;
            public bool Colored;
            public Kind Kind;
            public float At, Until, Slot = -1f;
        }

        private const int Most = 3;
        private static readonly List<Notice> shown = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => shown.Clear();

        internal static IReadOnlyList<Notice> Shown => shown;

        /// <summary>Hasta dónde llegan por abajo; lo que va en ese borde (quién habla, las frases) empieza después.</summary>
        public static float Bottom => Time.frameCount - drawnAt <= 1 ? bottom : 0f;
        private static float bottom;
        private static int drawnAt = -10;

        /// <summary>Lo primero, que es la noticia, y lo demás en renglones aparte: «a. b · c» son tres.</summary>
        internal static (string Main, string[] More) Split(string message)
        {
            var parts = new List<string>();
            foreach (string piece in message.Split(new[] { " · " }, StringSplitOptions.RemoveEmptyEntries))
                foreach (string line in piece.Split(new[] { ". " }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string text = line.Trim();
                    if (text.Length > 0) parts.Add(char.ToUpper(text[0]) + text.Substring(1));
                }
            if (parts.Count == 0) return (message, Array.Empty<string>());
            string main = parts[0];
            parts.RemoveAt(0);
            return (main, parts.ToArray());
        }

        internal static float Seconds(string message, Kind kind) => kind == Kind.Refusal ? Mathf.Clamp(message.Length * 0.07f, 3f, 5f) : Mathf.Clamp(message.Length * 0.085f, 4f, 8f);

        public static void Info(string message, NoticeTopic topic, int which)
        {
            var (title, icon) = topic switch
            {
                NoticeTopic.Ability => (RoleText.Ability((PlayerLook)which), AbilityIcons.Of((PlayerLook)which)),
                NoticeTopic.Errand => ("Encargo", ProceduralUiIcons.Tool),
                NoticeTopic.Team => ("Equipo", ObjectiveIcons.People),
                _ => (null, ProceduralUiIcons.Warning),
            };
            Push(message, title, icon, Kind.Info, Time.unscaledTime);
        }

        public static void Refuse(string message) => Push(message, null, ProceduralUiIcons.Warning, Kind.Refusal, Time.unscaledTime);

        internal static void Push(string message, string title, Texture2D icon, Kind kind, float now, bool colored = false)
        {
            if (string.IsNullOrEmpty(message)) return;
            // El mismo aviso otra vez (insistir en una puerta cerrada) alarga el que ya está: no se apilan iguales.
            foreach (var n in shown)
                if (n.Kind == kind && n.Whole == message && n.Title == title)
                {
                    n.Until = Mathf.Max(n.Until, now + Seconds(message, kind));
                    return;
                }
            // De lo que no se puede hacer y del paso de la misión solo importa lo último.
            if (kind != Kind.Info) shown.RemoveAll(n => n.Kind == kind);
            var (main, more) = Split(message);
            shown.Insert(0, new Notice { Whole = message, Title = title, Main = main, More = more, Icon = icon, Colored = colored, Kind = kind, At = now, Until = now + Seconds(message, kind) });
            if (shown.Count > Most) shown.RemoveRange(Most, shown.Count - Most);
        }

        public static void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            bottom = 0f;
            drawnAt = Time.frameCount;
            float now = Time.unscaledTime;
            for (int i = shown.Count - 1; i >= 0; i--) if (now >= shown[i].Until) shown.RemoveAt(i);
            if (shown.Count == 0) return;

            float full = HudGauge.Full + HudSkin.TS(34f), dial = HudSkin.TS(42f), gap = HudGauge.Gap, w = full - dial - gap, left = Screen.width - HudGauge.Margin - full;
            float y = HudSkin.S(46f), ease = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            for (int i = 0; i < shown.Count; i++)
            {
                var n = shown[i];
                bool no = n.Kind == Kind.Refusal;
                float come = Mathf.SmoothStep(0f, 1f, (now - n.At) / 0.22f), alpha = come * Mathf.Clamp01((n.Until - now) / 0.5f);
                var tone = no ? HudSkin.Danger : HudSkin.Accent;
                var head = HudSkin.Label(14f, HudGauge.Of(HudSkin.Accent, alpha), TextAnchor.UpperLeft, HudSkin.Weight.Display);
                var body = HudSkin.Label(16f, HudGauge.Of(HudSkin.Text, alpha), TextAnchor.UpperLeft, HudSkin.Weight.Medium, wrap: true);
                var small = HudSkin.Label(14f, HudGauge.Of(Color.Lerp(HudSkin.TextDim, HudSkin.Text, 0.45f), alpha), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);

                float titleH = n.Title != null ? HudSkin.TS(19f) : 0f, text = titleH + HudMeasure.Height(n.Main, body, w);
                for (int k = 0; k < n.More.Length; k++) text += HudSkin.S(3f) + HudMeasure.Height(n.More[k], small, w);
                float h = Mathf.Max(dial, text);

                // Los de abajo bajan a hacerle sitio al nuevo en vez de saltar.
                n.Slot = n.Slot < 0f ? y : Mathf.Lerp(n.Slot, y, ease);
                float x = left + (1f - come) * HudSkin.S(26f), top = n.Slot;
                HudSkin.CornerShade(new Rect(left, top, full, h), alpha);
                // Las marcas del emblema se van apagando: es lo que le queda en pantalla.
                float share = Mathf.Clamp01((n.Until - now) / Mathf.Max(0.1f, n.Until - n.At));
                RoleHud.Dial(new Rect(x, top, dial, dial), n.Icon, share, lit: !no, n.Colored ? new Color(1f, 1f, 1f, alpha) : HudGauge.Of(no ? HudSkin.Danger : HudSkin.Text, alpha), alpha, tone, n.Colored ? 0.62f : 0.54f);

                float tx = x + dial + gap, line = top + Mathf.Max(0f, (dial - text) * 0.5f);
                if (n.Title != null)
                {
                    HudSkin.Shadowed(new Rect(tx, line, w, titleH), n.Title, head);
                    line += titleH;
                }
                float mainH = HudMeasure.Height(n.Main, body, w);
                HudSkin.Shadowed(new Rect(tx, line, w, mainH), n.Main, body);
                line += mainH;
                for (int k = 0; k < n.More.Length; k++)
                {
                    float rowH = HudMeasure.Height(n.More[k], small, w);
                    line += HudSkin.S(3f);
                    HudSkin.Shadowed(new Rect(tx, line, w, rowH), n.More[k], small);
                    line += rowH;
                }
                y += h + HudSkin.S(20f);
                bottom = Mathf.Max(bottom, top + h + HudSkin.S(18f));
            }
        }
    }
}
