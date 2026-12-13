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

        private static Texture2D torchOn, torchOff, battery, crouch, warning, key, fuse, genericItem;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            torchOn = torchOff = battery = crouch = warning = key = fuse = genericItem = null;
        }

        public static Texture2D TorchOn => torchOn ??= BuildTorch(lit: true);
        public static Texture2D TorchOff => torchOff ??= BuildTorch(lit: false);
        public static Texture2D Battery => battery ??= BuildBattery();
        public static Texture2D Crouch => crouch ??= BuildCrouch();
        public static Texture2D Warning => warning ??= BuildWarning();
        public static Texture2D Key => key ??= BuildKey();
        public static Texture2D Fuse => fuse ??= BuildFuse();
        public static Texture2D GenericItem => genericItem ??= BuildGenericItem();

        public static Texture2D ForItemKind(ItemKind kind) => kind switch
        {
            ItemKind.Flashlight => TorchOn,
            ItemKind.Battery => Battery,
            ItemKind.Key => Key,
            ItemKind.Objective => Fuse,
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

        private static Texture2D BuildFuse() => Create("ui_fuse", p =>
        {
            FillRect(p, 44, 92, 84, 108);
            FillRect(p, 44, 20, 84, 36);
            StrokeRect(p, 48, 36, 80, 92, 4.4f);
            Line(p, new Vector2(64, 36), new Vector2(56, 56), 3.2f);
            Line(p, new Vector2(56, 56), new Vector2(72, 72), 3.2f);
            Line(p, new Vector2(72, 72), new Vector2(64, 92), 3.2f);
        });

        private static Texture2D BuildGenericItem() => Create("ui_item", p =>
        {
            StrokeRect(p, 32, 32, 96, 96, 4.8f);
            Line(p, new Vector2(32, 64), new Vector2(96, 64), 3.2f, 0.6f);
            Line(p, new Vector2(64, 32), new Vector2(64, 96), 3.2f, 0.6f);
        });
    }
}
