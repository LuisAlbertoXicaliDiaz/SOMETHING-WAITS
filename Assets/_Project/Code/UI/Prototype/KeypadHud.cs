using SomethingWaits.Inventory;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Teclado de la caja fuerte. Se marca con los números, con el ratón o con la cruceta; a la cuarta cifra se comprueba solo.
    /// La partida sigue mientras tanto: si te atacan o te apartas, se cierra. El código no se enseña aquí nunca.
    /// </summary>
    internal static class KeypadHud
    {
        internal const int Keys = 12, Columns = 3, Erase = 9, Zero = 10, Leave = 11;
        private enum Phase { Typing, Waiting, Wrong, Right }

        private static readonly string[] Names = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "Borrar", "0", "Salir" };
        private static readonly string[] Digit = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        private static readonly float[] press = new float[Keys];
        private static CodeLock shown;
        private static AudioSource voice;
        private static string typed = string.Empty;
        private static Phase phase;
        private static float phaseAt, openedAt, nextMove;
        private static int focus;
        private static Vector2 pointer; // en el teclado, de 0 a 1
        private static bool pointing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { shown = null; voice = null; typed = string.Empty; }

        public static bool IsOpen => CodeLock.Open != null;
        /// <summary>Lo marcado hasta ahora (pruebas).</summary>
        internal static string Typed => typed;

        private static void Begin(CodeLock box)
        {
            shown = box;
            typed = string.Empty;
            Go(Phase.Typing);
            openedAt = Time.unscaledTime;
            focus = 4;
            pointer = new Vector2(0.5f, 0.5f);
            pointing = false;
            CodeLock.Opening = false;
            CodeLock.Answered -= OnAnswer;
            CodeLock.Answered += OnAnswer;
        }

        private static void Go(Phase next) { phase = next; phaseAt = Time.unscaledTime; }

        private static void OnAnswer(bool right)
        {
            if (shown == null || phase != Phase.Waiting) return;
            CodeLock.Opening = right;
            Go(right ? Phase.Right : Phase.Wrong);
            Play(ProceduralSounds.ConsoleBeep, 0.6f, right ? 1.25f : 0.45f);
        }

        private static void Play(AudioClip clip, float volume, float pitch)
        {
            if (voice == null || clip == null) return;
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }

        /// <summary>Lee los controles. Se llama una vez por fotograma mientras está abierto.</summary>
        public static void Tick(GameObject host)
        {
            var box = CodeLock.Open;
            if (box == null) { shown = null; return; }
            if (voice == null)
            {
                voice = host.AddComponent<AudioSource>(); // propia: cada tecla suena con su tono
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
            }
            if (shown != box) Begin(box);
            for (int i = 0; i < Keys; i++) press[i] = Mathf.MoveTowards(press[i], 0f, Time.unscaledDeltaTime / 0.14f);

            float since = Time.unscaledTime - phaseAt;
            if (phase == Phase.Wrong && since > 0.75f) { typed = string.Empty; Go(Phase.Typing); }
            if (phase == Phase.Waiting && since > 3f) { typed = string.Empty; Go(Phase.Typing); } // el host no contesta
            if (phase == Phase.Right && since > 0.55f) { Close(); return; }
            if (Time.frameCount == CodeLock.OpenedFrame) return; // la misma pulsación que lo ha abierto
            if (ControlInput.CancelPressed || ControlInput.MenuPressed("Pause") || ControlInput.MenuPressed("Interact") && !ControlInput.SubmitPressed) { Close(); return; }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                for (int d = 0; d <= 9; d++)
                    if (keyboard[d == 0 ? Key.Digit0 : Key.Digit1 + (d - 1)].wasPressedThisFrame || keyboard[Key.Numpad0 + d].wasPressedThisFrame)
                        Press(d == 0 ? Zero : d - 1);
                if (keyboard.backspaceKey.wasPressedThisFrame) Press(Erase);
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 moved = mouse.delta.ReadValue();
                if (moved.sqrMagnitude > 0.5f && !ControlInput.IsGamepad)
                {
                    var pad = new Layout(Screen.width, Screen.height, HudSkin.Scale).Pad;
                    pointer = new Vector2(Mathf.Clamp01(pointer.x + moved.x / pad.width), Mathf.Clamp01(pointer.y - moved.y / pad.height));
                    pointing = true;
                    focus = Mathf.Min(3, (int)(pointer.y * 4f)) * Columns + Mathf.Min(2, (int)(pointer.x * 3f));
                }
                if (mouse.leftButton.wasPressedThisFrame) Press(focus);
            }

            Vector2 aim = ControlInput.Navigate;
            if (aim.sqrMagnitude < 0.25f) nextMove = 0f;
            else if (Time.unscaledTime >= nextMove)
            {
                nextMove = Time.unscaledTime + (nextMove == 0f ? 0.32f : 0.13f);
                pointing = false;
                focus = Move(focus, Mathf.Abs(aim.x) > Mathf.Abs(aim.y) ? new Vector2Int(aim.x > 0f ? 1 : -1, 0) : new Vector2Int(0, aim.y > 0f ? -1 : 1));
            }
            if (ControlInput.IsGamepad && ControlInput.MenuPressed("Battery")) Press(Erase);
            if (ControlInput.SubmitPressed) Press(focus);
        }

        internal static int Move(int from, Vector2Int by) =>
            (from / Columns + by.y + 4) % 4 * Columns + (from % Columns + by.x + Columns) % Columns;

        /// <summary>Una tecla. Con la cuarta cifra pregunta al host.</summary>
        internal static void Press(int key)
        {
            focus = key;
            press[key] = 1f;
            if (key == Leave) { Close(); return; }
            if (phase != Phase.Typing) return;
            if (key == Erase)
            {
                if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
                Play(ProceduralSounds.Click, 0.5f, 0.8f);
                return;
            }
            if (typed.Length >= CodeLock.Digits) return;
            int d = key == Zero ? 0 : key + 1;
            typed += Digit[d];
            Play(ProceduralSounds.Click, 0.6f, 1f + d * 0.05f);
            if (typed.Length < CodeLock.Digits || shown == null) return;
            Go(Phase.Waiting);
            shown.RequestCode(int.Parse(typed));
        }

        private static void Close()
        {
            CodeLock.Opening = false;
            CodeLock.Answered -= OnAnswer;
            CodeLock.Close();
            shown = null;
            typed = string.Empty;
        }

        /// <summary>Colocación, separada del dibujo para poder probarla. Las medidas son las de la placa pintada (Tools/generate-safe-keypad.py).</summary>
        internal readonly struct Layout
        {
            public readonly Rect Plate, Name, Screen, Pad;
            private readonly float key;
            public Layout(float w, float h, float scale)
            {
                float wide = 372f * scale, tall = 560f * scale;
                var p = Plate = new Rect(Mathf.Round((w - wide) * 0.5f), Mathf.Round(h * 0.43f - tall * 0.5f), Mathf.Round(wide), Mathf.Round(tall));
                Rect At(float x, float y, float cw, float ch) => new(p.x + x * scale, p.y + y * scale, cw * scale, ch * scale);
                Name = At(96f, 24f, 180f, 38f);
                Screen = At(46f, 82f, 280f, 82f);
                Pad = At(48f, 184f, 276f, 352f);
                key = 76f * scale;
            }

            /// <summary>Cuadro de una tecla redonda.</summary>
            public Rect Key(int i)
            {
                float w = Pad.width / Columns, h = Pad.height / 4f;
                return new Rect(Pad.x + (i % Columns + 0.5f) * w - key * 0.5f, Pad.y + (i / Columns + 0.5f) * h - key * 0.5f, key, key);
            }
        }

        private static Texture2D plateArt, keyArt;

        public static void Draw()
        {
            if (shown == null || CodeLock.Open == null || Event.current.type != EventType.Repaint) return;
            if (plateArt == null) plateArt = Resources.Load<Texture2D>("UI/Expediente/caja_placa");
            if (keyArt == null) keyArt = Resources.Load<Texture2D>("UI/Expediente/caja_tecla");
            float k = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - openedAt) / 0.16f), line = Mathf.Max(1f, HudSkin.S(1.5f)), since = Time.unscaledTime - phaseAt;
            var at = new Layout(Screen.width, Screen.height, HudSkin.Scale);
            Color tone = phase == Phase.Wrong ? HudSkin.Danger : phase == Phase.Right ? new Color(0.48f, 0.80f, 0.50f) : HudSkin.Accent;

            var p = at.Plate;
            HudSkin.GlowRect(new Rect(p.x - p.width * 0.6f, p.y - p.height * 0.35f, p.width * 2.2f, p.height * 1.7f), new Color(0f, 0f, 0f, 0.88f * k));
            if (plateArt != null) InputPromptIcons.DrawTexture(p, plateArt, new Color(1f, 1f, 1f, k));
            GUI.Label(at.Name, "Caja fuerte", Fixed(16f, new Color(0.10f, 0.065f, 0.025f, 0.95f * k), HudSkin.Weight.Display)); // grabado en el latón

            // La pantalla: cuatro cifras encendidas.
            var d = at.Screen;
            HudSkin.GlowRect(new Rect(d.x, d.y, d.width, d.height), HudGauge.Of(tone, 0.13f * k));
            bool blink = phase == Phase.Wrong && (int)(since / 0.12f) % 2 == 1;
            float cell = d.width / CodeLock.Digits;
            for (int i = 0; i < CodeLock.Digits; i++)
            {
                var r = new Rect(d.x + i * cell, d.y, cell, d.height);
                bool has = i < typed.Length, next = i == typed.Length && phase == Phase.Typing;
                if (has && !blink)
                {
                    HudSkin.GlowRect(new Rect(r.x, r.y + d.height * 0.05f, r.width, d.height * 0.9f), HudGauge.Of(tone, 0.22f * k));
                    HudSkin.Shadowed(r, typed.Substring(i, 1), Fixed(42f, HudGauge.Of(tone, k), HudSkin.Weight.SemiBold));
                }
                float pulse = next ? 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f) : has ? 0.7f : 0.25f;
                HudSkin.Rect(new Rect(r.x + cell * 0.26f, r.yMax - HudSkin.S(14f), cell * 0.48f, line * 1.5f), HudGauge.Of(tone, pulse * k));
            }

            var ivory = new Color(0.86f, 0.81f, 0.68f);
            for (int i = 0; i < Keys; i++)
            {
                var r = at.Key(i);
                bool lit = i == focus, word = i is Erase or Leave;
                float down = press[i], shrink = r.width * 0.022f * down;
                r = new Rect(r.x + shrink, r.y + shrink + HudSkin.S(2.5f) * down, r.width - shrink * 2f, r.height - shrink * 2f);
                if (lit) HudSkin.GlowRect(new Rect(r.x - r.width * 0.35f, r.y - r.height * 0.35f, r.width * 1.7f, r.height * 1.7f), HudGauge.Of(HudSkin.Accent, 0.55f * k));
                float shade = Mathf.Lerp(lit ? 1f : 0.84f, 0.70f, down);
                if (keyArt != null) InputPromptIcons.DrawTexture(r, keyArt, new Color(shade, shade, shade, k));
                if (lit) InputPromptIcons.DrawTexture(new Rect(r.x + r.width * 0.12f, r.y + r.height * 0.12f, r.width * 0.76f, r.height * 0.76f), AbilityIcons.Disc, HudGauge.Of(HudSkin.Accent, (0.10f + 0.16f * down) * k));
                HudSkin.Shadowed(r, Names[i], Fixed(word ? 12.5f : 27f, HudGauge.Of(lit ? Color.Lerp(ivory, HudSkin.Accent, 0.35f) : ivory, (word ? 0.85f : 1f) * k), HudSkin.Weight.Display));
            }
            if (pointing)
            {
                float dot = HudSkin.S(9f);
                InputPromptIcons.DrawTexture(new Rect(at.Pad.x + pointer.x * at.Pad.width - dot * 0.5f, at.Pad.y + pointer.y * at.Pad.height - dot * 0.5f, dot, dot), AbilityIcons.Disc, HudGauge.Of(HudSkin.Text, k));
            }
            string say = phase == Phase.Wrong ? "Código incorrecto" : phase == Phase.Right ? "Abierta" : null;
            if (say != null)
                HudSkin.Shadowed(new Rect(p.x - p.width * 0.5f, p.yMax + HudSkin.S(10f), p.width * 2f, HudSkin.TS(28f)), say, HudSkin.Label(17f, HudGauge.Of(tone, k), TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
        }

        /// <summary>Letra que no crece con el tamaño de texto: va dentro de teclas de tamaño fijo, ya grandes.</summary>
        private static GUIStyle Fixed(float size, Color c, HudSkin.Weight weight) => HudSkin.Label(size / HudSkin.TextScale, c, TextAnchor.MiddleCenter, weight);
    }
}
