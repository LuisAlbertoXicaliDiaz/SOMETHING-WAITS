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

        /// <summary>D-20: la hoja de la caja fuerte, con el código escrito a mano en mitad del texto.</summary>
        public const string CodeNoteTitle = "Hoja arrancada de una agenda";
        public const string CodeNoteBefore =
            "Han vuelto a cambiar la combinación de la caja fuerte. Tercera vez este mes, y yo sigo sin acordarme. La apunto aquí y luego quemo la hoja, lo juro:";
        public const string CodeNoteAfter =
            "Dentro está lo que nos mandaron guardar antes del corte de luz. Si alguien encuentra esto, no abráis la contención. Ya no somos los únicos que respiran aquí abajo.\n\n— R.";

        /// <summary>Hay algo que leer en el lado derecho de la pantalla.</summary>
        public static bool IsReading => ReadableNote.Open != null || NetworkScanner.OpenScreen != null || Inventory.PlayerInventory.ReadingCodeNote;

        public static void Draw()
        {
            if (NetworkScanner.OpenScreen != null && ReadableNote.Open == null)
            {
                DrawScannerResult(NetworkScanner.OpenScreen);
                return;
            }
            if (Inventory.PlayerInventory.ReadingCodeNote && ReadableNote.Open == null)
            {
                DrawCodeNote();
                return;
            }
            var note = ReadableNote.Open;
            if (note == null) return;
            if (note.IsMap)
            {
                DrawMap(note);
                return;
            }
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

        /// <summary>Resultado del escáner de Dirección al leerlo con E tras completar el análisis.</summary>
        private static void DrawScannerResult(NetworkScanner scanner)
        {
            var termBg = new Color(0.03f, 0.09f, 0.055f, 0.96f);
            var termEdge = new Color(0.24f, 0.85f, 0.44f, 0.72f);
            var termTitle = new Color(0.42f, 1f, 0.60f, 1f);
            var termBody = new Color(0.84f, 0.98f, 0.88f, 1f);

            float width = Mathf.Min(HudSkin.S(540f), Screen.width * 0.42f), pad = HudSkin.S(32f), inner = width - pad * 2f;
            var titleStyle = HudSkin.Label(20f, termTitle, TextAnchor.UpperLeft, HudSkin.Weight.Display, wrap: true);
            var bodyStyle = HudSkin.Label(18f, termBody, TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);
            float titleH = titleStyle.CalcHeight(new GUIContent(scanner.ResultTitle), inner);
            float bodyH = bodyStyle.CalcHeight(new GUIContent(scanner.ResultBody), inner);
            float height = pad * 2f + titleH + HudSkin.S(26f) + bodyH;
            var r = new Rect(Screen.width * 0.94f - width, Mathf.Clamp(Screen.height * 0.30f, HudSkin.S(40f), Mathf.Max(HudSkin.S(40f), Screen.height - height - HudSkin.S(180f))), width, height);

            HudSkin.Rect(new Rect(r.x + HudSkin.S(8f), r.y + HudSkin.S(10f), r.width, r.height), new Color(0f, 0f, 0f, 0.50f));
            HudSkin.Rect(r, termBg);
            HudSkin.Border(r, Mathf.Max(1f, HudSkin.S(2f)), termEdge);
            GUI.Label(new Rect(r.x + pad, r.y + pad, inner, titleH), scanner.ResultTitle, titleStyle);
            HudSkin.Rect(new Rect(r.x + pad, r.y + pad + titleH + HudSkin.S(10f), inner, Mathf.Max(1f, HudSkin.S(1.5f))), termEdge);
            GUI.Label(new Rect(r.x + pad, r.y + pad + titleH + HudSkin.S(24f), inner, bodyH), scanner.ResultBody, bodyStyle);
        }

        private static void DrawCodeNote()
        {
            string code = SafeCombination.Known ? SafeCombination.Spaced(SafeCombination.Code) : "? ? ? ?";
            float width = Mathf.Min(HudSkin.S(560f), Screen.width * 0.42f), pad = HudSkin.S(36f), inner = width - pad * 2f;
            var titleStyle = HudSkin.Label(22f, Ink, TextAnchor.UpperLeft, HudSkin.Weight.Display, wrap: true);
            var bodyStyle = HudSkin.Label(18f, Ink, TextAnchor.UpperLeft, HudSkin.Weight.Regular, wrap: true);
            var codeStyle = HudSkin.Label(40f, new Color(0.62f, 0.08f, 0.06f, 1f), TextAnchor.MiddleCenter, HudSkin.Weight.Display);
            float titleH = titleStyle.CalcHeight(new GUIContent(CodeNoteTitle), inner);
            float beforeH = bodyStyle.CalcHeight(new GUIContent(CodeNoteBefore), inner);
            float afterH = bodyStyle.CalcHeight(new GUIContent(CodeNoteAfter), inner);
            float codeH = HudSkin.S(64f);
            float height = pad * 2f + titleH + HudSkin.S(28f) + beforeH + codeH + HudSkin.S(16f) + afterH;
            var r = new Rect(Screen.width * 0.94f - width, Mathf.Clamp(Screen.height * 0.22f, HudSkin.S(40f), Mathf.Max(HudSkin.S(40f), Screen.height - height - HudSkin.S(180f))), width, height);

            HudSkin.Rect(new Rect(r.x + HudSkin.S(8f), r.y + HudSkin.S(10f), r.width, r.height), new Color(0f, 0f, 0f, 0.45f));
            HudSkin.Rect(r, Sheet);
            HudSkin.Border(r, Mathf.Max(1f, HudSkin.S(2f)), Edge);
            float y = r.y + pad;
            GUI.Label(new Rect(r.x + pad, y, inner, titleH), CodeNoteTitle, titleStyle);
            y += titleH + HudSkin.S(12f);
            HudSkin.Rect(new Rect(r.x + pad, y, inner, Mathf.Max(1f, HudSkin.S(1.5f))), Edge);
            y += HudSkin.S(16f);
            GUI.Label(new Rect(r.x + pad, y, inner, beforeH), CodeNoteBefore, bodyStyle);
            y += beforeH;
            // El código, grande y en rojo, con un círculo a mano alrededor.
            var codeRect = new Rect(r.x + pad, y + HudSkin.S(4f), inner, codeH - HudSkin.S(8f));
            float ringW = Mathf.Min(inner, HudSkin.MeasureWidth(code, codeStyle) + HudSkin.S(56f));
            var ring = new Rect(r.x + (r.width - ringW) * 0.5f, codeRect.y, ringW, codeRect.height);
            HudSkin.Border(ring, Mathf.Max(1f, HudSkin.S(2.5f)), new Color(0.62f, 0.08f, 0.06f, 0.75f));
            GUI.Label(codeRect, code, codeStyle);
            y += codeH + HudSkin.S(16f);
            GUI.Label(new Rect(r.x + pad, y, inner, afterH), CodeNoteAfter, bodyStyle);
        }

        /// <summary>Plano de evacuación en grande: no pausa la partida, oscurece suavemente el fondo y marca «usted está aquí».</summary>
        private static void DrawMap(ReadableNote note)
        {
            float w = Screen.width, h = Screen.height;
            HudSkin.Rect(new Rect(0f, 0f, w, h), new Color(0.01f, 0.012f, 0.016f, 0.62f));

            var tex = note.MapTexture;
            float aspect = tex != null && tex.height > 0 ? (float)tex.width / tex.height : 0.8f;
            float maxH = h * 0.80f, maxW = w * 0.84f;
            float imgH = Mathf.Min(maxH, maxW / aspect);
            float imgW = imgH * aspect;
            float pad = HudSkin.S(14f), headerH = HudSkin.S(38f), footerH = HudSkin.S(44f);
            float panelW = imgW + pad * 2f, panelH = imgH + pad * 2f + headerH + footerH;
            var panel = new Rect((w - panelW) * 0.5f, (h - panelH) * 0.5f, panelW, panelH);

            HudSkin.Rect(panel, new Color(0.04f, 0.045f, 0.055f, 0.94f));
            HudSkin.Border(panel, Mathf.Max(1f, HudSkin.S(2f)), new Color(HudSkin.Accent.r, HudSkin.Accent.g, HudSkin.Accent.b, 0.45f));

            GUI.Label(new Rect(panel.x + pad, panel.y + HudSkin.S(8f), imgW, headerH), note.Title.ToUpperInvariant(),
                HudSkin.Label(18f, HudSkin.Text, TextAnchor.MiddleLeft, HudSkin.Weight.Display));

            var imgRect = new Rect(panel.x + pad, panel.y + pad + headerH, imgW, imgH);
            if (tex != null) GUI.DrawTexture(imgRect, tex, ScaleMode.StretchToFill);

            // Marcador rojo de «usted está aquí» en la posición exacta de este plano (solo el dibujo del edificio).
            float mx = imgRect.x + imgRect.width * Mathf.Clamp01(note.MapMarkerUv.x);
            float my = imgRect.y + imgRect.height * (1f - Mathf.Clamp01(note.MapMarkerUv.y));
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            float halo = HudSkin.S(18f + 6f * pulse), dot = HudSkin.S(11f);
            HudSkin.Rect(new Rect(mx - halo * 0.5f, my - halo * 0.5f, halo, halo), new Color(0.95f, 0.16f, 0.14f, 0.38f * pulse));
            HudSkin.Rect(new Rect(mx - dot * 0.5f, my - dot * 0.5f, dot, dot), new Color(0.95f, 0.14f, 0.12f, 1f));
            HudSkin.Border(new Rect(mx - dot * 0.5f, my - dot * 0.5f, dot, dot), Mathf.Max(1f, HudSkin.S(1.5f)), Color.white);

            float tagW = HudSkin.S(136f), tagH = HudSkin.S(22f);
            float tagX = Mathf.Clamp(mx + HudSkin.S(12f), imgRect.x + HudSkin.S(6f), imgRect.xMax - tagW - HudSkin.S(6f));
            float tagY = Mathf.Clamp(my - tagH * 0.5f, imgRect.y + HudSkin.S(6f), imgRect.yMax - tagH - HudSkin.S(6f));
            HudSkin.Rect(new Rect(tagX, tagY, tagW, tagH), new Color(0.05f, 0.05f, 0.06f, 0.86f));
            GUI.Label(new Rect(tagX + HudSkin.S(6f), tagY, tagW - HudSkin.S(10f), tagH), "USTED ESTÁ AQUÍ",
                HudSkin.Label(12f, new Color(1f, 0.42f, 0.38f, 1f), TextAnchor.MiddleLeft, HudSkin.Weight.SemiBold));

            float icon = HudSkin.S(30f), hint = InputPromptIcons.MeasureHint(icon, "Cerrar mapa", 16f);
            InputPromptIcons.DrawHint(panel.xMax - pad - hint, panel.yMax - footerH * 0.5f, icon, "Interact", "Cerrar mapa", HudSkin.Accent, HudSkin.Text, 16f);
        }
    }
}
