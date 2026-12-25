using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Crear partida: a la izquierda, puerto y dificultad; a la derecha, el expediente de las criaturas: foto, nombre, descripción e historia
    /// (<see cref="CreatureStories"/>), nunca lo que hacen. Las que van a salir llevan una marca de lápiz rojo. Mismo papel que la sala previa (<see cref="LobbyHud"/>);
    /// las reglas (D-06, D-14) están en <see cref="MatchSetup"/>. Fotos de Tools/generate-creature-photos.py.
    /// </summary>
    public static class HostSetupHud
    {
        public enum Command { None, Start, Back }

        /// <summary>Colocación en pantalla, separada del dibujo para poder probarla.</summary>
        public readonly struct Layout
        {
            /// <summary>Tres por fila; en el bosque son siete y van de cuatro en cuatro.</summary>
            public readonly int Columns;
            private const int Rows = 2;
            /// <summary>Alto de la foto entre su ancho.</summary>
            private const float Tall = 1.1f;
            public readonly Rect Title, Help, PortLabel, PortField, MapLabel, Map, LevelLabel, Level, About, Main, Back, Status, Sheet, Heading, Random, Grid, Detail;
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
                PortLabel = new Rect(left, Help.yMax + 10f * scale, column, 24f * ts);
                PortField = new Rect(left, PortLabel.yMax, Mathf.Min(column, 200f * ts), 38f * ts);
                MapLabel = new Rect(left, PortField.yMax + 14f * scale, column, 24f * ts);
                Map = new Rect(left - 8f * scale, MapLabel.yMax, column, 44f * ts);
                LevelLabel = new Rect(left, Map.yMax + 8f * scale, column, 24f * ts);
                Level = new Rect(left - 8f * scale, LevelLabel.yMax, column, 44f * ts);
                About = new Rect(left, Level.yMax + 2f * scale, column, 48f * ts);
                Main = new Rect(left - 8f * scale, About.yMax + 18f * scale, column, 52f * ts);
                Back = new Rect(Main.x, Main.yMax + 2f * scale, column, 44f * ts);
                Status = new Rect(left, Back.yMax + 8f * scale, column, 44f * ts);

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
        /// <summary>Las criaturas del mapa elegido.</summary>
        private static int Count => MatchSetup.CountIn(MatchSetup.Map);
        private static readonly Color Pencil = new(0.56f, 0.05f, 0.04f, 1f);
        private static readonly Texture2D[] photos = new Texture2D[MatchSetup.Creatures.Length];
        private static readonly float[] marks = new float[MatchSetup.Creatures.Length], glow = new float[MatchSetup.Creatures.Length];
        private static Texture2D mark;
        private static float opened, refusedAt = -10f;
        private static int shown = -1;
        private static int reading = -1; // historia abierta, o -1
        private static float readingSince;
        private static bool onMap; // la línea de ayuda habla del mapa o de la dificultad, lo último que se haya mirado

        /// <summary>Con una historia abierta, Cancelar vuelve a las fichas y no al menú.</summary>
        public static int Reading { get => reading; set => reading = value; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            System.Array.Clear(photos, 0, photos.Length);
            mark = null;
        }

        public static void Begin()
        {
            opened = Time.unscaledTime;
            refusedAt = -10f;
            shown = reading = -1;
            System.Array.Clear(glow, 0, glow.Length);
            for (int i = 0; i < marks.Length; i++) marks[i] = On(i) ? 1f : 0f;
            HudSkin.ResetFocus(0);
        }

        private static bool On(int i) => MatchSetup.IsNightmare || MatchSetup.IsChosen(MatchSetup.Creatures[i].Id);

        /// <summary>Qué va a salir, dicho en una línea.</summary>
        internal static string Summary()
        {
            if (MatchSetup.IsNightmare) return Count > 6 ? "Han despertado las siete" : "Han despertado las seis";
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

        private static void MapRow(in Layout at, AudioSource sound, float k)
        {
            var now = MatchSetup.Map;
            HudSkin.Shadowed(at.MapLabel, "Mapa", HudSkin.Label(15f, Tint(HudSkin.Accent, k), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            bool next = HudSkin.MenuItem(at.Map, $"<  {MatchMaps.NameOf(now)}  >", false, true, 24f);
            if (HudSkin.LastItemFocused) onMap = true;
            int step = next ? 1 : HudSkin.LastItemFocused ? HudSkin.MenuHorizontal : 0;
            if (step == 0) return;
            MatchSetup.Map = (MatchMap)(((int)now + step + MatchMaps.Count) % MatchMaps.Count);
            if (sound != null) sound.PlayOneShot(ProceduralSounds.Click, 0.4f);
        }

        private static void DifficultyRow(in Layout at, AudioSource sound, float k)
        {
            var now = MatchSetup.Difficulty;
            HudSkin.Shadowed(at.LevelLabel, "Dificultad", HudSkin.Label(15f, Tint(HudSkin.Accent, k), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            bool next = HudSkin.MenuItem(at.Level, $"<  {MatchSetup.NameOf(now)}  >", false, true, 24f);
            if (HudSkin.LastItemFocused) onMap = false;
            int step = next ? 1 : HudSkin.LastItemFocused ? HudSkin.MenuHorizontal : 0; // izquierda baja y derecha sube
            if (step != 0)
            {
                MatchSetup.SetDifficulty((MatchDifficulty)(((int)now + step + MatchSetup.DifficultyCount) % MatchSetup.DifficultyCount));
                if (sound != null) sound.PlayOneShot(ProceduralSounds.Click, 0.4f);
            }
            HudSkin.Shadowed(at.About, onMap ? MatchMaps.About(MatchSetup.Map) : About(now), HudSkin.Label(14f, Tint(HudSkin.TextDim, k), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));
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
            var (id, name) = MatchSetup.Creatures[i];
            var r = at.PhotoAt(i);
            bool on = On(i), banned = MatchSetup.WhyNot(id) != null;
            var hit = new Rect(r.x, r.y, r.width, r.height + at.NameHeight);
            bool clicked = HudSkin.MenuTile(hit, !MatchSetup.IsNightmare, out bool lit);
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
            bool passed = !on && !MatchSetup.IsRandom; // ya se ha elegido, y no es esta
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
            var (id, name) = MatchSetup.Creatures[reading];
            var story = CreatureStories.Of(reading);
            CaseFile.Title(at.Title, name.Replace(' ', '\n').ToUpperInvariant(), HudSkin.Text, k);
            HudSkin.Shadowed(at.Help, "Izquierda y derecha pasan de una ficha a otra.",
                HudSkin.Label(16f, Tint(HudSkin.Text, 0.82f * k), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));

            int step = HudSkin.MenuHorizontal;
            bool chosen = MatchSetup.IsChosen(id), close = false, free = !MatchSetup.IsNightmare && MatchSetup.WhyNot(id) == null;
            string choose = MatchSetup.IsNightmare ? "Ya ha despertado" : chosen ? "Quitar la marca" : free ? $"Elegir a {name}" : "No puede ir con la elegida";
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

        private static Texture2D PhotoOf(int i) => photos[i] != null ? photos[i] : photos[i] = Resources.Load<Texture2D>("UI/Expediente/criatura_" + MatchSetup.Creatures[i].Id);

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
            string text = refused || shown >= 0 && MatchSetup.WhyNot(MatchSetup.Creatures[shown].Id) != null ? "The Dweller y The Crawler no pueden ir juntos."
                : shown >= 0 ? CreatureStories.Of(shown).Looks
                : MatchSetup.Chosen.Count > 1 ? $"Si bajas en solitario, solo sale {MatchSetup.NameOf(MatchSetup.Chosen[0])}."
                : MatchSetup.IsNightmare ? "Salen todas juntas, una tras otra, en pocos segundos."
                : "Señala una foto para leer su descripción.";
            CaseFile.Paragraph(r, text, 17f, refused ? Pencil : CaseFile.Ink, k, HudSkin.Weight.Regular);
        }
    }
}
