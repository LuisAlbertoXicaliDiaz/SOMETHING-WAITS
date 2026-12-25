using System.Linq;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;
using W = SomethingWaits.DebugTools.Editor.WardProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Edificios del bosque: todos de una planta, cada uno con su silueta y, los grandes, con dos salidas.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private static readonly Opening[] NoOpenings = System.Array.Empty<Opening>();
        private static Opening Door(float center, float width = 1.2f) => new(center, width);
        private static Opening Win(float center, float width = 1.2f, float sill = 1.05f, float top = 2.05f) => new(center, width, top, false, sill);

        /// <summary>Cuatro muros por fuera de un material y por dentro de otro, con suelo, techo y marcos en las ventanas.</summary>
        private static void House(PropMesh m, Rect r, Material outside, Material inside, Material floor, Material ceiling, Opening[] south, Opening[] north, Opening[] west, Opening[] east, bool boarded = false)
        {
            const float h = WallThickness * 0.5f;
            Slab(m, r.xMin - h, r.xMax + h, r.yMin - h, r.yMax + h, floor, ceiling);
            if (south != null) Side(true, r.yMin, r.xMin - h, r.xMax + h, outside, inside, south, -1f);
            if (north != null) Side(true, r.yMax, r.xMin - h, r.xMax + h, inside, outside, north, 1f);
            if (west != null) Side(false, r.xMin, r.yMin + h, r.yMax - h, outside, inside, west, -1f);
            if (east != null) Side(false, r.xMax, r.yMin + h, r.yMax - h, inside, outside, east, 1f);

            void Side(bool alongX, float at, float from, float to, Material neg, Material pos, Opening[] openings, float outward)
            {
                Wall(m, alongX, at, from, to, neg, pos, openings);
                foreach (var o in openings)
                {
                    Vector3 A(float along, float y, float off = 0f) => alongX ? V(along, y, at + off * outward) : V(at + off * outward, y, along);
                    Vector3 S(float along, float y, float depth) => alongX ? V(along, y, depth) : V(depth, y, along);
                    if (o.Sill <= 0f)
                    {
                        m.Solid(M.FloorConcrete, A(o.Center, -0.055f, 0.55f), S(o.Width + 0.5f, 0.12f, 0.9f), 0.02f); // umbral
                        continue;
                    }
                    float mid = (o.Sill + o.Height) * 0.5f, tall = o.Height - o.Sill;
                    foreach (float s in new[] { -1f, 1f })
                    {
                        m.Box(M.BoardsDark, A(o.Center + s * o.Width * 0.5f, mid), S(0.08f, tall + 0.16f, WallThickness + 0.08f), 0.01f);
                        m.Box(M.BoardsDark, A(o.Center, mid + s * tall * 0.5f), S(o.Width + 0.16f, 0.08f, WallThickness + (s < 0f ? 0.18f : 0.08f)), 0.01f);
                    }
                    m.Box(M.BoardsDark, A(o.Center, mid), S(0.04f, tall, 0.05f), 0.006f);
                    m.Box(M.BoardsDark, A(o.Center, mid), S(o.Width, 0.04f, 0.05f), 0.006f);
                    m.Box(M.Glass, A(o.Center, mid), S(o.Width, tall, 0.008f), 0f);
                    m.GlassCollider(A(o.Center, mid), S(o.Width, tall, 0.06f));
                    if (!boarded) continue;
                    for (int i = 0; i < 3; i++)
                    {
                        var tilt = Quaternion.AngleAxis(-8f + i * 7f + o.Center * 13f % 5f, alongX ? Vector3.forward : Vector3.right);
                        m.Box(M.WoodWorn, A(o.Center, o.Sill + 0.18f + i * tall * 0.34f, WallThickness * 0.5f + 0.05f), S(o.Width + 0.4f, 0.17f, 0.03f), 0.006f, tilt);
                    }
                }
            }
        }

        /// <summary>Tejado a dos aguas: hastiales del material de la pared y faldones de teja de madera.</summary>
        private static void Gable(PropMesh m, Rect r, bool ridgeX, float rise, float over, Material gable)
        {
            const float baseY = WallHeight + 0.2f, h = WallThickness * 0.5f;
            float half = (ridgeX ? r.height : r.width) * 0.5f + h, length = (ridgeX ? r.width : r.height) + h * 2f;
            Vector3 c = V(r.center.x, 0f, r.center.y), along = ridgeX ? Vector3.right : Vector3.forward, across = ridgeX ? Vector3.forward : Vector3.right;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 at = c + along * (s * (length * 0.5f - 0.05f)), a = at - across * half + Vector3.up * baseY, b = at + across * half + Vector3.up * baseY, top = at + Vector3.up * (baseY + rise);
                // Hastial: tablas verticales recortadas, por fuera.
                int n = Mathf.CeilToInt(half * 2f / 0.24f);
                for (int i = 0; i < n; i++)
                {
                    float u = -half + (i + 0.5f) * half * 2f / n, tall = rise * (1f - Mathf.Abs(u) / half);
                    if (tall < 0.05f) continue;
                    m.Box(gable, at + across * u + Vector3.up * (baseY + tall * 0.5f - 0.03f), ridgeX ? V(0.06f, tall, half * 2f / n - 0.012f) : V(half * 2f / n - 0.012f, tall, 0.06f), 0f);
                }
            }
            float run = half + over, slope = Mathf.Atan2(rise, half) * Mathf.Rad2Deg, span = run / Mathf.Cos(slope * Mathf.Deg2Rad);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 mid = c + across * (s * run * 0.5f) + Vector3.up * (baseY + rise - rise / half * run * 0.5f + 0.05f);
                var rot = Quaternion.AngleAxis((ridgeX ? 1f : -1f) * s * slope, along);
                m.Box(M.Shingle, mid, ridgeX ? V(length + over * 2f, 0.10f, span) : V(span, 0.10f, length + over * 2f), 0f, rot);
                m.Box(M.BoardsDark, c + across * (s * (run - 0.03f)) + Vector3.up * (baseY + rise - rise / half * run + 0.02f), ridgeX ? V(length + over * 2f, 0.16f, 0.05f) : V(0.05f, 0.16f, length + over * 2f), 0.008f);
            }
            m.Box(M.BoardsDark, c + Vector3.up * (baseY + rise + 0.10f), ridgeX ? V(length + over * 2f, 0.08f, 0.24f) : V(0.24f, 0.08f, length + over * 2f), 0.01f);
        }

        private static NetworkDoor DoorX(string name, float x, float z, float width = 1.2f, bool locked = false, float open = -100f) => LabDoor(name, V(x - width * 0.5f, 0f, z), 0f, width, open, locked, locked ? null : M.MetalGreen);
        private static NetworkDoor DoorZ(string name, float x, float z, float width = 1.2f, bool locked = false, float open = -100f) => LabDoor(name, V(x, 0f, z - width * 0.5f), -90f, width, open, locked, locked ? null : M.MetalGreen);

        /// <summary>Tabla tallada; la imagen lleva el texto.</summary>
        private static void WoodSign(PropMesh m, string id, Vector3 at, Vector3 normal, float width = 1.5f)
        {
            Vector3 side = Vector3.Cross(Vector3.up, -normal);
            var rot = Quaternion.LookRotation(-normal);
            m.Box(M.WoodWorn, at, V(width + 0.06f, width * 0.25f + 0.06f, 0.05f), 0.012f, rot);
            m.Panel(M.Image("madera_" + id), at + normal * 0.027f, normal, new Vector2(width, width * 0.25f));
            foreach (float s in new[] { -1f, 1f }) m.Cylinder(M.MetalBare, at + side * (s * width * 0.44f) + normal * 0.02f, at + side * (s * width * 0.44f) + normal * 0.036f, 0.012f, 8);
        }

        private static void BuildForestShells()
        {
            // ---- Garita y puerta ----
            var m = new PropMesh();
            var booth = Site("Refugio").Rect;
            House(m, booth, M.Logs, M.Boards, M.WoodWorn, M.Boards, new[] { Win(4.5f, 1.2f) }, new[] { Win(4.5f, 1.2f) }, new[] { Door(-36f) }, NoOpenings);
            Gable(m, booth, false, 0.9f, 0.45f, M.Boards);
            foreach (float s in new[] { -1f, 1f }) m.Solid(M.Logs, V(s * 2.05f, 1.6f, -34f), V(0.34f, 3.6f, 0.34f), 0.03f);
            m.Solid(M.Logs, V(0f, 3.25f, -34f), V(5.2f, 0.30f, 0.30f), 0.03f);
            WoodSign(m, "estacion", V(0f, 2.78f, -34.10f), Vector3.back, 2.6f);
            foreach (float x in new[] { -1.1f, 1.1f }) m.Cylinder(M.MetalDark, V(x, 3.0f, -34.1f), V(x, 3.14f, -34.1f), 0.012f, 6);
            m.Build("Garita", labStatic, labMeshes);

            // ---- Estación ----
            var st = Site("Estacion").Rect;
            m = new PropMesh();
            House(m, st, M.WallConcrete, M.WallLab, M.FloorTile, M.Ceiling,
                new[] { Win(-10.6f, 1.6f), Win(-6.6f, 1.6f), Door(0f, 1.6f), Win(6.6f, 1.6f), Win(10.6f, 1.6f) },
                new[] { Win(-10.6f), Win(-6.6f), Door(-1f), Win(2.4f), Win(6.4f), Win(10.6f) },
                new[] { Win(-2.6f, 1.6f), Door(2.2f), Win(7f) },
                new[] { Win(-2.6f, 1.6f), Door(2.2f), Win(7f) });
            Wall(m, false, -4f, -5.85f, 0.85f, M.WallLab, M.WallLab, Door(-2.5f));
            Wall(m, false, 4f, -5.85f, 0.85f, M.WallLab, M.WallLab, Door(-2.5f));
            Wall(m, true, 1f, -12.85f, 12.85f, M.WallLab, M.WallLab, Door(-8.5f), Door(0f, 1.4f), Door(8.5f));
            Wall(m, true, 3.4f, -12.85f, 12.85f, M.WallLab, M.WallLab, Door(-8.5f), Door(0f), Door(8.5f));
            Wall(m, false, -4f, 3.55f, 9.85f, M.WallLab, M.WallLab);
            Wall(m, false, 4f, 3.55f, 9.85f, M.WallLab, M.WallLab);
            m.Build("Bosque_Muros_Estacion", labStatic, labMeshes);
            m = new PropMesh();
            foreach (var (x, z, w, d) in new[] { (0f, -6.35f, 27.2f, 0.4f), (0f, 10.35f, 27.2f, 0.4f), (-13.4f, 2f, 0.4f, 17.1f), (13.4f, 2f, 0.4f, 17.1f) })
                m.Box(M.WallConcrete, V(x, 3.55f, z), V(w, 0.55f, d), 0.03f); // cornisa
            // Marquesina de la entrada.
            m.Solid(M.WallConcrete, V(0f, 2.75f, -7.3f), V(4.4f, 0.18f, 2.4f), 0.03f);
            foreach (float s in new[] { -1f, 1f }) m.Solid(M.MetalGrey, V(s * 1.95f, 1.33f, -8.3f), V(0.12f, 2.66f, 0.12f), 0.01f);
            WoodSign(m, "estacion", V(0f, 3.12f, -8.44f), Vector3.back, 2.4f);
            for (int i = 0; i < 3; i++) m.Box(M.MetalGrey, V(-8f + i * 7.5f, 3.75f, 3f), V(1.1f, 0.7f, 1.1f), 0.03f); // aire acondicionado
            m.Cylinder(M.MetalBare, V(9f, 3.4f, -2f), V(9f, 5.6f, -2f), 0.05f, 10);
            m.Lathe(M.MetalWhite, V(9f, 5.2f, -2.2f), V(0.3f, 0.6f, -0.7f), new[] { new Vector2(0f, 0f), new Vector2(0.45f, 0.08f), new Vector2(0.85f, 0.30f), new Vector2(0.82f, 0.32f), new Vector2(0.44f, 0.12f), new Vector2(0f, 0.05f) }, 24, smooth: true);
            m.Build("Estacion_Exterior", labStatic, labMeshes);

            // ---- Comedor ----
            var mess = Site("Comedor").Rect;
            m = new PropMesh();
            House(m, mess, M.Logs, M.Boards, M.WoodWorn, M.Boards,
                new[] { Win(-33.6f), Win(-28.8f, 1.6f), Win(-24.6f, 1.6f) }, new[] { Win(-28.8f, 1.6f), Win(-24.6f, 1.6f) },
                new[] { Door(-13.5f) }, new[] { Win(-14.4f), Door(-10.5f, 1.6f), Win(-6.8f) });
            Wall(m, false, -31f, -15.85f, -5.15f, M.TileWet, M.Boards, Door(-13.4f), new Opening(-10.9f, 1.8f, 2.0f, false, 1.0f));
            Wall(m, true, -9f, -35.85f, -31.15f, M.TileWet, M.MetalBare, Door(-33.4f));
            m.Build("Bosque_Muros_Comedor", labStatic, labMeshes);
            m = new PropMesh();
            Gable(m, mess, true, 2.5f, 0.7f, M.Boards);
            // Porche delantero.
            var tilt = Quaternion.Euler(0f, 0f, -9f);
            m.Box(M.Shingle, V(-20.6f, 2.95f, -10.5f), V(2.9f, 0.09f, 8.4f), 0f, tilt);
            foreach (float z in new[] { -14.4f, -11.8f, -9.2f, -6.6f }) m.Solid(M.Logs, V(-19.4f, 1.36f, z), V(0.18f, 2.74f, 0.18f), 0.03f);
            m.Box(M.WoodWorn, V(-19.4f, 2.68f, -10.5f), V(0.14f, 0.16f, 8.2f), 0.01f);
            m.Solid(M.WoodWorn, V(-20.55f, -0.05f, -10.5f), V(2.7f, 0.12f, 8.4f), 0.01f);
            foreach (float s in new[] { -13.1f, -7.9f }) m.Solid(M.WoodWorn, V(-19.4f, 0.92f, s), V(0.07f, 0.08f, 2.5f), 0.01f); // barandilla
            WoodSign(m, "comedor", V(-19.28f, 2.30f, -10.5f), Vector3.right, 2.0f);
            m.Cylinder(M.MetalBare, V(-33.6f, 3.4f, -12f), V(-33.6f, 6.6f, -12f), 0.16f, 14); // salida de humos
            m.Build("Comedor_Tejado", labStatic, labMeshes);

            // ---- Cabañas ----
            m = new PropMesh();
            Cabin("Cabana1", "cabana1", null, null, new[] { Win(6.8f, 1f) }, new[] { Door(6.8f) });
            Cabin("Cabana2", "cabana2", new[] { Door(-36f) }, null, new[] { Win(19.2f, 1f) }, new[] { Win(19.2f, 1f) });
            Cabin("Cabana3", "cabana3", new[] { Door(-23f) }, null, new[] { Win(19.8f, 1f) }, new[] { Win(19.8f, 1f) });
            Cabin("CabanaGuarda", "guarda", new[] { Door(-37.4f) }, new[] { Win(-39f, 1f) }, null, new[] { Win(33f, 1f) }, boarded: true);
            m.Build("Bosque_Muros_Cabanas", labStatic, labMeshes);
            void Cabin(string site, string sign, Opening[] s, Opening[] n, Opening[] w, Opening[] e, bool boarded = false)
            {
                var r = Site(site).Rect;
                House(m, r, M.Logs, M.Boards, M.WoodWorn, M.BoardsDark, s ?? NoOpenings, n ?? NoOpenings, w ?? NoOpenings, e ?? NoOpenings, boarded);
                Gable(m, r, true, 1.5f, 0.55f, M.Boards);
                bool south = s != null;
                Vector3 door = south ? V(s[0].Center, 0f, r.yMin) : V(r.xMax, 0f, e[0].Center), outward = south ? Vector3.back : Vector3.right;
                WoodSign(m, sign, door + outward * 0.19f + Vector3.up * 2.62f, outward, 1.3f);
            }

            // ---- Casa de botes y teleférico ----
            m = new PropMesh();
            var boat = Site("Embarcadero").Rect;
            House(m, boat, M.Boards, M.BoardsDark, M.WoodWorn, M.BoardsDark, new[] { Door(-5.5f) }, new[] { new Opening(-5.5f, 2.6f, 2.5f) }, new[] { Win(22.5f, 1f) }, new[] { Win(22.5f, 1f) });
            Gable(m, boat, false, 1.7f, 0.5f, M.Boards);
            WoodSign(m, "embarcadero", V(-5.5f, 2.62f, 19.31f), Vector3.back, 1.7f);
            var lift = Site("Teleferico").Rect;
            House(m, lift, M.WallConcrete, M.WallConcrete, M.FloorConcrete, M.Ceiling, new[] { Win(-24.3f), Door(-21f, 2f), Win(-17.7f) }, new[] { new Opening(-21f, 1.9f, 2.3f) }, new[] { Win(34.5f) }, new[] { Door(34.5f, 1.6f) });
            Gable(m, lift, false, 2.6f, 0.8f, M.BoardsDark);
            WoodSign(m, "teleferico", V(-21f, 2.66f, 30.80f), Vector3.back, 2.0f);
            m.Build("Bosque_Muros_Norte", labStatic, labMeshes);
            BuildPier();
            BuildCableway();

            // ---- Transmisión ----
            m = new PropMesh();
            var radio = Site("Transmision").Rect;
            House(m, radio, M.WallConcrete, M.WallConcrete, M.FloorConcrete, M.Ceiling, NoOpenings, new[] { Door(28f) }, new[] { Win(0.4f, 1f, 1.3f, 2.0f) }, new[] { Win(0.4f, 1f, 1.3f, 2.0f) });
            Sign(m, "transmision", V(28f, 2.62f, 3.68f), Vector3.forward);
            m.At(Vector3.zero);
            m.Build("Transmision_Muros", labStatic, labMeshes);
            BuildMast(V(34f, 0f, 9f));

            // ---- Garaje y calderas ----
            m = new PropMesh();
            var garage = Site("Garaje").Rect;
            var boiler = Site("Calderas").Rect;
            House(m, garage, M.MetalCorrugatedTeal, M.WallConcrete, M.FloorConcrete, M.Ceiling, new[] { Win(24.5f, 1.6f, 1.5f, 2.2f) }, new[] { Door(27f) }, new[] { new Opening(-25f, 3.4f, 2.7f) }, null);
            House(m, boiler, M.WallConcrete, M.WallConcrete, M.FloorConcrete, M.Ceiling, new[] { Win(34.5f, 1.6f, 1.5f, 2.2f) }, new[] { Door(34.5f) }, new[] { Door(-21f) }, new[] { Win(-21f, 1.6f, 1.5f, 2.2f) });
            Wall(m, true, -21f, 19.15f, 23.35f, M.WallConcrete, M.Boards, Door(21.3f));
            Wall(m, false, 23.5f, -21.15f, -17.15f, M.Boards, M.WallConcrete);
            m.Build("Bosque_Muros_Garaje", labStatic, labMeshes);
            m = new PropMesh();
            WoodSign(m, "garaje", V(18.8f, 2.95f, -25f), Vector3.left, 1.8f);
            WoodSign(m, "calderas", V(34.5f, 2.62f, -16.80f), Vector3.forward, 1.7f);
            m.Box(M.MetalCorrugatedTeal, V(24.5f, 3.62f, -23f), V(11.8f, 0.10f, 12.6f), 0f, Quaternion.Euler(0f, 0f, 2f));
            // Persiana del garaje, atascada a media altura.
            m.Cylinder(M.MetalDark, V(18.72f, 2.85f, -26.7f), V(18.72f, 2.85f, -23.3f), 0.17f, 16);
            m.Box(M.MetalGrey, V(18.80f, 2.58f, -25f), V(0.05f, 0.42f, 3.36f), 0.004f);
            // Chimenea: la segunda silueta que orienta desde lejos.
            m.Lathe(M.WallConcrete, V(40.6f, -0.2f, -26f), Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(1.0f, 0f), new Vector2(0.95f, 1f), new Vector2(0.62f, 15f), new Vector2(0.70f, 15f), new Vector2(0.70f, 15.5f), new Vector2(0.5f, 15.5f), new Vector2(0.45f, 14f), new Vector2(0f, 14f) }, 22);
            m.Collider(V(40.6f, 2f, -26f), V(1.6f, 4f, 1.6f));
            m.Pipe(M.MetalRust, 0.28f, V(38.9f, 2.6f, -26f), V(39.7f, 2.6f, -26f));
            m.Build("Garaje_Exterior", labStatic, labMeshes);

            // ---- Búnker ----
            m = new PropMesh();
            var bunk = Site("Bunker").Rect;
            House(m, bunk, M.WallConcrete, M.WallConcrete, M.FloorConcrete, M.WallConcrete, new[] { Door(36.4f, 1.4f) }, NoOpenings, new[] { Door(29.5f, 1.4f) }, NoOpenings);
            Wall(m, true, 28f, 26.15f, 39.85f, M.WallConcrete, M.WallConcrete, Door(29.6f), Door(36.4f, 1.6f));
            Wall(m, true, 31f, 26.15f, 39.85f, M.WallConcrete, M.WallConcrete, Door(29.6f), Door(36.4f));
            Wall(m, false, 33f, 24.15f, 27.85f, M.WallConcrete, M.WallConcrete);
            Wall(m, false, 33f, 31.15f, 35.85f, M.WallConcrete, M.WallConcrete);
            m.Build("Bosque_Muros_Bunker", labStatic, labMeshes);
            m = new PropMesh();
            // La tierra que lo cubre: losa de musgo abombada y muretes en las dos bocas.
            for (int i = 0; i < 4; i++)
                m.Box(M.MossRoof, V(33f, 3.52f + i * 0.24f, 30f), V(14.8f - i * 2.3f, 0.30f, 12.8f - i * 2.1f), 0.12f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Solid(M.WallConcrete, V(36.4f + s * 1.15f, 1.25f, 22.7f), V(0.3f, 2.9f, 2.4f), 0.03f, Quaternion.Euler(-6f, 0f, 0f));
                m.Solid(M.WallConcrete, V(24.7f, 1.25f, 29.5f + s * 1.15f), V(2.4f, 2.9f, 0.3f), 0.03f, Quaternion.Euler(0f, 0f, 6f));
            }
            Sign(m, "bunker", V(36.4f, 2.62f, 23.82f), Vector3.back);
            Sign(m, "bunker", V(25.82f, 2.62f, 29.5f), Vector3.left);
            m.At(Vector3.zero);
            foreach (var (x, z) in new[] { (29f, 33.5f), (37f, 26f) }) // respiraderos
            {
                m.Cylinder(M.MetalRust, V(x, 3.6f, z), V(x, 5.1f, z), 0.14f, 12);
                m.Cylinder(M.MetalRust, V(x, 5.1f, z), V(x, 5.2f, z), 0.26f, 12);
            }
            m.Build("Bunker_Exterior", labStatic, labMeshes);
        }

        private static void BuildPier()
        {
            var m = new PropMesh();
            var rng = new System.Random(8);
            for (int i = 0; i < 28; i++)
            {
                if (i is 13 or 21) continue; // faltan dos tablas
                m.Box(M.WoodWorn, V(-5.5f + (float)rng.NextDouble() * 0.08f, -0.03f, 25.85f + i * 0.29f), V(2.4f, 0.06f, 0.26f), 0.008f, Quaternion.Euler(0f, (float)rng.NextDouble() * 3f - 1.5f, 0f));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.WoodWorn, V(-5.5f + s * 1.0f, -0.13f, 29.7f), V(0.12f, 0.14f, 8.2f), 0.01f);
                for (int i = 0; i < 4; i++) m.Cylinder(M.Bark, V(-5.5f + s * 1.22f, -1.6f, 26.8f + i * 2.2f), V(-5.5f + s * 1.22f, i % 2 == 0 ? 0.75f : 0.18f, 26.8f + i * 2.2f), 0.09f, 10);
            }
            m.Collider(V(-5.5f, -0.10f, 29.75f), V(2.4f, 0.20f, 8.3f));
            m.Build("Embarcadero_Muelle", labStatic, labMeshes);
            // Barca volcada en la orilla y otra hundida a medias.
            var b = new PropMesh();
            Boat(b.At(V(-11.6f, 0.52f, 24.6f), 34f), flipped: true);
            Boat(b.At(V(-1.2f, -0.42f, 29.2f), -28f), flipped: false);
            b.At(Vector3.zero);
            b.Collider(V(-11.6f, 0.3f, 24.6f), V(1.7f, 0.6f, 2.6f));
            b.Build("Barcas", labStatic, labMeshes);
        }

        private static void Boat(PropMesh m, bool flipped)
        {
            var rings = new Vector3[8][];
            float up = flipped ? -1f : 1f;
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f, z = Mathf.Lerp(-1.7f, 1.8f, t), w = 0.62f * Mathf.Sin(Mathf.Clamp01(0.32f + t * 0.68f) * Mathf.PI) + 0.03f, lift = Mathf.Pow(t, 3f) * 0.22f;
                rings[i] = new[] { V(-w, (0.46f + lift) * up, z), V(-w * 0.82f, 0.18f * up, z), V(-w * 0.3f, lift * 0.6f * up, z), V(w * 0.3f, lift * 0.6f * up, z), V(w * 0.82f, 0.18f * up, z), V(w, (0.46f + lift) * up, z), V(w * 0.90f, (0.44f + lift) * up, z), V(0f, (0.10f + lift) * up, z), V(-w * 0.90f, (0.44f + lift) * up, z) };
            }
            m.Loft(M.WoodWorn, rings, smooth: false);
            if (!flipped) foreach (float z in new[] { -0.8f, 0.4f }) m.Box(M.WoodWorn, V(0f, 0.32f, z), V(1.0f, 0.04f, 0.24f), 0.006f);
        }

        /// <summary>Cables y postes que se pierden en el barranco, y la rueda motriz dentro de la estación.</summary>
        private static void BuildCableway()
        {
            var m = new PropMesh();
            foreach (float s in new[] { -1f, 1f })
            {
                m.Cylinder(M.MetalBare, V(-21f + s * 1.35f, 4.5f, 35.5f), V(-21f + s * 1.35f, 6.2f, 53f), 0.028f, 6, 0f);
                m.Cylinder(M.MetalBare, V(-21f + s * 1.35f, 6.2f, 53f), V(-21f + s * 1.35f, -6f, 86f), 0.028f, 6, 0f);
                m.Cylinder(M.MetalRust, V(-21f + s * 2.4f, -12f, 53f), V(-21f + s * 0.8f, 6.4f, 53f), 0.16f, 10);
                m.Cylinder(M.MetalDark, V(-21f + s * 1.35f, 2.9f, 39.6f), V(-21f + s * 1.35f, 4.86f, 39.6f), 0.05f, 8); // de lo que cuelga la cabina
            }
            for (int i = 0; i < 5; i++) m.Box(M.MetalRust, V(-21f, -9f + i * 3.4f, 53f), V(4.4f - i * 0.6f, 0.12f, 0.12f), 0.01f);
            m.Box(M.MetalRust, V(-21f, 6.4f, 53f), V(3.8f, 0.22f, 0.3f), 0.02f);
            // Motor y rueda motriz, contra el muro oeste.
            m.Cylinder(M.MetalRed, V(-24.6f, 2.55f, 36.2f), V(-24.6f, 2.70f, 36.2f), 0.85f, 30, 0.03f);
            m.Cylinder(M.MetalDark, V(-24.6f, 0.5f, 36.2f), V(-24.6f, 2.8f, 36.2f), 0.09f, 12);
            m.Solid(M.MetalTeal, V(-24.6f, 0.45f, 36.2f), V(1.3f, 0.9f, 1.1f), 0.04f);
            m.Build("Teleferico_Cables", labStatic, labMeshes);
        }

        /// <summary>Antena de celosía de 34 m con piloto rojo: se ve desde casi todo el mapa.</summary>
        private static void BuildMast(Vector3 at)
        {
            var m = new PropMesh();
            m.At(at);
            const float top = 34f;
            float Half(float y) => Mathf.Lerp(1.15f, 0.22f, y / top);
            const int bays = 17;
            for (int i = 0; i < bays; i++)
            {
                float y0 = top * i / bays, y1 = top * (i + 1) / bays, a = Half(y0), b = Half(y1);
                var low = new[] { V(-a, y0, -a), V(a, y0, -a), V(a, y0, a), V(-a, y0, a) };
                var high = new[] { V(-b, y1, -b), V(b, y1, -b), V(b, y1, b), V(-b, y1, b) };
                for (int k = 0; k < 4; k++)
                {
                    m.Cylinder(M.MetalRust, low[k], high[k], 0.055f, 6, 0f);
                    m.Cylinder(i % 4 < 2 ? M.MetalRed : M.MetalWhite, high[k], high[(k + 1) % 4], 0.03f, 5, 0f);
                    m.Cylinder(M.MetalRust, low[i % 2 == 0 ? k : (k + 1) % 4], high[i % 2 == 0 ? (k + 1) % 4 : k], 0.024f, 5, 0f);
                }
            }
            m.Cylinder(M.MetalWhite, V(0f, top, 0f), V(0f, top + 3.4f, 0f), 0.05f, 8);
            foreach (var (y, yaw) in new[] { (22f, 30f), (25f, 150f), (19f, 265f) })
            {
                Vector3 d = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                m.Lathe(M.MetalWhite, V(0f, y, 0f) + d * 0.5f, d, new[] { new Vector2(0f, 0f), new Vector2(0.5f, 0.05f), new Vector2(0.62f, 0.38f), new Vector2(0.55f, 0.38f), new Vector2(0f, 0.12f) }, 18);
            }
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f }) m.Solid(M.FloorConcrete, V(x * 1.15f, 0.1f, z * 1.15f), V(0.7f, 0.5f, 0.7f), 0.03f);
            m.Collider(V(0f, 2f, 0f), V(2.3f, 4f, 2.3f));
            // Tirantes.
            for (int i = 0; i < 3; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 120f + 20f, 0f) * Vector3.forward;
                m.Cylinder(M.MetalBare, V(0f, 21f, 0f), d * 3.3f + Vector3.up * 0.1f, 0.012f, 4, 0f);
            }
            m.At(Vector3.zero);
            m.Build("Antena", labStatic, labMeshes);
            foreach (float y in new[] { 17f, 27f, 37.4f })
            {
                var lens = new PropMesh();
                lens.Sphere(M.GlowRed, Vector3.zero, y > 30f ? 0.26f : 0.16f, 12);
                var go = lens.Build("Piloto_" + y, labStatic, labMeshes, at + Vector3.up * y + (y > 30f ? Vector3.zero : Vector3.left * Half(y)), isStatic: false);
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                PointGlow("Brillo_" + y, go.transform.position, new Color(1f, 0.10f, 0.05f), y > 30f ? 14f : 6f, y > 30f ? 16f : 9f);
            }
            PointLight(labStatic, at + Vector3.up * 5f, new Color(1f, 0.13f, 0.07f), 2.6f, 13f).name = "Luz_Antena";
        }

        /// <summary>Poste de sendero con tablas que apuntan. Cada tabla se lee por las dos caras.</summary>
        private static void SignPost(PropMesh m, float x, float z, params (string id, float yaw)[] boards)
        {
            m.At(Vector3.zero);
            Vector3 at = V(x, GroundHeight(x, z), z);
            m.Cylinder(M.Bark, at - Vector3.up * 0.3f, at + Vector3.up * (1.45f + boards.Length * 0.32f), 0.065f, 10);
            for (int i = 0; i < boards.Length; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, boards[i].yaw, 0f) * Vector3.forward, n = Vector3.Cross(Vector3.up, dir);
                Vector3 c = at + Vector3.up * (1.45f + (boards.Length - 1 - i) * 0.32f) + dir * 0.34f;
                m.Box(M.WoodWorn, c + n * 0.085f, V(0.035f, 0.27f, 1.08f), 0.008f, Quaternion.LookRotation(dir));
                m.Panel(M.Image($"madera_{boards[i].id}_d"), c + n * 0.104f, n, new Vector2(1.04f, 0.26f));
                m.Panel(M.Image($"madera_{boards[i].id}_i"), c + n * 0.066f, -n, new Vector2(1.04f, 0.26f));
            }
            m.Collider(at + Vector3.up * 0.8f, V(0.16f, 1.6f, 0.16f));
        }

        /// <summary>Poste de luz de madera. Encendido, es un faro entre los troncos; apagado, solo una silueta.</summary>
        private static void LampPost(string name, float x, float z, float yaw, bool on, float flicker = 0f)
        {
            Vector3 at = V(x, GroundHeight(x, z), z), arm = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var m = new PropMesh();
            m.Cylinder(M.Bark, Vector3.down * 0.4f, Vector3.up * 4.5f, 0.09f, 10);
            m.Cylinder(M.MetalDark, Vector3.up * 4.2f, Vector3.up * 4.42f + Vector3.forward * 0.95f, 0.025f, 8);
            m.Lathe(M.MetalGreen, V(0f, 4.46f, 0.95f), Vector3.down, new[] { new Vector2(0f, 0f), new Vector2(0.07f, 0.02f), new Vector2(0.24f, 0.16f), new Vector2(0.23f, 0.17f), new Vector2(0f, 0.08f) }, 18);
            m.Collider(V(0f, 1.5f, 0f), V(0.2f, 3.4f, 0.2f));
            var root = m.Build(name, labStatic, labMeshes, at, yaw);
            var bulb = new PropMesh();
            bulb.Sphere(on ? M.WindowGlow : M.TubeOff, V(0f, 4.27f, 0.95f), 0.075f, 12);
            var lens = bulb.Build("Bombilla", root.transform, labMeshes, isStatic: false).GetComponent<Renderer>();
            lens.shadowCastingMode = ShadowCastingMode.Off;
            if (!on) return;
            var light = PointLight(root.transform, V(0f, 4.1f, 0.95f), new Color(1f, 0.72f, 0.40f), 26f, 13f);
            light.type = LightType.Spot;
            light.spotAngle = 128f;
            light.innerSpotAngle = 50f;
            light.transform.rotation = Quaternion.LookRotation(Vector3.down);
            light.shadows = LightShadows.Soft;
            var f = root.AddComponent<FlickerLight>();
            SetRef(f, "target", light);
            SetRef(f, "tube", lens);
            SetColor(f, "tubeColor", new Color(3.6f, 2.3f, 1.1f));
            SetFloat(f, "instability", flicker);
        }

        /// <summary>Camioneta de los guardas (frente +Z).</summary>
        private static void Truck(PropMesh m, Material paint, bool hood = false)
        {
            m.Box(M.MetalDark, V(0f, 0.55f, 0f), V(1.6f, 0.22f, 4.7f), 0.03f);
            m.Box(paint, V(0f, 0.92f, 1.55f), V(1.86f, 0.62f, 1.55f), 0.09f);
            m.Box(paint, V(0f, 0.98f, 0.12f), V(1.88f, 0.76f, 1.45f), 0.06f);
            m.Box(paint, V(0f, 1.86f, -0.02f), V(1.62f, 0.10f, 1.22f), 0.04f);
            foreach (float x in new[] { -0.8f, 0.8f })
                foreach (var (z, tilt) in new[] { (0.72f, -28f), (-0.56f, 6f) }) m.Box(paint, V(x, 1.60f, z), V(0.07f, 0.60f, 0.08f), 0.01f, Quaternion.Euler(tilt, 0f, 0f));
            m.Box(M.Visor, V(0f, 1.60f, 0.74f), V(1.52f, 0.58f, 0.02f), 0f, Quaternion.Euler(-28f, 0f, 0f));
            m.Box(M.Visor, V(0f, 1.60f, -0.57f), V(1.52f, 0.46f, 0.02f), 0f);
            foreach (float x in new[] { -0.82f, 0.82f }) m.Box(M.Visor, V(x, 1.59f, 0.06f), V(0.02f, 0.44f, 1.0f), 0f);
            m.Box(M.MetalDark, V(0f, 0.86f, -1.55f), V(1.72f, 0.10f, 1.95f), 0.01f); // caja
            foreach (float x in new[] { -0.89f, 0.89f }) m.Box(paint, V(x, 1.08f, -1.55f), V(0.08f, 0.48f, 1.98f), 0.02f);
            m.Box(paint, V(0f, 1.08f, -2.52f), V(1.80f, 0.46f, 0.07f), 0.02f);
            m.Box(M.MetalBare, V(0f, 0.62f, 2.36f), V(1.84f, 0.18f, 0.12f), 0.03f);
            m.Box(M.MetalDark, V(0f, 0.95f, 2.335f), V(1.0f, 0.24f, 0.03f), 0.01f);
            foreach (float x in new[] { -0.68f, 0.68f })
            {
                m.Cylinder(M.Paper, V(x, 0.97f, 2.32f), V(x, 0.97f, 2.36f), 0.12f, 18);
                m.Box(M.MetalRed, V(x * 1.18f, 1.0f, -2.56f), V(0.12f, 0.20f, 0.02f), 0.004f);
                foreach (float z in new[] { 1.5f, -1.5f })
                {
                    m.Cylinder(M.Rubber, V(x * 1.02f, 0.36f, z), V(x * 1.38f, 0.36f, z), 0.37f, 24, 0.05f);
                    m.Cylinder(M.MetalBare, V(x * 1.36f, 0.36f, z), V(x * 1.40f, 0.36f, z), 0.19f, 16);
                }
            }
            if (hood) m.Box(paint, V(0f, 1.72f, 1.12f), V(1.74f, 0.05f, 1.35f), 0.02f, Quaternion.Euler(-58f, 0f, 0f));
            m.Collider(V(0f, 0.75f, 0f), V(1.95f, 1.2f, 4.9f));
            m.Collider(V(0f, 1.5f, 0.05f), V(1.75f, 0.9f, 1.5f));
        }

        private static void PicnicTable(PropMesh m)
        {
            m.Solid(M.WoodWorn, V(0f, 0.74f, 0f), V(1.9f, 0.06f, 0.78f), 0.01f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Solid(M.WoodWorn, V(0f, 0.44f, s * 0.72f), V(1.9f, 0.05f, 0.28f), 0.01f);
                m.Box(M.WoodWorn, V(s * 0.72f, 0.42f, 0f), V(0.08f, 0.08f, 1.55f), 0.01f);
                foreach (float k in new[] { -1f, 1f }) m.Box(M.WoodWorn, V(s * 0.72f, 0.37f, k * 0.38f), V(0.08f, 0.86f, 0.09f), 0.01f, Quaternion.Euler(k * 28f, 0f, 0f));
            }
        }

        private static void Campfire(PropMesh m, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < 11; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 360f / 11f, 0f) * Vector3.forward;
                m.Box(M.Rock, d * 0.62f + Vector3.up * 0.07f, V(0.26f, 0.20f, 0.22f), 0.08f, Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 8f));
            }
            m.Cylinder(M.Soil, Vector3.zero, Vector3.up * 0.03f, 0.55f, 20);
            for (int i = 0; i < 6; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 60f + 10f, 0f) * Vector3.forward, a = d * 0.44f + Vector3.up * 0.05f, b = d * 0.05f + Vector3.up * 0.30f;
                m.Cylinder(M.BarkDead, a, Vector3.Lerp(a, b, 0.55f), 0.045f, 7);
                m.Cylinder(M.Charred, Vector3.Lerp(a, b, 0.5f), b, 0.043f, 7); // la punta, carbonizada
            }
            for (int i = 0; i < 16; i++) // brasas
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * 0.30f;
                m.Box(i % 3 == 0 ? M.Charred : M.Ember, V(Mathf.Cos(a) * r, 0.045f, Mathf.Sin(a) * r), V(0.075f, 0.05f, 0.06f), 0.018f, Quaternion.Euler(0f, i * 47f, i * 13f % 20f));
            }
        }

        private static void WoodPile(PropMesh m, float length, int seed)
        {
            var rng = new System.Random(seed);
            for (int row = 0; row < 6; row++)
                for (float x = -length * 0.5f + 0.1f + row % 2 * 0.09f; x < length * 0.5f; x += 0.185f)
                {
                    float r = 0.075f + (float)rng.NextDouble() * 0.02f, z = (float)rng.NextDouble() * 0.08f - 0.04f;
                    m.Cylinder(rng.NextDouble() < 0.4 ? M.WoodWorn : M.BarkDead, V(x, 0.09f + row * 0.155f, z - 0.22f), V(x, 0.09f + row * 0.155f, z + 0.22f), r, 8, 0f);
                }
            m.Collider(V(0f, 0.48f, 0f), V(length, 0.96f, 0.5f));
        }

        private static void Tent(PropMesh m, bool torn)
        {
            // Lona a dos aguas sobre dos palos; una, rajada de arriba abajo.
            foreach (float s in new[] { -1f, 1f })
                m.Box(M.Canvas, V(s * 0.52f, 0.62f, 0f), V(0.02f, 1.62f, torn && s > 0f ? 1.5f : 2.3f), 0f, Quaternion.Euler(0f, 0f, s * 40f));
            m.Quad(M.Canvas, V(-1.04f, 0f, 1.15f), V(-0.02f, 1.23f, 1.15f), V(0.02f, 1.23f, 1.15f), V(1.04f, 0f, 1.15f), 0f, 2f, 1.2f);
            foreach (float z in new[] { -1.18f, 1.18f }) m.Cylinder(M.WoodWorn, V(0f, 0f, z), V(0f, 1.32f, z), 0.02f, 8);
            m.Cylinder(M.WoodWorn, V(0f, 1.27f, -1.2f), V(0f, 1.27f, 1.2f), 0.012f, 6);
            m.Box(M.SuitDark, V(-0.2f, 0.06f, 0.1f), V(0.7f, 0.10f, 1.8f), 0.045f, Quaternion.Euler(0f, 6f, 0f));
            if (torn) m.Box(M.Canvas, V(1.05f, 0.03f, 0.8f), V(0.9f, 0.02f, 0.7f), 0f, Quaternion.Euler(3f, 30f, 0f));
            m.Collider(V(0f, 0.5f, 0f), V(1.4f, 1.0f, 2.3f));
        }
    }
}
