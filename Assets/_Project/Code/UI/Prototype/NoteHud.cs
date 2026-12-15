using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>La nota que se está leyendo, a un lado para no perder de vista lo que hay delante.</summary>
    internal static class NoteHud
    {
        private static readonly Color Sheet = new Color(0.80f, 0.77f, 0.68f, 0.96f);
        private static readonly Color Ink = new Color(0.10f, 0.09f, 0.08f, 1f);
        private static readonly Color Edge = new Color(0.42f, 0.38f, 0.30f, 0.55f);

        public static void Draw()
        {
            var note = ReadableNote.Open;
            if (note == null) return;
            float width = Mathf.Min(HudSkin.S(560f), Screen.width * 0.42f), pad = HudSkin.S(36f), inner = width - pad * 2f;
            var titleStyle = HudSkin.Label(22f, Ink, TextAnchor.UpperLeft, HudSkin.Weight.Display, wrap: true);
            float titleH = titleStyle.CalcHeight(new GUIContent(note.Title), inner);
            var bodyStyle = HudSkin.Label(18f, Ink, TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);
            float bodyH = bodyStyle.CalcHeight(new GUIContent(note.Body), inner);
            float height = pad * 2f + titleH + HudSkin.S(28f) + bodyH;
            var r = new Rect(Screen.width * 0.94f - width, Mathf.Clamp(Screen.height * 0.29f, HudSkin.S(40f), Mathf.Max(HudSkin.S(40f), Screen.height - height - HudSkin.S(180f))), width, height);

            HudSkin.Rect(new Rect(r.x + HudSkin.S(8f), r.y + HudSkin.S(10f), r.width, r.height), new Color(0f, 0f, 0f, 0.45f));
            HudSkin.Rect(r, Sheet);
            HudSkin.Border(r, Mathf.Max(1f, HudSkin.S(2f)), Edge);
            GUI.Label(new Rect(r.x + pad, r.y + pad, inner, titleH), note.Title, titleStyle);
            HudSkin.Rect(new Rect(r.x + pad, r.y + pad + titleH + HudSkin.S(12f), inner, Mathf.Max(1f, HudSkin.S(1.5f))), Edge);
            GUI.Label(new Rect(r.x + pad, r.y + pad + titleH + HudSkin.S(28f), inner, bodyH), note.Body, bodyStyle);
        }
    }
}
