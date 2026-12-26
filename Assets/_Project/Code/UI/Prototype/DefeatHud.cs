using System.Collections.Generic;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Pantalla de derrota: a la izquierda el título y la salida, como en el menú; a la derecha, el expediente del equipo.
    /// La hoja lleva la foto de cada jugador, que se sella una a una, y el informe de incidente escrito debajo.
    /// </summary>
    public static class DefeatHud
    {
        /// <summary>Un miembro del equipo tal como estaba al perder: si luego se va, su ficha se queda.</summary>
        public readonly struct Member
        {
            public readonly string Player;
            public readonly PlayerLook Look;
            public readonly ulong Client;

            public Member(string player, PlayerLook look, ulong client = ulong.MaxValue)
            {
                Player = player;
                Look = look;
                Client = client;
            }
        }

        /// <summary>Colocación en pantalla, separada del dibujo para poder probarla.</summary>
        public readonly struct Layout
        {
            public readonly Rect Title, Reason, Button, Sheet, Heading, Photos, Names, Rows;
            public readonly Vector2 Photo;
            public readonly float PhotoGap, RowHeight;

            public Layout(float w, float h, float scale, float textScale, int members)
            {
                float ts = scale * textScale;
                Sheet = CaseFile.SheetRect(w, h);
                float sheetW = Sheet.width, sheetH = Sheet.height;

                float left = w * 0.068f, column = Sheet.x - left - w * 0.025f;
                Title = new Rect(left, h * 0.24f, column, 150f * scale);
                Reason = new Rect(left, Title.yMax + 34f * scale, column, 92f * ts);
                Button = new Rect(left - 8f * scale, Reason.yMax + 26f * scale, column, 54f * ts);

                float padX = sheetW * 0.078f, inner = sheetW - padX * 2f, x = Sheet.x + padX;
                Heading = new Rect(x, Sheet.y + sheetH * 0.066f, inner * 0.72f, 44f * ts);
                RowHeight = 29f * ts;
                float rowsH = RowHeight * RowCount;
                Rows = new Rect(x, Sheet.yMax - sheetH * 0.075f - rowsH, inner, rowsH);

                float namesH = 44f * ts, top = Heading.yMax + 16f * scale, room = Rows.y - 24f * scale - namesH - top;
                int n = Mathf.Clamp(members, 1, SessionMax);
                PhotoGap = inner * 0.034f;
                float pw = Mathf.Min((inner - PhotoGap * (n - 1)) / n, room / 1.25f, inner * 0.27f);
                Photo = new Vector2(pw, pw * 1.25f);
                float all = n * pw + (n - 1) * PhotoGap;
                Photos = new Rect(x + (inner - all) * 0.5f, top + (room - Photo.y) * 0.5f, all, Photo.y);
                Names = new Rect(x, Photos.yMax, Photos.width, namesH);
            }

            public Rect PhotoAt(int i) => new Rect(Photos.x + i * (Photo.x + PhotoGap), Photos.y, Photo.x, Photo.y);
        }

        internal const int RowCount = 5, SessionMax = 6;
        internal const float SheetAt = 1.0f, StampsAt = 2.2f, StampEvery = 0.42f, StampFall = 0.13f;

        private static readonly List<Member> team = new();
        internal static IReadOnlyList<Member> Team => team;
        private static int stamped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            team.Clear();
            stamped = 0;
        }

        /// <summary>Guarda quién estaba en la partida en el momento de terminar, ganada o perdida.</summary>
        public static void Begin()
        {
            stamped = 0;
            team.Clear();
            var found = new List<PlayerIdentity>(Object.FindObjectsByType<PlayerIdentity>());
            found.RemoveAll(p => !p.IsSpawned);
            found.Sort((a, b) => a.PlayerNumber.CompareTo(b.PlayerNumber));
            foreach (var p in found)
                team.Add(new Member(p.DisplayName, p.TryGetComponent(out PlayerAppearance look) ? look.Look : PlayerLook.Tecnico, p.OwnerClientId));
        }

        /// <summary>Solo para las capturas: un equipo de mentira.</summary>
        public static void SetTeamForCapture(IEnumerable<Member> members)
        {
            team.Clear();
            team.AddRange(members);
        }

        public static string ReasonFor(int members) => members > 1
            ? $"Todo el equipo cayó antes de llegar {MatchMaps.ToExit}."
            : $"Caíste antes de llegar {MatchMaps.ToExit}.";

        /// <summary>Dibuja la pantalla. Devuelve true al pulsar «Volver al menú».</summary>
        public static bool Draw(float since, float missionSeconds, AudioSource sound)
        {
            float w = Screen.width, h = Screen.height;
            var at = new Layout(w, h, HudSkin.Scale, HudSkin.TextScale, team.Count);

            HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.006f, 0.007f, 0.008f, 0.97f * Mathf.Clamp01(since / 1.1f)));
            float text = Mathf.InverseLerp(0.5f, 1.3f, since);
            if (text <= 0f) return false;

            DrawSheet(at, since, missionSeconds, sound);

            CaseFile.Title(at.Title, "NADIE\nHA SALIDO", HudSkin.Danger, text);
            HudSkin.Shadowed(at.Reason, ReasonFor(team.Count),
                HudSkin.Label(18f, new Color(HudSkin.Text.r, HudSkin.Text.g, HudSkin.Text.b, 0.86f * text), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true));

            bool leave = HudSkin.MenuItem(at.Button, "Volver al menú");
            InputPromptIcons.DrawHint(at.Title.x, h - HudSkin.S(38f), HudSkin.S(32f), "Submit", "Aceptar", HudSkin.Text, HudSkin.TextDim, 15f);
            return leave;
        }

        private static void DrawSheet(in Layout at, float since, float missionSeconds, AudioSource sound)
        {
            float k = Mathf.Clamp01((since - SheetAt) / 0.7f);
            if (k <= 0f || Event.current.type != EventType.Repaint) return;
            k = 1f - (1f - k) * (1f - k);
            bool still = AccessibilityPreferences.ReduceCameraMotion;
            var matrix = GUI.matrix;
            if (!still) GUI.matrix = Matrix4x4.Translate(new Vector3(0f, Mathf.Round(HudSkin.S(26f) * (1f - k)), 0f)) * matrix;

            CaseFile.DrawSheet(at.Sheet, CaseFile.Stained, k);
            CaseFile.Write(at.Heading, "Parte de incidente", 27f, CaseFile.Ink, k, TextAnchor.UpperLeft, HudSkin.Weight.Display);

            for (int i = 0; i < team.Count && i < SessionMax; i++) DrawMember(at, i, 1f, k);

            DrawRows(at, missionSeconds, k);

            for (int i = 0; i < team.Count && i < SessionMax; i++)
            {
                float t = (since - StampsAt - i * StampEvery) / StampFall;
                if (t <= 0f) break;
                if (t >= 1f && stamped <= i)
                {
                    stamped = i + 1;
                    CaseFile.Thud(sound);
                }
                CaseFile.DrawStamp(at.PhotoAt(i), i, CaseFile.NoReturn, t, still);
            }
            GUI.matrix = matrix;
        }

        /// <summary>La foto de uno del equipo con su nombre debajo.</summary>
        internal static void DrawMember(in Layout at, int i, float light, float alpha)
        {
            var r = at.PhotoAt(i);
            float edge = CaseFile.DrawPhoto(r, team[i].Look, light, alpha), line = at.Names.height * 0.5f;
            CaseFile.Write(new Rect(r.x, r.yMax + edge + HudSkin.S(2f), r.width, line), PlayerAppearance.PersonOf(team[i].Look), 18f, CaseFile.Ink, alpha, TextAnchor.MiddleCenter, HudSkin.Weight.Display);
            CaseFile.Write(new Rect(r.x, r.yMax + edge + HudSkin.S(2f) + line * 0.92f, r.width, line), team[i].Player, 13f, CaseFile.InkSoft, alpha, TextAnchor.MiddleCenter, HudSkin.Weight.Regular);
        }

        private static void DrawRows(in Layout at, float missionSeconds, float alpha)
        {
            var report = NetworkIncidentReport.Instance;
            var data = report != null && report.HasReport ? report.CurrentReport : new IncidentReportData { DurationSeconds = missionSeconds };
            var rows = IncidentReportHud.FormatRows(in data);
            HudSkin.Rect(new Rect(at.Rows.x, at.Rows.y - HudSkin.S(8f), at.Rows.width, Mathf.Max(1f, HudSkin.S(1.5f))), new Color(CaseFile.InkSoft.r, CaseFile.InkSoft.g, CaseFile.InkSoft.b, 0.55f * alpha));
            for (int i = 0; i < rows.Length; i++)
            {
                var r = new Rect(at.Rows.x, at.Rows.y + i * at.RowHeight, at.Rows.width, at.RowHeight);
                CaseFile.Write(r, rows[i].Label, 15f, CaseFile.InkSoft, alpha, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
                CaseFile.Write(r, rows[i].Value, 16f, CaseFile.Ink, alpha, TextAnchor.MiddleRight, HudSkin.Weight.SemiBold);
            }
        }
    }
}
