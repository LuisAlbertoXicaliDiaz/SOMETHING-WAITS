using SomethingWaits.Inventory;
using SomethingWaits.World;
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
        private static Texture2D redKeycard, blueKeycard, greenKeycard, yellowKeycard, boltCutter, vial, crank, codeNote, cellKey;
        private static Texture2D badgeColor, dartGunColor, fuseColor, batteryColor, torchColor, flareColor, syringeColor, doorWedgeColor, tapeColor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            torchOn = torchOff = battery = crouch = warning = key = blackKeycard = fuse = tool = crowbar = screwdriver = credential = genericItem = dartGun = decoy = null;
            redKeycard = blueKeycard = greenKeycard = yellowKeycard = boltCutter = vial = crank = codeNote = cellKey = null;
            badgeColor = dartGunColor = fuseColor = batteryColor = torchColor = flareColor = syringeColor = doorWedgeColor = tapeColor = null;
        }

        public static Texture2D TorchOn => torchOn ??= BuildTorch(lit: true);
        public static Texture2D TorchOff => torchOff ??= BuildTorch(lit: false);
        public static Texture2D Battery => battery ??= BuildBattery();
        public static Texture2D Crouch => crouch ??= BuildCrouch();
        public static Texture2D Warning => warning ??= BuildWarning();
        public static Texture2D Key => key ??= BuildKey();
        /// <summary>Los de las tarjetas salen de su propio modelo (ArtSource/Props/Tarjetas); si faltaran, el dibujado.</summary>
        private static Texture2D Card(string name) { var t = UnityEngine.Resources.Load<Texture2D>("UI/Tarjetas/" + name); return t != null ? t : null; }
        public static Texture2D BlackKeycard => blackKeycard ??= Card("TarjetaNegra") ?? BuildKeycard("ui_black_keycard", new Color(0.13f, 0.14f, 0.17f), new Color(0.86f, 0.68f, 0.22f));
        public static Texture2D RedKeycard => redKeycard ??= Card("TarjetaRoja") ?? BuildKeycard("ui_red_keycard", new Color(0.78f, 0.13f, 0.11f), new Color(1f, 0.55f, 0.45f));
        public static Texture2D BlueKeycard => blueKeycard ??= Card("TarjetaAzul") ?? BuildKeycard("ui_blue_keycard", new Color(0.13f, 0.34f, 0.86f), new Color(0.55f, 0.78f, 1f));
        public static Texture2D GreenKeycard => greenKeycard ??= Card("TarjetaVerde") ?? BuildKeycard("ui_green_keycard", new Color(0.12f, 0.62f, 0.26f), new Color(0.6f, 1f, 0.62f));
        public static Texture2D YellowKeycard => yellowKeycard ??= Card("TarjetaAmarilla") ?? BuildKeycard("ui_yellow_keycard", new Color(0.95f, 0.76f, 0.10f), new Color(1f, 0.95f, 0.6f));
        public static Texture2D BoltCutter => boltCutter ??= BuildBoltCutter();
        public static Texture2D Vial => vial ??= BuildVial();
        public static Texture2D Crank => crank ??= BuildCrank();
        public static Texture2D CodeNote => codeNote ??= BuildCodeNote();
        public static Texture2D CellKey => cellKey ??= BuildCellKey();
        // Versiones a color para el inventario; las blancas siguen sirviendo para el HUD tintado (linterna, pila).
        public static Texture2D CredentialColor => badgeColor ??= Card("Credencial") ?? BuildBadgeColor();
        public static Texture2D DartGunColor => dartGunColor ??= BuildDartGunColor();
        public static Texture2D FuseColor => fuseColor ??= BuildFuseColor();
        public static Texture2D BatteryColor => batteryColor ??= BuildBatteryColor();
        public static Texture2D TorchColor => torchColor ??= BuildTorchColor();
        public static Texture2D FlareColor => flareColor ??= BuildFlareColor();
        public static Texture2D SyringeColor => syringeColor ??= BuildSyringeColor();
        public static Texture2D DoorWedgeColor => doorWedgeColor ??= BuildDoorWedgeColor();
        public static Texture2D TapeColor => tapeColor ??= BuildTapeColor();

        /// <summary>Icono a color para una casilla del inventario: por papel en la misión y, si no, por tipo.</summary>
        public static Texture2D ForInventory(MissionItemRole role, ItemKind kind) => ForRole(role) ?? kind switch
        {
            ItemKind.Decoy => Decoy,
            ItemKind.DartGun => DartGunColor,
            ItemKind.Credential => CredentialColor,
            ItemKind.Objective => FuseColor,
            ItemKind.Battery => BatteryColor,
            ItemKind.Flashlight => TorchColor,
            ItemKind.Key => RedKeycard,
            ItemKind.Flare => FlareColor,
            ItemKind.Syringe => SyringeColor,
            ItemKind.DoorWedge => DoorWedgeColor,
            ItemKind.VideoTape => TapeColor,
            ItemKind.Shotgun => Shotgun,
            ItemKind.Shells => Shells,
            _ => null,
        };

        /// <summary>Icono a color según el papel del objeto en la misión; null si no tiene uno propio.</summary>
        public static Texture2D ForRole(MissionItemRole role)
        {
            if ((role & MissionItemRole.RedKeycard) != 0) return RedKeycard;
            if ((role & MissionItemRole.BlueKeycard) != 0) return BlueKeycard;
            if ((role & MissionItemRole.GreenKeycard) != 0) return GreenKeycard;
            if ((role & MissionItemRole.YellowKeycard) != 0) return YellowKeycard;
            if ((role & MissionItemRole.BlackKeycard) != 0) return BlackKeycard;
            if ((role & MissionItemRole.Crowbar) != 0) return Crowbar;
            if ((role & MissionItemRole.Screwdriver) != 0) return Screwdriver;
            if ((role & MissionItemRole.BoltCutter) != 0) return BoltCutter;
            if ((role & MissionItemRole.Crank) != 0) return Crank;
            if ((role & MissionItemRole.Vial) != 0) return Vial;
            if ((role & MissionItemRole.CodeNote) != 0) return CodeNote;
            if ((role & MissionItemRole.CellKey) != 0) return CellKey;
            return null;
        }
        private static Texture2D shotgun, shells;
        public static Texture2D Shotgun => shotgun ??= Drawn("Escopeta") ?? BuildDartGun();
        public static Texture2D Shells => shells ??= Drawn("Cartuchos") ?? BuildGenericItem();
        private static Texture2D Drawn(string name) { var t = UnityEngine.Resources.Load<Texture2D>("UI/Objetos/" + name); return t != null ? t : null; }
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
            ItemKind.Flare => FlareColor,
            ItemKind.Syringe => SyringeColor,
            ItemKind.DoorWedge => DoorWedgeColor,
            ItemKind.VideoTape => TapeColor,
            ItemKind.Shotgun => Shotgun,
            ItemKind.Shells => Shells,
            _ => GenericItem,
        };

        internal static Texture2D Create(string name, System.Action<Color[]> draw, bool mips = false)
        {
            var pixels = new Color[Size * Size];
            draw(pixels);
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: mips)
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                ignoreMipmapLimit = true, // la calidad de las texturas no toca los iconos
                filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, // con mipmaps: los que se dibujan muy pequeños
            };
            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: mips);
            return tex;
        }

        private static void Blend(Color[] p, int x, int y, float alpha)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size || alpha <= 0f) return;
            int idx = y * Size + x;
            float a = Mathf.Clamp01(p[idx].a + alpha * (1f - p[idx].a));
            p[idx] = new Color(1f, 1f, 1f, a);
        }

        internal static void FillRect(Color[] p, float x0, float y0, float x1, float y1, float alpha = 1f)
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

        internal static void Line(Color[] p, Vector2 a, Vector2 b, float radius, float alpha = 1f)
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

        internal static void Disc(Color[] p, Vector2 center, float radius, float alpha = 1f)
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

        /// <summary>Tarjeta de acceso a color: el color llena casi todo el icono para distinguirlas de un vistazo.</summary>
        private static Texture2D BuildKeycard(string name, Color body, Color accent) => Create(name, p =>
        {
            var edge = new Color(body.r * 0.45f, body.g * 0.45f, body.b * 0.45f, 1f);
            var hi = Color.Lerp(body, Color.white, 0.28f);
            var white = new Color(0.94f, 0.95f, 0.97f, 1f);
            var gold = new Color(0.98f, 0.80f, 0.30f, 1f);
            // Cuerpo con esquinas redondeadas y borde oscuro.
            RoundRectColor(p, 10, 24, 118, 104, 9f, edge);
            RoundRectColor(p, 14, 28, 114, 100, 6f, body);
            FillRectColor(p, 18, 88, 110, 96, hi);
            // Ranura del cordón, foto, chip y líneas de texto.
            RoundRectColor(p, 54, 90, 74, 95, 2.4f, edge);
            RoundRectColor(p, 20, 38, 50, 76, 3f, white);
            DiscColor(p, new Vector2(35, 63), 7f, new Color(0.45f, 0.48f, 0.55f, 1f));
            RoundRectColor(p, 24, 40, 46, 54, 5f, new Color(0.45f, 0.48f, 0.55f, 1f));
            RoundRectColor(p, 58, 58, 78, 74, 3f, gold);
            FillRectColor(p, 67, 58, 69, 74, new Color(0.75f, 0.58f, 0.18f, 1f));
            FillRectColor(p, 58, 65, 78, 67, new Color(0.75f, 0.58f, 0.18f, 1f));
            FillRectColor(p, 84, 68, 108, 72, white);
            FillRectColor(p, 84, 58, 102, 61, accent);
            FillRectColor(p, 58, 40, 108, 48, accent);
        });

        private static void RoundRectColor(Color[] p, float x0, float y0, float x1, float y1, float r, Color c)
        {
            for (int y = Mathf.Max(0, (int)y0 - 1); y <= Mathf.Min(Size - 1, (int)y1 + 1); y++)
                for (int x = Mathf.Max(0, (int)x0 - 1); x <= Mathf.Min(Size - 1, (int)x1 + 1); x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float qx = Mathf.Max(Mathf.Abs(px - (x0 + x1) * 0.5f) - ((x1 - x0) * 0.5f - r), 0f);
                    float qy = Mathf.Max(Mathf.Abs(py - (y0 + y1) * 0.5f) - ((y1 - y0) * 0.5f - r), 0f);
                    float cov = Mathf.Clamp01(r + 0.5f - Mathf.Sqrt(qx * qx + qy * qy));
                    if (cov > 0f) BlendColor(p, x, y, c, cov);
                }
        }

        private static void DiscColor(Color[] p, Vector2 center, float radius, Color c)
        {
            for (int y = Mathf.Max(0, (int)(center.y - radius - 2)); y <= Mathf.Min(Size - 1, (int)(center.y + radius + 2)); y++)
                for (int x = Mathf.Max(0, (int)(center.x - radius - 2)); x <= Mathf.Min(Size - 1, (int)(center.x + radius + 2)); x++)
                {
                    float cov = Mathf.Clamp01(radius + 0.75f - (new Vector2(x + 0.5f, y + 0.5f) - center).magnitude);
                    if (cov > 0f) BlendColor(p, x, y, c, cov);
                }
        }

        private static void PolyLine(Color[] p, float radius, Color c, params Vector2[] pts)
        {
            for (int i = 0; i < pts.Length - 1; i++) LineColor(p, pts[i], pts[i + 1], radius, c);
        }

        private static Texture2D BuildBoltCutter() => Create("ui_bolt_cutter", p =>
        {
            // Cizalla en diagonal: mandíbulas de acero arriba a la derecha, brazos rojos con puños negros abajo.
            var steel = new Color(0.80f, 0.83f, 0.88f, 1f);
            var steelDark = new Color(0.40f, 0.43f, 0.48f, 1f);
            var red = new Color(0.84f, 0.16f, 0.12f, 1f);
            var grip = new Color(0.10f, 0.10f, 0.12f, 1f);
            PolyLine(p, 4.4f, red, new Vector2(78, 76), new Vector2(40, 30), new Vector2(26, 12));
            PolyLine(p, 4.4f, red, new Vector2(80, 72), new Vector2(54, 26), new Vector2(46, 8));
            LineColor(p, new Vector2(36, 24), new Vector2(25, 10), 6.2f, grip);
            LineColor(p, new Vector2(52, 20), new Vector2(46, 6), 6.2f, grip);
            // Placas y mandíbulas.
            RoundRectColor(p, 72, 66, 92, 86, 4f, steelDark);
            PolyLine(p, 5.2f, steel, new Vector2(84, 80), new Vector2(102, 106), new Vector2(110, 112));
            PolyLine(p, 5.2f, steel, new Vector2(86, 78), new Vector2(110, 98), new Vector2(117, 103));
            LineColor(p, new Vector2(104, 106), new Vector2(112, 100), 1.6f, steelDark);
            DiscColor(p, new Vector2(78, 72), 3.2f, steel);
            DiscColor(p, new Vector2(88, 82), 3.2f, steel);
        });

        private static Texture2D BuildVial() => Create("ui_vial", p =>
        {
            // Vial de muestra: tubo de cristal con líquido verde que brilla, tapón rojo y etiqueta.
            var glass = new Color(0.78f, 0.88f, 0.95f, 0.55f);
            var glassEdge = new Color(0.85f, 0.93f, 1f, 1f);
            var liquid = new Color(0.30f, 1f, 0.42f, 1f);
            var liquidDeep = new Color(0.10f, 0.62f, 0.22f, 1f);
            var cap = new Color(0.82f, 0.16f, 0.14f, 1f);
            DiscColor(p, new Vector2(64, 60), 34f, new Color(0.3f, 1f, 0.45f, 0.10f)); // halo
            RoundRectColor(p, 46, 12, 82, 100, 17f, glassEdge);
            RoundRectColor(p, 50, 16, 78, 98, 13f, glass);
            RoundRectColor(p, 51, 17, 77, 70, 12f, liquidDeep);
            RoundRectColor(p, 54, 20, 74, 68, 10f, liquid);
            FillRectColor(p, 51, 64, 77, 70, liquid);
            DiscColor(p, new Vector2(60, 40), 3f, new Color(0.85f, 1f, 0.88f, 1f));
            DiscColor(p, new Vector2(68, 52), 2.2f, new Color(0.85f, 1f, 0.88f, 1f));
            FillRectColor(p, 55, 74, 58, 94, new Color(1f, 1f, 1f, 0.55f)); // brillo del cristal
            RoundRectColor(p, 50, 76, 78, 88, 2f, new Color(0.95f, 0.93f, 0.86f, 1f)); // etiqueta
            FillRectColor(p, 54, 81, 72, 83, new Color(0.25f, 0.25f, 0.3f, 1f));
            RoundRectColor(p, 42, 98, 86, 118, 4f, cap);
            for (int x = 47; x <= 81; x += 6) FillRectColor(p, x, 100, x + 2, 116, new Color(0.6f, 0.1f, 0.08f, 1f));
        });

        private static Texture2D BuildCrank() => Create("ui_crank", p =>
        {
            // Manivela en L: cubo cuadrado de acero, brazo y empuñadura de goma negra.
            var steel = new Color(0.78f, 0.81f, 0.86f, 1f);
            var steelDark = new Color(0.38f, 0.41f, 0.46f, 1f);
            var rubber = new Color(0.12f, 0.12f, 0.14f, 1f);
            var orange = new Color(0.95f, 0.55f, 0.12f, 1f);
            RoundRectColor(p, 14, 74, 42, 102, 4f, steelDark);
            RoundRectColor(p, 18, 78, 38, 98, 3f, steel);
            RoundRectColor(p, 23, 83, 33, 93, 1.5f, steelDark); // encaje cuadrado
            LineColor(p, new Vector2(36, 84), new Vector2(92, 44), 6f, steel);
            LineColor(p, new Vector2(38, 88), new Vector2(92, 49), 1.6f, new Color(1f, 1f, 1f, 0.6f));
            DiscColor(p, new Vector2(92, 44), 9f, steelDark);
            LineColor(p, new Vector2(92, 44), new Vector2(104, 14), 8.5f, rubber);
            LineColor(p, new Vector2(95, 38), new Vector2(98, 30), 9f, orange);
        });

        private static Texture2D BuildCellKey() => Create("ui_cell_key", p =>
        {
            // Llave antigua de hierro: anilla redonda con su agujero, caña y paletón dentado.
            var iron = new Color(0.72f, 0.66f, 0.55f, 1f);
            var dark = new Color(0.30f, 0.26f, 0.21f, 1f);
            var shine = new Color(1f, 0.97f, 0.88f, 0.55f);
            LineColor(p, new Vector2(52, 78), new Vector2(104, 26), 7.5f, dark);
            DiscColor(p, new Vector2(38, 92), 27f, dark);
            DiscColor(p, new Vector2(38, 92), 23f, iron);
            LineColor(p, new Vector2(52, 78), new Vector2(104, 26), 5f, iron);
            foreach (float t in new[] { 0.66f, 0.82f, 0.98f })
            {
                var at = Vector2.Lerp(new Vector2(52, 78), new Vector2(104, 26), t);
                LineColor(p, at, at + new Vector2(-14f, -14f), 5f, dark);
                LineColor(p, at, at + new Vector2(-12f, -12f), 3f, iron);
            }
            LineColor(p, new Vector2(56, 78), new Vector2(100, 34), 1.4f, shine);
            DiscColor(p, new Vector2(38, 92), 13f, dark);
            for (int y = 0; y < Size; y++) // el agujero de la anilla se ve a través
                for (int x = 0; x < Size; x++)
                    if ((new Vector2(x, y) - new Vector2(38, 92)).sqrMagnitude < 100f) p[y * Size + x] = Color.clear;
        });

        private static Texture2D BuildCodeNote() => Create("ui_code_note", p =>
        {
            // Hoja arrancada con renglones y cuatro cifras en rojo, la última rodeada.
            var paper = new Color(0.95f, 0.92f, 0.82f, 1f);
            var shade = new Color(0.72f, 0.68f, 0.56f, 1f);
            var ink = new Color(0.25f, 0.3f, 0.5f, 1f);
            var red = new Color(0.85f, 0.15f, 0.12f, 1f);
            RoundRectColor(p, 24, 12, 106, 114, 3f, shade);
            RoundRectColor(p, 22, 14, 102, 116, 3f, paper);
            for (int x = 22; x < 102; x += 8) DiscColor(p, new Vector2(x + 4, 116), 3.6f, shade); // borde arrancado
            for (int y = 26; y <= 98; y += 12) FillRectColor(p, 30, y, 94, y + 1, new Color(0.55f, 0.65f, 0.85f, 0.6f));
            FillRectColor(p, 32, 88, 76, 91, ink);
            FillRectColor(p, 32, 76, 64, 79, ink);
            // Cifras rojas a trazos.
            float bx = 32f, by = 40f;
            // «4 7 1 8» en siete segmentos: a arriba, b/c derecha, d abajo, e/f izquierda, g centro.
            foreach (string segs in new[] { "fgbc", "abc", "bc", "abcdefg" })
            {
                Vector2 tl = new(bx, by + 18), tr = new(bx + 9, by + 18), ml = new(bx, by + 9), mr = new(bx + 9, by + 9), bl = new(bx, by), br = new(bx + 9, by);
                foreach (char c in segs)
                {
                    var (a, b) = c switch { 'a' => (tl, tr), 'b' => (tr, mr), 'c' => (mr, br), 'd' => (bl, br), 'e' => (ml, bl), 'f' => (tl, ml), _ => (ml, mr) };
                    LineColor(p, a, b, 2.1f, red);
                }
                bx += 15f;
            }
            for (int a = 0; a < 40; a++)
            {
                float t0 = a / 40f * Mathf.PI * 2f, t1 = (a + 1) / 40f * Mathf.PI * 2f;
                LineColor(p, new Vector2(82 + Mathf.Cos(t0) * 12f, 49 + Mathf.Sin(t0) * 15f), new Vector2(82 + Mathf.Cos(t1) * 12f, 49 + Mathf.Sin(t1) * 15f), 1.6f, red);
            }
            RoundRectColor(p, 52, 106, 76, 120, 1f, new Color(0.9f, 0.85f, 0.6f, 0.7f)); // celo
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
            // Mono de cuerda sentado, de frente: pelo oscuro, cara rosada, ojos con aro rojo, dientes, chaleco amarillo y pantalón de rayas.
            var fur = new Color(0.20f, 0.14f, 0.12f, 1f);
            var furLight = new Color(0.34f, 0.24f, 0.20f, 1f);
            var face = new Color(0.90f, 0.70f, 0.62f, 1f);
            var lip = new Color(0.96f, 0.78f, 0.70f, 1f);
            var ear = new Color(0.84f, 0.50f, 0.40f, 1f);
            var red = new Color(0.74f, 0.13f, 0.12f, 1f);
            var vest = new Color(0.90f, 0.70f, 0.20f, 1f);
            var cloth = new Color(0.92f, 0.88f, 0.80f, 1f);
            var gold = new Color(0.98f, 0.80f, 0.34f, 1f);
            var goldDark = new Color(0.62f, 0.44f, 0.14f, 1f);
            // Piernas abiertas, con rayas, y pies.
            foreach (float s in new[] { -1f, 1f })
            {
                Vector2 hip = new(64 + s * 8, 24), foot = new(64 + s * 42, 14);
                LineColor(p, hip, foot, 9f, cloth);
                for (int i = 0; i < 5; i++)
                {
                    var at = Vector2.Lerp(hip, foot, 0.10f + i * 0.21f);
                    LineColor(p, at + new Vector2(s * 2f, 8f), at - new Vector2(s * 2f, 8f), 1.7f, red);
                }
                DiscColor(p, foot + new Vector2(s * 9f, -1f), 7f, fur);
                for (int i = 0; i < 3; i++) DiscColor(p, foot + new Vector2(s * (10f + i * 2.5f), -6f + i * 4f), 2.4f, ear);
            }
            // Cuerpo, chaleco y botones.
            DiscColor(p, new Vector2(64, 44), 20f, fur);
            RoundRectColor(p, 47, 24, 81, 56, 8f, vest);
            DiscColor(p, new Vector2(64, 58), 9f, fur);
            DiscColor(p, new Vector2(64, 40), 3f, red);
            DiscColor(p, new Vector2(64, 30), 3f, red);
            // Brazos y platillos.
            foreach (float s in new[] { -1f, 1f })
            {
                LineColor(p, new Vector2(64 + s * 18, 52), new Vector2(64 + s * 34, 40), 6f, fur);
                DiscColor(p, new Vector2(64 + s * 38, 42), 15f, goldDark);
                DiscColor(p, new Vector2(64 + s * 38, 42), 13f, gold);
                DiscColor(p, new Vector2(64 + s * 38, 42), 8f, goldDark);
                DiscColor(p, new Vector2(64 + s * 38, 42), 7f, gold);
                DiscColor(p, new Vector2(64 + s * 38, 42), 2.8f, goldDark);
            }
            // Cabeza: orejas, cara, ojos y la risa.
            foreach (float s in new[] { -1f, 1f })
            {
                DiscColor(p, new Vector2(64 + s * 28, 95), 9.5f, ear);
                DiscColor(p, new Vector2(64 + s * 28, 95), 5f, new Color(0.64f, 0.32f, 0.26f, 1f));
            }
            DiscColor(p, new Vector2(64, 96), 25.5f, furLight);
            DiscColor(p, new Vector2(64, 95), 24f, fur);
            DiscColor(p, new Vector2(56, 98), 12f, face);
            DiscColor(p, new Vector2(72, 98), 12f, face);
            RoundRectColor(p, 50, 78, 78, 98, 5f, face);
            foreach (float s in new[] { -1f, 1f })
            {
                var at = new Vector2(64 + s * 8.5f, 99);
                DiscColor(p, at, 7.6f, fur);
                DiscColor(p, at, 6.4f, cloth);
                DiscColor(p, at, 4.8f, red);
                DiscColor(p, at, 3.8f, cloth);
                DiscColor(p, at, 2.2f, Color.black);
            }
            RoundRectColor(p, 42, 70, 86, 89, 9f, lip);
            RoundRectColor(p, 46, 74, 82, 85, 5f, new Color(0.30f, 0.05f, 0.05f, 1f));
            RoundRectColor(p, 48, 75, 80, 84, 4f, cloth);
            for (int i = 0; i < 5; i++) FillRectColor(p, 53 + i * 5, 75, 54 + i * 5, 84, red);
        });

        private static Texture2D BuildBadgeColor() => Create("ui_badge_color", p =>
        {
            // Credencial colgada: cinta azul, pinza metálica, tarjeta blanca con cabecera naranja, foto y código de barras.
            var strap = new Color(0.16f, 0.36f, 0.82f, 1f);
            var clip = new Color(0.78f, 0.80f, 0.86f, 1f);
            var card = new Color(0.95f, 0.95f, 0.93f, 1f);
            var edge = new Color(0.42f, 0.44f, 0.50f, 1f);
            var head = new Color(0.95f, 0.50f, 0.12f, 1f);
            var ink = new Color(0.16f, 0.17f, 0.20f, 1f);
            LineColor(p, new Vector2(40, 124), new Vector2(58, 98), 5f, strap);
            LineColor(p, new Vector2(88, 124), new Vector2(70, 98), 5f, strap);
            RoundRectColor(p, 56, 90, 72, 102, 3f, clip);
            RoundRectColor(p, 28, 10, 100, 94, 7f, edge);
            RoundRectColor(p, 31, 13, 97, 91, 5f, card);
            RoundRectColor(p, 31, 72, 97, 91, 5f, head);
            FillRectColor(p, 31, 72, 97, 78, head);
            RoundRectColor(p, 58, 83, 70, 87, 2f, edge); // ranura
            RoundRectColor(p, 38, 40, 60, 66, 3f, new Color(0.62f, 0.68f, 0.76f, 1f));
            DiscColor(p, new Vector2(49, 58), 5.5f, new Color(0.35f, 0.38f, 0.45f, 1f));
            RoundRectColor(p, 41, 41, 57, 51, 5f, new Color(0.35f, 0.38f, 0.45f, 1f));
            FillRectColor(p, 66, 60, 92, 63, ink);
            FillRectColor(p, 66, 52, 86, 54, new Color(0.5f, 0.52f, 0.56f, 1f));
            FillRectColor(p, 66, 45, 90, 47, new Color(0.5f, 0.52f, 0.56f, 1f));
            for (int k = 0; k < 15; k++) FillRectColor(p, 38 + k * 3.6f, 20, 38 + k * 3.6f + (k % 3 == 0 ? 2.2f : 1.1f), 32, ink);
        });

        private static Texture2D BuildDartGunColor() => Create("ui_dart_gun_color", p =>
        {
            // Lanzadardos de perfil: cuerpo gris oscuro, bombona naranja, cañón de acero, empuñadura de goma y un dardo de plumas rojas.
            var body = new Color(0.30f, 0.32f, 0.36f, 1f);
            var bodyHi = new Color(0.48f, 0.50f, 0.56f, 1f);
            var steel = new Color(0.80f, 0.83f, 0.88f, 1f);
            var grip = new Color(0.12f, 0.12f, 0.14f, 1f);
            var tank = new Color(0.95f, 0.50f, 0.12f, 1f);
            var red = new Color(0.86f, 0.16f, 0.14f, 1f);
            LineColor(p, new Vector2(62, 76), new Vector2(112, 76), 3.2f, steel);
            RoundRectColor(p, 108, 71, 116, 81, 1.5f, body);
            LineColor(p, new Vector2(64, 62), new Vector2(96, 62), 5.5f, tank);
            DiscColor(p, new Vector2(97, 62), 5.5f, new Color(0.75f, 0.36f, 0.08f, 1f));
            RoundRectColor(p, 24, 64, 70, 86, 5f, body);
            FillRectColor(p, 28, 80, 66, 83, bodyHi);
            RoundRectColor(p, 40, 86, 60, 92, 2f, grip); // mira
            LineColor(p, new Vector2(44, 64), new Vector2(34, 30), 8f, grip);
            StrokeRectColor(p, 48, 50, 62, 64, 2.6f, body); // guardamonte
            LineColor(p, new Vector2(54, 62), new Vector2(56, 54), 1.8f, steel);
            // Dardo saliendo.
            LineColor(p, new Vector2(116, 76), new Vector2(124, 76), 1.4f, steel);
            DiscColor(p, new Vector2(120, 76), 2.6f, red);
        });

        private static Texture2D BuildFuseColor() => Create("ui_fuse_color", p =>
        {
            // Fusible de cartucho: casquillos de latón, cuerpo cerámico blanco con banda roja y lámina a la vista.
            var brass = new Color(0.90f, 0.70f, 0.26f, 1f);
            var brassDark = new Color(0.62f, 0.44f, 0.12f, 1f);
            var ceramic = new Color(0.93f, 0.92f, 0.88f, 1f);
            var red = new Color(0.84f, 0.16f, 0.13f, 1f);
            RoundRectColor(p, 36, 26, 92, 102, 8f, new Color(0.55f, 0.55f, 0.52f, 1f));
            RoundRectColor(p, 39, 28, 89, 100, 6f, ceramic);
            FillRectColor(p, 39, 58, 89, 70, red);
            RoundRectColor(p, 50, 40, 78, 54, 3f, new Color(0.18f, 0.2f, 0.24f, 1f)); // ventana
            LineColor(p, new Vector2(52, 47), new Vector2(76, 47), 1.4f, new Color(0.95f, 0.85f, 0.5f, 1f));
            RoundRectColor(p, 32, 98, 96, 116, 4f, brassDark);
            RoundRectColor(p, 34, 100, 94, 114, 3f, brass);
            RoundRectColor(p, 32, 12, 96, 30, 4f, brassDark);
            RoundRectColor(p, 34, 14, 94, 28, 3f, brass);
            FillRectColor(p, 40, 106, 88, 108, new Color(1f, 0.9f, 0.6f, 1f));
        });

        private static Texture2D BuildBatteryColor() => Create("ui_battery_color", p =>
        {
            // Pila grande: cuerpo negro, franja naranja con el rayo y polo de acero.
            var black = new Color(0.26f, 0.27f, 0.31f, 1f);
            var orange = new Color(0.98f, 0.55f, 0.10f, 1f);
            var steel = new Color(0.80f, 0.83f, 0.88f, 1f);
            RoundRectColor(p, 34, 14, 94, 104, 9f, black);
            RoundRectColor(p, 34, 62, 94, 104, 9f, orange);
            FillRectColor(p, 34, 62, 94, 70, orange);
            RoundRectColor(p, 52, 104, 76, 114, 3f, steel);
            LineColor(p, new Vector2(70, 98), new Vector2(58, 82), 3f, black);
            LineColor(p, new Vector2(58, 82), new Vector2(70, 80), 3f, black);
            LineColor(p, new Vector2(70, 80), new Vector2(60, 66), 3f, black);
            FillRectColor(p, 40, 24, 46, 54, new Color(1f, 1f, 1f, 0.25f));
        });

        private static Texture2D BuildTorchColor() => Create("ui_torch_color", p =>
        {
            // Linterna en diagonal: cuerpo negro, anillo amarillo, cristal encendido y haz de luz.
            var body = new Color(0.40f, 0.43f, 0.50f, 1f);
            var yellow = new Color(0.98f, 0.78f, 0.15f, 1f);
            var lens = new Color(1f, 0.97f, 0.80f, 1f);
            for (int k = 0; k < 6; k++) LineColor(p, new Vector2(82, 82), new Vector2(122 - k * 3, 106 + k * 4), 6f - k * 0.6f, new Color(1f, 0.95f, 0.7f, 0.10f));
            LineColor(p, new Vector2(20, 20), new Vector2(66, 66), 10f, body);
            LineColor(p, new Vector2(30, 30), new Vector2(52, 52), 10.5f, new Color(0.16f, 0.16f, 0.19f, 1f)); // goma
            for (int k = 0; k < 4; k++) LineColor(p, new Vector2(30 + k * 6, 36 + k * 6), new Vector2(36 + k * 6, 30 + k * 6), 1.3f, body);
            LineColor(p, new Vector2(58, 64), new Vector2(76, 82), 2f, new Color(0.75f, 0.78f, 0.85f, 1f)); // brillo del metal
            LineColor(p, new Vector2(64, 64), new Vector2(84, 84), 15f, body);
            LineColor(p, new Vector2(80, 80), new Vector2(86, 86), 16f, yellow);
            DiscColor(p, new Vector2(88, 88), 12.5f, lens);
            DiscColor(p, new Vector2(85, 91), 4f, Color.white);
            RoundRectColor(p, 40, 40, 48, 48, 2f, yellow); // botón
        });

        private static Texture2D BuildFlareColor() => Create("ui_flare_color", p =>
        {
            // Bengala de emergencia en diagonal: mitad inferior roja, mitad superior blanca, tapa negra y chispa roja.
            var red = new Color(0.86f, 0.14f, 0.12f, 1f);
            var white = new Color(0.94f, 0.94f, 0.92f, 1f);
            var cap = new Color(0.14f, 0.14f, 0.16f, 1f);
            var flame = new Color(1f, 0.36f, 0.16f, 1f);
            var core = new Color(1f, 0.92f, 0.72f, 1f);
            LineColor(p, new Vector2(22, 22), new Vector2(58, 58), 11f, red);
            LineColor(p, new Vector2(58, 58), new Vector2(90, 90), 11f, white);
            LineColor(p, new Vector2(90, 90), new Vector2(98, 98), 11.5f, cap);
            LineColor(p, new Vector2(18, 18), new Vector2(24, 24), 11.5f, cap);
            // Franja roja de aviso sobre la zona blanca.
            LineColor(p, new Vector2(68, 68), new Vector2(74, 74), 11.2f, red);
            // Chispa encendida en la punta superior.
            DiscColor(p, new Vector2(104, 104), 10f, new Color(1f, 0.25f, 0.12f, 0.45f));
            DiscColor(p, new Vector2(104, 104), 6.2f, flame);
            DiscColor(p, new Vector2(104, 104), 3.0f, core);
        });

        private static Texture2D BuildSyringeColor() => Create("ui_syringe_color", p =>
        {
            // Jeringa de adrenalina en diagonal: émbolo, cuerpo de vidrio con líquido verde/ámbar y aguja de acero.
            var steel = new Color(0.84f, 0.88f, 0.92f, 1f);
            var glass = new Color(0.74f, 0.84f, 0.88f, 0.85f);
            var fluid = new Color(0.20f, 0.88f, 0.46f, 1f);
            var cap = new Color(0.18f, 0.20f, 0.24f, 1f);
            LineColor(p, new Vector2(92, 92), new Vector2(114, 114), 2.2f, steel); // aguja
            LineColor(p, new Vector2(82, 82), new Vector2(92, 92), 6f, cap);       // boquilla
            LineColor(p, new Vector2(40, 40), new Vector2(82, 82), 11f, glass);    // cilindro
            LineColor(p, new Vector2(46, 46), new Vector2(76, 76), 8f, fluid);     // adrenalina
            LineColor(p, new Vector2(36, 44), new Vector2(44, 36), 4.5f, cap);     // pestaña
            LineColor(p, new Vector2(22, 22), new Vector2(40, 40), 4.2f, steel);   // émbolo
            LineColor(p, new Vector2(15, 29), new Vector2(29, 15), 4.5f, cap);     // tope
        });

        private static Texture2D BuildDoorWedgeColor() => Create("ui_door_wedge_color", p =>
        {
            // Cuña de goma naranja/negra vista de perfil: triángulo sólido con estrías antideslizantes.
            var orange = new Color(0.88f, 0.34f, 0.12f, 1f);
            var dark = new Color(0.20f, 0.18f, 0.18f, 1f);
            var hi = new Color(0.98f, 0.54f, 0.28f, 1f);
            for (int x = 18; x <= 110; x++)
            {
                float t = (x - 18f) / 92f;
                int top = Mathf.RoundToInt(34f + t * 54f);
                for (int y = 30; y <= top; y++)
                    BlendColor(p, x, y, y < 38 ? dark : orange, 1f);
                BlendColor(p, x, top, hi, 1f);
                if (top - 1 >= 38) BlendColor(p, x, top - 1, hi, 1f);
            }
            for (int k = 0; k < 4; k++)
            {
                float x = 44f + k * 16f;
                float y = 46f + k * 9f;
                LineColor(p, new Vector2(x, y), new Vector2(x + 7f, y + 4f), 2.2f, dark);
            }
        });

        private static Texture2D BuildTapeColor() => Create("ui_tape_color", p =>
        {
            // Cinta VHS de frente: carcasa, dos ventanas con su carrete y la etiqueta en medio.
            Color shell = new(0.20f, 0.20f, 0.22f), edge = new(0.42f, 0.42f, 0.45f), window = new(0.07f, 0.06f, 0.06f), reel = new(0.80f, 0.78f, 0.72f), label = new(0.86f, 0.82f, 0.68f), ink = new(0.62f, 0.16f, 0.12f);
            void Fill(int x0, int y0, int x1, int y1, Color c) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) BlendColor(p, x, y, c, 1f); }
            Fill(10, 32, 118, 96, edge);
            Fill(13, 35, 115, 93, shell);
            Fill(18, 46, 43, 84, window);
            Fill(85, 46, 110, 84, window);
            foreach (int cx in new[] { 33, 95 })
                for (int y = -10; y <= 10; y++)
                    for (int x = -10; x <= 10; x++)
                        if (x * x + y * y <= 90 && x * x + y * y > 18) BlendColor(p, cx + x, 65 + y, reel, 1f);
            Fill(47, 44, 81, 86, label);
            Fill(47, 76, 81, 86, ink);
            for (int k = 0; k < 3; k++) Fill(51, 52 + k * 7, 77 - k * 5, 53 + k * 7, new Color(0.25f, 0.23f, 0.22f));
        });

        private static Texture2D BuildGenericItem() => Create("ui_item", p =>
        {
            StrokeRect(p, 32, 32, 96, 96, 4.8f);
            Line(p, new Vector2(32, 64), new Vector2(96, 64), 3.2f, 0.6f);
            Line(p, new Vector2(64, 32), new Vector2(64, 96), 3.2f, 0.6f);
        });
    }
}
