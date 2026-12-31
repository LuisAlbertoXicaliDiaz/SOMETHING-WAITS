using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>Iconos del menú de opciones, con el mismo trazo que los de las habilidades. Blancos, para teñirlos; 128 × 128, origen abajo a la izquierda.</summary>
    internal static class OptionIcons
    {
        private static Texture2D[] made = new Texture2D[32];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => made = new Texture2D[32];

        private static Texture2D Make(int slot, string name, System.Action<Color[]> draw) =>
            made[slot] != null ? made[slot] : made[slot] = ProceduralUiIcons.Create("ui_opc_" + name, draw, mips: true);

        private static Vector2 V(float x, float y) => new(x, y);
        private static void Line(Color[] p, Vector2 a, Vector2 b, float t) => ProceduralUiIcons.Line(p, a, b, t);
        private static void Dot(Color[] p, float x, float y, float r) => ProceduralUiIcons.Disc(p, V(x, y), r);
        private static void Path(Color[] p, float t, params Vector2[] at) { for (int i = 1; i < at.Length; i++) Line(p, at[i - 1], at[i], t); }
        private static void Arc(Color[] p, float x, float y, float rx, float ry, float from, float to, float t)
        {
            int n = Mathf.Max(6, Mathf.CeilToInt(Mathf.Abs(to - from) / 8f));
            Vector2 At(int i) { float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad; return V(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry); }
            for (int i = 1; i <= n; i++) Line(p, At(i - 1), At(i), t);
        }
        private static void Round(Color[] p, float x0, float y0, float x1, float y1, float r, float t)
        {
            Line(p, V(x0 + r, y0), V(x1 - r, y0), t); Line(p, V(x0 + r, y1), V(x1 - r, y1), t);
            Line(p, V(x0, y0 + r), V(x0, y1 - r), t); Line(p, V(x1, y0 + r), V(x1, y1 - r), t);
            Arc(p, x0 + r, y0 + r, r, r, 180, 270, t); Arc(p, x1 - r, y0 + r, r, r, 270, 360, t);
            Arc(p, x1 - r, y1 - r, r, r, 0, 90, t); Arc(p, x0 + r, y1 - r, r, r, 90, 180, t);
        }

        /// <summary>Monitor.</summary>
        public static Texture2D Screen => Make(0, "pantalla", p =>
        {
            Round(p, 14, 40, 114, 108, 8, 5f);
            Line(p, V(64, 40), V(64, 22), 5f);
            Line(p, V(40, 20), V(88, 20), 5f);
        });

        /// <summary>Altavoz con ondas.</summary>
        public static Texture2D Speaker => Make(1, "sonido", p =>
        {
            Path(p, 5f, V(18, 50), V(36, 50), V(62, 26), V(62, 102), V(36, 78), V(18, 78), V(18, 50));
            Arc(p, 66, 64, 18, 18, -48, 48, 5f);
            Arc(p, 66, 64, 38, 38, -48, 48, 5f);
        });

        /// <summary>Mando.</summary>
        public static Texture2D Pad => Make(2, "mando", p =>
        {
            Path(p, 5f, V(40, 92), V(88, 92));
            Arc(p, 40, 68, 26, 24, 90, 190, 5f); Arc(p, 88, 68, 26, 24, 90, -10, 5f);
            Path(p, 5f, V(14, 64), V(10, 38)); Path(p, 5f, V(114, 64), V(118, 38));
            Arc(p, 22, 36, 12, 12, 180, 330, 5f); Arc(p, 106, 36, 12, 12, 210, 360, 5f);
            Path(p, 5f, V(32, 30), V(46, 48), V(82, 48), V(96, 30));
            Line(p, V(30, 70), V(50, 70), 4.4f); Line(p, V(40, 60), V(40, 80), 4.4f);
            Dot(p, 84, 64, 5.5f); Dot(p, 96, 76, 5.5f);
        });

        /// <summary>Pluma: quién lo ha hecho.</summary>
        public static Texture2D Quill => Make(3, "creditos", p =>
        {
            Path(p, 5f, V(30, 34), V(50, 78), V(76, 104), V(112, 114), V(106, 78), V(84, 48), V(40, 40));
            Path(p, 4.4f, V(18, 14), V(44, 48), V(88, 92));
            Line(p, V(40, 14), V(104, 14), 4.4f);
        });

        /// <summary>Cristal tallado: calidad de la imagen.</summary>
        public static Texture2D Gem => Make(4, "calidad", p =>
        {
            Path(p, 5f, V(36, 104), V(92, 104), V(116, 76), V(64, 16), V(12, 76), V(36, 104));
            Line(p, V(12, 76), V(116, 76), 4.4f);
            Path(p, 4.4f, V(36, 104), V(46, 76), V(64, 16), V(82, 76), V(92, 104));
        });

        public static Texture2D Sun => Make(5, "brillo", p =>
        {
            Arc(p, 64, 64, 20, 20, 0, 360, 5.5f);
            for (int i = 0; i < 8; i++)
            {
                var d = V(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f));
                Line(p, V(64, 64) + d * 34f, V(64, 64) + d * 50f, 5f);
            }
        });

        /// <summary>Paleta: color y ayuda para daltonismo.</summary>
        public static Texture2D Palette => Make(6, "color", p =>
        {
            Arc(p, 64, 64, 50, 46, 20, 318, 5f);
            Path(p, 5f, V(111, 80), V(108, 62), V(92, 56), V(80, 48), V(88, 36), V(101, 33));
            Dot(p, 38, 60, 7.5f); Dot(p, 50, 84, 7.5f); Dot(p, 78, 86, 7.5f); Dot(p, 50, 38, 7.5f);
        });

        public static Texture2D Eye => Make(7, "ver", p =>
        {
            Arc(p, 64, 28, 62, 62, 36, 144, 5f);
            Arc(p, 64, 100, 62, 62, 216, 324, 5f);
            Arc(p, 64, 64, 16, 16, 0, 360, 5f);
            Dot(p, 64, 64, 6f);
        });

        public static Texture2D Aim => Make(8, "mira", p =>
        {
            Arc(p, 64, 64, 34, 34, 0, 360, 5f);
            Line(p, V(64, 112), V(64, 82), 5f); Line(p, V(64, 46), V(64, 16), 5f);
            Line(p, V(16, 64), V(46, 64), 5f); Line(p, V(82, 64), V(112, 64), 5f);
            Dot(p, 64, 64, 4.5f);
        });

        /// <summary>Persona dentro de un círculo: accesibilidad.</summary>
        public static Texture2D Person => Make(9, "accesibilidad", p =>
        {
            Arc(p, 64, 64, 52, 52, 0, 360, 5f);
            Dot(p, 64, 92, 7.5f);
            Path(p, 5f, V(38, 74), V(56, 70), V(72, 70), V(90, 74));
            Path(p, 5f, V(50, 32), V(58, 56), V(58, 70)); Path(p, 5f, V(78, 32), V(70, 56), V(70, 70));
            Line(p, V(58, 56), V(70, 56), 5f);
        });

        public static Texture2D Note => Make(10, "musica", p =>
        {
            Path(p, 5.5f, V(46, 32), V(46, 98), V(100, 110), V(100, 46));
            Line(p, V(46, 80), V(100, 92), 5.5f);
            Dot(p, 34, 30, 14f); Dot(p, 88, 44, 14f);
        });

        /// <summary>Fauces: los sustos.</summary>
        public static Texture2D Jaws => Make(11, "sustos", p =>
        {
            Path(p, 5f, V(14, 92), V(28, 100), V(100, 100), V(114, 92));
            Path(p, 5f, V(14, 92), V(26, 66), V(36, 88), V(48, 60), V(58, 88), V(64, 70), V(70, 88), V(80, 60), V(92, 88), V(102, 66), V(114, 92));
            Path(p, 5f, V(22, 36), V(36, 22), V(92, 22), V(106, 36));
            Path(p, 5f, V(22, 36), V(34, 54), V(44, 34), V(54, 52), V(64, 34), V(74, 52), V(84, 34), V(94, 54), V(106, 36));
        });

        /// <summary>Viento: el ambiente.</summary>
        public static Texture2D Wind => Make(12, "ambiente", p =>
        {
            Line(p, V(12, 74), V(74, 74), 5f); Arc(p, 74, 90, 16, 16, -90, 170, 5f);
            Line(p, V(12, 54), V(96, 54), 5f); Arc(p, 96, 66, 12, 12, -90, 150, 5f);
            Line(p, V(24, 34), V(66, 34), 5f); Arc(p, 66, 22, 12, 12, 90, -150, 5f);
        });

        public static Texture2D Headphones => Make(13, "auriculares", p =>
        {
            Arc(p, 64, 58, 46, 48, 0, 180, 5.5f);
            Round(p, 14, 20, 36, 60, 8, 5f); Round(p, 92, 20, 114, 60, 8, 5f);
        });

        public static Texture2D Mouse => Make(14, "raton", p =>
        {
            Line(p, V(34, 78), V(34, 46), 5f); Line(p, V(94, 78), V(94, 46), 5f);
            Arc(p, 64, 78, 30, 34, 0, 180, 5f); Arc(p, 64, 46, 30, 32, 180, 360, 5f);
            Line(p, V(34, 72), V(94, 72), 4.4f); Line(p, V(64, 98), V(64, 82), 6f);
        });

        public static Texture2D Keyboard => Make(15, "teclado", p =>
        {
            Round(p, 10, 30, 118, 98, 9, 5f);
            for (int r = 0; r < 2; r++) for (int i = 0; i < 5; i++) Dot(p, 28 + i * 18f, 82 - r * 16f, 4.6f);
            Line(p, V(40, 46), V(88, 46), 5f);
        });

        /// <summary>Tecla en blanco: su letra se escribe encima.</summary>
        public static Texture2D BlankKey => Make(16, "tecla", p => Round(p, 14, 14, 114, 114, 18, 4.6f));

        /// <summary>Letra A con su remate: tipografía y tamaño del texto.</summary>
        public static Texture2D Letter => Make(17, "letra", p =>
        {
            Path(p, 6f, V(28, 22), V(64, 108), V(100, 22));
            Line(p, V(42, 52), V(86, 52), 5f);
            Line(p, V(16, 20), V(42, 20), 4.4f); Line(p, V(86, 20), V(112, 20), 4.4f);
        });

        public static Texture2D Gauge => Make(18, "rendimiento", p =>
        {
            Arc(p, 64, 50, 50, 50, -12, 192, 5f);
            Line(p, V(64, 50), V(92, 80), 5.5f); Dot(p, 64, 50, 8f);
            Line(p, V(64, 88), V(64, 80), 4f); Line(p, V(28, 54), V(36, 54), 4f);
        });

        /// <summary>Flecha que vuelve sobre sí misma.</summary>
        public static Texture2D Undo => Make(19, "restablecer", p =>
        {
            Arc(p, 64, 60, 40, 40, 130, -170, 5.5f);
            Path(p, 5.5f, V(28, 112), V(37, 91), V(60, 98));
        });

        /// <summary>Micrófono: la voz del equipo.</summary>
        public static Texture2D Microphone => Make(21, "microfono", p =>
        {
            Line(p, V(48, 92), V(48, 66), 5.5f); Line(p, V(80, 92), V(80, 66), 5.5f);
            Arc(p, 64, 92, 16, 18, 0, 180, 5.5f); Arc(p, 64, 66, 16, 18, 180, 360, 5.5f);
            Arc(p, 64, 66, 34, 36, 180, 360, 5.5f);
            Line(p, V(64, 30), V(64, 14), 5.5f); Line(p, V(42, 12), V(86, 12), 5.5f);
        });

        public static Texture2D Cube => Make(20, "programas", p =>
        {
            Path(p, 5f, V(64, 114), V(108, 90), V(108, 40), V(64, 14), V(20, 40), V(20, 90), V(64, 114));
            Path(p, 5f, V(20, 90), V(64, 66), V(108, 90)); Line(p, V(64, 66), V(64, 14), 5f);
        });
    }
}
