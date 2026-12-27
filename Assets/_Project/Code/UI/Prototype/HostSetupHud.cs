using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Crear partida: a la izquierda, puerto, mapa (dos fotos que se abren y se cierran) y dificultad (cuatro arañazos que se van llenando); a la derecha, el expediente de las criaturas: foto, nombre, descripción e historia
    /// (<see cref="CreatureStories"/>), nunca lo que hacen. Las que van a salir llevan una marca de lápiz rojo. Mismo papel que la sala previa (<see cref="LobbyHud"/>);
    /// las reglas (D-06, D-14) están en <see cref="MatchSetup"/>. Fotos de Tools/generate-creature-photos.py.
    /// </summary>
    public static class HostSetupHud
    {
        public enum Command { None, Start, Back }

        /// <summary>Colocación en pantalla, separada del dibujo para poder probarla.</summary>
        public readonly struct Layout
        {
            /// <summary>Con más de seis fotos van de cuatro en cuatro.</summary>
            public readonly int Columns;
            private const int Rows = 2;
            /// <summary>Alto de la foto entre su ancho.</summary>
            private const float Tall = 1.1f;
            public readonly Rect Title, Help, PortLabel, PortField, Map, LevelLabel, Level, About, Main, Back, Status, Sheet, Heading, Random, Grid, Detail;
            public readonly Vector2 Photo, Cell;
            /// <summary>Alto del nombre y de «Leer historia», bajo cada foto.</summary>
            public readonly float NameHeight, StoryHeight;

            public Layout(float w, float h, float scale, float textScale, int photos)
            {
                Columns = photos > 6 ? 4 : 3;
                float ts = scale * textScale;
                Sheet = CaseFile.SheetRect(w, h);
                float left = w * 0.068f, column = Sheet.x - left - w * 0.025f;
                Title = new Rect(left, h * 0.105f, column, 150f * scale);
                Help = new Rect(left, Title.yMax + 28f * scale, column, 48f * ts);
                PortLabel = new Rect(left, Help.yMax + 8f * scale, 74f * ts, 38f * ts);
                PortField = new Rect(PortLabel.xMax, PortLabel.y, Mathf.Min(column - PortLabel.width, 140f * ts), PortLabel.height);
                // Las fotos de los mapas se quedan con el alto que sobre: con la letra grande encogen ellas, no el texto.
                float below = (8f + 2f + 14f + 2f + 6f) * scale + (24f + 46f + 48f + 52f + 44f + 44f) * ts;
                Map = new Rect(left, PortField.yMax + 14f * scale, column, 0f);
                float spare = h - 46f - below - Map.y;
                Map.height = Mathf.Clamp(spare, 74f * scale, 232f * scale);
                float extra = Mathf.Clamp(spare - Map.height, 0f, 26f * scale);
                LevelLabel = new Rect(left, Map.yMax + 8f * scale, column, 24f * ts);
                Level = new Rect(left, LevelLabel.yMax, column, 46f * ts + extra);
                About = new Rect(left, Level.yMax + 2f * scale, column, 48f * ts);
                Main = new Rect(left - 8f * scale, About.yMax + 14f * scale, column, 52f * ts);
                Back = new Rect(Main.x, Main.yMax + 2f * scale, column, 44f * ts);
                Status = new Rect(left, Back.yMax + 6f * scale, column, 44f * ts);

                float padX = Sheet.width * 0.078f, inner = Sheet.width - padX * 2f, bottom = Sheet.yMax - Sheet.height * 0.055f;
                Heading = new Rect(Sheet.x + padX, Sheet.y + Sheet.height * 0.060f, inner, 40f * ts);
                Random = new Rect(Heading.x, Heading.yMax, inner, 32f * ts);
                float detail = 62f * ts;
                Detail = new Rect(Heading.x, bottom - detail, inner, detail);
                float top = Random.yMax + 14f * scale;
                Grid = new Rect(Heading.x, top, inner, Detail.y - 14f * scale - top);
                Cell = new Vector2(inner / Columns, Grid.height / Rows);
                NameHeight = 25f * ts;
                StoryHeight = 20f * ts;
                float ph = Mathf.Min((Cell.y - NameHeight - StoryHeight - 14f * scale) / (1f + 0.07f / Tall), Cell.x * 0.86f * Tall);
                Photo = new Vector2(ph / Tall, ph);
            }

            /// <summary>«Leer historia», debajo del nombre.</summary>
            public Rect StoryAt(int i)
            {
                var r = PhotoAt(i);
                return new Rect(r.x, Mathf.Round(r.yMax + Photo.x * 0.035f + 2f + NameHeight), r.width, StoryHeight);
            }

            /// <summary>Con una historia abierta: marcar, pasar de ficha y volver, en la columna izquierda.</summary>
            public Rect ReadingItem(int i) => new Rect(Main.x, PortLabel.y + 12f + i * (Main.height * 0.96f), Main.width, Main.height * 0.92f);

            public Rect PhotoAt(int i) => new Rect(
                Mathf.Round(Grid.x + (i % Columns + 0.5f) * Cell.x - Photo.x * 0.5f), Mathf.Round(Grid.y + i / Columns * Cell.y + Photo.x * 0.035f), Mathf.Round(Photo.x), Mathf.Round(Photo.y));
        }

        private const string PortControl = "field_port";
        private const int FirstPhoto = 3; // mapa, dificultad y al azar; detrás de las fotos, reunir y volver
        private static int Count => PhotosIn(MatchSetup.Map);
        /// <summary>Las criaturas del mapa y, en el laboratorio, Dogdi: siempre está, así que solo se lee su historia.</summary>
        internal static int PhotosIn(MatchMap map) => MatchSetup.CountIn(map) + (map == MatchMap.Laboratorio ? 1 : 0);
        internal static bool AlwaysThere(int i) => MatchSetup.Map == MatchMap.Laboratorio && i == MatchSetup.CountIn(MatchMap.Laboratorio);
        internal static (string Id, string Name) FileAt(int i) => AlwaysThere(i) ? (MatchSetup.HoundId, MatchSetup.HoundName) : MatchSetup.Creatures[i];
        internal static CreatureStories.Story StoryAt(int i) => AlwaysThere(i) ? CreatureStories.Hound : CreatureStories.Of(i);
        private static readonly Color Pencil = new(0.56f, 0.05f, 0.04f, 1f);
        private static readonly Texture2D[] photos = new Texture2D[MatchSetup.Creatures.Length + 1]; // la última, Dogdi
        private static readonly float[] marks = new float[MatchSetup.Creatures.Length], glow = new float[MatchSetup.Creatures.Length];
        private static Texture2D mark, claw;
        private static float opened, refusedAt = -10f;
        private static int shown = -1;
        private static int reading = -1; // historia abierta, o -1
        private static float readingSince;
        // Lo que se mueve al cambiar de mapa o de dificultad.
        private static float open, filled, struck = -10f, turned = -10f, slideFrom;
        private static MatchMap backdrop, before;

        /// <summary>Con una historia abierta, Cancelar vuelve a las fichas y no al menú.</summary>
        public static int Reading { get => reading; set => reading = value; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            System.Array.Clear(photos, 0, photos.Length);
            mark = claw = null;
        }

        public static void Begin()
        {
            opened = Time.unscaledTime;
            refusedAt = -10f;
            shown = reading = -1;
            System.Array.Clear(glow, 0, glow.Length);
            open = MatchSetup.Map == MatchMap.Bosque ? 1f : 0f;
            filled = 0f; // los arañazos se llenan al entrar
            struck = turned = -10f;
            backdrop = before = MatchSetup.Map;
            for (int i = 0; i < marks.Length; i++) marks[i] = On(i) ? 1f : 0f;
            HudSkin.ResetFocus(0);
        }

        private static bool On(int i) => !AlwaysThere(i) && (MatchSetup.IsNightmare || MatchSetup.IsChosen(MatchSetup.Creatures[i].Id));

        /// <summary>Qué va a salir, dicho en una línea.</summary>
        internal static string Summary()
        {
            if (MatchSetup.IsNightmare) return MatchSetup.CountIn(MatchSetup.Map) > 6 ? "Han despertado las siete" : "Han despertado las seis";
            if (MatchSetup.IsRandom) return MatchSetup.Difficulty == MatchDifficulty.Dificil ? "Nadie sabe cuáles han despertado" : "Nadie sabe cuál ha despertado";
            return MatchSetup.Chosen.Count == 1 ? $"Ha despertado {MatchSetup.NameOf(MatchSetup.Chosen[0])}"
                : $"Han despertado {MatchSetup.NameOf(MatchSetup.Chosen[0])} y {MatchSetup.NameOf(MatchSetup.Chosen[1])}";
        }

        internal static string About(MatchDifficulty difficulty) => difficulty switch
        {
            MatchDifficulty.Facil => "Una sola criatura, algo más lenta, y tarda más en aparecer.",
            MatchDifficulty.Dificil => "Criaturas más rápidas que aparecen antes. Al azar, dos si hay compañía.",
            MatchDifficulty.Pesadilla => "Todas a la vez, a la máxima dificultad. También en solitario.",
            _ => "Hasta dos criaturas si hay compañía. Al azar, una.",
        };

        public static Command Draw(ref string port, string status, AudioSource sound)
        {
            float w = Screen.width, h = Screen.height;
            var at = new Layout(w, h, HudSkin.Scale, HudSkin.TextScale, Count);
            float k = Mathf.Clamp01((Time.unscaledTime - opened) / 0.45f);
            bool repaint = Event.current.type == EventType.Repaint;

            HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.010f, 0.012f, 0.014f, 1f));
            if (repaint) Backdrop(w, h, k);
            CaseFile.DrawSheet(at.Sheet, CaseFile.Clean, k);
            if (reading >= 0)
            {
                DrawStory(at, sound, k);
                return Command.None;
            }
            CaseFile.Title(at.Title, "CREAR\nPARTIDA", HudSkin.Text, k);
            HudSkin.Shadowed(at.Help, ControlInput.IsGamepad ? "Conecta un teclado para cambiar el puerto." : "Pasa tu IP y el puerto a tu equipo: caben hasta 6 jugadores.",
                HudSkin.Label(16f, Tint(HudSkin.Text, 0.82f * k), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));
            PortField(at, ref port, k);

            int count = Count; // el mapa puede cambiar a mitad de este dibujo
            HudSkin.MenuGrid(FirstPhoto, count, at.Columns);
            HudSkin.BeginMenu(FirstPhoto + count + 2);
            MapRow(at, sound, k);
            DifficultyRow(at, sound, k);

            CaseFile.Write(at.Heading, Summary(), 27f, MatchSetup.IsRandom && !MatchSetup.IsNightmare ? CaseFile.Ink : Pencil, k, TextAnchor.UpperLeft, HudSkin.Weight.Display);
            RandomRow(at, sound, k);

            int lit = -1;
            for (int i = 0; i < count; i++)
            {
                if (Photo(at, i, sound, k, repaint)) lit = i;
                if (reading >= 0) return Command.None;
            }
            if (repaint) shown = lit;
            Detail(at, k);

            var command = Command.None;
            if (HudSkin.MenuItem(at.Main, "Reunir al equipo")) command = Command.Start;
            if (HudSkin.MenuItem(at.Back, "Volver", false, true, 21f)) command = Command.Back;
            if (!string.IsNullOrEmpty(status))
                HudSkin.Shadowed(at.Status, status, HudSkin.Label(15f, Tint(HudSkin.Accent, k), TextAnchor.UpperLeft, HudSkin.Weight.SemiBold, wrap: true));
            float hint = InputPromptIcons.DrawHint(at.Title.x, h - HudSkin.S(38f), HudSkin.S(32f), "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
            InputPromptIcons.DrawHint(at.Title.x + hint + HudSkin.S(26f), h - HudSkin.S(38f), HudSkin.S(32f), "Battery", "Leer historia", HudSkin.Text, HudSkin.TextDim, 15f);
            return command;
        }

        private static Color Tint(Color c, float alpha) => new(c.r, c.g, c.b, alpha);

        private static void PortField(in Layout at, ref string port, float k)
        {
            var e = Event.current;
            bool typing = GUI.GetNameOfFocusedControl() == PortControl;
            if (typing && (e.type == EventType.KeyDown && e.keyCode is KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Escape or KeyCode.Tab
                || e.type == EventType.MouseDown && !at.PortField.Contains(e.mousePosition)))
            {
                GUIUtility.keyboardControl = 0;
                HudSkin.HoldMenu(); // ese Enter solo termina de escribir
                if (e.type == EventType.KeyDown) e.Use();
                typing = false;
            }
            if (typing) HudSkin.HoldMenu();
            HudSkin.Shadowed(at.PortLabel, "Puerto", HudSkin.Label(15f, Tint(HudSkin.Accent, k), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            GUI.SetNextControlName(PortControl);
            port = GUI.TextField(at.PortField, port, 5, HudSkin.Field);
            HudSkin.FadeRect(new Rect(at.PortField.x, at.PortField.yMax, at.PortField.width, typing ? 2f : 1f), Tint(typing ? HudSkin.Accent : HudSkin.TextDim, (typing ? 0.9f : 0.35f) * k));
        }

        // ---------------- Mapa y dificultad ----------------

        private static float Ease(float since, float seconds) => 1f - Mathf.Pow(1f - Mathf.Clamp01((Time.unscaledTime - since) / seconds), 3f);
        private static float Weight => Mathf.Clamp01(filled / (MatchSetup.DifficultyCount - 1f));

        /// <summary>Detrás de todo, el sitio al que se va: la foto entra empujando a la anterior y enrojece con la dificultad.</summary>
        private static void Backdrop(float w, float h, float k)
        {
            if (backdrop != MatchSetup.Map)
            {
                before = backdrop;
                backdrop = MatchSetup.Map;
                turned = Time.unscaledTime;
                slideFrom = backdrop > before ? 1f : -1f;
            }
            float p = AccessibilityPreferences.MotionScale < 0.5f ? 1f : Ease(turned, 0.75f), wide = w * 0.62f;
            float drift = 1.08f + 0.05f * Mathf.Sin(Time.unscaledTime * 0.11f) * AccessibilityPreferences.MotionScale;
            var tint = Color.Lerp(new Color(0.86f, 0.88f, 0.90f), new Color(1f, 0.36f, 0.28f), Weight * Weight);
            float seen = 0.92f * k;
            if (p < 1f) MapPhotos.Fill(new Rect(-slideFrom * wide * 0.35f * p, 0f, wide, h), MapPhotos.Of(before), drift, 0f, new Color(tint.r, tint.g, tint.b, seen * (1f - p)));
            MapPhotos.Fill(new Rect(slideFrom * wide * 0.35f * (1f - p), 0f, wide, h), MapPhotos.Of(backdrop), drift, 0f, new Color(tint.r, tint.g, tint.b, seen * p));
            // Sombra para leer la columna, y la foto se pierde hacia la mesa.
            HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.006f, 0.007f, 0.009f, 0.34f));
            HudSkin.FadeRect(new Rect(0f, 0f, wide * 0.9f, h), new Color(0.006f, 0.007f, 0.009f, 0.62f));
            HudSkin.FadeRightRect(new Rect(wide * 0.45f, 0f, wide * 0.56f, h), new Color(0.010f, 0.012f, 0.014f, 1f));
            HudSkin.Rect(new Rect(wide, 0f, w - wide, h), new Color(0.010f, 0.012f, 0.014f, 1f));
            HudSkin.FadeBottomRect(new Rect(0f, h * 0.55f, wide, h * 0.45f), new Color(0.006f, 0.007f, 0.009f, 0.75f));
        }

        /// <summary>Dos fotos en fila: la elegida se abre y la otra se recoge. Clic en una la elige; con teclado o mando, izquierda y derecha.</summary>
        private static void MapRow(in Layout at, AudioSource sound, float k)
        {
            var now = MatchSetup.Map;
            var r = at.Map;
            float gap = HudSkin.S(8f), narrow = r.width * 0.27f, big = r.width - gap - narrow, t = Mathf.SmoothStep(0f, 1f, open);
            var cards = new Rect[MatchMaps.Count];
            float first = Mathf.Round(Mathf.Lerp(big, narrow, t));
            cards[0] = new Rect(r.x, r.y, first, r.height);
            cards[1] = new Rect(r.x + first + gap, r.y, r.width - first - gap, r.height);
            int over = System.Array.FindIndex(cards, c => c.Contains(Event.current.mousePosition));

            bool pressed = HudSkin.MenuTile(r, true, out _), focused = HudSkin.LastItemFocused;
            int next = pressed ? over >= 0 && over != (int)now ? over : ControlInput.SubmitPressed ? ((int)now + 1) % MatchMaps.Count : (int)now
                : focused && HudSkin.MenuHorizontal != 0 ? Mathf.Clamp((int)now + HudSkin.MenuHorizontal, 0, MatchMaps.Count - 1) : (int)now;
            if (next != (int)now)
            {
                MatchSetup.Map = (MatchMap)next;
                if (sound != null) sound.PlayOneShot(ProceduralSounds.Click, 0.4f);
            }
            if (Event.current.type != EventType.Repaint) return;
            float goal = (int)MatchSetup.Map;
            open = AccessibilityPreferences.MotionScale < 0.5f ? goal : Mathf.Lerp(open, goal, 1f - Mathf.Exp(-9f * Mathf.Min(Time.unscaledDeltaTime, 0.05f)));
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                float on = i == 0 ? 1f - t : t;
                bool lit = over == i;
                HudSkin.Rect(new Rect(c.x - 2f, c.y - 2f, c.width + 4f, c.height + 4f), new Color(0f, 0f, 0f, 0.75f * k));
                float light = Mathf.Lerp(lit ? 0.62f : 0.36f, 1f, on), zoom = 1.04f + 0.10f * (1f - on) + (lit ? 0.02f : 0f) + 0.025f * Mathf.Sin(Time.unscaledTime * 0.23f) * AccessibilityPreferences.MotionScale;
                MapPhotos.Fill(c, MapPhotos.Of((MatchMap)i), zoom, 0f, new Color(light, light, light, k));
                HudSkin.FadeBottomRect(new Rect(c.x, c.y + c.height * 0.25f, c.width, c.height * 0.75f), new Color(0f, 0f, 0f, 0.92f * k));
                // El nombre encoge con su foto.
                string name = MatchMaps.NameOf((MatchMap)i);
                float room = c.width - HudSkin.S(20f), size = Mathf.Lerp(15f, 26f, on);
                var ink = Color.Lerp(HudSkin.TextDim, HudSkin.Text, Mathf.Max(on, lit ? 0.8f : 0f));
                float need = HudSkin.MeasureWidth(name, HudSkin.Label(size, ink, TextAnchor.LowerLeft, HudSkin.Weight.Display));
                if (need > room) size *= room / need;
                // Bajo el nombre de la abierta, cómo es el sitio.
                float told = Mathf.Clamp01((on - 0.75f) * 4f), lines = HudSkin.TS(38f) * told;
                if (told > 0f)
                    HudSkin.Shadowed(new Rect(c.x + HudSkin.S(12f), c.yMax - HudSkin.S(9f) - HudSkin.TS(38f), c.width - HudSkin.S(24f), HudSkin.TS(38f)), MatchMaps.About((MatchMap)i), HudSkin.Label(13f, Tint(HudSkin.Text, 0.80f * told * k), TextAnchor.LowerLeft, HudSkin.Weight.Regular, wrap: true));
                HudSkin.Shadowed(new Rect(c.x + HudSkin.S(12f), c.y, c.width, c.height - HudSkin.S(11f) - lines), name, HudSkin.Label(size, Tint(ink, k), TextAnchor.LowerLeft, HudSkin.Weight.Display));
                if (on > 0.02f) HudSkin.Rect(new Rect(c.x, c.yMax - Mathf.Max(2f, HudSkin.S(3f)), c.width * on, Mathf.Max(2f, HudSkin.S(3f))), Tint(HudSkin.Accent, k));
            }
            if (focused) HudSkin.Border(new Rect(r.x - HudSkin.S(5f), r.y - HudSkin.S(5f), r.width + HudSkin.S(10f), r.height + HudSkin.S(10f)), Mathf.Max(1f, HudSkin.S(1.5f)), Tint(HudSkin.Accent, 0.65f * k));
        }

        private static Color LevelInk(int level) => level switch { 0 => new Color(0.74f, 0.78f, 0.70f), 1 => HudSkin.Accent, 2 => new Color(0.90f, 0.42f, 0.18f), _ => new Color(0.92f, 0.16f, 0.12f) };

        /// <summary>Cuatro arañazos, uno por nivel: se llenan hasta el elegido. Clic en uno va a ese nivel.</summary>
        private static void DifficultyRow(in Layout at, AudioSource sound, float k)
        {
            var now = MatchSetup.Difficulty;
            int count = MatchSetup.DifficultyCount;
            var r = at.Level;
            HudSkin.Shadowed(at.LevelLabel, "Dificultad", HudSkin.Label(15f, Tint(HudSkin.Accent, k), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            float cell = Mathf.Min(r.height * 0.80f, r.width * 0.54f / count), marksX = r.xMax - cell * count;
            var area = new Rect(marksX, r.y, cell * count, r.height);
            int over = area.Contains(Event.current.mousePosition) ? Mathf.Clamp((int)((Event.current.mousePosition.x - marksX) / cell), 0, count - 1) : -1;

            bool pressed = HudSkin.MenuTile(r, true, out bool lit), focused = HudSkin.LastItemFocused;
            int next = pressed ? over >= 0 ? over : ((int)now + 1) % count
                : focused && HudSkin.MenuHorizontal != 0 ? Mathf.Clamp((int)now + HudSkin.MenuHorizontal, 0, count - 1) : (int)now; // izquierda baja y derecha sube
            if (next != (int)now)
            {
                MatchSetup.SetDifficulty((MatchDifficulty)next);
                struck = Time.unscaledTime;
                if (sound == null) { }
                else if (next == count - 1) sound.PlayOneShot(ProceduralSounds.Thunk, 0.45f);
                else sound.PlayOneShot(ProceduralSounds.Click, 0.4f);
            }
            var level = MatchSetup.Difficulty;
            if (Event.current.type == EventType.Repaint)
            {
                filled = AccessibilityPreferences.MotionScale < 0.5f ? (int)level : Mathf.MoveTowards(filled, (int)level, Time.unscaledDeltaTime * 7f);
                var ink = LevelInk((int)level);
                float hit = 1f - Ease(struck, 0.35f);
                if (lit) HudSkin.GlowRect(new Rect(r.x - HudSkin.S(30f), r.y - HudSkin.S(16f), r.width * 0.7f, r.height + HudSkin.S(32f)), Tint(ink, 0.13f * k));
                // En Pesadilla, el nombre no se queda quieto del todo.
                float shake = level == MatchDifficulty.Pesadilla && !AccessibilityPreferences.ReduceFlicker ? 0.7f * Mathf.Max(0f, Mathf.PerlinNoise(Time.unscaledTime * 9f, 3f) - 0.62f) * 6f : 0f;
                float size = 28f * (1f + 0.16f * hit * AccessibilityPreferences.MotionScale);
                var name = new Rect(r.x + HudSkin.S(shake), r.y, marksX - r.x - HudSkin.S(8f), r.height);
                string text = MatchSetup.NameOf(level);
                float need = HudSkin.MeasureWidth(text, HudSkin.Label(28f, ink, TextAnchor.MiddleLeft, HudSkin.Weight.Display));
                if (need > name.width) size *= name.width / need;
                HudSkin.Shadowed(name, text, HudSkin.Label(size, Tint(Color.Lerp(ink, Color.white, hit * 0.5f), k), TextAnchor.MiddleLeft, HudSkin.Weight.Display));
                for (int i = 0; i < count; i++) Scratch(new Rect(marksX + cell * i, r.y, cell, r.height), i, Mathf.Clamp01(filled - i + 1f), over == i, hit * ((int)level == i ? 1f : 0f), k);
                HudSkin.FadeRect(new Rect(r.x, r.yMax, r.width * (focused ? 1f : 0.55f), Mathf.Max(1f, HudSkin.S(1.5f))), Tint(focused ? HudSkin.Accent : HudSkin.TextDim, (focused ? 0.8f : 0.30f) * k));
            }
            HudSkin.Shadowed(at.About, About(level), HudSkin.Label(14f, Tint(HudSkin.Text, 0.74f * k), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));
        }

        /// <summary>Un arañazo; cada uno, más largo que el anterior. Se llena de abajo arriba.</summary>
        private static void Scratch(Rect cell, int i, float fill, bool over, float hit, float k)
        {
            if (claw == null) claw = Resources.Load<Texture2D>("UI/Expediente/aranazo");
            if (claw == null) return;
            float tall = cell.height * (0.70f + 0.13f * i) * (1f + 0.10f * hit), wide = tall * claw.width / claw.height * 1.7f;
            var r = new Rect(cell.center.x - wide * 0.5f, cell.yMax - tall, wide, tall);
            var full = LevelInk(i);
            if (fill > 0f) HudSkin.GlowRect(new Rect(r.x - wide, r.y - tall * 0.25f, wide * 3f, tall * 1.5f), Tint(full, (0.10f + 0.45f * hit) * fill * k));
            var old = GUI.color;
            GUI.color = over ? new Color(0.80f, 0.80f, 0.76f, 0.42f * k) : new Color(0.62f, 0.64f, 0.62f, 0.22f * k);
            GUI.DrawTexture(r, claw);
            if (fill > 0f)
            {
                GUI.color = Tint(Color.Lerp(full, Color.white, hit * 0.7f), 0.98f * k);
                GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - r.height * fill, r.width, r.height * fill), claw, new Rect(0f, 0f, 1f, fill), true);
            }
            GUI.color = old;
        }

        /// <summary>«Que decida el azar»: borra las marcas. En Pesadilla no hay nada que decidir.</summary>
        private static void RandomRow(in Layout at, AudioSource sound, float k)
        {
            bool nightmare = MatchSetup.IsNightmare, on = MatchSetup.IsRandom && !nightmare;
            var r = at.Random;
            string text = nightmare ? "En Pesadilla no se elige" : on ? "Lo decide el azar. Marca una foto para elegir tú" : "Dejar que decida el azar";
            float wide = Mathf.Min(r.width, HudSkin.MeasureWidth(text, HudSkin.Label(17f, CaseFile.Ink, TextAnchor.MiddleLeft, HudSkin.Weight.Medium)) + r.height);
            if (HudSkin.MenuTile(new Rect(r.x, r.y, wide, r.height), !nightmare, out bool lit) && !on)
            {
                MatchSetup.ClearCreatures();
                if (sound != null) sound.PlayOneShot(ProceduralSounds.Paper, 0.6f);
            }
            if (Event.current.type != EventType.Repaint) return;
            float line = Mathf.Max(1.5f, HudSkin.S(2f)), box = r.height * 0.48f;
            var ink = nightmare ? CaseFile.InkSoft : lit ? CaseFile.InkBlue : CaseFile.Ink;
            float x = r.x;
            if (!nightmare)
            {
                var b = new Rect(Mathf.Round(r.x), Mathf.Round(r.y + (r.height - box) * 0.5f), Mathf.Round(box), Mathf.Round(box));
                HudSkin.Border(b, line, Tint(ink, 0.85f * k));
                if (on) HudSkin.Rect(new Rect(b.x + line * 2f, b.y + line * 2f, b.width - line * 4f, b.height - line * 4f), Tint(Pencil, 0.9f * k));
                x = b.xMax + HudSkin.S(10f);
            }
            CaseFile.Write(new Rect(x, r.y, r.xMax - x, r.height), text, 17f, ink, k, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            if (lit && !nightmare) HudSkin.Rect(new Rect(x, r.yMax - HudSkin.S(3f), wide - (x - r.x) - HudSkin.S(4f), line), Tint(ink, 0.75f * k));
        }

        /// <summary>Una foto. Devuelve si tiene el foco o el ratón encima.</summary>
        private static bool Photo(in Layout at, int i, AudioSource sound, float k, bool repaint)
        {
            var (id, name) = FileAt(i);
            var r = at.PhotoAt(i);
            bool always = AlwaysThere(i), on = On(i), banned = !always && MatchSetup.WhyNot(id) != null;
            var hit = new Rect(r.x, r.y, r.width, r.height + at.NameHeight);
            bool clicked = HudSkin.MenuTile(hit, always || !MatchSetup.IsNightmare, out bool lit);
            if (clicked && always) { Read(i, sound); return false; } // no se elige: se lee
            if (clicked)
            {
                bool done = MatchSetup.Toggle(id);
                if (!done) refusedAt = Time.unscaledTime;
                else if (On(i)) CaseFile.Thud(sound, 0.35f);
                else if (sound != null) sound.PlayOneShot(ProceduralSounds.Paper, 0.5f);
                on = On(i);
            }
            lit |= hit.Contains(Event.current.mousePosition);
            bool typing = GUI.GetNameOfFocusedControl() == PortControl;
            if (lit && !typing && ControlInput.MenuPressed("Battery") || LobbyHud.StoryLink(at.StoryAt(i), k)) { Read(i, sound); return false; }
            if (!repaint) return lit;

            float dt = Time.unscaledDeltaTime;
            glow[i] = Mathf.MoveTowards(glow[i], lit ? 1f : 0f, dt * 7f);
            marks[i] = Mathf.MoveTowards(marks[i], on ? 1f : 0f, dt / 0.16f);
            if (glow[i] > 0f)
                HudSkin.GlowRect(new Rect(r.x - r.width * 0.3f, r.y - r.height * 0.22f, r.width * 1.6f, r.height * 1.44f), new Color(1f, 0.80f, 0.42f, 0.50f * glow[i] * k));
            bool passed = !on && !always && !MatchSetup.IsRandom; // ya se ha elegido, y no es esta
            float light = on ? 1f : banned ? 0.42f : Mathf.Lerp(passed ? 0.70f : 0.90f, 1f, glow[i]);
            float edge = CaseFile.DrawPhoto(r, PhotoOf(i), light, k);
            if (lit)
                HudSkin.Border(new Rect(r.x - edge, r.y - edge, r.width + edge * 2f, r.height + edge * 2f), Mathf.Max(2f, HudSkin.S(2f)), Tint(CaseFile.Ink, 0.8f * k));

            float x = at.Grid.x + i % at.Columns * at.Cell.x, y = r.yMax + edge + HudSkin.S(2f);
            CaseFile.Write(new Rect(x, y, at.Cell.x, at.NameHeight), name, 19f, on ? Pencil : banned ? CaseFile.InkSoft : CaseFile.Ink, k, TextAnchor.MiddleCenter, HudSkin.Weight.Display);

            if (marks[i] <= 0f) return lit;
            Circle(r, AccessibilityPreferences.ReduceCameraMotion ? 1f : Mathf.Lerp(1.22f, 1f, marks[i]), marks[i] * k, i % 2 == 1);
            return lit;
        }

        // ---------------- Leer historia ----------------

        private static void Read(int creature, AudioSource sound)
        {
            reading = creature;
            readingSince = Time.unscaledTime;
            HudSkin.ResetFocus(0);
            if (sound != null) sound.PlayOneShot(ProceduralSounds.Paper, 0.7f);
        }

        public static void CloseStory()
        {
            if (reading < 0) return;
            HudSkin.ResetFocus(FirstPhoto + reading);
            reading = -1;
        }

        /// <summary>La ficha entera, como las de los personajes: foto, procedencia, descripción e historia.</summary>
        private static void DrawStory(in Layout at, AudioSource sound, float k)
        {
            HudSkin.BeginMenu(4);
            var (id, name) = FileAt(reading);
            var story = StoryAt(reading);
            CaseFile.Title(at.Title, name.Replace(' ', '\n').ToUpperInvariant(), HudSkin.Text, k);
            HudSkin.Shadowed(at.Help, "Izquierda y derecha pasan de una ficha a otra.",
                HudSkin.Label(16f, Tint(HudSkin.Text, 0.82f * k), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));

            int step = HudSkin.MenuHorizontal;
            bool always = AlwaysThere(reading), chosen = MatchSetup.IsChosen(id), close = false, free = !always && !MatchSetup.IsNightmare && MatchSetup.WhyNot(id) == null;
            string choose = always ? "Siempre está abajo" : MatchSetup.IsNightmare ? "Ya ha despertado" : chosen ? "Quitar la marca" : free ? $"Elegir a {name}" : "No puede ir con la elegida";
            if (HudSkin.MenuItem(at.ReadingItem(0), choose, false, free || chosen && !MatchSetup.IsNightmare) && MatchSetup.Toggle(id))
            {
                if (chosen) { if (sound != null) sound.PlayOneShot(ProceduralSounds.Paper, 0.5f); }
                else CaseFile.Thud(sound, 0.35f);
            }
            if (HudSkin.MenuItem(at.ReadingItem(1), "Ficha siguiente", false, true, 21f)) step = 1;
            if (HudSkin.MenuItem(at.ReadingItem(2), "Ficha anterior", false, true, 21f)) step = -1;
            if (HudSkin.MenuItem(at.ReadingItem(3), "Volver a las fichas", false, true, 21f)) close = true;
            float hint = InputPromptIcons.DrawHint(at.Title.x, Screen.height - HudSkin.S(38f), HudSkin.S(32f), "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
            InputPromptIcons.DrawHint(at.Title.x + hint + HudSkin.S(26f), Screen.height - HudSkin.S(38f), HudSkin.S(32f), "Cancel", "Volver", HudSkin.Text, HudSkin.TextDim, 15f);

            float show = k * Mathf.Clamp01((Time.unscaledTime - readingSince) / 0.18f), gap = HudSkin.S(26f), x = at.Grid.x, w = at.Grid.width, bottom = at.Detail.yMax;
            CaseFile.Write(at.Heading, name, 31f, On(reading) ? Pencil : CaseFile.Ink, show, TextAnchor.UpperLeft, HudSkin.Weight.Display);
            CaseFile.Write(at.Random, story.Origin, 17f, CaseFile.InkBlue, show, TextAnchor.UpperLeft, HudSkin.Weight.SemiBold);
            float photoW = w * 0.36f, photoH = photoW * 1.1f, edge = photoW * 0.035f, top = at.Random.yMax + HudSkin.S(12f);
            var photo = new Rect(x + edge, top + edge, photoW, photoH);
            if (Event.current.type == EventType.Repaint)
            {
                CaseFile.DrawPhoto(photo, PhotoOf(reading), 1f, show);
                if (On(reading)) Circle(photo, 1f, show, reading % 2 == 1);
            }
            float under = photo.yMax + edge + HudSkin.S(22f);
            CaseFile.Paragraph(new Rect(x, under, photoW + edge * 2f, bottom - under), story.Looks, 20f, CaseFile.InkBlue, show, HudSkin.Weight.Regular);
            float textX = photo.xMax + edge + gap;
            CaseFile.Paragraph(new Rect(textX, top, x + w - textX, bottom - top), story.Text, 27f, CaseFile.Ink, show, HudSkin.Weight.Regular);

            if (close) CloseStory();
            else if (step != 0)
            {
                int focus = HudSkin.FocusIndex, count = Count;
                Read((reading + step + count) % count, sound);
                HudSkin.ResetFocus(focus);
            }
        }

        private static Texture2D PhotoOf(int i)
        {
            int slot = AlwaysThere(i) ? photos.Length - 1 : i;
            return photos[slot] != null ? photos[slot] : photos[slot] = Resources.Load<Texture2D>("UI/Expediente/criatura_" + FileAt(i).Id);
        }

        /// <summary>Vuelta de lápiz rojo alrededor de una foto.</summary>
        private static void Circle(Rect r, float big, float alpha, bool flipped)
        {
            if (mark == null) mark = Resources.Load<Texture2D>("UI/Expediente/marca_roja");
            float w = r.width * 1.22f * big, h = r.height * 1.18f * big;
            CaseFile.Image(new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h), mark, Color.white, alpha, flipped);
        }

        /// <summary>Al pie de la hoja: la descripción de la criatura señalada, o la norma que toca saber.</summary>
        private static void Detail(in Layout at, float k)
        {
            var r = at.Detail;
            HudSkin.Rect(new Rect(r.x, r.y - HudSkin.S(7f), r.width, Mathf.Max(1f, HudSkin.S(1.5f))), Tint(CaseFile.InkSoft, 0.5f * k));
            bool refused = Time.unscaledTime - refusedAt < 3f;
            string text = refused || shown >= 0 && !AlwaysThere(shown) && MatchSetup.WhyNot(FileAt(shown).Id) != null ? "The Dweller y The Crawler no pueden ir juntos."
                : shown >= 0 ? StoryAt(shown).Looks + (AlwaysThere(shown) ? " No se elige: está en todas las partidas." : "")
                : MatchSetup.Chosen.Count > 1 ? $"Si bajas en solitario, solo sale {MatchSetup.NameOf(MatchSetup.Chosen[0])}."
                : MatchSetup.IsNightmare ? "Salen todas juntas, una tras otra, en pocos segundos."
                : "Señala una foto para leer su descripción.";
            CaseFile.Paragraph(r, text, 17f, refused ? Pencil : CaseFile.Ink, k, HudSkin.Weight.Regular);
        }
    }
}
