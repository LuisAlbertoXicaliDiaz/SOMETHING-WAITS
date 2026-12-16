using SomethingWaits.Inventory;
using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Iconos técnicos dibujados por código propio a 128x128 sin mipmaps (nítidos a cualquier resolución).
    /// Se generan una sola vez en caché con trazos blancos sobre fondo transparente para tintarlos con GUI.color.
    /// </summary>
    internal static class ProceduralUiIcons
    {
        public const int Size = 128;

        private static Texture2D torchOn, torchOff, battery, crouch, warning, key, blackKeycard, fuse, tool, crowbar, screwdriver, credential, genericItem, dartGun, decoy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            torchOn = torchOff = battery = crouch = warning = key = blackKeycard = fuse = tool = crowbar = screwdriver = credential = genericItem = dartGun = null;
        }

        public static Texture2D TorchOn => torchOn ??= BuildTorch(lit: true);
        public static Texture2D TorchOff => torchOff ??= BuildTorch(lit: false);
        public static Texture2D Battery => battery ??= BuildBattery();
        public static Texture2D Crouch => crouch ??= BuildCrouch();
        public static Texture2D Warning => warning ??= BuildWarning();
        public static Texture2D Key => key ??= BuildKey();
        public static Texture2D BlackKeycard => blackKeycard ??= BuildBlackKeycard();
        public static Texture2D Fuse => fuse ??= BuildFuse();
        public static Texture2D Tool => tool ??= BuildTool();
        public static Texture2D Crowbar => crowbar ??= BuildCrowbar();
        public static Texture2D Screwdriver => screwdriver ??= BuildScrewdriver();
        public static Texture2D Credential => credential ??= BuildCredential();
        public static Texture2D DartGun => dartGun ??= BuildDartGun();
        public static Texture2D Decoy => decoy ??= BuildDecoy();
        public static Texture2D GenericItem => genericItem ??= BuildGenericItem();

        public static Texture2D ForItemKind(ItemKind kind) => kind switch
        {
            ItemKind.Flashlight => TorchOn,
            ItemKind.Battery => Battery,
            ItemKind.Key => Key,
            ItemKind.Objective => Fuse,
            ItemKind.Tool => Tool,
            ItemKind.Credential => Credential,
            ItemKind.DartGun => DartGun,
            ItemKind.Decoy => Decoy,
            _ => GenericItem,
        };

        private static Texture2D Create(string name, System.Action<Color[]> draw)
        {
            var pixels = new Color[Size * Size];
            draw(pixels);
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: false)
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false);
            return tex;
        }

        private static void Blend(Color[] p, int x, int y, float alpha)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size || alpha <= 0f) return;
            int idx = y * Size + x;
            float a = Mathf.Clamp01(p[idx].a + alpha * (1f - p[idx].a));
            p[idx] = new Color(1f, 1f, 1f, a);
        }

        private static void FillRect(Color[] p, float x0, float y0, float x1, float y1, float alpha = 1f)
        {
            int ix0 = Mathf.Clamp(Mathf.FloorToInt(x0), 0, Size - 1);
            int ix1 = Mathf.Clamp(Mathf.CeilToInt(x1), 0, Size - 1);
            int iy0 = Mathf.Clamp(Mathf.FloorToInt(y0), 0, Size - 1);
            int iy1 = Mathf.Clamp(Mathf.CeilToInt(y1), 0, Size - 1);
            for (int y = iy0; y <= iy1; y++)
                for (int x = ix0; x <= ix1; x++)
                    Blend(p, x, y, alpha);
        }

        private static void StrokeRect(Color[] p, float x0, float y0, float x1, float y1, float t)
        {
            FillRect(p, x0, y0, x1, y0 + t);
            FillRect(p, x0, y1 - t, x1, y1);
            FillRect(p, x0, y0, x0 + t, y1);
            FillRect(p, x1 - t, y0, x1, y1);
        }

        private static void Line(Color[] p, Vector2 a, Vector2 b, float radius, float alpha = 1f)
        {
            Vector2 ab = b - a;
            float lenSq = Mathf.Max(0.0001f, ab.sqrMagnitude);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x) - radius - 2f), 0, Size - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x) + radius + 2f), 0, Size - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y) - radius - 2f), 0, Size - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y) + radius + 2f), 0, Size - 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var pt = new Vector2(x + 0.5f, y + 0.5f);
                    float h = Mathf.Clamp01(Vector2.Dot(pt - a, ab) / lenSq);
                    float d = (pt - (a + ab * h)).magnitude;
                    float cov = Mathf.Clamp01(radius + 0.75f - d);
                    if (cov > 0f) Blend(p, x, y, cov * alpha);
                }
        }

        private static void Disc(Color[] p, Vector2 center, float radius, float alpha = 1f)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = (new Vector2(x + 0.5f, y + 0.5f) - center).magnitude;
                    float cov = Mathf.Clamp01(radius + 0.75f - d);
                    if (cov > 0f) Blend(p, x, y, cov * alpha);
                }
        }

        private static Texture2D BuildTorch(bool lit) => Create(lit ? "ui_torch_on" : "ui_torch_off", p =>
        {
            StrokeRect(p, 14, 50, 68, 78, 5f);
            FillRect(p, 30, 60, 42, 68);
            Line(p, new Vector2(68, 50), new Vector2(88, 38), 3.2f);
            Line(p, new Vector2(68, 78), new Vector2(88, 90), 3.2f);
            Line(p, new Vector2(88, 38), new Vector2(88, 90), 3.4f);
            if (lit)
            {
                Line(p, new Vector2(98, 64), new Vector2(118, 64), 3.0f);
                Line(p, new Vector2(96, 48), new Vector2(114, 36), 2.8f);
                Line(p, new Vector2(96, 80), new Vector2(114, 92), 2.8f);
            }
            else
            {
                Line(p, new Vector2(98, 46), new Vector2(114, 82), 2.8f, 0.55f);
            }
        });

        private static Texture2D BuildBattery() => Create("ui_battery", p =>
        {
            StrokeRect(p, 34, 22, 94, 100, 5.2f);
            FillRect(p, 52, 100, 76, 112);
            FillRect(p, 46, 36, 82, 54, 0.88f);
            FillRect(p, 46, 62, 82, 80, 0.88f);
        });

        private static Texture2D BuildCrouch() => Create("ui_crouch", p =>
        {
            Disc(p, new Vector2(68, 96), 11f);
            Line(p, new Vector2(62, 82), new Vector2(48, 56), 5.6f);
            Line(p, new Vector2(48, 56), new Vector2(72, 44), 5.6f);
            Line(p, new Vector2(72, 44), new Vector2(64, 22), 5.2f);
            Line(p, new Vector2(48, 56), new Vector2(36, 28), 4.8f);
            Line(p, new Vector2(60, 74), new Vector2(86, 66), 4.4f);
        });

        private static Texture2D BuildWarning() => Create("ui_warning", p =>
        {
            Line(p, new Vector2(64, 108), new Vector2(20, 28), 4.4f);
            Line(p, new Vector2(20, 28), new Vector2(108, 28), 4.4f);
            Line(p, new Vector2(108, 28), new Vector2(64, 108), 4.4f);
            Line(p, new Vector2(64, 84), new Vector2(64, 54), 4.8f);
            Disc(p, new Vector2(64, 40), 4.8f);
        });

        private static Texture2D BuildKey() => Create("ui_key", p =>
        {
            StrokeRect(p, 20, 36, 108, 92, 4.8f);
            FillRect(p, 24, 72, 104, 82, 0.9f);
            FillRect(p, 32, 48, 56, 64, 0.78f);
            FillRect(p, 68, 52, 96, 58, 0.68f);
        });

        private static Texture2D BuildBlackKeycard() => Create("ui_black_keycard", p =>
        {
            // Tarjeta negra con borde metálico gris, banda dorada y chip ámbar para distinguirla al instante de la roja.
            FillRectColor(p, 18, 34, 110, 94, new Color(0.11f, 0.12f, 0.15f, 1f));
            StrokeRectColor(p, 18, 34, 110, 94, 4.2f, new Color(0.55f, 0.58f, 0.64f, 1f));
            FillRectColor(p, 22, 72, 106, 84, new Color(0.86f, 0.68f, 0.22f, 1f));
            FillRectColor(p, 32, 46, 54, 62, new Color(0.98f, 0.78f, 0.26f, 1f));
            FillRectColor(p, 64, 52, 98, 58, new Color(0.52f, 0.54f, 0.58f, 0.9f));
        });

        private static void FillRectColor(Color[] p, float x0, float y0, float x1, float y1, Color c)
        {
            int ix0 = Mathf.Clamp(Mathf.FloorToInt(x0), 0, Size - 1);
            int ix1 = Mathf.Clamp(Mathf.CeilToInt(x1), 0, Size - 1);
            int iy0 = Mathf.Clamp(Mathf.FloorToInt(y0), 0, Size - 1);
            int iy1 = Mathf.Clamp(Mathf.CeilToInt(y1), 0, Size - 1);
            for (int y = iy0; y <= iy1; y++)
                for (int x = ix0; x <= ix1; x++)
                    p[y * Size + x] = c;
        }

        private static void StrokeRectColor(Color[] p, float x0, float y0, float x1, float y1, float t, Color c)
        {
            FillRectColor(p, x0, y0, x1, y0 + t, c);
            FillRectColor(p, x0, y1 - t, x1, y1, c);
            FillRectColor(p, x0, y0, x0 + t, y1, c);
            FillRectColor(p, x1 - t, y0, x1, y1, c);
        }

        private static void BlendColor(Color[] p, int x, int y, Color c, float cov)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size) return;
            float sa = Mathf.Clamp01(c.a * cov);
            if (sa <= 0f) return;
            int idx = y * Size + x;
            Color d = p[idx];
            float outA = sa + d.a * (1f - sa);
            if (outA <= 1e-5f) return;
            float inv = 1f / outA;
            p[idx] = new Color(
                (c.r * sa + d.r * d.a * (1f - sa)) * inv,
                (c.g * sa + d.g * d.a * (1f - sa)) * inv,
                (c.b * sa + d.b * d.a * (1f - sa)) * inv,
                outA);
        }

        private static void LineColor(Color[] p, Vector2 a, Vector2 b, float radius, Color c)
        {
            Vector2 ab = b - a;
            float lenSq = Mathf.Max(0.0001f, ab.sqrMagnitude);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x) - radius - 2f), 0, Size - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x) + radius + 2f), 0, Size - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y) - radius - 2f), 0, Size - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y) + radius + 2f), 0, Size - 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var pt = new Vector2(x + 0.5f, y + 0.5f);
                    float h = Mathf.Clamp01(Vector2.Dot(pt - a, ab) / lenSq);
                    float d = (pt - (a + ab * h)).magnitude;
                    float cov = Mathf.Clamp01(radius + 0.75f - d);
                    if (cov > 0f) BlendColor(p, x, y, c, cov);
                }
        }

        private static Texture2D BuildCrowbar() => Create("ui_crowbar", p =>
        {
            // Palanca clásica de acero forjado: cuerpo rojo central, extremos y gancho en acero plateado.
            var red = new Color(0.80f, 0.19f, 0.14f, 1f);
            var redHi = new Color(0.92f, 0.34f, 0.25f, 0.55f);
            var steel = new Color(0.82f, 0.85f, 0.90f, 1f);
            var steelShade = new Color(0.46f, 0.50f, 0.56f, 1f);

            // Extremo inferior en cincel angulado (acero pulido).
            LineColor(p, new Vector2(22, 16), new Vector2(36, 26), 3.2f, steel);
            LineColor(p, new Vector2(35, 25), new Vector2(44, 42), 4.6f, steel);

            // Tramo central recto rojo (sin empuñadura negra).
            LineColor(p, new Vector2(44, 42), new Vector2(68, 92), 4.8f, red);
            LineColor(p, new Vector2(42, 43), new Vector2(66, 93), 1.6f, redHi);

            // Cuello superior y gancho curvo de ~128° en acero pulido.
            var hookPts = new[]
            {
                new Vector2(68, 92),
                new Vector2(73, 104),
                new Vector2(82, 108),
                new Vector2(93, 104),
                new Vector2(104, 94),
            };
            for (int i = 0; i < hookPts.Length - 1; i++)
                LineColor(p, hookPts[i], hookPts[i + 1], 4.8f, steel);

            // Uña bifurcada en V al final del gancho.
            LineColor(p, new Vector2(101, 96), new Vector2(115, 86), 2.5f, steel);
            LineColor(p, new Vector2(99, 91), new Vector2(109, 78), 2.5f, steel);
            LineColor(p, new Vector2(103, 93), new Vector2(109, 86), 1.4f, steelShade);
        });

        private static Texture2D BuildScrewdriver() => Create("ui_screwdriver", p =>
        {
            // Desarmador azul cobalto con panel amarillo, varilla cromada y punta Phillips negra.
            var blue = new Color(0.18f, 0.25f, 0.78f, 1f);
            var yellow = new Color(0.90f, 0.86f, 0.16f, 1f);
            var chrome = new Color(0.86f, 0.89f, 0.94f, 1f);
            var tipDark = new Color(0.14f, 0.15f, 0.18f, 1f);

            // Panza ergonómica azul + collarín hexagonal.
            LineColor(p, new Vector2(22, 22), new Vector2(46, 46), 9.4f, blue);
            LineColor(p, new Vector2(46, 46), new Vector2(56, 56), 7.0f, blue);
            LineColor(p, new Vector2(56, 56), new Vector2(63, 63), 9.0f, blue);
            // Inserción amarilla lateral.
            LineColor(p, new Vector2(26, 26), new Vector2(44, 44), 4.6f, yellow);
            // Varilla cromada brillante.
            LineColor(p, new Vector2(64, 64), new Vector2(100, 100), 2.8f, chrome);
            // Punta Phillips negra imantada.
            LineColor(p, new Vector2(99, 99), new Vector2(111, 111), 3.3f, tipDark);
        });

        private static Texture2D BuildFuse() => Create("ui_fuse", p =>
        {
            FillRect(p, 44, 92, 84, 108);
            FillRect(p, 44, 20, 84, 36);
            StrokeRect(p, 48, 36, 80, 92, 4.4f);
            Line(p, new Vector2(64, 36), new Vector2(56, 56), 3.2f);
            Line(p, new Vector2(56, 56), new Vector2(72, 72), 3.2f);
            Line(p, new Vector2(72, 72), new Vector2(64, 92), 3.2f);
        });

        private static Texture2D BuildTool() => Create("ui_tool", p =>
        {
            Line(p, new Vector2(28, 28), new Vector2(82, 82), 6.2f);
            FillRect(p, 76, 76, 102, 102, 0.92f);
            Line(p, new Vector2(90, 90), new Vector2(106, 106), 3.4f);
            FillRect(p, 22, 22, 42, 42, 0.85f);
        });

        private static Texture2D BuildCredential() => Create("ui_credential", p =>
        {
            StrokeRect(p, 28, 20, 100, 100, 4.6f);
            Line(p, new Vector2(54, 100), new Vector2(64, 114), 3.6f);
            Line(p, new Vector2(74, 100), new Vector2(64, 114), 3.6f);
            Disc(p, new Vector2(64, 72), 12f, 0.85f);
            FillRect(p, 42, 36, 86, 46, 0.78f);
            FillRect(p, 48, 28, 80, 32, 0.65f);
        });

        private static Texture2D BuildDartGun() => Create("ui_dart_gun", p =>
        {
            // Lanzadardos de perfil mirando a la derecha: cilindro trasero, cuerpo, cañón largo, bombona,
            // mira en lo alto, guardamonte y empuñadura inclinada.
            FillRect(p, 30, 62, 66, 80);
            Disc(p, new Vector2(24, 72), 9f);
            FillRect(p, 24, 63, 32, 81);
            Line(p, new Vector2(66, 76), new Vector2(118, 76), 2.6f);
            FillRect(p, 114, 72, 120, 80);
            Line(p, new Vector2(66, 66), new Vector2(94, 66), 4.2f, 0.85f);
            Disc(p, new Vector2(94, 66), 4.2f, 0.85f);
            FillRect(p, 40, 80, 58, 84);
            StrokeRect(p, 42, 84, 58, 96, 2.6f);
            Line(p, new Vector2(40, 64), new Vector2(30, 30), 7.5f);
            Line(p, new Vector2(52, 62), new Vector2(54, 46), 2.4f);
            Line(p, new Vector2(54, 46), new Vector2(44, 44), 2.4f);
            Line(p, new Vector2(48, 60), new Vector2(50, 52), 1.6f);
        });

        private static Texture2D BuildDecoy() => Create("ui_decoy", p =>
        {
            // Mono de cuerda de frente: cabeza con orejas, cuerpo, piernas y un platillo en cada mano.
            Disc(p, new Vector2(64, 88), 17f);
            Disc(p, new Vector2(43, 92), 7.5f);
            Disc(p, new Vector2(85, 92), 7.5f);
            Disc(p, new Vector2(64, 57), 15f);
            Line(p, new Vector2(57, 44), new Vector2(55, 22), 5.5f);
            Line(p, new Vector2(71, 44), new Vector2(73, 22), 5.5f);
            Line(p, new Vector2(52, 64), new Vector2(36, 58), 4.2f);
            Line(p, new Vector2(76, 64), new Vector2(92, 58), 4.2f);
            Line(p, new Vector2(30, 44), new Vector2(30, 72), 4f);
            Line(p, new Vector2(98, 44), new Vector2(98, 72), 4f);
        });

        private static Texture2D BuildGenericItem() => Create("ui_item", p =>
        {
            StrokeRect(p, 32, 32, 96, 96, 4.8f);
            Line(p, new Vector2(32, 64), new Vector2(96, 64), 3.2f, 0.6f);
            Line(p, new Vector2(64, 32), new Vector2(64, 96), 3.2f, 0.6f);
        });
    }
}
