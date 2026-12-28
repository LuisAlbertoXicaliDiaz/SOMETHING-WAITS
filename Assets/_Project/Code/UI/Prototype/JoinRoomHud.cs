using SomethingWaits.Net;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Unirse con código: las seis casillas en la etiqueta de un casete y, a la izquierda, qué pasa y qué se puede hacer (aprobado por el usuario el 2026-12-26).
    /// Se escribe con el teclado, se pega entero o, con mando, se cambia cada signo con arriba y abajo. Un error no borra lo escrito.
    /// </summary>
    public static class JoinRoomHud
    {
        public enum Command { None, Join, Cancel, Back }

        /// <summary>Colocación en pantalla, separada del dibujo para poder probarla.</summary>
        public readonly struct Layout
        {
            public readonly Rect Title, Help, Status, Tape;
            private readonly Rect first;
            private readonly float step;

            public Layout(float w, float h, float scale, float textScale)
            {
                float ts = scale * textScale, left = w * 0.068f, column = Mathf.Min(w * 0.29f, 640f * ts);
                Title = new Rect(left, h * 0.155f, column, 150f * scale);
                Help = new Rect(left, Title.yMax + 28f * scale, column, 72f * ts);
                // El aviso más largo ocupa dos líneas; si no caben a lo ancho, cuatro.
                Status = new Rect(left, Help.yMax + 16f * scale, column, (column < 550f * ts ? 102f : 78f) * ts);
                first = new Rect(left - 8f * scale, Status.yMax + 14f * scale, column, 54f * ts);
                step = 54f * ts;
                float from = left + column + w * 0.03f, room = w - from - w * 0.043f;
                float wide = Mathf.Min(room, h * 0.62f / CassetteHud.Aspect), tall = wide * CassetteHud.Aspect;
                Tape = new Rect(Mathf.Round(from + (room - wide) * 0.5f), Mathf.Round(h * 0.18f + (h * 0.62f - tall) * 0.5f), Mathf.Round(wide), Mathf.Round(tall));
            }

            public Rect Item(int i) => new(first.x, first.y + i * step, first.width, first.height * (i == 0 ? 1f : 0.88f));
        }

        private const int Items = 4; // casillas, entrar, pegar y volver
        private static readonly CodeEntry entry = new();
        private static float opened, failedAt = -10f, turnAgain, moveAgain;
        private static int turnWas, moveWas, typedFrame = -1, writeFrom = -1;
        private static RoomError seen;
        private static string note;
        private static float noteUntil;
        private static bool writing;

        public static string Code => entry.Code;
        internal static CodeEntry Entry => entry;

        public static void Begin()
        {
            opened = Time.unscaledTime;
            entry.Clear();
            seen = RoomError.None;
            note = null;
            writing = ControlInput.IsGamepad;
            HudSkin.ResetFocus(0);
        }

        /// <summary>Con mando, Cancelar deja de escribir antes de salir de la pantalla.</summary>
        public static bool StopWriting()
        {
            if (!writing || !ControlInput.IsGamepad) return false;
            writing = false;
            HudSkin.ResetFocus(entry.Missing == 0 ? 1 : 0);
            return true;
        }

        /// <summary>Qué se lee bajo la explicación mientras no hay error.</summary>
        internal static string StatusFor(RoomState state, int missing) => state switch
        {
            RoomState.Searching => "Buscando la sala…",
            RoomState.Entering or RoomState.Open => "Entrando…",
            _ => missing == 0 ? "Código completo." : missing == RoomCode.Length ? "Escribe el código." : missing == 1 ? "Falta 1." : $"Faltan {missing}.",
        };

        public static Command Draw(RoomState state, RoomError error, AudioSource sound)
        {
            float w = Screen.width, h = Screen.height, now = Time.unscaledTime;
            var at = new Layout(w, h, HudSkin.Scale, HudSkin.TextScale);
            float k = Mathf.Clamp01((now - opened) / 0.45f), ease = 1f - Mathf.Pow(1f - k, 3f);
            bool busy = state is RoomState.Searching or RoomState.Entering or RoomState.Open, pad = ControlInput.IsGamepad;
            if (error != seen)
            {
                seen = error;
                if (error != RoomError.None) { failedAt = now; writing = false; CaseFile.Thud(sound, 0.5f); HudSkin.ResetFocus(1); }
            }

            if (!busy) Write(sound, pad);
            if (writing && pad || typedFrame == Time.frameCount || LetterHeld) HudSkin.HoldMenu(); // esas teclas escriben, no mueven el menú
            HudSkin.BeginMenu(busy ? 1 : Items);

            // El casete entra desde la derecha y se posa.
            var tape = at.Tape;
            tape.x += (1f - ease) * w * 0.10f * AccessibilityPreferences.MotionScale;
            CaseFile.Title(at.Title, "UNIRSE CON\nCÓDIGO", HudSkin.Text, k);
            HudSkin.Shadowed(at.Help, "Pide a quien creó la sala las seis letras y números de su cinta.",
                HudSkin.Label(17f, Tint(HudSkin.Text, 0.82f * k), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));

            var command = Command.None;
            if (busy)
            {
                if (HudSkin.MenuItem(at.Item(0), "Dejar de buscar")) command = Command.Cancel;
            }
            else
            {
                bool boxes = HudSkin.MenuTile(default, true, out bool lit, tape);
                if (boxes && pad) { writing = true; writeFrom = Time.frameCount; if (entry.Missing == 0) entry.MoveTo(0); }
                if (HudSkin.MenuItem(at.Item(0), error != RoomError.None ? "Volver a intentar" : "Entrar", false, entry.Missing == 0, 28f)) command = Command.Join;
                if (HudSkin.MenuItem(at.Item(1), "Pegar código", false, true, 24f)) Paste(sound);
                if (HudSkin.MenuItem(at.Item(2), "Volver", false, true, 22f)) command = Command.Back;
                Pick(tape, pad, sound);
                if (lit && pad && !writing) HudSkin.Border(new Rect(tape.x - 6f, tape.y - 6f, tape.width + 12f, tape.height + 12f), Mathf.Max(1f, HudSkin.S(1.5f)), Tint(HudSkin.Accent, 0.65f * k));
            }

            int here = busy || error != RoomError.None && entry.Missing == 0 || pad && !writing ? -1 : entry.At;
            CassetteHud.Draw(tape, i => entry[i], true, here, busy ? 4f : 1f, k);
            if (!busy) CassetteHud.Stamp(tape, error, Mathf.Clamp01((now - failedAt) / 0.14f), k);
            if (here >= 0 && pad) Arrows(CassetteHud.BoxAt(tape, here), k);

            bool noted = note != null && now < noteUntil;
            string text = noted ? note : StatusFor(state, entry.Missing);
            var ink = HudSkin.Accent;
            if (!noted && !busy && error != RoomError.None)
            {
                var (what, fix) = RoomFlow.Explain(error);
                text = what + "\n" + fix;
                ink = new Color(0.95f, 0.40f, 0.34f);
            }
            HudSkin.Shadowed(at.Status, text, HudSkin.Label(18f, Tint(ink, k), TextAnchor.UpperLeft, HudSkin.Weight.SemiBold, wrap: true));
            Hints(at, busy, pad, h);
            return command;
        }

        private static void Hints(in Layout at, bool busy, bool pad, float h)
        {
            float x = at.Title.x, y = h - HudSkin.S(38f), icon = HudSkin.S(32f), gap = HudSkin.S(26f);
            if (!pad && !busy)
            {
                x += Key(x, y, "A-Z  2-9", "Escribir") + gap;
                x += Key(x, y, "Ctrl+V", "Pegar") + gap;
                x += Key(x, y, "Retroceso", "Borrar") + gap;
            }
            else x += InputPromptIcons.DrawHint(x, y, icon, "Submit", writing && !busy ? "Siguiente casilla" : "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f) + gap;
            if (writing && pad && !busy) x += InputPromptIcons.DrawHint(x, y, icon, "Battery", "Borrar", HudSkin.Text, HudSkin.TextDim, 15f) + gap;
            InputPromptIcons.DrawHint(x, y, icon, "Cancel", busy ? "Dejar de buscar" : writing && pad ? "Dejar de escribir" : "Volver", HudSkin.Text, HudSkin.TextDim, 15f);
        }

        private static float Key(float x, float y, string key, string says)
        {
            var cap = HudSkin.Label(13.5f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold);
            float tall = HudSkin.TS(26f), wide = HudSkin.MeasureWidth(key, cap) + HudSkin.S(14f);
            HudSkin.Border(new Rect(x, y - tall * 0.5f, wide, tall), Mathf.Max(1f, HudSkin.S(1.5f)), HudSkin.TextDim);
            HudSkin.Shadowed(new Rect(x, y - tall * 0.5f, wide, tall), key, HudSkin.Label(13.5f, HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
            float room = HudSkin.MeasureWidth(says, HudSkin.Label(15f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            HudSkin.Shadowed(new Rect(x + wide + HudSkin.S(8f), y - tall * 0.5f, room + 4f, tall), says, HudSkin.Label(15f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            return wide + HudSkin.S(8f) + room;
        }

        private static void Arrows(Rect box, float k)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = box.width * 0.16f;
            for (int row = 0; row < 6; row++)
            {
                float t = (row + 0.5f) / 6f, wide = s * t * 1.6f, high = Mathf.Ceil(s / 6f);
                HudSkin.Rect(new Rect(box.center.x - wide * 0.5f, box.y - s * 1.25f + row * s / 6f, wide, high), Tint(HudSkin.Accent, k));
                HudSkin.Rect(new Rect(box.center.x - wide * 0.5f, box.yMax + s * 1.25f - row * s / 6f - high, wide, high), Tint(HudSkin.Accent, k));
            }
        }

        // ---------------- Escribir ----------------

        private static bool LetterHeld
        {
            get
            {
                var keys = Keyboard.current;
                return keys != null && !ControlInput.IsGamepad && (keys.wKey.isPressed || keys.aKey.isPressed || keys.sKey.isPressed || keys.dKey.isPressed);
            }
        }

        private static void Write(AudioSource sound, bool pad)
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if ((e.control || e.command) && e.keyCode == KeyCode.V) { Paste(sound); e.Use(); return; }
                if (e.keyCode == KeyCode.Backspace) { entry.Erase(); Typed(sound, ProceduralSounds.Paper, 0.35f); e.Use(); return; }
                if (e.keyCode == KeyCode.Delete) { entry.Clear(); Typed(sound, ProceduralSounds.Paper, 0.5f); e.Use(); return; }
                if (e.keyCode is KeyCode.LeftArrow or KeyCode.RightArrow) { entry.Move(e.keyCode == KeyCode.LeftArrow ? -1 : 1); e.Use(); return; }
                if (e.character > ' ' && !e.control && !e.alt)
                {
                    if (entry.Type(e.character)) { Typed(sound, ProceduralSounds.Click, 0.45f); if (entry.Missing == 0) HudSkin.ResetFocus(1); }
                    else if (char.IsLetterOrDigit(e.character)) Say($"Los códigos no llevan «{char.ToUpperInvariant(e.character)}»: mira si es otra letra.");
                    e.Use();
                }
                return;
            }
            if (!pad || !writing || e.type != EventType.Repaint || Time.frameCount == writeFrom) return;
            var stick = ControlInput.Navigate;
            int turn = stick.y > 0.55f ? 1 : stick.y < -0.55f ? -1 : 0, move = turn != 0 ? 0 : stick.x > 0.55f ? 1 : stick.x < -0.55f ? -1 : 0;
            if (Again(turn, ref turnWas, ref turnAgain, 0.09f)) { entry.Turn(turn); Typed(sound, ProceduralSounds.Click, 0.25f); }
            if (Again(move, ref moveWas, ref moveAgain, 0.16f)) entry.Move(move);
            if (ControlInput.MenuPressed("Battery")) { entry.Erase(); Typed(sound, ProceduralSounds.Paper, 0.35f); return; }
            if (!ControlInput.SubmitPressed || entry[entry.At] == '\0') return;
            if (entry.At < RoomCode.Length - 1) { entry.Move(1); Typed(sound, ProceduralSounds.Click, 0.45f); return; }
            if (entry.Missing > 0) return;
            writing = false;
            typedFrame = Time.frameCount;
            HudSkin.ResetFocus(1);
        }

        internal static bool Again(int way, ref int was, ref float next, float every)
        {
            float now = Time.unscaledTime;
            bool go = way != 0 && (way != was || now >= next);
            if (go) next = now + (way == was ? every : 0.35f);
            was = way;
            return go;
        }

        private static void Typed(AudioSource sound, AudioClip clip, float volume)
        {
            typedFrame = Time.frameCount;
            seen = RoomError.None;
            note = null;
            Changed = true;
            if (sound != null) sound.PlayOneShot(clip, volume);
        }

        /// <summary>Se ha tocado el código después de un error: quien dibuja quita el aviso.</summary>
        internal static bool Changed { get; set; }

        private static void Paste(AudioSource sound)
        {
            if (entry.Paste(GUIUtility.systemCopyBuffer)) { Typed(sound, ProceduralSounds.Paper, 0.6f); writing = false; HudSkin.ResetFocus(1); }
            else Say("No hay ningún código copiado.");
        }

        private static void Say(string text)
        {
            note = text;
            noteUntil = Time.unscaledTime + 3f;
        }

        private static void Pick(Rect tape, bool pad, AudioSource sound)
        {
            for (int i = 0; i < RoomCode.Length; i++)
                if (GUI.Button(CassetteHud.BoxAt(tape, i), GUIContent.none, GUIStyle.none)) { entry.MoveTo(i); Typed(sound, ProceduralSounds.Click, 0.3f); }
        }

        private static Color Tint(Color c, float a) => new(c.r, c.g, c.b, a);
    }
}
