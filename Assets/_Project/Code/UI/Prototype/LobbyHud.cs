using SomethingWaits.Players;
using SomethingWaits.Roles;
using SomethingWaits.Voice;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Sala previa: las seis fichas sobre la mesa. Cada jugador coge una, las cogidas llevan el nombre de quien la tiene
    /// y no se pueden repetir (lo comprueba el host). Pulsar una ficha la elige y pone LISTO; hasta soltarla, pulsándola otra vez, no se puede coger otra. «Leer historia» abre la ficha entera: quién es y qué sabe hacer.
    /// Con el equipo listo, el host da la orden de bajar.
    /// </summary>
    public static class LobbyHud
    {
        public enum Command { None, Start, Leave }

        /// <summary>Colocación en pantalla, separada del dibujo para poder probarla.</summary>
        public readonly struct Layout
        {
            public const int Columns = 4, Rows = 2;
            public readonly Rect Title, Help, Tape, Copy, Players, NameLabel, NameField, Status, Main, Leave, Sheet, Heading, Grid;
            public readonly Vector2 Photo, Cell;
            /// <summary>Alto de los dos letreros de cada ficha juntos: el jugador, encima de la foto; el personaje, debajo.</summary>
            public readonly float NameHeight;
            /// <summary>Alto del oficio, en su propio renglón bajo el nombre: en uno solo, los de fichas vecinas se juntaban (usuario, 2026-12-24).</summary>
            public readonly float JobHeight;
            /// <summary>Alto de «Leer historia», bajo el nombre del personaje.</summary>
            public readonly float StoryHeight;
            private readonly float lift, readFrom;

            /// <param name="room">Con sala: el casete con su código ocupa el sitio de la explicación.</param>
            public Layout(float w, float h, float scale, float textScale, bool room = false)
            {
                float ts = scale * textScale;
                Sheet = CaseFile.SheetRect(w, h);
                float left = w * 0.068f, column = Sheet.x - left - w * 0.025f;
                Title = new Rect(left, h * 0.16f, column, 150f * scale);
                Help = new Rect(left, Title.yMax + 32f * scale, column, 96f * ts);
                readFrom = Help.yMax + 6f * scale;
                Tape = Copy = Players = default;
                float under = readFrom;
                if (room)
                {
                    // El casete se queda con el alto que sobre: con la letra grande encoge él, no el texto.
                    float below = (12f + 6f + 14f + 14f + 4f + 62f) * scale + (46f + 24f + 38f + 28f + 54f + 46f) * ts, from = Title.yMax + 26f * scale;
                    float tall = Mathf.Clamp(h - below - from, 90f * scale, column * CassetteHud.Aspect), wide = tall / CassetteHud.Aspect;
                    Tape = new Rect(left, Mathf.Round(from), Mathf.Round(wide), Mathf.Round(tall));
                    Copy = new Rect(left - 8f * scale, Tape.yMax + 12f * scale, column * 0.56f, 46f * ts);
                    Players = new Rect(Copy.xMax, Copy.y, Mathf.Min(left + column, Mathf.Max(Tape.xMax, Copy.xMax + 190f * ts)) - Copy.xMax, Copy.height); // junto a la cinta también en pantallas anchas
                    under = Copy.yMax + 6f * scale;
                }
                NameLabel = new Rect(left, under, column, 24f * ts);
                NameField = new Rect(left, NameLabel.yMax, Mathf.Min(column, 330f * ts), 38f * ts);
                Status = new Rect(left, NameField.yMax + 14f * scale, column, 28f * ts);
                Main = new Rect(left - 8f * scale, Status.yMax + 14f * scale, column, 54f * ts);
                Leave = new Rect(Main.x, Main.yMax + 4f * scale, column, 46f * ts);

                float padX = Sheet.width * 0.078f, inner = Sheet.width - padX * 2f;
                Heading = new Rect(Sheet.x + padX, Sheet.y + Sheet.height * 0.066f, inner, 44f * ts);
                float top = Heading.yMax + 14f * scale, bottom = Sheet.yMax - Sheet.height * 0.055f;
                Grid = new Rect(Sheet.x + padX, top, inner, bottom - top);
                Cell = new Vector2(inner / Columns, Grid.height / Rows);
                NameHeight = 46f * ts;
                JobHeight = 18f * ts;
                StoryHeight = 20f * ts;
                float ph = Mathf.Min((Cell.y - NameHeight - JobHeight - StoryHeight - 22f * scale) / 1.07f, Cell.x * 0.86f * 1.25f);
                Photo = new Vector2(ph / 1.25f, ph);
                lift = NameHeight * 0.5f + Photo.x * 0.035f + 7f * scale;
            }

            /// <summary>Borde izquierdo de la casilla. La última fila, si no está llena, va centrada.</summary>
            public float CellX(int i)
            {
                int inRow = Mathf.Min(Columns, PlayerAppearance.Count - i / Columns * Columns);
                return Grid.x + (i % Columns + (inRow > 0 ? (Columns - inRow) * 0.5f : 0f)) * Cell.x;
            }

            public Rect PhotoAt(int i) => new Rect(
                Mathf.Round(CellX(i) + (Cell.x - Photo.x) * 0.5f), Mathf.Round(Grid.y + i / Columns * Cell.y + lift), Mathf.Round(Photo.x), Mathf.Round(Photo.y));

            /// <summary>«Leer historia», debajo del nombre del personaje.</summary>
            public Rect StoryAt(int i)
            {
                var r = PhotoAt(i);
                return new Rect(r.x, Mathf.Round(r.yMax + Photo.x * 0.035f + 2f + NameHeight * 0.5f + JobHeight), r.width, StoryHeight);
            }

            /// <summary>Con una historia abierta: elegir, pasar de ficha y volver, en la columna izquierda.</summary>
            public Rect ReadingItem(int i) => new Rect(Main.x, readFrom + i * (Main.height * 0.96f), Main.width, Main.height * 0.92f);

            /// <summary>El nombre del jugador, justo encima de su foto.</summary>
            public Rect OwnerAt(int i) => new Rect(CellX(i), Mathf.Round(Grid.y + i / Columns * Cell.y), Cell.x, NameHeight * 0.5f);
        }

        private const string NameControl = "sala_nombre";
        private static string typedName = string.Empty, sentName = string.Empty, myTag, tagFor;
        private static float typedAt;
        private const int Items = PlayerAppearance.Count + 3; // fotos, bajar, salir y el nombre
        private static readonly PlayerAppearance[] owners = new PlayerAppearance[PlayerAppearance.Count];
        private static readonly float[] stampAge = new float[PlayerAppearance.Count];
        private static readonly float[] glow = new float[PlayerAppearance.Count];
        private static readonly string[] names = new string[PlayerAppearance.Count], jobs = new string[PlayerAppearance.Count];
        private static float opened, copiedAt = -10f;
        private static int reading = -1; // historia abierta, o -1
        private static float readingSince;
        private static bool typing;
        private static int aim, lastFocus = -1, lastHover = -1; // ficha a la que se acaba de pasar y dónde estaban el foco y el ratón
        private static float aimedAt = -1f; // cuándo, o -1 si ya no hay nada pendiente
        private static bool aimSent;
        private static int cancelUsed = -1; // fotograma en que «volver» ya cerró otra cosa: no suelta además el personaje
        private const int ReadingItems = 4;
        private static int statusReady = -1, statusTotal = -1;
        private static string statusText = string.Empty;

        /// <summary>Al abrirse: el foco del mando empieza en las fotos y nada está sellado.</summary>
        public static void Begin()
        {
            opened = Time.unscaledTime;
            reading = lastFocus = lastHover = -1;
            aimedAt = -1f;
            spelling = false;
            typedName = sentName = PlayerIdentity.ChosenName;
            myTag = tagFor = null;
            System.Array.Clear(stampAge, 0, stampAge.Length);
            System.Array.Clear(glow, 0, glow.Length);
            HudSkin.ResetFocus((int)PlayerAppearance.Chosen);
        }

        public static string StatusFor(int ready, int total) => total <= 1
            ? "Estás a solas ahí abajo."
            : ready >= total ? "Todo el equipo está listo." : $"{ready} de {total} listos.";

        /// <param name="code">Código de la sala, o null si se juega sin ella.</param>
        public static Command Draw(bool isHost, AudioSource sound, string code = null)
        {
            float w = Screen.width, h = Screen.height;
            var at = new Layout(w, h, HudSkin.Scale, HudSkin.TextScale, code != null);
            float k = Mathf.Clamp01((Time.unscaledTime - opened) / 0.5f);
            bool repaint = Event.current.type == EventType.Repaint;

            PlayerAppearance mine = null;
            int ready = 0, total = 0;
            bool othersReady = true;
            System.Array.Clear(owners, 0, owners.Length);
            foreach (var p in PlayerAppearance.All)
            {
                total++;
                if (p.IsOwner) mine = p;
                if (p.Ready) ready++;
                else if (!p.IsOwner) othersReady = false;
                owners[(int)p.Look] = p;
            }

            HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.010f, 0.012f, 0.014f, 1f));
            CaseFile.DrawSheet(at.Sheet, CaseFile.Clean, k);
            if (reading >= 0)
            {
                DrawStory(at, mine, sound, k);
                return Command.None;
            }
            CaseFile.Write(at.Heading, $"Orden de entrada · {MatchMaps.Installation}", 27f, CaseFile.Ink, k, TextAnchor.UpperLeft, HudSkin.Weight.Display);

            if (!spelling) NameField(at, mine, k);
            else Spell(at, mine, sound, k);
            if (mine != null && repaint)
            {
                string shown = PlayerName(mine);
                if (shown != tagFor) { tagFor = shown; myTag = $"{shown} (tú)"; }
            }
            HudSkin.MenuGrid(0, PlayerAppearance.Count, Layout.Columns);
            HudSkin.BeginMenu(code != null ? Items + 1 : Items);
            VoiceChat.Typing = typing || spelling;
            bool still = AccessibilityPreferences.ReduceCameraMotion;
            bool amReady = mine != null && mine.Ready, blockedTile = false;
            // Listo: las fotos son una sola, la mía. Las demás ocupan su mismo sitio para el foco, así que el marco no se va a otra.
            int held = amReady ? (int)mine.Look : -1;
            if (amReady && HudSkin.FocusIndex < PlayerAppearance.Count) HudSkin.FocusOn(held);
            if (repaint && mine != null) Follow(at, mine, amReady);
            int shownAt = mine == null ? -1 : aimedAt >= 0f ? aim : (int)mine.Look, pointed = HudSkin.FocusIndex;
            // Un solo marco: donde está mi nombre, salvo al pasar por la ficha de otro.
            int framed = !amReady && pointed < PlayerAppearance.Count && owners[pointed] != null && owners[pointed] != mine ? pointed : shownAt;
            for (int i = 0; i < PlayerAppearance.Count; i++)
            {
                var look = (PlayerLook)i;
                var owner = owners[i];
                bool isMine = owner != null && owner == mine, free = owner == null;
                var r = at.PhotoAt(i);
                var hit = new Rect(r.x, at.OwnerAt(i).y, r.width, r.yMax + at.NameHeight * 0.5f + at.JobHeight - at.OwnerAt(i).y);
                bool clicked = HudSkin.MenuTile(hit, isMine || (free && !amReady), out bool lit, amReady ? at.PhotoAt(held) : hit);
                if (clicked && mine != null)
                {
                    if (sound != null) sound.PlayOneShot(ProceduralSounds.Click, 0.5f);
                    if (isMine && amReady) mine.RequestReady(false);
                    else mine.RequestPick(look);
                }
                if (amReady && free && HudSkin.Hovers(hit)) blockedTile = true;
                if (lit && !typing && ControlInput.MenuPressed("Battery")) { Read(i, sound); return Command.None; }
                if (StoryLink(at.StoryAt(i), k)) { Read(i, sound); return Command.None; }
                if (!repaint) continue;
                bool here = i == shownAt; // mi nombre va con el marco, sin esperar al host
                free |= isMine;
                lit = i == framed;

                glow[i] = Mathf.MoveTowards(glow[i], lit ? 1f : 0f, Time.unscaledDeltaTime * 7f);
                if (glow[i] > 0f)
                    HudSkin.GlowRect(new Rect(r.x - r.width * 0.3f, r.y - r.height * 0.22f, r.width * 1.6f, r.height * 1.44f), new Color(1f, 0.80f, 0.42f, 0.55f * glow[i] * k));
                float light = here ? 1f : !free ? 0.5f : amReady ? 0.55f : Mathf.Lerp(0.74f, 1f, glow[i]);
                float edge = CaseFile.DrawPhoto(r, look, light, k);
                if (lit) CaseFile.Frame(r, edge, k);

                // Nombre y oficio, uno debajo del otro y con aire a los lados: dos fichas seguidas nunca se leen como una.
                float row = at.NameHeight * 0.5f, side = HudSkin.S(16f), x = at.CellX(i) + side, wide = at.Cell.x - side * 2f, y = r.yMax + edge + HudSkin.S(2f);
                names[i] ??= PlayerAppearance.PersonOf(look);
                jobs[i] ??= PlayerAppearance.NameOf(look);
                CaseFile.Write(new Rect(x, y, wide, row), names[i], 18f, free ? CaseFile.Ink : CaseFile.InkSoft, k, TextAnchor.MiddleCenter, HudSkin.Weight.Display);
                CaseFile.Write(new Rect(x, y + row, wide, at.JobHeight), jobs[i], 13.5f, CaseFile.InkSoft, k, TextAnchor.UpperCenter, HudSkin.Weight.Medium);
                if ((here || !free) && owner != null) VoiceHud.Beside(new Rect(x, at.OwnerAt(i).y, wide, at.OwnerAt(i).height), here ? myTag : PlayerName(owner), owner, k);
                if (here || !free)
                    CaseFile.Write(new Rect(x, at.OwnerAt(i).y, wide, at.OwnerAt(i).height), here ? myTag : PlayerName(owner), 18f, CaseFile.InkBlue, k, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold);

                bool stamped = owner != null && owner.Ready;
                float before = stampAge[i];
                stampAge[i] = stamped ? Mathf.MoveTowards(before, 1f, Time.unscaledDeltaTime / 0.13f) : 0f;
                if (stamped && before < 1f && stampAge[i] >= 1f) CaseFile.Thud(sound, 0.45f);
                CaseFile.DrawStamp(r, i, CaseFile.Ready, stampAge[i], still, 0.86f);
            }

            CaseFile.Title(at.Title, MatchMaps.InForest ? "¿QUIÉN\nENTRA?" : "¿QUIÉN\nBAJA?", HudSkin.Text, k);
            if (code != null) Room(at, code, total, sound, k);
            else HudSkin.Shadowed(at.Help, "Ponte nombre y elige una ficha. Para cambiar, pulsa otra vez la tuya. No se pueden repetir.",
                HudSkin.Label(17f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.82f * k), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));
            if (ready != statusReady || total != statusTotal) statusText = StatusFor(statusReady = ready, statusTotal = total);
            HudSkin.Shadowed(at.Status, blockedTile ? "Suelta tu ficha para cambiar." : statusText, HudSkin.Label(17f, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, k), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));

            VoiceHud.LobbyHint(at.Status, k);

            var command = Command.None;
            string main = isHost ? othersReady ? MatchMaps.InForest ? "Entrar en el bosque" : "Bajar al laboratorio" : MatchMaps.InForest ? "Entrar sin esperar" : "Bajar sin esperar" : amReady ? "Todavía no" : "Estoy listo";
            if (HudSkin.MenuItem(at.Main, main, false, mine != null))
            {
                if (isHost) command = Command.Start;
                else mine.RequestReady(!amReady);
            }
            if (HudSkin.MenuItem(at.Leave, "Salir de la partida", false, true, 21f)) command = Command.Leave;
            // El nombre también se elige y se escribe con el mando: el ratón y el teclado usan el campo de siempre.
            if (HudSkin.MenuTile(default, mine != null, out bool naming, at.NameField) && !spelling)
            {
                if (ControlInput.IsGamepad) StartSpelling();
                else GUI.FocusControl(NameControl);
            }
            if (naming && !spelling && !typing) HudSkin.Border(new Rect(at.NameField.x - HudSkin.S(8f), at.NameField.y - HudSkin.S(3f), at.NameField.width + HudSkin.S(16f), at.NameField.height + HudSkin.S(6f)), Mathf.Max(1f, HudSkin.S(1.5f)), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.65f * k));
            if (spelling)
            {
                float at0 = at.Title.x, line = h - HudSkin.S(38f), icon = HudSkin.S(32f);
                at0 += InputPromptIcons.DrawHint(at0, line, icon, "Navigate", "Cambiar letra", HudSkin.Text, HudSkin.TextDim, 15f) + HudSkin.S(20f);
                at0 += InputPromptIcons.DrawHint(at0, line, icon, "Battery", "Borrar", HudSkin.Text, HudSkin.TextDim, 15f) + HudSkin.S(20f);
                InputPromptIcons.DrawHint(at0, line, icon, "Submit", "Listo", HudSkin.Text, HudSkin.TextDim, 15f);
                return Command.None;
            }
            // Volver suelta el personaje elegido. Sin elegir no saca de la partida de golpe: lleva el foco a «Salir de la partida».
            if (repaint && !typing && ControlInput.CancelPressed && Time.frameCount != cancelUsed)
            {
                if (amReady)
                {
                    mine.RequestReady(false);
                    HudSkin.FocusOn((int)mine.Look);
                    if (sound != null) sound.PlayOneShot(ProceduralSounds.Paper, 0.6f);
                }
                else HudSkin.ResetFocus(HudSkin.ItemCount - 2);
            }
            float hint = InputPromptIcons.DrawHint(at.Title.x, h - HudSkin.S(38f), HudSkin.S(32f), "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
            hint += HudSkin.S(26f) + InputPromptIcons.DrawHint(at.Title.x + hint + HudSkin.S(26f), h - HudSkin.S(38f), HudSkin.S(32f), "Battery", "Leer historia", HudSkin.Text, HudSkin.TextDim, 15f);
            if (amReady) InputPromptIcons.DrawHint(at.Title.x + hint + HudSkin.S(26f), h - HudSkin.S(38f), HudSkin.S(32f), "Cancel", "Soltar", HudSkin.Text, HudSkin.TextDim, 15f);
            return command;
        }

        /// <summary>
        /// Pasar a una ficha libre, con el ratón o con el mando, ya es llevarla: el nombre y el marco se van con ella y la de antes queda limpia.
        /// Al host se le pide al pararse un momento, no por cada foto que se cruza. Con LISTO no se mueve nada.
        /// </summary>
        private static void Follow(in Layout at, PlayerAppearance mine, bool amReady)
        {
            float now = Time.unscaledTime;
            int over = -1;
            for (int i = 0; i < PlayerAppearance.Count && over < 0; i++) if (HudSkin.Hovers(at.PhotoAt(i))) over = i;
            if (over != lastHover)
            {
                lastHover = over;
                if (over >= 0 && !amReady) HudSkin.FocusOn(over);
            }
            int focus = HudSkin.FocusIndex;
            bool onPhoto = focus < PlayerAppearance.Count, moved = focus != lastFocus && lastFocus >= 0;
            lastFocus = focus;
            if (amReady) { aimedAt = -1f; return; }
            if (moved && onPhoto && (owners[focus] == null || owners[focus] == mine)) (aim, aimedAt, aimSent) = (focus, now, false);
            if (aimedAt >= 0f)
            {
                var owner = owners[aim];
                float waited = now - aimedAt;
                if (owner != null && (owner != mine || waited > 0.5f) || waited > 2f) aimedAt = -1f; // ya es mía, se adelantó otro o no hay respuesta
                else if (owner == null && !aimSent && waited > 0.12f)
                {
                    aimSent = true;
                    mine.RequestLook((PlayerLook)aim);
                }
            }
            else if (onPhoto && owners[focus] == null) HudSkin.FocusOn(lastFocus = (int)mine.Look);
        }

        /// <summary>El casete con el código, copiarlo y cuántos hay.</summary>
        private static void Room(in Layout at, string code, int players, AudioSource sound, float k)
        {
            CassetteHud.Draw(at.Tape, i => code[i], false, -1, 1f, k);
            bool copied = Time.unscaledTime - copiedAt < 1.8f;
            if (HudSkin.MenuItem(at.Copy, copied ? "Copiado" : "Copiar código", copied, true, 23f))
            {
                GUIUtility.systemCopyBuffer = code;
                copiedAt = Time.unscaledTime;
                if (sound != null) sound.PlayOneShot(ProceduralSounds.Paper, 0.6f);
            }
            HudSkin.Shadowed(at.Players, $"{players} de {Net.ConnectionRules.MaxPlayers}" + (HudSkin.TextScale > 1.2f ? "" : " jugadores"),
                HudSkin.Label(17f, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, k), TextAnchor.MiddleRight, HudSkin.Weight.SemiBold));
        }

        // ---------------- Leer historia ----------------

        /// <summary>Solo para pruebas y capturas.</summary>
        public static int Reading { get => reading; set => reading = value; }

        private static void Read(int look, AudioSource sound)
        {
            reading = look;
            readingSince = Time.unscaledTime;
            HudSkin.ResetFocus(0);
            if (sound != null) sound.PlayOneShot(ProceduralSounds.Paper, 0.7f);
        }

        /// <summary>Enlace a tinta con su subrayado, pequeño, bajo cada foto.</summary>
        internal static bool StoryLink(Rect r, float k)
        {
            bool over = HudSkin.Hovers(r);
            var ink = over ? CaseFile.InkBlue : CaseFile.InkSoft;
            CaseFile.Write(r, "Leer historia", 14.5f, ink, k, TextAnchor.MiddleCenter, HudSkin.Weight.Medium);
            if (Event.current.type == EventType.Repaint)
            {
                float wide = Mathf.Min(r.width, HudSkin.MeasureWidth("Leer historia", HudSkin.Label(14.5f, ink, TextAnchor.MiddleCenter, HudSkin.Weight.Medium)));
                HudSkin.Rect(new Rect(Mathf.Round(r.center.x - wide * 0.5f), Mathf.Round(r.yMax - HudSkin.S(1f)), wide, over ? 2f : 1f), new Color(ink.r, ink.g, ink.b, (over ? 0.9f : 0.5f) * k));
            }
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>Pasar de ficha: izquierda y derecha, o los botones de arriba del mando.</summary>
        internal static int PageStep()
        {
            if (HudSkin.MenuHorizontal != 0) return HudSkin.MenuHorizontal;
            if (Event.current.type != EventType.Repaint) return 0;
            return ControlInput.MenuPressed("Next") ? 1 : ControlInput.MenuPressed("Previous") ? -1 : 0;
        }

        /// <summary>La ficha entera: foto, edad, vida y lo que aporta al equipo.</summary>
        private static void DrawStory(in Layout at, PlayerAppearance mine, AudioSource sound, float k)
        {
            HudSkin.BeginMenu(ReadingItems, pages: true);
            var look = (PlayerLook)reading;
            var story = CharacterStories.Of(look);
            var owner = owners[reading];
            float show = k * Mathf.Clamp01((Time.unscaledTime - readingSince) / 0.18f);

            CaseFile.Title(at.Title, $"{story.Name}\n{story.Surname}".ToUpperInvariant(), HudSkin.Text, k);
            HudSkin.Shadowed(at.Help, "Izquierda y derecha pasan de una ficha a otra.",
                HudSkin.Label(17f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.82f * k), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));

            int step = PageStep();
            bool isMine = mine != null && owner == mine, locked = mine != null && mine.Ready, free = isMine || (owner == null && mine != null && !locked), close = false;
            string choose = isMine && locked ? $"Soltar a {story.Name}" : free ? $"Elegir a {story.Name}" : owner != null ? "Ya tiene dueño" : "Suelta antes el tuyo";
            if (HudSkin.MenuItem(at.ReadingItem(0), choose, false, free))
            {
                if (isMine && locked) mine.RequestReady(false);
                else mine.RequestPick(look);
                if (sound != null) sound.PlayOneShot(ProceduralSounds.Click, 0.5f);
                close = true;
            }
            if (HudSkin.MenuItem(at.ReadingItem(1), "Ficha siguiente", false, true, 21f)) step = 1;
            if (HudSkin.MenuItem(at.ReadingItem(2), "Ficha anterior", false, true, 21f)) step = -1;
            if (HudSkin.MenuItem(at.ReadingItem(3), "Volver a las fichas", false, true, 21f) || ControlInput.CancelPressed) close = true;
            float hint = InputPromptIcons.DrawHint(at.Title.x, Screen.height - HudSkin.S(38f), HudSkin.S(32f), "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
            InputPromptIcons.DrawHint(at.Title.x + hint + HudSkin.S(26f), Screen.height - HudSkin.S(38f), HudSkin.S(32f), "Cancel", "Volver", HudSkin.Text, HudSkin.TextDim, 15f);

            StorySheet(at, look, story, mine != null && mine.TryGetComponent(out PlayerRole role) ? role.Settings : null, show);

            if (close)
            {
                cancelUsed = Time.frameCount;
                HudSkin.ResetFocus(reading);
                lastFocus = -1; // leer una ficha no es elegirla
                reading = -1;
            }
            else if (step != 0)
            {
                int focus = HudSkin.FocusIndex;
                Read((int)PlayerAppearance.Next(look, step), sound);
                HudSkin.ResetFocus(focus);
            }
        }

        private static void StorySheet(in Layout at, PlayerLook look, in CharacterStories.Story story, RoleSettings roles, float k)
        {
            float gap = HudSkin.S(24f), x = at.Grid.x, w = at.Grid.width, bottom = at.Grid.yMax;
            CaseFile.Write(at.Heading, $"{story.Name} {story.Surname}", 31f, CaseFile.Ink, k, TextAnchor.UpperLeft, HudSkin.Weight.Display);
            var facts = new Rect(x, at.Heading.yMax - HudSkin.TS(4f), w, HudSkin.TS(26f));
            CaseFile.Write(facts, $"{story.Age} años. {story.Job}.", 17f, CaseFile.InkBlue, k, TextAnchor.UpperLeft, HudSkin.Weight.SemiBold);

            float top = facts.yMax + HudSkin.S(16f), roleHeight = roles != null ? (bottom - top) * 0.40f : 0f;
            float textHeight = bottom - top - roleHeight - gap;
            float photoH = Mathf.Min(textHeight - HudSkin.S(8f), w * 0.30f * 1.25f), photoW = photoH / 1.25f;
            float edge = photoW * 0.035f;
            if (Event.current.type == EventType.Repaint) CaseFile.DrawPhoto(new Rect(x + edge, top + edge, photoW, photoH), look, 1f, k);
            float textX = x + photoW + edge * 2f + gap;
            CaseFile.Paragraph(new Rect(textX, top, x + w - textX, textHeight), story.Text, 21f, CaseFile.Ink, k, HudSkin.Weight.Regular);
            if (roles == null) return;

            float y = bottom - roleHeight;
            HudSkin.Rect(new Rect(x, y - gap * 0.4f, w, Mathf.Max(1f, HudSkin.S(1.5f))), new Color(CaseFile.InkSoft.r, CaseFile.InkSoft.g, CaseFile.InkSoft.b, 0.55f * k));
            // Los tres textos con el mismo tamaño: el mayor con el que caben.
            var parts = new[] { ("Habilidad", $"{RoleText.Ability(look)}. {RoleText.Active(look, roles)}"), ("Ventaja", RoleText.Passive(look, roles)), ("Límite", RoleText.Limit(look, roles)) };
            float size = 19f, label, row;
            do
            {
                label = HudSkin.MeasureWidth("Habilidad", HudSkin.Label(size, CaseFile.InkBlue, TextAnchor.UpperLeft, HudSkin.Weight.SemiBold)) + HudSkin.S(18f);
                row = HudSkin.S(9f);
                float total = -row;
                foreach (var (_, text) in parts) total += row + HudSkin.MeasureHeight(text, HudSkin.Label(size, CaseFile.Ink, TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true), w - label);
                if (total <= bottom - y || size <= 9f) break;
                size -= 0.5f;
            } while (true);
            foreach (var (name, text) in parts)
            {
                CaseFile.Paragraph(new Rect(x, y, label, bottom - y), name, size, CaseFile.InkBlue, k, HudSkin.Weight.SemiBold);
                y += row + CaseFile.Paragraph(new Rect(x + label, y, w - label, 9999f), text, size, CaseFile.Ink, k, HudSkin.Weight.Regular);
            }
        }

        // ---------------- Escribir el nombre con el mando ----------------

        private static bool spelling;
        private static readonly NameEntry spelled = new();
        private static float turnAgain, moveAgain;
        private static int turnWas, moveWas, spellFrom;

        private static void StartSpelling()
        {
            spelling = true;
            turnWas = moveWas = 0;
            spellFrom = Time.frameCount;
            spelled.Begin(typedName, PlayerIdentity.MaxName);
            HudSkin.HoldMenu();
        }

        /// <summary>Arriba y abajo cambian la letra; izquierda y derecha se mueven; al salir por la derecha, letra nueva.</summary>
        private static void Spell(in Layout at, PlayerAppearance mine, AudioSource sound, float k)
        {
            HudSkin.HoldMenu();
            if (Event.current.type == EventType.Repaint && Time.frameCount != spellFrom) // la pulsación que lo ha abierto no cuenta
            {
                var stick = ControlInput.Navigate;
                int turn = stick.y > 0.55f ? 1 : stick.y < -0.55f ? -1 : 0, move = turn != 0 ? 0 : stick.x > 0.55f ? 1 : stick.x < -0.55f ? -1 : 0;
                if (JoinRoomHud.Again(turn, ref turnWas, ref turnAgain, 0.09f)) { spelled.Turn(turn); if (sound != null) sound.PlayOneShot(ProceduralSounds.Click, 0.25f); }
                if (JoinRoomHud.Again(move, ref moveWas, ref moveAgain, 0.16f)) spelled.Move(move);
                if (ControlInput.MenuPressed("Battery")) { spelled.Erase(); if (sound != null) sound.PlayOneShot(ProceduralSounds.Paper, 0.35f); }
                bool drop = ControlInput.CancelPressed || !ControlInput.IsGamepad;
                if (drop || ControlInput.SubmitPressed)
                {
                    spelling = false;
                    cancelUsed = Time.frameCount;
                    if (!drop) { typedName = spelled.Text; typedAt = 0f; }
                }
            }
            HudSkin.Shadowed(at.NameLabel, "Tu nombre", HudSkin.Label(15f, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, k), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            string text = spelled.Raw;
            float step = at.NameField.width / PlayerIdentity.MaxName;
            for (int i = 0; i < text.Length; i++)
            {
                bool here = i == spelled.At;
                var box = new Rect(at.NameField.x + step * i, at.NameField.y, step, at.NameField.height);
                HudSkin.Shadowed(box, text[i] == ' ' ? "·" : text[i].ToString(), HudSkin.Label(here ? 24f : 19f, here ? HudSkin.Accent : HudSkin.Text, TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
                if (here) HudSkin.Rect(new Rect(box.x + 1f, box.yMax, box.width - 2f, Mathf.Max(2f, HudSkin.S(2f))), HudSkin.Accent);
            }
        }

        /// <summary>«Tu nombre»: se escribe aquí y los demás lo ven sobre tu ficha al momento.</summary>
        private static void NameField(in Layout at, PlayerAppearance mine, float k)
        {
            var e = Event.current;
            typing = GUI.GetNameOfFocusedControl() == NameControl;
            bool done = typing && (e.type == EventType.KeyDown && e.keyCode is KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Escape or KeyCode.Tab
                || e.type == EventType.MouseDown && !at.NameField.Contains(e.mousePosition));
            if (done)
            {
                GUIUtility.keyboardControl = 0;
                HudSkin.HoldMenu(); // ese Enter solo termina de escribir
                if (e.type == EventType.KeyDown) e.Use();
                typing = false;
            }
            if (typing) HudSkin.HoldMenu();

            HudSkin.Shadowed(at.NameLabel, "Tu nombre", HudSkin.Label(15f, new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, k), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
            GUI.SetNextControlName(NameControl);
            string next = GUI.TextField(at.NameField, typedName, PlayerIdentity.MaxName, HudSkin.Field);
            if (next != typedName) { typedName = next; typedAt = Time.unscaledTime; }
            if (typedName.Length == 0 && !typing)
                HudSkin.Shadowed(at.NameField, "Escribe tu nombre", HudSkin.Label(17f, new Color(HudSkin.TextDim.r, HudSkin.TextDim.g, HudSkin.TextDim.b, 0.8f * k), TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            var line = typing ? HudSkin.Accent : HudSkin.TextDim;
            HudSkin.FadeRect(new Rect(at.NameField.x, at.NameField.yMax, at.NameField.width, typing ? 2f : 1f), new Color(line.r, line.g, line.b, (typing ? 0.9f : 0.5f) * k));

            // Se manda al parar de escribir, no con cada letra.
            if (typedName == sentName || mine == null || (typing && Time.unscaledTime - typedAt < 0.4f) || !mine.TryGetComponent(out PlayerIdentity identity)) return;
            identity.RequestName(typedName);
            sentName = typedName;
        }

        private static string PlayerName(PlayerAppearance p) =>
            p.TryGetComponent(out PlayerIdentity identity) && !string.IsNullOrEmpty(identity.DisplayName) ? identity.DisplayName : "Compañero";
    }
}
