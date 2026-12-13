using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Aspecto de un punto de la piel: color, relieve (m), brillo y metal.</summary>
    internal struct Surface
    {
        public Color Color;
        public float Height, Smooth, Metal;

        public Surface(Color color, float height, float smooth, float metal = 0f)
        {
            Color = color;
            Height = height;
            Smooth = smooth;
            Metal = metal;
        }

        public static Surface Lerp(in Surface a, in Surface b, float t) =>
            new(Color.Lerp(a.Color, b.Color, t), Mathf.Lerp(a.Height, b.Height, t), Mathf.Lerp(a.Smooth, b.Smooth, t), Mathf.Lerp(a.Metal, b.Metal, t));

        public Surface Tinted(Color tint, float amount)
        {
            var s = this;
            s.Color = Color.Lerp(Color, Color * tint, amount);
            return s;
        }
    }

    /// <summary>Pinta un punto del cuerpo en reposo. ao: 1 al aire, 0 en el fondo de un pliegue.</summary>
    internal delegate Surface Painter(Vector3 point, Vector3 normal, float ao);

    /// <summary>Imagen de ArtSource/Creatures leída directamente del disco: no forma parte del juego, solo se pinta con ella.</summary>
    internal sealed class Picture
    {
        private static readonly Dictionary<string, Picture> Cache = new();
        private readonly Color[] pixels;
        private readonly int w, h;

        private Picture(string name)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes($"ArtSource/Creatures/{name}.png"));
            pixels = tex.GetPixels();
            w = tex.width;
            h = tex.height;
            UnityEngine.Object.DestroyImmediate(tex);
        }

        /// <summary>Lee todas las imágenes de una criatura. Hay que hacerlo antes de pintar: se pinta en varios hilos y Unity solo las abre desde el principal.</summary>
        public static void Open(string creature)
        {
            foreach (string file in Directory.GetFiles("ArtSource/Creatures", creature + "_*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                Cache[name] = new Picture(name);
            }
        }

        public static Picture Load(string name) => Cache[name];

        /// <summary>u y v en 0–1 desde abajo a la izquierda. Fuera de la imagen repite (wrap) o devuelve alfa 0.</summary>
        public Color At(float u, float v, bool wrap)
        {
            if (!wrap && (u < 0f || v < 0f || u > 1f || v > 1f)) return Color.clear;
            float x = u * w - 0.5f, y = v * h - 0.5f;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float tx = x - x0, ty = y - y0;
            return Color.Lerp(Color.Lerp(Get(x0, y0), Get(x0 + 1, y0), tx), Color.Lerp(Get(x0, y0 + 1), Get(x0 + 1, y0 + 1), tx), ty);

            Color Get(int i, int j) => wrap ? pixels[((j % h + h) % h) * w + (i % w + w) % w] : pixels[Mathf.Clamp(j, 0, h - 1) * w + Mathf.Clamp(i, 0, w - 1)];
        }

        /// <summary>Muestra repetida cada tantos metros, proyectada por los tres ejes y fundida.</summary>
        public Color Around(Vector3 p, Vector3 n, float meters)
        {
            var b = new Vector3(Mathf.Pow(Mathf.Abs(n.x), 5f), Mathf.Pow(Mathf.Abs(n.y), 5f), Mathf.Pow(Mathf.Abs(n.z), 5f));
            b /= b.x + b.y + b.z;
            p /= meters;
            Color c = Color.clear;
            if (b.x > 0.02f) c += At(p.z + 0.37f, p.y, true) * b.x;
            if (b.y > 0.02f) c += At(p.x, p.z + 0.61f, true) * b.y;
            if (b.z > 0.02f) c += At(p.x + 0.13f, p.y + 0.29f, true) * b.z;
            return c / Mathf.Max(0.01f, c.a);
        }

        /// <summary>
        /// Vista dibujada con regla: cx, píxel (en fracción) del eje; y0, fracción de alto del cero; scale, metros que mide el alto de la imagen.
        /// </summary>
        public Color View(float across, float up, float cx, float y0, float scale) => At(cx + across / scale * h / w, y0 + up / scale, false);
    }

    /// <summary>Desplegado automático y horneado de la piel de una criatura en una sola textura.</summary>
    internal sealed class SkinAtlas
    {
        public const string Folder = "Assets/_Project/Art/Textures/Creatures";
        private const string MaterialFolder = "Assets/_Project/Art/Materials/Creatures";

        private readonly string name;
        private readonly int size;
        private readonly List<Vector3> pos = new(), nor = new();
        private readonly List<float> ao = new();
        private readonly List<BoneWeight> weights = new();
        private readonly List<int> tri = new(), piece = new();
        private readonly List<Painter> painters = new();

        public SkinAtlas(string name, int size)
        {
            this.name = name;
            this.size = size;
        }

        public void Add(Painter painter, List<Vector3> p, List<Vector3> n, List<float> occlusion, List<BoneWeight> w, List<int> t)
        {
            int first = pos.Count;
            pos.AddRange(p);
            nor.AddRange(n);
            ao.AddRange(occlusion);
            weights.AddRange(w);
            foreach (int i in t) tri.Add(i + first);
            for (int i = 0; i < t.Count / 3; i++) piece.Add(painters.Count);
            painters.Add(painter);
        }

        private static float Axis(Vector3 v, int cls) => (cls / 2 == 0 ? v.x : cls / 2 == 1 ? v.y : v.z) * (cls % 2 == 0 ? 1f : -1f);
        private static Vector2 Flat(Vector3 p, int cls) => cls / 2 == 0 ? new Vector2(p.z, p.y) : cls / 2 == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);

        /// <summary>Despliega, pinta, guarda las texturas y vuelca la malla con su material.</summary>
        public void Bake(SculptedSkin skin)
        {
            int count = tri.Count / 3;
            // ---- Cada triángulo mira hacia uno de los seis lados; los vecinos iguales forman un retal ----
            var cls = new int[count];
            var face = new Vector3[count];
            for (int t = 0; t < count; t++)
            {
                face[t] = (nor[tri[t * 3]] + nor[tri[t * 3 + 1]] + nor[tri[t * 3 + 2]]).normalized;
                for (int c = 1; c < 6; c++) if (Axis(face[t], c) > Axis(face[t], cls[t])) cls[t] = c;
            }
            var near = new int[count * 3];
            Array.Fill(near, -1);
            var edges = new Dictionary<(int, int), int>(count * 2);
            for (int i = 0; i < tri.Count; i++)
            {
                int a = tri[i], b = tri[i - i % 3 + (i + 1) % 3];
                var key = a < b ? (a, b) : (b, a);
                if (!edges.TryGetValue(key, out int other)) edges[key] = i;
                else
                {
                    near[i] = other / 3;
                    near[other] = i / 3;
                }
            }
            for (int pass = 0; pass < 8; pass++)
                for (int t = 0; t < count; t++)
                {
                    int best = cls[t], votes = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        if (near[t * 3 + k] < 0) continue;
                        int c = cls[near[t * 3 + k]], v = 0;
                        for (int j = 0; j < 3; j++) if (near[t * 3 + j] >= 0 && cls[near[t * 3 + j]] == c) v++;
                        if (v <= votes || Axis(face[t], c) < 0.35f) continue;
                        votes = v;
                        best = c;
                    }
                    if (votes >= 2) cls[t] = best;
                }
            var chart = new int[count];
            var charts = new List<List<int>>();
            void Split()
            {
                charts.Clear();
                Array.Fill(chart, -1);
                var open = new Stack<int>();
                for (int t = 0; t < count; t++)
                {
                    if (chart[t] >= 0) continue;
                    var list = new List<int>();
                    chart[t] = charts.Count;
                    open.Push(t);
                    while (open.Count > 0)
                    {
                        int a = open.Pop();
                        list.Add(a);
                        for (int k = 0; k < 3; k++)
                        {
                            int b = near[a * 3 + k];
                            if (b < 0 || chart[b] >= 0 || cls[b] != cls[a]) continue;
                            chart[b] = charts.Count;
                            open.Push(b);
                        }
                    }
                    charts.Add(list);
                }
            }
            Split();
            // Retales diminutos: se unen al vecino con el que más borde comparten.
            for (int pass = 0; pass < 3; pass++)
            {
                foreach (var list in charts)
                {
                    if (list.Count > 30) continue;
                    var votes = new int[6];
                    foreach (int t in list) for (int k = 0; k < 3; k++) if (near[t * 3 + k] >= 0 && chart[near[t * 3 + k]] != chart[t]) votes[cls[near[t * 3 + k]]]++;
                    int best = cls[list[0]], most = 0;
                    Vector3 mean = Vector3.zero;
                    foreach (int t in list) mean += face[t];
                    for (int c = 0; c < 6; c++) if (votes[c] > most && Axis(mean.normalized, c) > 0.2f) { most = votes[c]; best = c; }
                    foreach (int t in list) cls[t] = best;
                }
                Split();
            }

            // ---- Colocación en la textura, por estantes ----
            var min = new Vector2[charts.Count];
            var extent = new Vector2[charts.Count];
            float area = 0f;
            for (int c = 0; c < charts.Count; c++)
            {
                Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
                foreach (int t in charts[c])
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 q = Flat(pos[tri[t * 3 + k]], cls[t]);
                        lo = Vector2.Min(lo, q);
                        hi = Vector2.Max(hi, q);
                    }
                min[c] = lo;
                extent[c] = hi - lo;
                area += extent[c].x * extent[c].y;
            }
            var order = new List<int>();
            for (int c = 0; c < charts.Count; c++) order.Add(c);
            order.Sort((a, b) => extent[b].y.CompareTo(extent[a].y));
            var place = new Vector2[charts.Count];
            float scale = size / Mathf.Sqrt(area) * 1.1f;
            const float pad = 6f;
            while (!Pack()) scale *= 0.97f;
            bool Pack()
            {
                float x = pad, y = pad, shelf = 0f;
                foreach (int c in order)
                {
                    Vector2 e = extent[c] * scale + Vector2.one * pad;
                    if (x + e.x > size)
                    {
                        x = pad;
                        y += shelf;
                        shelf = 0f;
                    }
                    if (x + e.x > size || y + e.y > size) return false;
                    place[c] = new Vector2(x, y);
                    x += e.x;
                    shelf = Mathf.Max(shelf, e.y);
                }
                return true;
            }

            // ---- Dibujo ----
            int texels = size * size;
            var owner = new int[texels]; // triángulo + 1
            var bary = new Vector2[texels];
            Vector2 Texel(int t, int k) { int c = chart[t]; return place[c] + (Flat(pos[tri[t * 3 + k]], cls[t]) - min[c]) * scale; }
            for (int t = 0; t < count; t++)
            {
                Vector2 a = Texel(t, 0), b = Texel(t, 1), c = Texel(t, 2);
                float det = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(det) < 1e-6f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 1f)), x1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 1f));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - 1f)), y1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 1f));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f - a.x, py = y + 0.5f - a.y;
                        float v = (px * (c.y - a.y) - (c.x - a.x) * py) / det, w = ((b.x - a.x) * py - px * (b.y - a.y)) / det;
                        const float slack = 0.02f;
                        if (v < -slack || w < -slack || v + w > 1f + slack) continue;
                        int i = y * size + x;
                        if (owner[i] != 0 && (v < 0f || w < 0f || v + w > 1f)) continue;
                        owner[i] = t + 1;
                        bary[i] = new Vector2(v, w);
                    }
            }
            var color = new Color[texels];
            var mask = new Color[texels];
            var height = new float[texels];
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x, t = owner[i] - 1;
                    if (t < 0) continue;
                    int a = tri[t * 3], b = tri[t * 3 + 1], c = tri[t * 3 + 2];
                    float v = bary[i].x, w = bary[i].y, u = 1f - v - w, open = ao[a] * u + ao[b] * v + ao[c] * w;
                    var s = painters[piece[t]](pos[a] * u + pos[b] * v + pos[c] * w, (nor[a] * u + nor[b] * v + nor[c] * w).normalized, open);
                    color[i] = new Color(Mathf.Clamp01(s.Color.r), Mathf.Clamp01(s.Color.g), Mathf.Clamp01(s.Color.b), 1f);
                    mask[i] = new Color(s.Metal, Mathf.Lerp(0.25f, 1f, open), 0f, s.Smooth);
                    height[i] = s.Height;
                }
            });
            var normal = new Color[texels];
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    normal[i] = new Color(0.5f, 0.5f, 1f);
                    if (owner[i] == 0) continue;
                    float H(int dx, int dy)
                    {
                        int qx = x + dx, qy = y + dy;
                        if (qx < 0 || qy < 0 || qx >= size || qy >= size) return height[i];
                        int o = owner[qy * size + qx];
                        return o != 0 && chart[o - 1] == chart[owner[i] - 1] ? height[qy * size + qx] : height[i];
                    }
                    var n = new Vector3((H(-1, 0) - H(1, 0)) * 0.5f * scale, (H(0, -1) - H(0, 1)) * 0.5f * scale, 1f).normalized;
                    normal[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            });
            // Extiende los bordes: si no, al alejarse asoma el negro entre retales.
            var filled = new bool[texels];
            for (int i = 0; i < texels; i++) filled[i] = owner[i] != 0;
            for (int pass = 0; pass < 6; pass++)
            {
                var next = (bool[])filled.Clone();
                Parallel.For(1, size - 1, y =>
                {
                    for (int x = 1; x < size - 1; x++)
                    {
                        int i = y * size + x;
                        if (filled[i]) continue;
                        foreach (int j in new[] { i - 1, i + 1, i - size, i + size })
                        {
                            if (!filled[j]) continue;
                            color[i] = color[j];
                            normal[i] = normal[j];
                            mask[i] = mask[j];
                            next[i] = true;
                            break;
                        }
                    }
                });
                filled = next;
            }
            Color mean2 = Color.gray;
            for (int i = 0; i < texels; i++) if (!filled[i]) { color[i] = mean2; mask[i] = new Color(0f, 1f, 0f, 0.3f); normal[i] = new Color(0.5f, 0.5f, 1f); }

            PrototypeAssetBuilder.EnsureFolder(Folder);
            PrototypeAssetBuilder.EnsureFolder(MaterialFolder);
            Save("color", color, false);
            Save("normal", normal, true);
            Save("mask", mask, true);
            AssetDatabase.Refresh();

            // ---- Malla ----
            int sub = skin.SubOf(Material());
            var map = new Dictionary<(int, int), int>();
            for (int t = 0; t < count; t++)
                for (int k = 0; k < 3; k++)
                {
                    int src = tri[t * 3 + k];
                    if (!map.TryGetValue((src, chart[t]), out int dst))
                    {
                        dst = skin.Positions.Count;
                        map[(src, chart[t])] = dst;
                        skin.Positions.Add(pos[src]);
                        skin.Normals.Add(nor[src]);
                        skin.Uvs.Add(Texel(t, k) / size);
                        skin.Weights.Add(weights[src]);
                    }
                    skin.Subs[sub].triangles.Add(dst);
                }
            Debug.Log($"[SkinAtlas] {name}: {count} triángulos, {charts.Count} retales, {1000f / scale:0.00} mm por píxel");
        }

        private void Save(string kind, Color[] pixels, bool linear)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, linear);
            tex.SetPixels(pixels);
            File.WriteAllBytes($"{Folder}/{name}_{kind}.png", tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private Texture2D Import(string kind)
        {
            string path = $"{Folder}/{name}_{kind}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var type = kind == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type || importer.sRGBTexture != (kind == "color") || importer.textureCompression != TextureImporterCompression.CompressedHQ || importer.anisoLevel != 4)
            {
                importer.textureType = type;
                importer.sRGBTexture = kind == "color";
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private Material Material()
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            var mask = Import("mask");
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", Import("color"));
            mat.SetTexture("_BumpMap", Import("normal"));
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.SetFloat("_Smoothness", 1f);
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
