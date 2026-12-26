using SomethingWaits.Missions;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// El objetivo, arriba a la izquierda: emblema del paso con las marcas de lo que lleváis de misión, qué hacer ahora
    /// y, si hay que reunir varias cosas, cuáles tenéis ya. Al cambiar de paso, un aviso en el centro.
    /// </summary>
    internal static class ObjectiveHud
    {
        private static readonly MissionStage[] Variable =
        {
            MissionStage.FindRedKeycard, MissionStage.FindCredentials, MissionStage.FindFuse, MissionStage.DeliverFuse, MissionStage.ActivateGenerators,
            MissionStage.ScanSample, MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather,
        };
        private static readonly MissionStage[] Classic =
        {
            MissionStage.FindFuse, MissionStage.DeliverFuse, MissionStage.StartGenerator, MissionStage.RestoreSystems,
            MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather,
        };

        private static readonly MissionStage[] Hunt = { MissionStage.CollectSpecimens, MissionStage.ActivateGenerators, MissionStage.ActivateExtraction, MissionStage.WaitForElevator, MissionStage.Gather };

        private static string whole, main = string.Empty, detail = string.Empty, stepText = string.Empty;
        private static int stepKey = -1;

        /// <summary>Qué paso es, desde 1, y cuántos hay. Falso si esa etapa no es un paso de la misión.</summary>
        internal static bool TryStep(MissionStage stage, bool variable, out int step, out int total, bool hunt = false)
        {
            var all = hunt ? Hunt : variable ? Variable : Classic;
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
            var small = HudSkin.Label(14f, Color.Lerp(HudSkin.TextDim, HudSkin.Text, 0.25f), TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);
            float w = Mathf.Min(Screen.width * 0.40f, Mathf.Max(HudSkin.MeasureWidth(main, body), detail.Length > 0 ? HudSkin.MeasureWidth(detail, small) : 0f, HudSkin.TS(190f)) + HudSkin.S(4f));
            float head = HudSkin.TS(20f), mainH = HudSkin.MeasureHeight(main, body, w), detailH = detail.Length > 0 ? HudSkin.MeasureHeight(detail, small, w) + HudSkin.S(3f) : 0f;
            float have = HasItems(mission) ? HudSkin.TS(34f) : 0f, h = Mathf.Max(dial, head + mainH + detailH + have);

            HudSkin.CornerShadeLeft(new Rect(0f, HudSkin.S(4f), tx + w + HudSkin.S(20f), y + h - HudSkin.S(4f)), 0.9f); // incluye la línea de la sesión

            bool isStep = TryStep(stage, mission.GeneratorsRequired > 0, out int step, out int total, mission.HuntsSpecimens);
            RoleHud.Dial(new Rect(x, y, dial, dial), ObjectiveIcons.Of(stage), isStep ? (step - 1f) / total + pulse * 0.001f : 0f, pulse > 0f, Color.Lerp(HudSkin.Text, HudSkin.Accent, pulse), 1f);

            HudSkin.Shadowed(new Rect(tx, y - HudSkin.S(1f), w, head), "Objetivo", HudSkin.Label(14f, HudSkin.Accent, TextAnchor.MiddleLeft, HudSkin.Weight.Display));
            if (isStep)
            {
                if (stepKey != step * 100 + total) { stepKey = step * 100 + total; stepText = $"Paso {step} de {total}"; }
                HudSkin.Shadowed(new Rect(tx + HudSkin.TS(92f), y - HudSkin.S(1f), w + HudSkin.S(80f), head), stepText, HudSkin.Label(13f, HudSkin.TextDim, TextAnchor.MiddleLeft, HudSkin.Weight.Regular));
            }
            float line = y + head;
            HudSkin.Shadowed(new Rect(tx, line, w, mainH), main, body);
            line += mainH;
            if (detail.Length > 0) HudSkin.Shadowed(new Rect(tx, line + HudSkin.S(3f), w, detailH), detail, small);
            if (have > 0f) Items(mission, tx, line + detailH + HudSkin.S(7f), HudSkin.TS(25f));

            ErrandHud.Draw(x, y + h + HudSkin.S(16f), tx);
            if (age <= 4f && !downed) Banner(stage, age, completed);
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
                x = Item(x, y, size, ProceduralUiIcons.BlackKeycard, (m.CredentialsMask & 1) != 0, colored: true);
                Item(x, y, size, ProceduralUiIcons.CredentialColor, (m.CredentialsMask & 2) != 0, colored: true);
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

        /// <summary>Lo que ya está, encendido y subrayado; lo que falta, apagado.</summary>
        private static float Item(float x, float y, float size, Texture2D icon, bool done, bool colored)
        {
            var tint = done ? colored ? Color.white : HudSkin.Accent : colored ? new Color(1f, 1f, 1f, 0.34f) : HudGauge.Of(HudSkin.TextDim, 0.55f);
            InputPromptIcons.DrawTexture(new Rect(x, y, size, size), icon, tint);
            if (done) HudSkin.Rect(new Rect(x + size * 0.15f, y + size + HudSkin.S(2f), size * 0.7f, Mathf.Max(1.5f, HudSkin.S(2f))), HudSkin.Accent);
            return x + size + HudSkin.S(10f);
        }

        private static void Banner(MissionStage stage, float age, bool completed)
        {
            float a = Mathf.Clamp01(age * 3f) * Mathf.Clamp01((4f - age) / 0.8f);
            var style = HudSkin.Label(22f, HudGauge.Of(HudSkin.Text, a), TextAnchor.MiddleCenter, HudSkin.Weight.Display, wrap: true);
            float w = Mathf.Min(Screen.width * 0.72f, HudSkin.MeasureWidth(main, style) + HudSkin.S(120f));
            float h = Mathf.Max(HudSkin.TS(46f), HudSkin.MeasureHeight(main, style, w - HudSkin.S(60f)) + HudSkin.S(18f)), dial = HudSkin.TS(54f);
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.22f, w, h);
            float above = r.y - HudSkin.S(8f);
            if (completed)
            {
                HudSkin.Shadowed(new Rect(r.x, above - HudSkin.TS(22f), r.width, HudSkin.TS(22f)), "Paso completado", HudSkin.Label(15f, HudGauge.Of(HudSkin.Accent, a), TextAnchor.MiddleCenter, HudSkin.Weight.SemiBold));
                above -= HudSkin.TS(28f);
            }
            RoleHud.Dial(new Rect(r.center.x - dial * 0.5f, above - dial, dial, dial), ObjectiveIcons.Of(stage), Mathf.Clamp01(age / 0.9f), true, HudGauge.Of(HudSkin.Text, a), a);
            HudSkin.SoftStrip(r, a * 0.85f, danger: false, underline: true);
            HudSkin.Shadowed(new Rect(r.x + HudSkin.S(30f), r.y, r.width - HudSkin.S(60f), r.height), main, style);
        }
    }
}
