using System.IO;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Genera texturas botánicas de alta calidad por código (hojas con nervaduras y mapa normal,
    /// frondas de helecho pinnadas, tallo fibroso y sustrato de tierra húmeda) dentro de Textures/Lab.
    /// </summary>
    internal static class BotanicalTextures
    {
        private const int LeafSize = 512;
        private const int TileSize = 512;

        private static readonly string[] RequiredFiles =
        {
            "plant_leaf_color.png", "plant_leaf_dry_color.png", "plant_leaf_normal.png", "plant_leaf_mask.png",
            "plant_fern_color.png", "plant_fern_dry_color.png", "plant_fern_normal.png", "plant_fern_mask.png",
            "soil_color.png", "soil_normal.png", "soil_mask.png",
            "stem_color.png", "stem_normal.png",
        };

        public static void EnsureGenerated(bool force = false)
        {
            string folder = LabMaterials.TextureFolder;
            Directory.CreateDirectory(folder);
            if (!force && AllExist(folder)) return;

            GenerateBroadLeaf(folder);
            GenerateFernFrond(folder);
            GenerateSoil(folder);
            GenerateStem(folder);
        }

        private static bool AllExist(string folder)
        {
            foreach (string file in RequiredFiles)
                if (!File.Exists(Path.Combine(folder, file))) return false;
            return true;
        }

        // ---------------- Hoja tropical ancha (viva + seca + normal + mask) ----------------

        private static void GenerateBroadLeaf(string folder)
        {
            int n = LeafSize;
            var liveCol = new Color[n * n];
            var dryCol = new Color[n * n];
            var mask = new Color[n * n];
            var height = new float[n * n];

            for (int y = 0; y < n; y++)
            {
                float v = (y + 0.5f) / n; // 0 = pecíolo, 1 = punta
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n;
                    float dx = (u - 0.5f) * 2f; // -1..1
                    float adx = Mathf.Abs(dx);

                    // Forma orgánica de hoja tropical: pecíolo corto + lámina ovada-lanceolada + punta acuminada.
                    float edgeNoise = (Fbm(v * 7.5f + 1.3f, Mathf.Sign(dx) * 2.1f + 4.7f, 3) - 0.5f) * 0.08f;
                    float serrate = Mathf.Sin(v * 34f) * 0.018f * Mathf.SmoothStep(0.12f, 0.35f, v) * Mathf.SmoothStep(0.96f, 0.72f, v);
                    float bladeWidth;
                    if (v < 0.09f)
                    {
                        // Pecíolo delgado en la base.
                        bladeWidth = Mathf.Lerp(0.045f, 0.075f, v / 0.09f);
                    }
                    else
                    {
                        float t = (v - 0.09f) / 0.91f;
                        // Curva orgánica ancha abajo-centro y punta fina arriba.
                        float baseCurve = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI), 0.72f);
                        float fullness = Mathf.Lerp(1.12f, 0.52f, Mathf.Pow(t, 1.35f));
                        bladeWidth = Mathf.Clamp01(baseCurve * fullness * 0.94f + edgeNoise + serrate);
                        if (t > 0.88f) bladeWidth *= Mathf.SmoothStep(1f, 0.88f, t);
                    }

                    // Ligera asimetría natural en el nervio central.
                    float midCurve = Mathf.Sin(v * Mathf.PI) * 0.025f;
                    float distFromMid = Mathf.Abs(dx - midCurve);
                    float signedDist = bladeWidth - distFromMid;
                    float alphaLive = Mathf.Clamp01(signedDist * 42f);

                    // Borde ligeramente dañado/mordido en la versión seca.
                    float dryBite = Fbm(u * 9.5f + 8.1f, v * 9.5f + 3.4f, 3);
                    float dryEdge = signedDist - (dryBite > 0.68f ? (dryBite - 0.68f) * 0.38f : 0f);
                    float alphaDry = Mathf.Clamp01(dryEdge * 40f);

                    // Nervio central (más grueso en la base, se afina hacia la punta).
                    float midThick = Mathf.Lerp(0.055f, 0.008f, v);
                    float midVein = Mathf.Exp(-Mathf.Pow(distFromMid / Mathf.Max(0.004f, midThick), 2f));

                    // Venas laterales arqueadas (7-8 pares) que nacen del nervio central y suben hacia el borde.
                    float sideVein = 0f;
                    float microVein = 0f;
                    if (v > 0.09f && bladeWidth > 0.06f)
                    {
                        float relX = distFromMid / Mathf.Max(0.08f, bladeWidth);
                        // Coordenada curva a lo largo de la lámina siguiendo el arco de las venas.
                        float veinPhase = (v - 0.09f) * 8.2f - Mathf.Pow(relX, 1.18f) * 1.45f;
                        float frac = Mathf.Abs(veinPhase - Mathf.Round(veinPhase));
                        float veinW = Mathf.Lerp(0.055f, 0.022f, relX) * Mathf.Lerp(1.1f, 0.55f, v);
                        sideVein = Mathf.Exp(-Mathf.Pow(frac / Mathf.Max(0.008f, veinW), 2f))
                            * Mathf.SmoothStep(0.02f, 0.12f, relX)
                            * Mathf.SmoothStep(1.0f, 0.80f, relX)
                            * Mathf.SmoothStep(0.97f, 0.85f, v);

                        // Red fina de venillas secundarias.
                        float cell = Fbm(u * 26f + 1.5f, v * 26f + 2.3f, 3);
                        microVein = Mathf.Clamp01((cell - 0.45f) * 2.4f) * 0.25f;
                    }

                    // Relieve de la hoja: nervio sobresale, venas laterales forman canales/crestas y la lámina se abomba ligeramente entre venas.
                    float pillow = Mathf.Sin(Mathf.Clamp01(distFromMid / Mathf.Max(0.05f, bladeWidth)) * Mathf.PI) * 0.22f;
                    float hVal = 0.5f + midVein * 0.34f + sideVein * 0.16f + pillow * 0.12f + microVein * 0.06f;
                    height[y * n + x] = hVal;

                    // Coloración viva realista: verde selva profundo con clorofila luminosa, venas verde-lima y manchas orgánicas.
                    float mottle = Fbm(u * 6.5f + 2.7f, v * 6.5f + 5.1f, 4);
                    float fine = Fbm(u * 22f + 9.2f, v * 22f + 1.8f, 3);
                    var deepGreen = new Color(0.075f, 0.22f, 0.065f);
                    var richGreen = new Color(0.145f, 0.36f, 0.105f);
                    var freshTip = new Color(0.24f, 0.46f, 0.13f);
                    var veinCol = new Color(0.32f, 0.52f, 0.17f);
                    var spotDark = new Color(0.055f, 0.12f, 0.045f);

                    Color c = Color.Lerp(deepGreen, richGreen, Mathf.Clamp01(mottle * 1.25f - 0.1f));
                    c = Color.Lerp(c, freshTip, Mathf.SmoothStep(0.55f, 0.98f, v) * 0.42f);
                    c = Color.Lerp(c, veinCol, Mathf.Clamp01(midVein * 0.85f + sideVein * 0.58f));
                    // Ligero oscurecimiento en el borde y manchitas sutiles de humedad.
                    float edgeShade = Mathf.SmoothStep(0.65f, 1.0f, distFromMid / Mathf.Max(0.05f, bladeWidth));
                    c = Color.Lerp(c, spotDark, edgeShade * 0.28f + Mathf.Clamp01((fine - 0.66f) * 2.5f) * 0.32f);
                    // Base del pecíolo ligeramente más pálida/fibrosa.
                    if (v < 0.12f) c = Color.Lerp(new Color(0.16f, 0.26f, 0.09f), c, v / 0.12f);

                    // Coloración seca/marchita: ocre, oliva apagado y bordes necróticos.
                    var dryBase = new Color(0.36f, 0.28f, 0.11f);
                    var dryLight = new Color(0.50f, 0.38f, 0.15f);
                    var dryRot = new Color(0.18f, 0.12f, 0.06f);
                    Color cd = Color.Lerp(dryBase, dryLight, mottle);
                    cd = Color.Lerp(cd, new Color(0.54f, 0.44f, 0.19f), Mathf.Clamp01(midVein * 0.65f + sideVein * 0.4f));
                    cd = Color.Lerp(cd, dryRot, Mathf.Clamp01(edgeShade * 0.55f + (fine - 0.52f) * 1.6f));

                    // Mantener RGB útil incluso fuera del recorte para evitar halos negros en mipmaps.
                    liveCol[y * n + x] = new Color(c.r, c.g, c.b, alphaLive);
                    dryCol[y * n + x] = new Color(cd.r, cd.g, cd.b, alphaDry);

                    // Mask URP: R=metallic (0), G=occlusion, A=smoothness (cera natural en la lámina, mate en venas).
                    float ao = Mathf.Clamp01(0.74f + midVein * 0.10f - edgeShade * 0.14f + (fine - 0.5f) * 0.15f);
                    float smooth = Mathf.Clamp01(0.46f - midVein * 0.16f - sideVein * 0.10f + (mottle - 0.5f) * 0.16f);
                    mask[y * n + x] = new Color(0f, ao, 0f, smooth);
                }
            }

            SavePng(Path.Combine(folder, "plant_leaf_color.png"), n, liveCol);
            SavePng(Path.Combine(folder, "plant_leaf_dry_color.png"), n, dryCol);
            SavePng(Path.Combine(folder, "plant_leaf_mask.png"), n, mask);
            SavePng(Path.Combine(folder, "plant_leaf_normal.png"), n, BuildNormalMap(height, n, 3.6f, tiled: false));
        }

        // ---------------- Fronda de helecho pinnada (viva + seca + normal + mask) ----------------

        private static void GenerateFernFrond(string folder)
        {
            int n = LeafSize;
            var liveCol = new Color[n * n];
            var dryCol = new Color[n * n];
            var mask = new Color[n * n];
            var height = new float[n * n];

            const int pairs = 15;
            for (int y = 0; y < n; y++)
            {
                float v = (y + 0.5f) / n;
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n;
                    float dx = (u - 0.5f) * 2f; // -1..1
                    float adx = Mathf.Abs(dx);

                    // Raquis central muy fino y ligeramente curvo.
                    float rachisX = Mathf.Sin(v * Mathf.PI) * 0.022f;
                    float rx = dx - rachisX;
                    float arx = Mathf.Abs(rx);
                    float rachisHalf = Mathf.Lerp(0.032f, 0.006f, v);
                    float rachisDist = rachisHalf - arx;

                    // Envolvente general de la fronda (ancha abajo-medio, estrecha arriba).
                    float env = v < 0.07f
                        ? 0f
                        : Mathf.Pow(Mathf.Sin(Mathf.Clamp01((v - 0.05f) / 0.95f) * Mathf.PI), 0.62f) * Mathf.Lerp(1.06f, 0.42f, v);

                    float pinnaDist = -1f;
                    float pinnaVein = 0f;
                    if (v > 0.06f && v < 0.985f && env > 0.04f)
                    {
                        // Ligero desfase alterno entre lado izquierdo y derecho (como helechos reales!).
                        float sideOffset = rx >= 0f ? 0.22f : 0f;
                        float pIdx = (v - 0.07f) * pairs + sideOffset;
                        float nearest = Mathf.Round(pIdx);
                        if (nearest >= 0f && nearest < pairs)
                        {
                            float baseV = 0.07f + (nearest - sideOffset) / pairs;
                            float pLen = Mathf.Clamp01(env * 0.95f);
                            // Cada foliolo sale inclinado hacia adelante (+v) y ligeramente arqueado.
                            float along = arx / Mathf.Max(0.06f, pLen);
                            float targetV = baseV + along * (0.042f + 0.028f * pLen) - along * along * 0.012f;
                            float dv = Mathf.Abs(v - targetV);

                            // Forma de cada foliolo: más ancho cerca de la base, dentado fino y punta aguzada.
                            float lobe = Mathf.Sin(along * 18f) * 0.0045f * Mathf.SmoothStep(0.05f, 0.25f, along);
                            float pWidth = (0.024f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(along) * Mathf.PI), 0.55f) * Mathf.Lerp(1.1f, 0.45f, along) + lobe)
                                * Mathf.Lerp(1.05f, 0.65f, v);
                            if (along >= 0f && along <= 1.02f)
                            {
                                pinnaDist = pWidth - dv;
                                pinnaVein = Mathf.Exp(-Mathf.Pow(dv / 0.0045f, 2f)) * Mathf.SmoothStep(1f, 0.15f, along);
                            }
                        }
                    }

                    // Punta terminal del helecho.
                    float tipDist = v > 0.90f ? (0.08f * (1f - (v - 0.90f) / 0.10f) - arx) : -1f;

                    float bestDist = Mathf.Max(rachisDist, Mathf.Max(pinnaDist, tipDist));
                    float alpha = Mathf.Clamp01(bestDist * 55f);

                    float noise = Fbm(u * 12f + 4.3f, v * 12f + 7.2f, 3);
                    float fine = Fbm(u * 28f + 1.1f, v * 28f + 3.9f, 2);

                    float rachisH = Mathf.Exp(-Mathf.Pow(arx / Mathf.Max(0.005f, rachisHalf), 2f));
                    height[y * n + x] = 0.5f + rachisH * 0.28f + pinnaVein * 0.18f + Mathf.Clamp01(bestDist * 14f) * 0.14f;

                    var fernDark = new Color(0.06f, 0.24f, 0.06f);
                    var fernBright = new Color(0.18f, 0.44f, 0.11f);
                    var stemCol = new Color(0.14f, 0.26f, 0.08f);
                    Color c = Color.Lerp(fernDark, fernBright, Mathf.Clamp01(v * 0.55f + noise * 0.55f));
                    c = Color.Lerp(c, stemCol, rachisH * 0.75f);
                    c = Color.Lerp(c, new Color(0.28f, 0.52f, 0.15f), pinnaVein * 0.35f);
                    c *= 0.88f + fine * 0.24f;

                    var dryA = new Color(0.32f, 0.24f, 0.10f);
                    var dryB = new Color(0.48f, 0.36f, 0.14f);
                    Color cd = Color.Lerp(dryA, dryB, noise) * (0.85f + fine * 0.25f);
                    float alphaDry = Mathf.Clamp01((bestDist - (noise > 0.65f ? (noise - 0.65f) * 0.03f : 0f)) * 55f);

                    liveCol[y * n + x] = new Color(c.r, c.g, c.b, alpha);
                    dryCol[y * n + x] = new Color(cd.r, cd.g, cd.b, alphaDry);
                    mask[y * n + x] = new Color(0f, Mathf.Clamp01(0.75f + pinnaVein * 0.1f), 0f, Mathf.Clamp01(0.38f + noise * 0.16f));
                }
            }

            SavePng(Path.Combine(folder, "plant_fern_color.png"), n, liveCol);
            SavePng(Path.Combine(folder, "plant_fern_dry_color.png"), n, dryCol);
            SavePng(Path.Combine(folder, "plant_fern_mask.png"), n, mask);
            SavePng(Path.Combine(folder, "plant_fern_normal.png"), n, BuildNormalMap(height, n, 3.2f, tiled: false));
        }

        // ---------------- Sustrato de tierra húmeda (embaldosable) ----------------

        private static void GenerateSoil(string folder)
        {
            int n = TileSize;
            var col = new Color[n * n];
            var mask = new Color[n * n];
            var height = new float[n * n];

            for (int y = 0; y < n; y++)
            {
                float v = (float)y / n;
                for (int x = 0; x < n; x++)
                {
                    float u = (float)x / n;
                    float macro = FbmTile(u, v, 6, 3, 11);
                    float clumps = FbmTile(u, v, 18, 3, 29);
                    float grit = FbmTile(u, v, 46, 2, 71);
                    float perlite = FbmTile(u, v, 58, 2, 113);

                    float hVal = macro * 0.42f + clumps * 0.38f + grit * 0.20f;
                    // Grumos pequeños más marcados.
                    if (perlite > 0.78f) hVal += (perlite - 0.78f) * 0.9f;
                    height[y * n + x] = hVal;

                    var darkLoam = new Color(0.085f, 0.058f, 0.038f);
                    var midLoam = new Color(0.165f, 0.115f, 0.072f);
                    var peat = new Color(0.23f, 0.16f, 0.095f);
                    Color c = Color.Lerp(darkLoam, midLoam, Mathf.Clamp01(macro * 1.15f));
                    c = Color.Lerp(c, peat, Mathf.Clamp01((clumps - 0.45f) * 1.4f));
                    c *= 0.84f + grit * 0.32f;

                    // Pequeños granos de perlita/mineral de sustrato de laboratorio.
                    if (perlite > 0.80f)
                    {
                        float pAmt = Mathf.Clamp01((perlite - 0.80f) * 6.5f);
                        c = Color.Lerp(c, new Color(0.60f, 0.56f, 0.48f), pAmt * 0.75f);
                    }

                    // Tierra ligeramente húmeda en las depresiones.
                    float wetness = Mathf.Clamp01(1f - macro * 1.25f);
                    c *= Mathf.Lerp(1f, 0.72f, wetness);

                    col[y * n + x] = new Color(c.r, c.g, c.b, 1f);
                    float ao = Mathf.Clamp01(0.55f + hVal * 0.45f);
                    float smooth = Mathf.Clamp01(0.14f + wetness * 0.26f);
                    mask[y * n + x] = new Color(0f, ao, 0f, smooth);
                }
            }

            SavePng(Path.Combine(folder, "soil_color.png"), n, col);
            SavePng(Path.Combine(folder, "soil_mask.png"), n, mask);
            SavePng(Path.Combine(folder, "soil_normal.png"), n, BuildNormalMap(height, n, 5.2f, tiled: true));
        }

        // ---------------- Tallo fibroso (embaldosable) ----------------

        private static void GenerateStem(string folder)
        {
            int n = 256;
            var col = new Color[n * n];
            var height = new float[n * n];

            for (int y = 0; y < n; y++)
            {
                float v = (float)y / n;
                for (int x = 0; x < n; x++)
                {
                    float u = (float)x / n;
                    float fibers = FbmTile(u * 4f, v * 0.5f, 8, 3, 53);
                    float nodes = Mathf.Exp(-Mathf.Pow(Mathf.Abs(((v * 3f) % 1f) - 0.5f) * 18f, 2f));
                    height[y * n + x] = fibers * 0.65f + nodes * 0.35f;

                    var baseCol = Color.Lerp(new Color(0.10f, 0.22f, 0.07f), new Color(0.20f, 0.33f, 0.10f), fibers);
                    baseCol = Color.Lerp(baseCol, new Color(0.24f, 0.28f, 0.12f), nodes * 0.45f);
                    col[y * n + x] = new Color(baseCol.r, baseCol.g, baseCol.b, 1f);
                }
            }

            SavePng(Path.Combine(folder, "stem_color.png"), n, col);
            SavePng(Path.Combine(folder, "stem_normal.png"), n, BuildNormalMap(height, n, 2.8f, tiled: true));
        }

        // ---------------- Utilidades de ruido, normal map y PNG ----------------

        private static Color[] BuildNormalMap(float[] h, int n, float strength, bool tiled)
        {
            var outCol = new Color[n * n];
            int Sample(int c) => tiled ? ((c % n) + n) % n : Mathf.Clamp(c, 0, n - 1);

            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float l = h[y * n + Sample(x - 1)];
                    float r = h[y * n + Sample(x + 1)];
                    float d = h[Sample(y - 1) * n + x];
                    float u = h[Sample(y + 1) * n + x];
                    var normal = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    outCol[y * n + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                }
            return outCol;
        }

        private static void SavePng(string path, int size, Color[] pixels)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
            try
            {
                tex.SetPixels(pixels);
                tex.Apply(updateMipmaps: false);
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        private static float Hash2(int x, int y, int seed = 0)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0x00FFFFFFu) / 16777215f;
        }

        private static float ValueNoise(float x, float y, int seed = 0)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);
            float a = Hash2(xi, yi, seed);
            float b = Hash2(xi + 1, yi, seed);
            float c = Hash2(xi, yi + 1, seed);
            float d = Hash2(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Fbm(float x, float y, int octaves, int seed = 0)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(x, y, seed + i * 17) * amp;
                norm += amp;
                x *= 2.03f;
                y *= 2.03f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        private static float ValueNoiseTile(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float xf = x - x0, yf = y - y0;
            float su = xf * xf * (3f - 2f * xf);
            float sv = yf * yf * (3f - 2f * yf);
            int ix0 = ((x0 % period) + period) % period;
            int iy0 = ((y0 % period) + period) % period;
            int ix1 = (ix0 + 1) % period;
            int iy1 = (iy0 + 1) % period;
            float a = Hash2(ix0, iy0, seed);
            float b = Hash2(ix1, iy0, seed);
            float c = Hash2(ix0, iy1, seed);
            float d = Hash2(ix1, iy1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, su), Mathf.Lerp(c, d, su), sv);
        }

        private static float FbmTile(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int p = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoiseTile(u, v, p, seed + i * 31) * amp;
                norm += amp;
                p *= 2;
                amp *= 0.5f;
            }
            return sum / norm;
        }
    }
}
