using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// La misión, arriba a la izquierda: en cuál de las tres vais, el emblema del paso con las marcas de lo que lleváis, qué hay que
    /// conseguir y por qué, y si son varias cosas, cuáles tenéis ya. Nunca dice dónde está nada (usuario, 2026-12-27).
    /// Al cambiar de paso, un aviso arriba a la derecha.
    /// </summary>
    internal static class ObjectiveHud
    {
        private static readonly MissionStage[] Variable =
        {
            MissionStage.FindRedKeycard, MissionStage.FindCredentials, MissionStage.FindFuse, MissionStage.DeliverFuse, MissionStage.ActivateGenerators,
            MissionStage.ScanSample, MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather,
        };
        private static readonly MissionStage[] VariableSurprise =
        {
            MissionStage.FindRedKeycard, MissionStage.FindCredentials, MissionStage.FindFuse, MissionStage.DeliverFuse, MissionStage.ActivateGenerators,
            MissionStage.Surprise, MissionStage.ScanSample, MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather,
        };
        private static readonly MissionStage[] Classic =
        {
            MissionStage.FindFuse, MissionStage.DeliverFuse, MissionStage.StartGenerator, MissionStage.RestoreSystems,
            MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather,
        };
        private static readonly MissionStage[] ClassicSurprise =
        {
            MissionStage.FindFuse, MissionStage.DeliverFuse, MissionStage.StartGenerator, MissionStage.RestoreSystems,
            MissionStage.Surprise, MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather,
        };

        private static readonly MissionStage[] Hunt = { MissionStage.CollectSpecimens, MissionStage.ActivateGenerators, MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather };
        private static readonly MissionStage[] HuntSurprise = { MissionStage.CollectSpecimens, MissionStage.ActivateGenerators, MissionStage.Surprise, MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather };

        private static string whole, main = string.Empty, detail = string.Empty, chapterText = string.Empty;
        private static int chapterKey = -1;

        /// <summary>Qué paso es, desde 1, y cuántos hay. Falso si esa etapa no es un paso de la misión.</summary>
        internal static bool TryStep(MissionStage stage, bool variable, out int step, out int total, bool hunt = false, bool surprise = false)
        {
            var all = hunt ? (surprise ? HuntSurprise : Hunt) : variable ? (surprise ? VariableSurprise : Variable) : (surprise ? ClassicSurprise : Classic);
            total = all.Length;
            step = System.Array.IndexOf(all, stage) + 1;
            return step > 0;
        }

        /// <summary>Separa lo que hay que hacer de la aclaración («… (2 en Planta Baja · testigo ámbar)»), que va debajo y más pequeña.</summary>
        internal static (string Main, string Detail) Split(string objective)
        {
            if (string.IsNullOrEmpty(objective)) return (string.Empty, string.Empty);
            string text = objective, extra = string.Empty;
            int open = text.LastIndexOf(" (", System.StringComparison.Ordinal);
            if (open > 0 && text.EndsWith(")") && text.IndexOf('/', open) < 0)
            {
                extra = text.Substring(open + 2, text.Length - open - 3);
                text = text.Substring(0, open);
            }
            else if (text.IndexOf(" · ", System.StringComparison.Ordinal) is var dot && dot > 0)
            {
                extra = text.Substring(dot + 3);
                text = text.Substring(0, dot);
            }
            extra = extra.Replace(" · ", ", ");
            if (extra.Length > 0) extra = char.ToUpper(extra[0]) + extra.Substring(1);
            return (text, extra);
        }

        public static void Draw(LabMission mission, string objective, float changedAt, bool completed, bool downed)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!ReferenceEquals(whole, objective)) { whole = objective; (main, detail) = Split(objective); }
            var stage = mission.Stage;
            float age = Time.unscaledTime - changedAt, pulse = Mathf.Clamp01(1f - age / 3.8f);

            float x = HudGauge.Margin, y = HudSkin.S(46f), dial = HudSkin.TS(58f), tx = x + dial + HudSkin.S(14f);
            var body = HudSkin.Label(18f, Color.Lerp(HudSkin.Text, HudSkin.Accent, pulse), TextAnchor.UpperLeft, HudSkin.Weight.Medium, wrap: true);
            var title = HudSkin.Label(15f, HudSkin.Accent, TextAnchor.MiddleLeft, HudSkin.Weight.Display);
            var small = HudSkin.Label(14f, Color.Lerp(HudSkin.TextDim, HudSkin.Text, 0.25f), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);
            float w = Mathf.Min(Screen.width * 0.40f, Mathf.Max(HudMeasure.Width(main, body), Mathf.Max(detail.Length > 0 ? HudMeasure.Width(detail, small) : 0f, HudSkin.TS(190f))) + HudSkin.S(4f));
            float head = HudSkin.TS(20f), mainH = HudMeasure.Height(main, body, w), detailH = detail.Length > 0 ? HudMeasure.Height(detail, small, w) + HudSkin.S(3f) : 0f;
            float have = stage == MissionStage.FindCredentials ? HudSkin.TS(56f) : HasItems(mission) ? HudSkin.TS(34f) : 0f, h = Mathf.Max(dial, head + mainH + detailH + have);

            HudSkin.CornerShadeLeft(new Rect(0f, HudSkin.S(4f), tx + w + HudSkin.S(20f), y + h - HudSkin.S(4f)), 0.9f); // incluye la línea de la sesión

            var activeSurprise = SurpriseMission.Active;
            bool hasSurprise = activeSurprise != null && activeSurprise.IsSpawned && activeSurprise.IsActiveMission;
            string surpriseTitle = hasSurprise ? SurpriseRules.TitleOf(activeSurprise.Kind) : null;
            bool isStep = TryStep(stage, mission.GeneratorsRequired > 0, out int step, out int total, mission.HuntsSpecimens, hasSurprise);
            Emblem(new Rect(x, y, dial, dial), mission, isStep ? (step - 1f) / total + pulse * 0.001f : 0f, pulse > 0f, Color.Lerp(HudSkin.Text, HudSkin.Accent, pulse), 1f);
            var (number, chapter) = MissionModel.Chapter(stage, mission.HuntsSpecimens, surpriseTitle);
            int key = number * 2 + (hasSurprise ? 1 : 0);
            if (chapterKey != key) { chapterKey = key; chapterText = number > 0 ? $"Misión {number} de {MissionModel.ChaptersOf(hasSurprise)}" : "Misión"; }

            HudSkin.Shadowed(new Rect(tx, y - HudSkin.S(1f), w, head), chapterText, title);
            if (number > 0)
                HudSkin.Shadowed(new Rect(tx + HudMeasure.Width(chapterText, title) + HudSkin.S(12f), y - HudSkin.S(1f), w + HudSkin.S(120f), head), chapter, HudSkin.Label(13f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            float line = y + head;
            HudSkin.Shadowed(new Rect(tx, line, w, mainH), main, body);
            line += mainH;
            if (detail.Length > 0) HudSkin.Shadowed(new Rect(tx, line + HudSkin.S(3f), w, detailH), detail, small);
            if (have > 0f) Items(mission, tx, line + detailH + HudSkin.S(7f), HudSkin.TS(25f));

            float below = y + h + HudSkin.S(16f);
            below = SurpriseHud.Draw(x, below, tx);
            ErrandHud.Draw(x, below, tx);
            if (age <= 4f && !downed && changedAt != announced)
            {
                announced = changedAt;
                Announce(mission, completed);
            }
        }

        private static bool HasItems(LabMission m) => m.Stage switch
        {
            MissionStage.FindCredentials or MissionStage.CollectSpecimens => true,
            MissionStage.ActivateGenerators => m.GeneratorsRequired is > 0 and <= 8,
            MissionStage.Gather => m.PlayersTotal is > 1 and <= 8,
            _ => false,
        };

        private static void Items(LabMission m, float x, float y, float size)
        {
            if (m.Stage == MissionStage.FindCredentials)
            {
                Row(x, y, size, ProceduralUiIcons.BlackKeycard, "Tarjeta negra", (m.CredentialsMask & 1) != 0);
                Row(x, y + size + HudSkin.S(4f), size, ProceduralUiIcons.CredentialColor, "Credencial", (m.CredentialsMask & 2) != 0);
                return;
            }
            if (m.Stage == MissionStage.CollectSpecimens)
            {
                for (int i = 0, found = SpecimenHunt.Count(m.SpecimenMask); i < SpecimenHunt.Required; i++)
                    x = Item(x, y, size, ObjectiveIcons.Of(MissionStage.CollectSpecimens), i < found, colored: false);
                return;
            }
            bool power = m.Stage == MissionStage.ActivateGenerators;
            int total = power ? m.GeneratorsRequired : m.PlayersTotal, done = power ? m.GeneratorsRunning : m.PlayersInside;
            for (int i = 0; i < total; i++) x = Item(x, y, size, power ? ObjectiveIcons.Generator : ObjectiveIcons.People, i < done, colored: false);
        }

        /// <summary>El emblema del paso: el objeto con sus colores, si va de conseguir uno.</summary>
        private static void Emblem(Rect r, LabMission m, float share, bool lit, Color ink, float alpha)
        {
            var colored = ObjectiveIcons.Colored(m.Stage, m.Cell);
            RoleHud.Dial(r, colored != null ? colored : ObjectiveIcons.Of(m.Stage), share, lit, colored != null ? new Color(1f, 1f, 1f, alpha) : ink, alpha, fit: colored != null ? 0.62f : 0.54f);
        }

        private static void Row(float x, float y, float size, Texture2D icon, string name, bool done)
        {
            InputPromptIcons.DrawTexture(new Rect(x, y, size, size), icon, done ? Color.white : new Color(1f, 1f, 1f, 0.45f));
            var style = HudSkin.Label(14f, done ? HudSkin.Text : HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Medium);
            float tx = x + size + HudSkin.S(9f);
            HudSkin.Shadowed(new Rect(tx, y, HudSkin.TS(200f), size), name, style);
            if (done) HudSkin.Shadowed(new Rect(tx + HudMeasure.Width(name, style) + HudSkin.S(10f), y, HudSkin.TS(120f), size), "ya la tienen", HudSkin.Label(13f, HudSkin.Accent, TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));
        }

        /// <summary>Lo que ya está, encendido y subrayado; lo que falta, apagado.</summary>
        private static float Item(float x, float y, float size, Texture2D icon, bool done, bool colored)
        {
            var tint = done ? colored ? Color.white : HudSkin.Accent : colored ? new Color(1f, 1f, 1f, 0.34f) : HudGauge.Of(HudSkin.TextDim, 0.55f);
            InputPromptIcons.DrawTexture(new Rect(x, y, size, size), icon, tint);
            if (done) HudSkin.Rect(new Rect(x + size * 0.15f, y + size + HudSkin.S(2f), size * 0.7f, Mathf.Max(1.5f, HudSkin.S(2f))), HudSkin.Accent);
            return x + size + HudSkin.S(10f);
        }

        private static float announced = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => announced = float.NegativeInfinity;

        /// <summary>Al cambiar de paso, un aviso con los demás (NoticeHud); el objetivo se queda encendido un momento en su sitio.</summary>
        private static void Announce(LabMission mission, bool completed)
        {
            var activeSurprise = SurpriseMission.Active;
            string surpriseTitle = activeSurprise != null && activeSurprise.IsSpawned && activeSurprise.IsActiveMission ? SurpriseRules.TitleOf(activeSurprise.Kind) : null;
            var (number, chapter) = MissionModel.Chapter(mission.Stage, mission.HuntsSpecimens, surpriseTitle);
            bool opens = number > 0 && (completed && (mission.Stage is MissionStage.FindFuse or MissionStage.ScanSample or MissionStage.Surprise || mission.Stage == MissionStage.ActivateExtraction && mission.Scanner == null)
                || mission.Stage is MissionStage.FindRedKeycard || number == 1 && mission.HuntsSpecimens && SpecimenHunt.Count(mission.SpecimenMask) == 0);
            var colored = ObjectiveIcons.Colored(mission.Stage, mission.Cell);
            NoticeHud.Push(main, opens ? $"{chapterText}: {chapter}" : completed ? "Paso completado" : "Objetivo", colored != null ? colored : ObjectiveIcons.Of(mission.Stage), NoticeHud.Kind.Step, Time.unscaledTime, colored != null);
        }
    }
}
