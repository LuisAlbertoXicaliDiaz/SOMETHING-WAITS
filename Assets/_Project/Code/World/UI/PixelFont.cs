using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Fuente bitmap 5×7 generada por código con soporte español básico (tildes, ñ, ·, :, .)
    /// para la etiqueta del vial y la pantalla 3D del escáner sin recursos ni paquetes externos.
    /// </summary>
    public static class PixelFont
    {
        public static int MeasureWidth(string text, int scale = 1)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            return text.Length * 6 * Mathf.Max(1, scale) - Mathf.Max(1, scale);
        }

        public static void DrawText(
            Color32[] pixels, int w, int h,
            string text, int x, int topY, int scale, Color32 color, bool italic = false)
        {
            if (pixels == null || string.IsNullOrEmpty(text)) return;
            scale = Mathf.Max(1, scale);
            int cx = x;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                var rows = Glyph(ch, out bool acute, out bool tilde);
                int glyphH = rows.Length;
                for (int r = 0; r < glyphH; r++)
                {
                    int bits = rows[r];
                    int slant = italic ? (glyphH - 1 - r) / 3 : 0;
                    for (int c = 0; c < 5; c++)
                    {
                        if ((bits & (1 << (4 - c))) == 0) continue;
                        PlotScaled(pixels, w, h, cx + (c + slant) * scale, topY - r * scale, scale, color);
                    }
                }
                if (acute)
                {
                    int slant = italic ? 2 : 0;
                    PlotScaled(pixels, w, h, cx + (3 + slant) * scale, topY + 2 * scale, scale, color);
                    PlotScaled(pixels, w, h, cx + (2 + slant) * scale, topY + 1 * scale, scale, color);
                }
                else if (tilde)
                {
                    int slant = italic ? 2 : 0;
                    PlotScaled(pixels, w, h, cx + (1 + slant) * scale, topY + 2 * scale, scale, color);
                    PlotScaled(pixels, w, h, cx + (2 + slant) * scale, topY + 2 * scale, scale, color);
                    PlotScaled(pixels, w, h, cx + (3 + slant) * scale, topY + 2 * scale, scale, color);
                }
                cx += 6 * scale;
            }
        }

        private static void PlotScaled(Color32[] pixels, int w, int h, int x0, int y0, int scale, Color32 color)
        {
            for (int dy = 0; dy < scale; dy++)
            {
                int py = y0 - dy;
                if (py < 0 || py >= h) continue;
                int row = py * w;
                for (int dx = 0; dx < scale; dx++)
                {
                    int px = x0 + dx;
                    if (px >= 0 && px < w) pixels[row + px] = color;
                }
            }
        }

        private static int[] Glyph(char ch, out bool acute, out bool tilde)
        {
            acute = false;
            tilde = false;
            switch (ch)
            {
                case 'Á': acute = true; ch = 'A'; break;
                case 'É': acute = true; ch = 'E'; break;
                case 'Í': acute = true; ch = 'I'; break;
                case 'Ó': acute = true; ch = 'O'; break;
                case 'Ú': acute = true; ch = 'U'; break;
                case 'Ñ': tilde = true; ch = 'N'; break;
                case 'á': acute = true; ch = 'a'; break;
                case 'é': acute = true; ch = 'e'; break;
                case 'í': acute = true; ch = 'i'; break;
                case 'ó': acute = true; ch = 'o'; break;
                case 'ú': acute = true; ch = 'u'; break;
                case 'ñ': tilde = true; ch = 'n'; break;
            }

            return ch switch
            {
                'A' => new[] { 0b01110, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001, 0b10001 },
                'B' => new[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10001, 0b10001, 0b11110 },
                'C' => new[] { 0b01110, 0b10001, 0b10000, 0b10000, 0b10000, 0b10001, 0b01110 },
                'D' => new[] { 0b11100, 0b10010, 0b10001, 0b10001, 0b10001, 0b10010, 0b11100 },
                'E' => new[] { 0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b11111 },
                'F' => new[] { 0b11111, 0b10000, 0b10000, 0b11110, 0b10000, 0b10000, 0b10000 },
                'G' => new[] { 0b01110, 0b10001, 0b10000, 0b10111, 0b10001, 0b10001, 0b01110 },
                'H' => new[] { 0b10001, 0b10001, 0b10001, 0b11111, 0b10001, 0b10001, 0b10001 },
                'I' => new[] { 0b01110, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110 },
                'J' => new[] { 0b00111, 0b00010, 0b00010, 0b00010, 0b10010, 0b10010, 0b01100 },
                'K' => new[] { 0b10001, 0b10010, 0b10100, 0b11000, 0b10100, 0b10010, 0b10001 },
                'L' => new[] { 0b10000, 0b10000, 0b10000, 0b10000, 0b10000, 0b10000, 0b11111 },
                'M' => new[] { 0b10001, 0b11011, 0b10101, 0b10101, 0b10001, 0b10001, 0b10001 },
                'N' => new[] { 0b10001, 0b11001, 0b10101, 0b10011, 0b10001, 0b10001, 0b10001 },
                'O' => new[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 },
                'P' => new[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10000, 0b10000, 0b10000 },
                'Q' => new[] { 0b01110, 0b10001, 0b10001, 0b10001, 0b10101, 0b10010, 0b01101 },
                'R' => new[] { 0b11110, 0b10001, 0b10001, 0b11110, 0b10100, 0b10010, 0b10001 },
                'S' => new[] { 0b01111, 0b10000, 0b10000, 0b01110, 0b00001, 0b00001, 0b11110 },
                'T' => new[] { 0b11111, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100 },
                'U' => new[] { 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01110 },
                'V' => new[] { 0b10001, 0b10001, 0b10001, 0b10001, 0b10001, 0b01010, 0b00100 },
                'W' => new[] { 0b10001, 0b10001, 0b10001, 0b10101, 0b10101, 0b11011, 0b10001 },
                'X' => new[] { 0b10001, 0b10001, 0b01010, 0b00100, 0b01010, 0b10001, 0b10001 },
                'Y' => new[] { 0b10001, 0b10001, 0b01010, 0b00100, 0b00100, 0b00100, 0b00100 },
                'Z' => new[] { 0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b10000, 0b11111 },

                'a' => new[] { 0b00000, 0b00000, 0b01110, 0b00001, 0b01111, 0b10001, 0b01111 },
                'b' => new[] { 0b10000, 0b10000, 0b11110, 0b10001, 0b10001, 0b10001, 0b11110 },
                'c' => new[] { 0b00000, 0b00000, 0b01110, 0b10000, 0b10000, 0b10001, 0b01110 },
                'd' => new[] { 0b00001, 0b00001, 0b01111, 0b10001, 0b10001, 0b10001, 0b01111 },
                'e' => new[] { 0b00000, 0b00000, 0b01110, 0b10001, 0b11111, 0b10000, 0b01110 },
                'f' => new[] { 0b00110, 0b01001, 0b01000, 0b11100, 0b01000, 0b01000, 0b01000 },
                'g' => new[] { 0b00000, 0b01111, 0b10001, 0b01111, 0b00001, 0b10001, 0b01110 },
                'h' => new[] { 0b10000, 0b10000, 0b11110, 0b10001, 0b10001, 0b10001, 0b10001 },
                'i' => new[] { 0b00100, 0b00000, 0b01100, 0b00100, 0b00100, 0b00100, 0b01110 },
                'j' => new[] { 0b00010, 0b00000, 0b00110, 0b00010, 0b00010, 0b10010, 0b01100 },
                'k' => new[] { 0b10000, 0b10000, 0b10010, 0b10100, 0b11000, 0b10100, 0b10010 },
                'l' => new[] { 0b01100, 0b00100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110 },
                'm' => new[] { 0b00000, 0b00000, 0b11010, 0b10101, 0b10101, 0b10101, 0b10001 },
                'n' => new[] { 0b00000, 0b00000, 0b11110, 0b10001, 0b10001, 0b10001, 0b10001 },
                'o' => new[] { 0b00000, 0b00000, 0b01110, 0b10001, 0b10001, 0b10001, 0b01110 },
                'p' => new[] { 0b00000, 0b11110, 0b10001, 0b10001, 0b11110, 0b10000, 0b10000 },
                'q' => new[] { 0b00000, 0b01111, 0b10001, 0b10001, 0b01111, 0b00001, 0b00001 },
                'r' => new[] { 0b00000, 0b00000, 0b10110, 0b11001, 0b10000, 0b10000, 0b10000 },
                's' => new[] { 0b00000, 0b00000, 0b01111, 0b10000, 0b01110, 0b00001, 0b11110 },
                't' => new[] { 0b01000, 0b01000, 0b11100, 0b01000, 0b01000, 0b01001, 0b00110 },
                'u' => new[] { 0b00000, 0b00000, 0b10001, 0b10001, 0b10001, 0b10011, 0b01101 },
                'v' => new[] { 0b00000, 0b00000, 0b10001, 0b10001, 0b10001, 0b01010, 0b00100 },
                'w' => new[] { 0b00000, 0b00000, 0b10001, 0b10001, 0b10101, 0b10101, 0b01010 },
                'x' => new[] { 0b00000, 0b00000, 0b10001, 0b01010, 0b00100, 0b01010, 0b10001 },
                'y' => new[] { 0b00000, 0b10001, 0b10001, 0b01111, 0b00001, 0b10001, 0b01110 },
                'z' => new[] { 0b00000, 0b00000, 0b11111, 0b00010, 0b00100, 0b01000, 0b11111 },

                '0' => new[] { 0b01110, 0b10001, 0b10011, 0b10101, 0b11001, 0b10001, 0b01110 },
                '1' => new[] { 0b00100, 0b01100, 0b00100, 0b00100, 0b00100, 0b00100, 0b01110 },
                '2' => new[] { 0b01110, 0b10001, 0b00001, 0b00110, 0b01000, 0b10000, 0b11111 },
                '3' => new[] { 0b11110, 0b00001, 0b00001, 0b01110, 0b00001, 0b00001, 0b11110 },
                '4' => new[] { 0b00010, 0b00110, 0b01010, 0b10010, 0b11111, 0b00010, 0b00010 },
                '5' => new[] { 0b11111, 0b10000, 0b11110, 0b00001, 0b00001, 0b10001, 0b01110 },
                '6' => new[] { 0b01110, 0b10000, 0b11110, 0b10001, 0b10001, 0b10001, 0b01110 },
                '7' => new[] { 0b11111, 0b00001, 0b00010, 0b00100, 0b01000, 0b01000, 0b01000 },
                '8' => new[] { 0b01110, 0b10001, 0b10001, 0b01110, 0b10001, 0b10001, 0b01110 },
                '9' => new[] { 0b01110, 0b10001, 0b10001, 0b01111, 0b00001, 0b10001, 0b01110 },

                ':' => new[] { 0b00000, 0b00100, 0b00100, 0b00000, 0b00100, 0b00100, 0b00000 },
                '.' => new[] { 0b00000, 0b00000, 0b00000, 0b00000, 0b00000, 0b01100, 0b01100 },
                '·' => new[] { 0b00000, 0b00000, 0b00100, 0b01110, 0b00100, 0b00000, 0b00000 },
                '-' => new[] { 0b00000, 0b00000, 0b00000, 0b11111, 0b00000, 0b00000, 0b00000 },
                '%' => new[] { 0b11001, 0b11010, 0b00010, 0b00100, 0b01000, 0b01011, 0b10011 },
                _ => new[] { 0, 0, 0, 0, 0, 0, 0 },
            };
        }
    }
}
