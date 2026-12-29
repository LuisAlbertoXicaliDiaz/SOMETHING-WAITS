using System;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    internal static partial class OptionsPanel
    {
        /// <summary>Lo que cuenta la ficha de la derecha sobre la fila elegida.</summary>
        private struct Detail
        {
            public string Title, Body, Now, Default, Link;
            public string NowLabel, DefaultLabel;
            public int Cost;      // 0 = no afecta a la fluidez; 1–3
            public float Share;   // parte de la esfera que se enciende
            public Texture2D Icon;
            public Action<Rect, float> Preview;
        }

        /// <summary>Datos opcionales de una fila.</summary>
        private struct Extra
        {
            public Texture2D Icon;
            public int Cost;
            public bool OncePerPress;
            public Action<Rect, float> Preview;
        }

        private static readonly float[] RowBlend = new float[64], SwitchBlend = new float[64];

        private static Color Fade(Color c, float a) => new(c.r, c.g, c.b, c.a * a);

        private static void Pill(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, HudSkin.White, ScaleMode.StretchToFill, true, 0f, c, 0f, r.height * 0.5f);
        }

        /// <summary>Etiqueta que encoge lo justo para caber en su hueco.</summary>
        private static void Fit(Rect r, string text, float size, Color c, TextAnchor anchor, HudSkin.Weight weight)
        {
            var style = HudSkin.Label(size, c, anchor, weight);
            float wide = HudSkin.MeasureWidth(text, style);
            if (wide > r.width) style = HudSkin.Label(size * r.width / wide, c, anchor, weight);
            HudSkin.Shadowed(r, text, style);
        }

        private sealed class Rows
        {
            private const float NameShare = 0.50f;
            private readonly float x, w, alpha, startY;
            private readonly bool locked;
            private float y;
            private Texture2D sectionIcon;

            public float ContentHeight => y - startY + HudSkin.S(16f);

            public Rows(float x, float y, float w, float alpha, bool locked)
            {
                this.x = x;
                this.y = startY = y;
                this.w = w;
                this.alpha = alpha;
                this.locked = locked;
            }

            public void Section(string title, Texture2D icon)
            {
                sectionIcon = icon;
                if (y > startY + 2f) y += Mathf.Round(HudSkin.S(24f));
                var r = new Rect(x, y, w, Mathf.Round(HudSkin.TS(30f)));
                float s = Mathf.Round(HudSkin.TS(22f));
                InputPromptIcons.DrawTexture(new Rect(r.x, r.center.y - s * 0.5f, s, s), icon, Fade(HudSkin.Accent, alpha));
                HudSkin.Shadowed(new Rect(r.x + s + HudSkin.S(10f), r.y, w, r.height), title, HudSkin.Label(19f, Fade(HudSkin.Accent, 0.96f * alpha), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
                y += r.height + Mathf.Round(HudSkin.S(3f));
                HudSkin.FadeRect(new Rect(x, y, w, Mathf.Max(1f, HudSkin.S(1f))), Fade(HudSkin.Accent, 0.42f * alpha));
                y += Mathf.Round(HudSkin.S(5f));
            }

            public void Space(float px = 10f) => y += Mathf.Round(HudSkin.S(px));

            private Rect Next(float height, string title, string body, in Extra extra, out int id, out float blend, out bool focused)
            {
                var r = new Rect(x, y, w, Mathf.Round(HudSkin.TS(height)));
                y += r.height;
                id = controlIndex++;
                bool over = !locked && HudSkin.Hovers(r);
                // El ratón elige la fila al moverse por encima: nunca hay dos marcadas a la vez.
                if (over && (Event.current.type == EventType.MouseDown || (mouseMoved && GUIUtility.hotControl == 0))) focusIndex = id;
                focused = id == focusIndex;
                if (focused && id != heardRow && Event.current.type == EventType.Repaint)
                {
                    if (heardRow >= 0) UiSounds.Move();
                    heardRow = id;
                }
                if (focused)
                {
                    hasFocusedRow = true;
                    focusedRowTop = r.y;
                    focusedRowBottom = r.yMax;
                    detail = new Detail { Title = title, Body = body, Icon = extra.Icon != null ? extra.Icon : sectionIcon, Cost = extra.Cost, Preview = extra.Preview };
                }
                blend = focused ? 1f : 0f;
                if (id < RowBlend.Length)
                {
                    if (Event.current.type == EventType.Repaint) RowBlend[id] = Mathf.MoveTowards(RowBlend[id], blend, Time.unscaledDeltaTime * 9f);
                    blend = RowBlend[id];
                }
                HudSkin.Rect(new Rect(r.x, r.yMax - 1f, r.width, 1f), Fade(HudSkin.TextDim, 0.11f * alpha));
                if (blend > 0.01f)
                {
                    HudSkin.FadeRect(new Rect(r.x, r.y, r.width, r.height - 1f), Fade(HudSkin.Accent, 0.17f * blend * alpha));
                    HudSkin.Rect(new Rect(r.x, r.y, Mathf.Max(2f, HudSkin.S(3f)), r.height - 1f), Fade(HudSkin.Accent, blend * alpha));
                }
                return r;
            }

            private static Rect Right(Rect r) => new(r.x + r.width * NameShare, r.y, r.width * (1f - NameShare) - HudSkin.S(10f), r.height);

            private void Name(Rect r, string text, float blend, bool changed = false)
            {
                float inset = HudSkin.S(14f + 4f * blend), dot = HudSkin.S(5f);
                Fit(new Rect(r.x + inset, r.y, r.width * NameShare - inset - HudSkin.S(20f), r.height), text, 16f,
                    Fade(Color.Lerp(HudSkin.Text, new Color(1f, 0.90f, 0.68f, 1f), blend * 0.7f), alpha), TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
                if (changed) Pill(new Rect(r.x + r.width * NameShare - HudSkin.S(13f), r.center.y - dot * 0.5f, dot, dot), Fade(HudSkin.Accent, 0.9f * alpha));
            }

            private static void Tell(string now, string byDefault, float share)
            {
                detail.Now = now;
                detail.Default = byDefault;
                detail.Share = share;
            }

            /// <summary>Texto informativo; también se puede elegir, para que el mando llegue a él.</summary>
            public void Info(string label, string value, string body)
            {
                var r = Next(40f, label, body, default, out _, out float blend, out bool focused);
                if (focused) detail.Share = 1f;
                Name(r, label, blend);
                Fit(Right(r), value, 15f, Fade(HudSkin.TextDim, alpha), TextAnchor.MiddleRight, HudSkin.Weight.Regular);
            }

            public void Credit(in GameCredits.Entry e)
            {
                var r = Next(42f, e.What, e.About, default, out _, out float blend, out bool focused);
                if (focused)
                {
                    detail.Share = 1f;
                    detail.NowLabel = "De";
                    detail.Now = e.Who;
                    detail.DefaultLabel = "Licencia";
                    detail.Default = e.License;
                    detail.Link = e.Link;
                }
                Name(r, e.What, blend);
                Fit(Right(r), e.Who, 15.5f, Fade(Color.Lerp(HudSkin.TextDim, HudSkin.Accent, blend), alpha), TextAnchor.MiddleRight, HudSkin.Weight.Medium);
            }

            public int Step(string label, string[] names, int index, int byDefault, string body, Extra extra = default) =>
                Step(label, i => names[i], index, names.Length, byDefault, body, extra);

            /// <param name="count">Cuántos valores se pueden elegir; <paramref name="index"/> puede ser mayor («Personalizado»).</param>
            public int Step(string label, Func<int, string> name, int index, int count, int byDefault, string body, Extra extra = default)
            {
                var r = Next(44f, label, body, extra, out int id, out float blend, out bool focused);
                if (focused) Tell(name(index), byDefault < 0 ? null : name(byDefault), index >= count ? 0.5f : (index + 1f) / count);
                Name(r, label, blend, byDefault >= 0 && index != byDefault);
                var c = Right(r);
                float b = Mathf.Round(HudSkin.TS(30f));
                var left = new Rect(c.x, c.center.y - b * 0.5f, b, b);
                var right = new Rect(c.xMax - b, c.center.y - b * 0.5f, b, b);
                var mid = new Rect(left.xMax, c.y, right.x - left.xMax, c.height);
                bool pips = count <= 8;
                Fit(new Rect(mid.x, mid.y - (pips ? HudSkin.TS(3f) : 0f), mid.width, mid.height), name(index), 16f,
                    Fade(Color.Lerp(HudSkin.Text, HudSkin.Accent, blend * 0.6f), alpha), TextAnchor.MiddleCenter, HudSkin.Weight.Medium);
                if (pips)
                {
                    float gap = HudSkin.S(4f), pw = Mathf.Min(HudSkin.S(22f), (mid.width - gap * count) / count), ph = Mathf.Max(2f, HudSkin.S(2.5f)), px = mid.center.x - (pw * count + gap * (count - 1)) * 0.5f;
                    for (int i = 0; i < count; i++)
                        HudSkin.Rect(new Rect(px + i * (pw + gap), mid.yMax - HudSkin.TS(8f), pw, ph), i == index ? Fade(HudSkin.Accent, alpha) : new Color(1f, 1f, 1f, 0.16f * alpha));
                }
                if (locked) return index;
                int next = index;
                if (focused)
                {
                    int h = ConsumeHorizontal(out bool repeat);
                    if (h != 0 && !(extra.OncePerPress && repeat)) next = index >= count ? (h < 0 ? count - 1 : index) : Mathf.Clamp(index + h, 0, count - 1);
                    if (SubmitOnce()) next = (index + 1) % count;
                }
                if (Arrow(left, "‹", index > 0, alpha)) next = Mathf.Min(index, count) - 1;
                if (Arrow(right, "›", index < count - 1, alpha)) next = index + 1;
                if (next != index) UiSounds.Adjust();
                return next;
            }

            private static bool Arrow(Rect r, string text, bool enabled, float alpha)
            {
                bool over = enabled && HudSkin.Hovers(r);
                if (over) HudSkin.GlowRect(r, Fade(HudSkin.Accent, 0.30f * alpha));
                HudSkin.Shadowed(r, text, HudSkin.Label(22f, Fade(over ? HudSkin.Accent : HudSkin.TextDim, (enabled ? 1f : 0.22f) * alpha), TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
                return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
            }

            public bool Toggle(string label, bool value, bool byDefault, string body, Extra extra = default)
            {
                var r = Next(44f, label, body, extra, out int id, out float blend, out bool focused);
                if (focused) Tell(value ? "Sí" : "No", byDefault ? "Sí" : "No", value ? 1f : 0f);
                Name(r, label, blend, value != byDefault);
                var c = Right(r);
                float at = value ? 1f : 0f;
                if (id < SwitchBlend.Length)
                {
                    if (Event.current.type == EventType.Repaint) SwitchBlend[id] = openBlend < 1f ? at : Mathf.MoveTowards(SwitchBlend[id], at, Time.unscaledDeltaTime * 8f);
                    at = SwitchBlend[id];
                }
                float tall = HudSkin.TS(22f), wide = tall * 2.05f, pad = Mathf.Max(2f, HudSkin.TS(3f)), knob = tall - pad * 2f;
                var track = new Rect(Mathf.Round(c.xMax - wide), Mathf.Round(c.center.y - tall * 0.5f), wide, tall);
                Pill(track, Color.Lerp(new Color(0.20f, 0.21f, 0.21f, 0.95f * alpha), Fade(HudSkin.Accent, 0.92f * alpha), at));
                Pill(new Rect(track.x + pad + (wide - knob - pad * 2f) * at, track.y + pad, knob, knob), Color.Lerp(Fade(HudSkin.TextDim, alpha), new Color(0.07f, 0.06f, 0.05f, alpha), at));
                HudSkin.Shadowed(new Rect(c.x, c.y, track.x - c.x - HudSkin.S(14f), c.height), value ? "Sí" : "No",
                    HudSkin.Label(16f, Fade(value ? HudSkin.Text : HudSkin.TextDim, alpha), TextAnchor.MiddleRight, HudSkin.Weight.Medium));
                if (locked) return value;
                bool was = value;
                if (focused)
                {
                    int h = ConsumeHorizontal(out _);
                    if (h != 0) value = h > 0;
                    if (SubmitOnce()) value = !value;
                }
                if (GUI.Button(c, GUIContent.none, GUIStyle.none)) value = !value;
                if (value != was) UiSounds.Adjust();
                return value;
            }

            public float Slider(string label, float value, float min, float max, float byDefault, Func<float, string> show, string body, Extra extra = default)
            {
                var r = Next(44f, label, body, extra, out int id, out float blend, out bool focused);
                float k = Mathf.InverseLerp(min, max, value);
                if (focused) Tell(show(value), show(byDefault), k);
                Name(r, label, blend, show(value) != show(byDefault));
                var c = Right(r);
                float textW = HudSkin.TS(82f);
                var track = new Rect(c.x, c.y, c.width - textW, c.height);
                HudSkin.Shadowed(new Rect(track.xMax, c.y, textW, c.height), show(value),
                    HudSkin.Label(16f, Fade(Color.Lerp(HudSkin.Text, HudSkin.Accent, blend * 0.6f), alpha), TextAnchor.MiddleRight, HudSkin.Weight.Medium));

                float line = Mathf.Max(3f, HudSkin.S(4f)), knob = HudSkin.S(15f + 3f * blend), mid = track.center.y;
                Pill(new Rect(track.x, mid - line * 0.5f, track.width, line), new Color(1f, 1f, 1f, 0.15f * alpha));
                Pill(new Rect(track.x, mid - line * 0.5f, Mathf.Max(line, track.width * k), line), Fade(HudSkin.Accent, 0.95f * alpha));
                // Muesca donde está el valor de fábrica.
                float mark = track.x + knob * 0.5f + (track.width - knob) * Mathf.InverseLerp(min, max, byDefault);
                HudSkin.Rect(new Rect(Mathf.Round(mark - 1f), mid + HudSkin.S(8f), 2f, HudSkin.S(6f)), Fade(HudSkin.TextDim, 0.8f * alpha));
                float at = track.x + knob * 0.5f + (track.width - knob) * k;
                if (blend > 0.05f) HudSkin.GlowRect(new Rect(at - knob * 1.4f, mid - knob * 1.4f, knob * 2.8f, knob * 2.8f), Fade(HudSkin.Accent, 0.34f * blend * alpha));
                Pill(new Rect(at - knob * 0.5f, mid - knob * 0.5f, knob, knob), Fade(HudSkin.Text, alpha));

                if (locked) return value;
                if (focused)
                {
                    int step = ConsumeHorizontal(out _);
                    float moved = Mathf.Clamp(value + step * (max - min) * 0.02f, min, max);
                    if (step != 0 && !Mathf.Approximately(moved, value)) { value = moved; UiSounds.Adjust(); }
                }
                float dragged = GUI.HorizontalSlider(track, value, min, max, HudSkin.InvisibleTrack(track.height), HudSkin.InvisibleTrack(track.height));
                if (Notch(dragged, min, max) != Notch(value, min, max)) UiSounds.Adjust(); // al arrastrar, un tic por muesca
                return dragged;
            }

            private static int Notch(float value, float min, float max) => Mathf.RoundToInt(Mathf.InverseLerp(min, max, value) * 20f);

            /// <summary>Tecla o botón de una acción. Con teclado, si se puede cambiar, al elegirla espera la tecla nueva.</summary>
            public void Binding(string label, string body, params string[] actions)
            {
                bool keyboard = (InputPromptIcons.PreviewDevice ?? ControlInput.LastDevice) == ControlInput.DeviceKind.KeyboardMouse;
                bool can = keyboard && actions.Length == 1 && KeyboardBindings.CanChange(actions[0]), waiting = can && listening == actions[0];
                var r = Next(44f, label, body, new Extra { Icon = keyboard ? OptionIcons.Keyboard : OptionIcons.Pad }, out _, out float blend, out bool focused);
                if (focused)
                {
                    detail.Share = 1f;
                    if (can)
                    {
                        detail.NowLabel = "Tecla";
                        detail.Now = KeyboardBindings.LabelFor(actions[0]);
                    }
                    detail.Body = body + (can ? " Pulsa Aceptar o haz clic para cambiarla." : keyboard ? " Es fija." : string.Empty);
                }
                Name(r, label, blend, can && !KeyboardBindings.IsDefault(actions[0]));
                var c = Right(r);
                if (waiting)
                {
                    float pulse = AccessibilityPreferences.ReduceFlicker ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
                    Fit(c, "Pulsa la tecla nueva…", 16f, Fade(HudSkin.Accent, pulse * alpha), TextAnchor.MiddleRight, HudSkin.Weight.SemiBold);
                    return;
                }
                float s = Mathf.Round(HudSkin.TS(34f)), gap = HudSkin.S(6f);
                for (int i = 0; i < actions.Length; i++)
                    InputPromptIcons.Draw(new Rect(Mathf.Round(c.xMax - (actions.Length - i) * s - (actions.Length - 1 - i) * gap), Mathf.Round(c.center.y - s * 0.5f), s, s), actions[i],
                        Fade(Color.Lerp(HudSkin.Text, HudSkin.Accent, blend * 0.6f), 0.95f * alpha));
                if (!can || locked) return;
                if ((focused && SubmitOnce()) || GUI.Button(c, GUIContent.none, GUIStyle.none)) { UiSounds.Choose(); Listen(actions[0]); }
            }

            public bool Link(string text, string body)
            {
                var r = Next(44f, text, body, new Extra { Icon = OptionIcons.Undo }, out _, out float blend, out bool focused);
                if (focused) detail.Share = 1f;
                float s = HudSkin.TS(20f), inset = HudSkin.S(14f + 4f * blend);
                var c = Fade(Color.Lerp(HudSkin.TextDim, HudSkin.Accent, blend), alpha);
                InputPromptIcons.DrawTexture(new Rect(r.x + inset, r.center.y - s * 0.5f, s, s), OptionIcons.Undo, c);
                HudSkin.Shadowed(new Rect(r.x + inset + s + HudSkin.S(10f), r.y, r.width, r.height), text, HudSkin.Label(18f, c, TextAnchor.MiddleLeft, HudSkin.Weight.Display));
                bool chosen = !locked && ((focused && SubmitOnce()) || GUI.Button(r, GUIContent.none, GUIStyle.none));
                if (chosen) UiSounds.Choose();
                return chosen;
            }

            private static int ConsumeHorizontal(out bool repeat)
            {
                int value = pendingHorizontal;
                repeat = pendingRepeat;
                pendingHorizontal = 0;
                return value;
            }

            private static bool SubmitOnce()
            {
                if (!inputPass || !ControlInput.SubmitPressed || submitFrame == Time.frameCount) return false;
                submitFrame = Time.frameCount;
                ControlInput.BlockGameplayThisFrame();
                return true;
            }
        }

        // ---------------- Ficha del ajuste elegido ----------------

        /// <summary>Esfera con el icono (sus marcas dicen cuánto hay puesto), qué hace el ajuste, cómo está y cuánto cuesta en fluidez.</summary>
        private static void DrawDetail(Rect r, float alpha)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(detail.Title)) return;
            detailShare = Mathf.Lerp(detailShare, detail.Share, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            HudSkin.FadeVerticalRect(new Rect(r.x - HudSkin.S(26f), r.y, Mathf.Max(1f, HudSkin.S(1f)), r.height), Fade(HudSkin.TextDim, 0.35f * alpha));
            float dial = HudSkin.S(118f), y = r.y + HudSkin.S(6f);
            RoleHud.Dial(new Rect(r.x, y, dial, dial), detail.Icon, detailShare, true, Fade(HudSkin.Text, alpha), alpha);
            y += dial + HudSkin.S(20f);

            var title = HudSkin.Label(25f, Fade(HudSkin.Text, alpha), TextAnchor.UpperLeft, HudSkin.Weight.Display, wrap: true);
            float h = HudSkin.MeasureHeight(detail.Title, title, r.width);
            HudSkin.Shadowed(new Rect(r.x, y, r.width, h), detail.Title, title);
            y += h + HudSkin.S(10f);
            string say = Time.unscaledTime < noticeUntil ? notice : detail.Body;
            var body = HudSkin.Label(15.5f, Fade(Time.unscaledTime < noticeUntil ? HudSkin.Accent : Color.Lerp(HudSkin.TextDim, HudSkin.Text, 0.55f), alpha), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);
            h = HudSkin.MeasureHeight(say, body, r.width);
            HudSkin.Shadowed(new Rect(r.x, y, r.width, h), say, body);
            y += h + HudSkin.S(18f);

            if (detail.Preview != null)
            {
                var box = new Rect(r.x, y, r.width, HudSkin.S(104f));
                detail.Preview(box, alpha);
                y = box.yMax + HudSkin.S(18f);
            }
            if (!string.IsNullOrEmpty(detail.Now)) Fact(r, ref y, detail.NowLabel ?? "Ahora", detail.Now, HudSkin.Accent, alpha);
            if (!string.IsNullOrEmpty(detail.Default)) Fact(r, ref y, detail.DefaultLabel ?? "De fábrica", detail.Default, HudSkin.Text, alpha);
            if (detail.Cost > 0)
            {
                float row = HudSkin.TS(34f), pw = HudSkin.TS(20f), ph = HudSkin.TS(8f), gap = HudSkin.S(5f);
                Fact(r, ref y, "Coste en fluidez", string.Empty, HudSkin.Text, alpha);
                for (int i = 0; i < 3; i++)
                    HudSkin.Rect(new Rect(r.xMax - (3 - i) * pw - (2 - i) * gap, y - row * 0.5f - ph * 0.5f, pw, ph), i < detail.Cost ? Fade(HudSkin.Accent, alpha) : new Color(1f, 1f, 1f, 0.16f * alpha));
            }
            if (!string.IsNullOrEmpty(detail.Link))
            {
                y += HudSkin.S(10f);
                var link = HudSkin.Label(13f, Fade(HudSkin.TextDim, alpha), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);
                HudSkin.Shadowed(new Rect(r.x, y, r.width, HudSkin.MeasureHeight(detail.Link, link, r.width)), detail.Link, link);
            }
        }

        private static void Fact(Rect r, ref float y, string name, string value, Color ink, float alpha)
        {
            float row = HudSkin.TS(34f);
            HudSkin.Rect(new Rect(r.x, y, r.width, 1f), Fade(HudSkin.TextDim, 0.18f * alpha));
            HudSkin.Shadowed(new Rect(r.x, y, r.width * 0.5f, row), name, HudSkin.Label(14.5f, Fade(HudSkin.TextDim, alpha), TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            Fit(new Rect(r.x + r.width * 0.42f, y, r.width * 0.58f, row), value, 16f, Fade(ink, alpha), TextAnchor.MiddleRight, HudSkin.Weight.SemiBold);
            y += row;
        }
    }
}
