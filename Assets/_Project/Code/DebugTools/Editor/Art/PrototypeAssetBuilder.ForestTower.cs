using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Torre de vigilancia de incendios (usuario, 2026-12-24): de madera, cuatro tramos de escalera entre las patas, balcón con
    /// barandilla y caseta acristalada. Arriba la niebla queda debajo y no se ve el suelo del bosque. Su encargo: encender tres
    /// señales de humo repartidas por el mapa y marcarlas desde arriba en la mesa del buscador de incendios.
    /// Medidas en metros desde el centro de la torre; el frente, por donde se llega, es −Z.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static readonly Vector3 TowerAt = new(11.5f, 0f, -14.5f);
        private const float TowerDeck = 10.4f, FlightRise = TowerDeck / 4f, FlightX = 1.7f, LandingWide = 1.6f, LegX = 3.6f, LegFront = -3.9f, LegRear = 4.47f;
        private const float DeckX = 4.85f, DeckFront = -4.95f, DeckRear = 4.65f, LaneA = 2.5f, LaneB = 3.7f, HoleZ0 = LaneB - 0.6f, HoleZ1 = LaneB + 0.6f;
        private const float AlcoveX = 1.30f, AlcoveZ = 0.55f;
        private const float CabinX = 3.5f, CabinFront = -3.6f, CabinRear = 2.85f, CabinHeight = 2.5f;
        private static Vector4 TowerCabin => new(TowerAt.x - CabinX, TowerAt.z + CabinFront, TowerAt.x + CabinX, TowerAt.z + CabinRear);

        /// <summary>Metros hasta el claro de la torre (negativo: dentro).</summary>
        private static float TowerDistance(float x, float z) => RectDistance(Rect.MinMaxRect(TowerAt.x - 4.8f, TowerAt.z - 5.2f, TowerAt.x + 4.8f, TowerAt.z + 5.0f), x, z);

        private static readonly (string name, float x, float z)[] SignalFires = { ("Sur", -6.0f, -23.6f), ("Oeste", -18.7f, -3.0f), ("Lago", 15.8f, 20.5f) };

        private static void BuildForestTower()
        {
            var m = new PropMesh();
            m.At(TowerAt);
            Trestle(m);
            for (int i = 0; i < 4; i++) Flight(m, i % 2 == 0 ? 1f : -1f, i % 2 == 0 ? LaneA : LaneB, i * FlightRise);
            for (int i = 1; i < 4; i++) Landing(m, i % 2 == 1 ? 1f : -1f, i * FlightRise);
            Deck(m);
            Balcony(m);
            WoodSign(m, "torre", V(0f, 2.62f, LegFront - 0.10f), Vector3.back, 2.1f);
            m.Build("Torre_Estructura", labStatic, labMeshes);

            var c = new PropMesh();
            c.At(TowerAt);
            Cabin(c);
            c.Build("Torre_Caseta", labStatic, labMeshes);

            var f = new PropMesh();
            f.At(TowerAt + Vector3.up * TowerDeck);
            CabinFurniture(f);
            f.Build("Torre_Muebles", labStatic, labMeshes);

            var g = new PropMesh();
            g.At(TowerAt);
            TowerShed(g);
            g.Build("Torre_Cobertizo", labStatic, labMeshes);

            // Rescoldo en la estufa: alguien ha estado aquí hace poco.
            var ember = PointLight(labDynamic, TowerAt + V(2.78f, TowerDeck + 0.42f, -2.62f), new Color(1f, 0.42f, 0.14f), 0.9f, 2.6f);
            ember.name = "Luz_Estufa_Torre";

            // Escondites: el ropero y el catre arriba, un cajón de leña en el balcón y otro en el cobertizo del pie.
            Hide("Bosque_Torre_Ropero", HidingKind.Locker, TowerAt + V(-0.80f, TowerDeck, CabinRear - 0.40f), 0f);
            Hide("Bosque_Torre_Catre", HidingKind.Bed, TowerAt + V(CabinX - 0.50f, TowerDeck, 1.74f), 90f);
            Hide("Bosque_Torre_Balcon", HidingKind.Bin, TowerAt + V(2.48f, TowerDeck, 3.72f), -90f);
            Hide("Bosque_Torre_Cobertizo", HidingKind.Bin, TowerAt + V(2.70f, 0f, -2.24f), 90f);
        }

        // ---------------- Estructura ----------------

        /// <summary>Viga sin colisión entre dos puntos.</summary>
        private static void Beam(PropMesh m, Material mat, Vector3 a, Vector3 b, float w, float h) =>
            m.Box(mat, (a + b) * 0.5f, V(w, h, Vector3.Distance(a, b)), 0.012f, Quaternion.LookRotation(b - a, Mathf.Abs((b - a).normalized.y) > 0.95f ? Vector3.forward : Vector3.up));

        /// <summary>Patas, aspas y tirantes de cable. Por el frente y por la izquierda, abajo se pasa.</summary>
        private static void Trestle(PropMesh m)
        {
            var legs = new[] { V(-LegX, 0f, LegFront), V(LegX, 0f, LegFront), V(LegX, 0f, LegRear), V(-LegX, 0f, LegRear) };
            foreach (var leg in legs)
            {
                m.Solid(M.FloorConcrete, leg + V(0f, 0.08f, 0f), V(0.62f, 0.34f, 0.62f), 0.03f);
                m.Solid(M.WoodWorn, leg + V(0f, TowerDeck * 0.5f - 0.1f, 0f), V(0.26f, TowerDeck - 0.2f, 0.26f), 0.03f);
                foreach (float y in new[] { 3.4f, 6.9f }) m.Box(M.MetalRust, leg + V(0f, y, 0f), V(0.30f, 0.16f, 0.30f), 0.01f);
                float sx = Mathf.Sign(leg.x), sz = Mathf.Sign(leg.z);
                Vector3 anchor = V(sx * 6.8f, 0f, sz * 7.2f);
                anchor.y = GroundHeight(TowerAt.x + anchor.x, TowerAt.z + anchor.z);
                m.Cylinder(M.MetalDark, leg + V(0f, TowerDeck - 0.5f, 0f), anchor, 0.011f, 6, 0f);
                m.Cylinder(M.MetalRust, anchor - Vector3.up * 0.2f, anchor + Vector3.up * 0.22f, 0.035f, 8);
            }
            float[] levels = { 0.45f, 3.4f, 6.9f, TowerDeck - 0.35f };
            for (int side = 0; side < 4; side++)
            {
                Vector3 a = legs[side], b = legs[(side + 1) % 4], along = (b - a).normalized, inset = along * 0.12f;
                for (int k = 1; k < 3; k++) Beam(m, M.WoodWorn, a + inset + Vector3.up * levels[k], b - inset + Vector3.up * levels[k], 0.13f, 0.20f);
                for (int k = 0; k < 3; k++)
                {
                    if (k == 0 && side is 0 or 3 && k == 0) continue; // el paso
                    Beam(m, M.WoodWorn, a + inset + Vector3.up * levels[k], b - inset + Vector3.up * levels[k + 1], 0.07f, 0.17f);
                    Beam(m, M.WoodWorn, a + inset + Vector3.up * levels[k + 1], b - inset + Vector3.up * levels[k], 0.07f, 0.17f);
                }
                if (side is 1 or 2) m.Collider((a + b) * 0.5f + Vector3.up * 2.25f, side == 2 ? V(LegX * 2f, 1.5f, 0.10f) : V(0.10f, 1.5f, LegRear - LegFront)); // arriba bloquea de pie, agachado pasa por debajo de las aspas
            }
        }

        /// <summary>Tramo de doce peldaños sin contrahuella. Se pisa una rampa invisible, como en las demás escaleras del juego.</summary>
        private static void Flight(PropMesh m, float dir, float z, float y0)
        {
            const int steps = 13;
            const float rise = FlightRise / steps, tread = FlightX * 2f / steps, width = 1.2f;
            float x0 = -dir * FlightX, x1 = dir * FlightX;
            for (int i = 0; i < steps; i++)
                m.Box(M.WoodWorn, V(x0 + dir * (i + 0.5f) * tread, y0 + (i + 1) * rise - 0.025f, z), V(tread + 0.035f, 0.05f, width - 0.10f), 0.008f);
            foreach (float s in new[] { -1f, 1f })
                Beam(m, M.BoardsDark, V(x0 - dir * 0.05f, y0 - 0.02f, z + s * (width * 0.5f - 0.03f)), V(x1 - dir * 0.05f, y0 + FlightRise - 0.10f, z + s * (width * 0.5f - 0.03f)), 0.05f, 0.24f);
            Vector3 from = V(x0 - dir * tread, y0, z), to = V(x1 - dir * tread, y0 + FlightRise, z);
            var rot = Quaternion.LookRotation(to - from);
            m.Collider((from + to) * 0.5f - rot * Vector3.up * 0.08f, V(width, 0.16f, Vector3.Distance(from, to)), rot);
            m.Collider(V(x1 - dir * tread * 0.5f, y0 + FlightRise - 0.08f, z), V(tread + 0.10f, 0.16f, width)); // el último, llano
            foreach (float s in new[] { -1f, 1f })
                Railing(m, V(x0, y0, z + s * (width * 0.5f - 0.03f)), V(x1, y0 + FlightRise, z + s * (width * 0.5f - 0.03f)));
        }

        private static void Landing(PropMesh m, float side, float y)
        {
            float mid = side * (FlightX + LandingWide * 0.5f), edge = side * (FlightX + LandingWide), z0 = LaneA - 0.6f, z1 = LaneB + 0.6f;
            for (int i = 0; i < 8; i++) m.Box(M.WoodWorn, V(mid, y - 0.025f, z0 + 0.15f + i * 0.30f), V(LandingWide, 0.05f, 0.297f), 0.006f);
            m.Collider(V(mid, y - 0.08f, (z0 + z1) * 0.5f), V(LandingWide, 0.16f, z1 - z0));
            foreach (float z in new[] { z0 + 0.08f, z1 - 0.08f }) Beam(m, M.BoardsDark, V(side * FlightX, y - 0.14f, z), V(side * (LegX - 0.1f), y - 0.14f, z), 0.08f, 0.18f);
            Beam(m, M.BoardsDark, V(edge - side * 0.05f, y - 0.14f, z0), V(edge - side * 0.05f, y - 0.14f, z1), 0.08f, 0.18f);
            Railing(m, V(edge, y, z0 + 0.03f), V(edge, y, z1 - 0.03f));
            Railing(m, V(side * FlightX, y, z0 + 0.03f), V(edge, y, z0 + 0.03f));
            Railing(m, V(side * FlightX, y, z1 - 0.03f), V(edge, y, z1 - 0.03f));
        }

        /// <summary>Barandilla de madera con su colisión, recta o en pendiente.</summary>
        private static void Railing(PropMesh m, Vector3 a, Vector3 b)
        {
            float length = Vector3.Distance(a, b);
            int gaps = Mathf.Max(1, Mathf.RoundToInt(length / 1.25f));
            for (int i = 0; i <= gaps; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)i / gaps);
                m.Box(M.WoodWorn, p + Vector3.up * 0.50f, V(0.07f, 1.04f, 0.07f), 0.01f);
            }
            Beam(m, M.WoodWorn, a + Vector3.up * 1.04f, b + Vector3.up * 1.04f, 0.10f, 0.055f);
            Beam(m, M.WoodWorn, a + Vector3.up * 0.58f, b + Vector3.up * 0.58f, 0.035f, 0.10f);
            // En pendiente, a tramos rectos: una caja inclinada mete la esquina en el rellano y corta el paso.
            int parts = Mathf.Abs(b.y - a.y) < 0.01f ? 1 : 6;
            for (int i = 0; i < parts; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)i / parts), q = Vector3.Lerp(a, b, (i + 1f) / parts);
                float low = Mathf.Min(p.y, q.y), high = Mathf.Max(p.y, q.y) + 1.2f;
                m.Collider(V((p.x + q.x) * 0.5f, (low + high) * 0.5f, (p.z + q.z) * 0.5f), V(Mathf.Max(0.05f, Mathf.Abs(q.x - p.x)), high - low, Mathf.Max(0.05f, Mathf.Abs(q.z - p.z))));
            }
        }

        private static void Deck(PropMesh m)
        {
            const float y = TowerDeck;
            for (float z = DeckFront + 0.1f; z < DeckRear; z += 0.2f)
            {
                bool hole = z + 0.1f > HoleZ0 && z - 0.1f < HoleZ1;
                if (!hole) { m.Box(M.WoodWorn, V(0f, y - 0.025f, z), V(DeckX * 2f, 0.05f, 0.197f), 0.005f); continue; }
                m.Box(M.WoodWorn, V((-DeckX - FlightX) * 0.5f, y - 0.025f, z), V(DeckX - FlightX, 0.05f, 0.19f), 0.005f);
                m.Box(M.WoodWorn, V((DeckX + FlightX + 0.1f) * 0.5f, y - 0.025f, z), V(DeckX - FlightX - 0.1f, 0.05f, 0.19f), 0.005f);
            }
            const float thick = 0.16f, cy = y - thick * 0.5f;
            m.Collider(V(0f, cy, (DeckFront + HoleZ0) * 0.5f), V(DeckX * 2f, thick, HoleZ0 - DeckFront));
            m.Collider(V((-DeckX - FlightX) * 0.5f, cy, (HoleZ0 + DeckRear) * 0.5f), V(DeckX - FlightX, thick, DeckRear - HoleZ0));
            m.Collider(V((DeckX + FlightX + 0.1f) * 0.5f, cy, (HoleZ0 + DeckRear) * 0.5f), V(DeckX - FlightX - 0.1f, thick, DeckRear - HoleZ0));
            m.Collider(V(0f, cy, (HoleZ1 + DeckRear) * 0.5f), V(FlightX * 2f + 0.3f, thick, DeckRear - HoleZ1));
            foreach (float z in new[] { DeckFront + 0.08f, LegFront, -2.8f, -1.7f, -0.6f, 0.5f, 1.6f, LegRear }) Beam(m, M.BoardsDark, V(-DeckX, y - 0.15f, z), V(DeckX, y - 0.15f, z), 0.10f, 0.20f);
            foreach (float s in new[] { -1f, 1f })
            {
                Beam(m, M.WoodWorn, V(s * LegX, y - 0.36f, DeckFront), V(s * LegX, y - 0.36f, DeckRear), 0.18f, 0.24f);
                foreach (float z in new[] { LegFront, LegRear }) Beam(m, M.WoodWorn, V(s * LegX, y - 1.35f, z), V(s * (DeckX - 0.05f), y - 0.24f, z), 0.09f, 0.12f); // jabalcones
            }
            float x = DeckX - 0.08f, zf = DeckFront + 0.08f, zr = DeckRear - 0.08f;
            Railing(m, V(-x, y, zf), V(x, y, zf));
            Railing(m, V(x, y, zf), V(x, y, zr));
            Railing(m, V(-x, y, zr), V(x, y, zr));
            Railing(m, V(-x, y, zf), V(-x, y, zr));
            Railing(m, V(FlightX + 0.14f, y, HoleZ0 - 0.18f), V(FlightX + 0.14f, y, zr)); // al otro extremo del hueco
        }

        // ---------------- Caseta ----------------

        private static void Cabin(PropMesh m)
        {
            const float y = TowerDeck;
            // Pared baja de tablas, cristalera y dintel; alongX: la pared corre en X.
            void Wall(bool alongX, float at, float from, float to, bool glazed)
            {
                float mid = (from + to) * 0.5f, length = to - from;
                Vector3 P(float a, float h) => alongX ? V(a, y + h, at) : V(at, y + h, a);
                Vector3 S(float a, float h, float t) => alongX ? V(a, h, t) : V(t, h, a);
                if (!glazed) { m.Solid(M.Boards, P(mid, CabinHeight * 0.5f), S(length, CabinHeight, 0.07f), 0.006f); return; }
                m.Solid(M.Boards, P(mid, 0.46f), S(length, 0.92f, 0.07f), 0.006f);
                m.Box(M.WoodWorn, P(mid, 0.945f), S(length, 0.05f, 0.16f), 0.008f);
                m.Solid(M.Boards, P(mid, 2.26f), S(length, 0.48f, 0.07f), 0.006f);
                m.Box(M.WoodWorn, P(mid, 2.00f), S(length, 0.05f, 0.10f), 0.006f);
                m.Box(M.Glass, P(mid, 1.48f), S(length, 1.02f, 0.008f), 0f);
                m.GlassCollider(P(mid, 1.48f), S(length, 1.06f, 0.05f));
                int panes = Mathf.Max(1, Mathf.RoundToInt(length / 0.82f));
                for (int i = 0; i <= panes; i++) m.Box(M.WoodWorn, P(from + length * i / panes, 1.48f), S(0.055f, 1.04f, 0.07f), 0.006f);
                m.Box(M.WoodWorn, P(mid, 1.48f), S(length, 0.03f, 0.04f), 0.004f);
            }
            Wall(true, CabinFront, -CabinX, CabinX, true);
            Wall(false, CabinX, CabinFront, CabinRear, true);
            Wall(false, -CabinX, CabinFront, -1.35f, true);
            Wall(false, -CabinX, -0.15f, CabinRear, true);
            Wall(true, CabinRear, -CabinX, -1.35f, true);
            Wall(true, CabinRear, -1.35f, AlcoveX, false);
            Wall(true, CabinRear, AlcoveX, CabinX, true);
            // Alcoba del catre: dos tabiques y un paso sin puerta.
            m.Solid(M.BoardsDark, V(AlcoveX, y + CabinHeight * 0.5f, (AlcoveZ + CabinRear) * 0.5f), V(0.06f, CabinHeight, CabinRear - AlcoveZ), 0.006f);
            m.Solid(M.BoardsDark, V((2.52f + CabinX) * 0.5f, y + CabinHeight * 0.5f, AlcoveZ), V(CabinX - 2.52f, CabinHeight, 0.06f), 0.006f);
            m.Solid(M.BoardsDark, V((AlcoveX + 2.52f) * 0.5f, y + 2.30f, AlcoveZ), V(2.52f - AlcoveX, 0.40f, 0.06f), 0.006f);
            foreach (float px in new[] { AlcoveX, 2.52f }) m.Solid(M.WoodWorn, V(px, y + CabinHeight * 0.5f, AlcoveZ), V(0.09f, CabinHeight, 0.10f), 0.01f);
            m.Solid(M.Boards, V(-CabinX, y + 2.31f, -0.75f), V(0.07f, 0.38f, 1.2f), 0.006f);
            foreach (float z in new[] { -1.35f, -0.15f }) m.Solid(M.WoodWorn, V(-CabinX, y + CabinHeight * 0.5f, z), V(0.12f, CabinHeight, 0.10f), 0.01f);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float z in new[] { CabinFront, CabinRear }) m.Solid(M.WoodWorn, V(sx * CabinX, y + CabinHeight * 0.5f, z), V(0.16f, CabinHeight, 0.16f), 0.015f);

            // Tejado a cuatro aguas con su linterna.
            const float cz = (CabinFront + CabinRear) * 0.5f, ex = CabinX + 0.75f, ez = (CabinRear - CabinFront) * 0.5f + 0.75f, eave = y + CabinHeight + 0.04f, neck = y + 4.35f, n = 0.46f;
            m.Box(M.BoardsDark, V(0f, eave - 0.02f, cz), V(ex * 2f, 0.05f, ez * 2f), 0f);
            Hip(eave + 0.01f, ex, ez, neck, n, cz);
            m.Box(M.BoardsDark, V(0f, neck + 0.20f, cz), V(0.80f, 0.60f, 0.80f), 0.01f);
            for (int i = 0; i < 4; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Box(M.WoodWorn, V(0f, neck + 0.10f + i * 0.11f, cz + s * 0.41f), V(0.56f, 0.03f, 0.05f), 0.004f);
                    m.Box(M.WoodWorn, V(s * 0.41f, neck + 0.10f + i * 0.11f, cz), V(0.05f, 0.03f, 0.56f), 0.004f);
                }
            m.Box(M.BoardsDark, V(0f, neck + 0.52f, cz), V(1.16f, 0.04f, 1.16f), 0f);
            Hip(neck + 0.54f, 0.60f, 0.60f, neck + 1.0f, 0.05f, cz);
            m.Cylinder(M.MetalRust, V(0f, neck + 0.95f, cz), V(0f, neck + 1.75f, cz), 0.018f, 8);

            void Hip(float y0, float x, float z, float y1, float top, float c)
            {
                var low = new[] { V(-x, y0, c - z), V(x, y0, c - z), V(x, y0, c + z), V(-x, y0, c + z) };
                var high = new[] { V(-top, y1, c - top), V(top, y1, c - top), V(top, y1, c + top), V(-top, y1, c + top) };
                for (int i = 0; i < 4; i++)
                {
                    int k = (i + 1) % 4;
                    m.Quad(M.Shingle, low[i], high[i], high[k], low[k], 0f, Vector3.Distance(low[i], low[k]), Vector3.Distance((low[i] + low[k]) * 0.5f, (high[i] + high[k]) * 0.5f));
                    m.Cylinder(M.BoardsDark, low[i], high[i], 0.045f, 8, 0f); // limatesa
                }
            }
        }

        /// <summary>Lo que dejó el último vigía. Suelo de la caseta en y = 0.</summary>
        private static void CabinFurniture(PropMesh m)
        {
            const float back = CabinFront + 0.035f; // cara de dentro de la cristalera del frente
            // Mesa de la radio, bajo la cristalera.
            const float dz = back + 0.32f;
            m.Solid(M.Boards, V(-0.70f, 0.74f, dz), V(1.9f, 0.05f, 0.60f), 0.008f);
            foreach (float x in new[] { -1.58f, 0.18f }) foreach (float z in new[] { -0.24f, 0.24f }) m.Box(M.WoodWorn, V(x, 0.36f, dz + z), V(0.06f, 0.72f, 0.06f), 0.008f);
            m.Solid(M.Boards, V(-0.02f, 0.60f, dz), V(0.42f, 0.24f, 0.52f), 0.006f); // cajón
            m.Sphere(M.MetalBare, V(-0.02f, 0.60f, dz + 0.275f), 0.016f, 10);
            m.Solid(M.MetalGreen, V(-1.32f, 0.90f, dz - 0.05f), V(0.44f, 0.27f, 0.26f), 0.015f);
            m.Box(M.MetalDark, V(-1.32f, 0.90f, dz + 0.082f), V(0.38f, 0.21f, 0.008f), 0.003f);
            foreach (float x in new[] { -1.44f, -1.20f }) m.Cylinder(M.Chrome, V(x, 0.86f, dz + 0.085f), V(x, 0.86f, dz + 0.115f), 0.026f, 14);
            m.Cylinder(M.Chrome, V(-1.14f, 1.03f, dz - 0.10f), V(-1.08f, 1.80f, dz - 0.12f), 0.004f, 6);
            m.Pipe(M.Rubber, 0.006f, V(-1.12f, 0.84f, dz + 0.08f), V(-1.02f, 0.78f, dz + 0.15f), V(-0.94f, 0.79f, dz + 0.11f));
            m.Box(M.Rubber, V(-0.92f, 0.79f, dz + 0.11f), V(0.06f, 0.045f, 0.09f), 0.012f);
            foreach (float s in new[] { -1f, 1f }) m.Cylinder(M.MetalDark, V(-0.02f + s * 0.035f, 0.80f, dz - 0.08f), V(-0.02f + s * 0.035f, 0.80f, dz + 0.06f), 0.028f, 14); // prismáticos
            m.Box(M.MetalDark, V(-0.02f, 0.80f, dz - 0.02f), V(0.07f, 0.02f, 0.05f), 0.006f);
            m.Cylinder(M.MetalWhite, V(-0.30f, 0.765f, dz - 0.12f), V(-0.30f, 0.855f, dz - 0.12f), 0.042f, 16); // taza
            m.Box(M.BoardsDark, V(-0.60f, 0.775f, dz + 0.10f), V(0.34f, 0.022f, 0.24f), 0.004f, Quaternion.Euler(0f, 8f, 0f)); // libro de guardia
            m.Box(M.Paper, V(-0.60f, 0.788f, dz + 0.10f), V(0.31f, 0.006f, 0.22f), 0f, Quaternion.Euler(0f, 8f, 0f));
            // Banqueta con patas aisladas: así se espera a que pase una tormenta.
            Vector3 stool = V(-0.95f, 0f, dz + 0.72f);
            m.Solid(M.WoodWorn, stool + V(0f, 0.46f, 0f), V(0.40f, 0.05f, 0.40f), 0.01f);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            {
                m.Cylinder(M.WoodWorn, stool + V(sx * 0.15f, 0.06f, sz * 0.15f), stool + V(sx * 0.13f, 0.44f, sz * 0.13f), 0.02f, 8);
                m.Cylinder(M.GlassGreen, stool + V(sx * 0.15f, 0f, sz * 0.15f), stool + V(sx * 0.15f, 0.07f, sz * 0.15f), 0.035f, 12);
            }

            // Estufa de hierro con su tubo, que sale por el tejado, y una cafetera.
            Vector3 stove = V(2.78f, 0f, back + 0.52f);
            m.Solid(M.MetalRust, stove + V(0f, 0.02f, 0f), V(0.86f, 0.03f, 0.86f), 0.004f);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) m.Cylinder(M.MetalDark, stove + V(sx * 0.18f, 0.03f, sz * 0.18f), stove + V(sx * 0.15f, 0.20f, sz * 0.15f), 0.022f, 8);
            m.Cylinder(M.MetalDark, stove + V(0f, 0.18f, 0f), stove + V(0f, 0.74f, 0f), 0.25f, 24, 0.02f);
            m.Cylinder(M.MetalDark, stove + V(0f, 0.74f, 0f), stove + V(0f, 0.78f, 0f), 0.29f, 24, 0.008f);
            m.Collider(stove + V(0f, 0.42f, 0f), V(0.52f, 0.78f, 0.52f));
            m.Box(M.MetalBare, stove + V(0f, 0.44f, 0.245f), V(0.24f, 0.22f, 0.03f), 0.01f);
            for (int i = 0; i < 4; i++) m.Box(M.Ember, stove + V(-0.06f + i * 0.04f, 0.42f, 0.262f), V(0.014f, 0.12f, 0.004f), 0f);
            m.Cylinder(M.MetalDark, stove + V(0f, 0.76f, -0.10f), stove + V(0f, 3.75f, -0.10f), 0.065f, 16);
            m.Cylinder(M.MetalRust, stove + V(0f, 3.75f, -0.10f), stove + V(0f, 3.84f, -0.10f), 0.12f, 16);
            m.Cylinder(M.MetalWhite, stove + V(0.10f, 0.78f, 0.10f), stove + V(0.10f, 0.96f, 0.10f), 0.062f, 16, 0.014f);
            m.Cylinder(M.MetalWhite, stove + V(0.15f, 0.86f, 0.13f), stove + V(0.23f, 0.94f, 0.18f), 0.014f, 8);

            // Librería baja con los partes de cada verano.
            Vector3 books = V(-CabinX + 0.035f + 0.16f, 0f, -2.45f);
            m.Solid(M.BoardsDark, books + V(0f, 0.02f, 0f), V(0.30f, 0.04f, 1.70f), 0.004f);
            m.Solid(M.BoardsDark, books + V(0f, 0.45f, 0f), V(0.30f, 0.03f, 1.70f), 0.004f);
            m.Solid(M.BoardsDark, books + V(0f, 0.88f, 0f), V(0.32f, 0.03f, 1.74f), 0.004f);
            foreach (float z in new[] { -0.84f, 0f, 0.84f }) m.Solid(M.BoardsDark, books + V(0f, 0.45f, z), V(0.30f, 0.88f, 0.03f), 0.004f);
            var rng = new System.Random(41);
            var spines = new[] { M.MetalGreen, M.SuitDark, M.MetalRed, M.BoardsDark, M.Cardboard, M.Paper };
            for (int row = 0; row < 2; row++)
                for (float z = -0.79f; z < 0.76f; z += 0.05f)
                {
                    if (Mathf.Abs(z) < 0.05f || rng.NextDouble() < 0.22) continue; // faltan tomos
                    float h = 0.22f + (float)rng.NextDouble() * 0.10f;
                    m.Box(spines[rng.Next(spines.Length)], books + V(0.02f, (row == 0 ? 0.04f : 0.465f) + h * 0.5f, z), V(0.21f, h, 0.038f), 0.004f, Quaternion.Euler(rng.NextDouble() < 0.15 ? 9f : 0f, 0f, 0f));
                }

            // Tablero con fotos atadas con hilo rojo, en el tabique de la alcoba.
            Vector3 pin = V(AlcoveX - 0.045f, 1.55f, 1.92f);
            m.Box(M.WoodWorn, pin, V(0.025f, 0.80f, 1.14f), 0.006f);
            m.Box(M.Cardboard, pin - Vector3.right * 0.010f, V(0.012f, 0.72f, 1.06f), 0f);
            var photos = new[] { (0.40f, 0.20f), (0.08f, 0.24f), (-0.30f, 0.16f), (0.26f, -0.12f), (-0.10f, -0.08f), (-0.38f, -0.20f) };
            for (int i = 0; i < photos.Length; i++)
            {
                Vector3 at = pin + V(-0.019f, photos[i].Item2, photos[i].Item1);
                var tilt = Quaternion.Euler(i * 23 % 11 - 5f, 0f, 0f);
                m.Box(M.Paper, at, V(0.003f, 0.17f, 0.21f), 0f, tilt);
                m.Box(i == 4 ? M.Rubber : M.MetalDark, at + tilt * V(-0.002f, 0.012f, 0f), V(0.002f, 0.125f, 0.185f), 0f, tilt); // una, quemada
                m.Sphere(M.MetalRed, at + V(-0.006f, 0.07f, 0f), 0.008f, 8);
                if (i > 0) m.Cylinder(M.MetalRed, at + V(-0.008f, 0.07f, 0f), pin + V(-0.027f, photos[i - 1].Item2 + 0.07f, photos[i - 1].Item1), 0.0022f, 5, 0f);
            }

            // Estera, conservas encima de la alacena, botas y un impermeable colgado.
            m.Box(M.SuitDark, V(-0.35f, 0.006f, 0.95f), V(2.0f, 0.010f, 1.15f), 0f, Quaternion.Euler(0f, 4f, 0f));
            foreach (var (x, h) in new[] { (-3.20f, 0.11f), (-3.10f, 0.11f), (-3.15f, 0.09f) }) m.Cylinder(M.MetalBare, V(x, 0.945f, CabinRear - 0.20f), V(x, 0.945f + h, CabinRear - 0.20f), 0.040f, 14);
            m.Cylinder(M.Paper, V(-2.66f, 0.945f, CabinRear - 0.20f), V(-2.66f, 1.005f, CabinRear - 0.20f), 0.022f, 10);
            foreach (float z in new[] { 0.10f, 0.26f })
            {
                m.Box(M.Rubber, V(-CabinX + 0.20f, 0.05f, z), V(0.28f, 0.10f, 0.10f), 0.03f, Quaternion.Euler(0f, z * 40f, 0f));
                m.Cylinder(M.Rubber, V(-CabinX + 0.12f, 0.08f, z), V(-CabinX + 0.12f, 0.36f, z), 0.055f, 12);
            }
            foreach (float s in new[] { 0f, 1f }) m.Cylinder(M.MetalDark, V(2.82f + s * 0.40f, 1.72f, AlcoveZ - 0.03f), V(2.82f + s * 0.40f, 1.74f, AlcoveZ - 0.11f), 0.008f, 8);
            Vector3 coat = V(2.84f, 0f, AlcoveZ - 0.10f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(M.Canvas, coat + V(s * 0.095f, 1.17f, 0f), V(0.20f, 0.86f, 0.08f), 0.03f, Quaternion.Euler(0f, 0f, s * 3.5f)); // faldón
                m.Box(M.Canvas, coat + V(s * 0.235f, 1.26f, 0f), V(0.11f, 0.60f, 0.09f), 0.035f, Quaternion.Euler(0f, 0f, s * 8f)); // manga
            }
            m.Box(M.Canvas, coat + V(0f, 1.60f, 0f), V(0.34f, 0.10f, 0.10f), 0.04f);
            m.Box(M.Canvas, coat + V(0f, 1.68f, 0.01f), V(0.19f, 0.15f, 0.10f), 0.05f, Quaternion.Euler(14f, 0f, 0f)); // capucha caída
            for (int i = 0; i < 4; i++) m.Box(M.MetalDark, coat + V(0f, 1.48f - i * 0.17f, -0.045f), V(0.018f, 0.030f, 0.010f), 0.003f);

            // Muescas de los días, dentro de la alcoba: de cinco en cinco, hasta que dejan de ser rectas.
            for (int i = 0; i < 33; i++)
            {
                int five = i / 5, k = i % 5;
                float x = AlcoveX + 0.033f, z = 1.05f + five % 4 * 0.30f + k * 0.045f, y = 1.62f - five / 4 * 0.22f;
                m.Box(M.WoodWorn, V(x, y, k == 4 ? z - 0.115f : z), V(0.004f, 0.13f, 0.010f), 0f, Quaternion.Euler(k == 4 ? 62f : i > 26 ? (i * 37 % 50) - 25f : 0f, 0f, 0f));
            }

            // Gancho del farol.
            m.Cylinder(M.MetalDark, V(0f, 2.46f, -0.33f), V(0f, 2.24f, -0.33f), 0.005f, 6);
        }

        /// <summary>Lo del balcón: catalejo en la esquina, campana de niebla y manta en la barandilla. Y la silla del rellano.</summary>
        private static void Balcony(PropMesh m)
        {
            const float y = TowerDeck;
            Vector3 scope = V(DeckX - 0.52f, y, DeckFront + 0.52f);
            for (int i = 0; i < 3; i++) m.Cylinder(M.WoodWorn, scope + Quaternion.Euler(0f, i * 120f + 15f, 0f) * V(0f, 0f, 0.30f), scope + Vector3.up * 1.12f, 0.018f, 8);
            m.Cylinder(M.MetalDark, scope + Vector3.up * 1.08f, scope + Vector3.up * 1.22f, 0.035f, 12);
            Vector3 aim = V(0.52f, 0.10f, -0.62f).normalized;
            m.Cylinder(M.MetalYellow, scope + Vector3.up * 1.28f - aim * 0.38f, scope + Vector3.up * 1.28f + aim * 0.20f, 0.034f, 18);
            m.Cylinder(M.BoardsDark, scope + Vector3.up * 1.28f + aim * 0.16f, scope + Vector3.up * 1.28f + aim * 0.46f, 0.046f, 18);
            m.Collider(scope + Vector3.up * 0.65f, V(0.30f, 1.3f, 0.30f));

            Vector3 bell = V(-DeckX + 0.34f, y, DeckFront + 0.34f); // campana, en la esquina de la izquierda
            m.Solid(M.WoodWorn, bell + Vector3.up * 1.05f, V(0.10f, 2.1f, 0.10f), 0.01f);
            m.Box(M.WoodWorn, bell + V(0.20f, 2.02f, 0.20f), V(0.08f, 0.08f, 0.62f), 0.01f, Quaternion.Euler(0f, 45f, 0f));
            m.Lathe(M.MetalYellow, bell + V(0.32f, 1.66f, 0.32f), Vector3.up, new[] { new Vector2(0.125f, 0f), new Vector2(0.105f, 0.05f), new Vector2(0.080f, 0.16f), new Vector2(0.055f, 0.22f), new Vector2(0.012f, 0.245f), new Vector2(0.012f, 0.33f) }, 24, true);
            m.Cylinder(M.Rubber, bell + V(0.32f, 1.70f, 0.32f), bell + V(0.32f, 1.38f, 0.32f), 0.007f, 6);

            m.Box(M.Canvas, V(DeckX - 0.08f, y + 0.80f, -1.2f), V(0.13f, 0.56f, 0.95f), 0.03f); // manta tendida

            // La silla del segundo rellano, de cara al bosque.
            m.At(TowerAt + V(-FlightX - LandingWide + 0.30f, FlightRise * 2f, 3.72f), 90f);
            m.Box(M.WoodWorn, V(0f, 0.45f, 0f), V(0.42f, 0.04f, 0.40f), 0.01f);
            foreach (float sx in new[] { -0.18f, 0.18f })
            {
                m.Box(M.WoodWorn, V(sx, 0.22f, -0.17f), V(0.04f, 0.44f, 0.04f), 0.006f);
                m.Box(M.WoodWorn, V(sx, 0.50f, 0.18f), V(0.04f, 1.00f, 0.04f), 0.006f);
            }
            foreach (float h in new[] { 0.66f, 0.80f, 0.94f }) m.Box(M.WoodWorn, V(0f, h, 0.18f), V(0.36f, 0.06f, 0.02f), 0.005f);
            m.Collider(V(0f, 0.48f, 0f), V(0.40f, 0.96f, 0.40f));
            m.At(TowerAt);
        }

        /// <summary>Cobertizo al pie, entre las patas: tablas, tejado de chapa y herramientas. Se entra por la izquierda.</summary>
        private static void TowerShed(PropMesh m)
        {
            const float x0 = 0.45f, x1 = 3.25f, z0 = -3.55f, z1 = -0.85f, h = 2.3f, d0 = -2.85f, d1 = -1.65f;
            m.Solid(M.BoardsDark, V((x0 + x1) * 0.5f, h * 0.5f, z0), V(x1 - x0, h, 0.07f), 0.006f);
            m.Solid(M.BoardsDark, V((x0 + x1) * 0.5f, h * 0.5f, z1), V(x1 - x0, h, 0.07f), 0.006f);
            m.Solid(M.BoardsDark, V(x1, h * 0.5f, (z0 + z1) * 0.5f), V(0.07f, h, z1 - z0), 0.006f);
            m.Solid(M.BoardsDark, V(x0, h * 0.5f, (z0 + d0) * 0.5f), V(0.07f, h, d0 - z0), 0.006f);
            m.Solid(M.BoardsDark, V(x0, h * 0.5f, (d1 + z1) * 0.5f), V(0.07f, h, z1 - d1), 0.006f);
            m.Solid(M.BoardsDark, V(x0, h - 0.10f, (d0 + d1) * 0.5f), V(0.07f, 0.20f, d1 - d0), 0.006f);
            foreach (float z in new[] { d0, d1 }) m.Solid(M.WoodWorn, V(x0, h * 0.5f, z), V(0.11f, h, 0.09f), 0.01f);
            m.Solid(M.MetalRust, V((x0 + x1) * 0.5f, h + 0.10f, (z0 + z1) * 0.5f), V(x1 - x0 + 0.5f, 0.04f, z1 - z0 + 0.4f), 0.004f, Quaternion.Euler(0f, 0f, 4f));
            // Herramientas colgadas en la pared del frente: batefuegos, pala y hacha. Falta una.
            m.Box(M.WoodWorn, V(1.45f, 1.72f, z0 + 0.05f), V(1.5f, 0.08f, 0.03f), 0.006f);
            foreach (float x in new[] { 0.90f, 1.27f, 1.64f, 2.01f }) m.Cylinder(M.MetalDark, V(x, 1.72f, z0 + 0.06f), V(x, 1.74f, z0 + 0.14f), 0.008f, 8);
            foreach (float x in new[] { 0.90f, 1.27f, 2.01f }) m.Cylinder(M.WoodWorn, V(x, 1.78f, z0 + 0.11f), V(x, 0.55f, z0 + 0.10f), 0.016f, 8);
            m.Box(M.Rubber, V(0.90f, 0.42f, z0 + 0.10f), V(0.30f, 0.34f, 0.02f), 0.006f);
            m.Box(M.MetalGrey, V(1.27f, 0.42f, z0 + 0.10f), V(0.20f, 0.30f, 0.03f), 0.012f);
            m.Box(M.MetalRust, V(2.07f, 0.62f, z0 + 0.10f), V(0.20f, 0.12f, 0.035f), 0.008f);
            for (int k = 0; k < 3; k++) // manguera enrollada
            {
                float r = 0.24f - k * 0.035f;
                m.Pipe(M.Canvas, 0.022f, Enumerable.Range(0, 21).Select(i => V(2.72f + Mathf.Cos(i * Mathf.PI / 10f) * r, 1.46f - k * 0.012f + Mathf.Sin(i * Mathf.PI / 10f) * r, z0 + 0.075f + k * 0.03f)).ToArray());
            }
            m.Solid(M.MetalRed, V(2.86f, 0.20f, z0 + 0.32f), V(0.36f, 0.40f, 0.19f), 0.03f); // bidón
        }

        // ---------------- Mar de niebla ----------------

        /// <summary>Tres capas horizontales que <see cref="FogBanks"/> enciende al subir.</summary>
        private static MeshRenderer BuildFogSea()
        {
            const float half = 170f;
            var at = new List<Vector3>();
            var layer = new List<Vector2>();
            var tri = new List<int>();
            foreach (var (y, k) in new[] { (4.7f, 0f), (5.6f, 1f), (6.4f, 2f) })
            {
                int q = at.Count;
                foreach (var (x, z) in new[] { (-half, -half), (-half, half), (half, half), (half, -half) }) { at.Add(V(x, y, z)); layer.Add(new Vector2(k, 0f)); }
                tri.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 });
            }
            var mesh = new Mesh { name = "Mar_de_niebla" };
            mesh.SetVertices(at);
            mesh.SetUVs(0, layer);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, labMeshes);
            var go = new GameObject("Mar_de_niebla");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = M.FogSea;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.allowOcclusionWhenDynamic = false;
            r.enabled = false;
            return r;
        }

        // ---------------- Encargo: las tres columnas ----------------

        private static void BuildTowerErrand()
        {
            var chest = RewardBox("Arcon_Torre", TowerAt + V(0.50f, TowerDeck, CabinRear - 0.60f), 180f);
            errandRewards.Add((chest, new[] { dartGunItem, syringeItem, batteryItem }, "Bosque_Columnas", "Hoja arrancada del cuaderno",
                "Tres columnas, a la misma altura, sin viento. Las marqué en la mesa: las tres líneas se cruzan en un valle que no está en ningún mapa.\n\nLlamé por radio para dar el aviso. Contestó una voz de mujer, muy joven, y me pidió que no mandara a nadie. Luego me dio las gracias por mi nombre.\n\nSi las habéis encendido vosotros, ya sabe que estáis aquí."));
            var points = SignalFires.Select((s, i) => BuildSignalFire(s.name, V(s.x, GroundHeight(s.x, s.z), s.z), i)).Append(BuildFireFinder(SignalFires.Length)).ToArray();
            Errand("Encargo_4_Columnas", "Las tres columnas", "Marcadas las tres columnas: el arcón de la torre ya se puede abrir", points, chest, null, BuildTowerLamp());
        }

        /// <summary>Señal de humo: leña apilada en su cerco de piedras. Encendida, arde toda la partida y su columna asoma por encima de la niebla.</summary>
        private static ErrandPoint BuildSignalFire(string name, Vector3 at, int index)
        {
            var root = Interactive("Senal_" + name, at, index * 40f, out var audio);
            audio.maxDistance = 26f;
            var rng = new System.Random(500 + index);
            var m = new PropMesh();
            for (int i = 0; i < 13; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 360f / 13f, 0f) * Vector3.forward;
                m.Box(M.Rock, d * 0.86f + Vector3.up * 0.08f, V(0.32f, 0.26f, 0.26f), 0.09f, Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 8f));
            }
            m.Cylinder(M.Soil, Vector3.zero, Vector3.up * 0.03f, 0.78f, 22);
            for (int i = 0; i < 9; i++) // en pabellón
            {
                Vector3 d = Quaternion.Euler(0f, i * 40f + 7f, 0f) * Vector3.forward;
                m.Cylinder(i % 3 == 0 ? M.Bark : M.BarkDead, d * 0.60f + Vector3.up * 0.02f, d * -0.06f + Vector3.up * (1.12f + 0.16f * (float)rng.NextDouble()), 0.052f, 8);
            }
            // Bidón rojo y tabla con el número de la señal.
            m.Box(M.MetalRed, V(1.18f, 0.20f, 0.42f), V(0.32f, 0.40f, 0.17f), 0.03f, Quaternion.Euler(0f, 24f, 0f));
            m.Cylinder(M.MetalDark, V(1.10f, 0.40f, 0.44f), V(1.08f, 0.47f, 0.44f), 0.025f, 10);
            m.Cylinder(M.BarkDead, V(-1.10f, -0.3f, 0.35f), V(-1.10f, 1.15f, 0.35f), 0.035f, 8);
            m.Box(M.WoodWorn, V(-1.10f, 1.02f, 0.40f), V(0.36f, 0.26f, 0.03f), 0.008f);
            for (int i = 0; i <= index; i++) m.Box(M.MetalYellow, V(-1.10f - 0.035f * index + i * 0.07f, 1.02f, 0.418f), V(0.022f, 0.13f, 0.004f), 0f);
            m.Fill(root, labMeshes);
            Solid(root, V(0f, 0.55f, 0f), V(1.45f, 1.1f, 1.45f));

            var on = new GameObject("Ardiendo");
            on.transform.SetParent(root.transform, false);
            BuildCampfire("Hoguera_Senal_" + name, at + Vector3.up * 0.12f, 1.35f);
            GameObject.Find("Hoguera_Senal_" + name).transform.SetParent(on.transform, true);
            var column = new GameObject("Columna_de_humo");
            column.transform.SetParent(on.transform, false);
            column.transform.localPosition = Vector3.up * 1.0f;
            column.AddComponent<MeshFilter>().sharedMesh = SmokeColumnMesh();
            var r = column.AddComponent<MeshRenderer>();
            r.sharedMaterial = M.SignalSmoke;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.allowOcclusionWhenDynamic = false;
            var point = Point(root, audio, ErrandPoint.Kind.Lantern, index, "Encender la señal de humo", null, Vector3.zero, new Object[0], new Object[] { on });
            on.SetActive(false);
            return point;
        }

        private static Mesh smokeColumn;

        private static Mesh SmokeColumnMesh()
        {
            if (smokeColumn != null && AssetDatabase.Contains(smokeColumn) && AssetDatabase.GetAssetPath(smokeColumn) == AssetDatabase.GetAssetPath(labMeshes)) return smokeColumn;
            const int rows = 18;
            var at = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int i = 0; i <= rows; i++)
                foreach (float x in new[] { -1f, 1f }) { at.Add(V(0f, 27f * i / rows, 0f)); uv.Add(new Vector2(x, (float)i / rows)); }
            for (int i = 0; i < rows; i++) { int q = i * 2; tri.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); }
            smokeColumn = new Mesh { name = "Columna_de_humo" };
            smokeColumn.SetVertices(at);
            smokeColumn.SetUVs(0, uv);
            smokeColumn.SetTriangles(tri, 0);
            smokeColumn.bounds = new Bounds(V(2f, 14f, 1f), V(16f, 32f, 16f)); // el sombreador la abre y la tumba
            AssetDatabase.AddObjectToAsset(smokeColumn, labMeshes);
            return smokeColumn;
        }

        /// <summary>Mesa del buscador de incendios, en medio de la caseta: plano redondo, aro graduado y mira que gira.</summary>
        private static ErrandPoint BuildFireFinder(int index)
        {
            var root = Interactive("Buscador_Torre", TowerAt + V(0f, TowerDeck, -0.33f), 0f, out var audio);
            audio.maxDistance = 20f;
            var m = new PropMesh();
            m.Box(M.Boards, V(0f, 0.44f, 0f), V(0.52f, 0.88f, 0.52f), 0.012f);
            m.Box(M.WoodWorn, V(0f, 0.90f, 0f), V(0.80f, 0.05f, 0.80f), 0.012f);
            m.Cylinder(M.MetalDark, V(0f, 0.925f, 0f), V(0f, 0.945f, 0f), 0.36f, 40, 0.004f);
            m.Cylinder(M.Paper, V(0f, 0.945f, 0f), V(0f, 0.949f, 0f), 0.315f, 40, 0f);
            m.Panel(M.Image("plan_bosque"), V(0f, 0.951f, 0f), Vector3.up, new Vector2(0.36f, 0.45f));
            m.Lathe(M.MetalYellow, V(0f, 0.945f, 0f), Vector3.up, new[] { new Vector2(0.320f, 0f), new Vector2(0.352f, 0f), new Vector2(0.352f, 0.014f), new Vector2(0.320f, 0.014f), new Vector2(0.320f, 0f) }, 48);
            for (int i = 0; i < 36; i++)
            {
                var turn = Quaternion.Euler(0f, i * 10f, 0f);
                m.Box(M.Rubber, turn * V(0f, 0.9602f, 0.342f), V(0.003f, 0.001f, i % 9 == 0 ? 0.020f : 0.010f), 0f, turn);
            }
            m.Fill(root, labMeshes);
            var sight = new PropMesh();
            sight.Box(M.MetalBare, V(0f, 0.022f, 0f), V(0.026f, 0.008f, 0.68f), 0.002f);
            sight.Box(M.MetalYellow, V(0f, 0.075f, 0.325f), V(0.050f, 0.11f, 0.006f), 0.002f);
            foreach (float s in new[] { -1f, 1f }) sight.Box(M.MetalYellow, V(s * 0.020f, 0.085f, -0.325f), V(0.010f, 0.13f, 0.006f), 0.002f);
            sight.Cylinder(M.Chrome, V(0f, 0.014f, 0f), V(0f, 0.036f, 0f), 0.018f, 14);
            var arm = sight.Build("Mira", root.transform, labMeshes, V(0f, 0.945f, 0f), isStatic: false).transform;
            Solid(root, V(0f, 0.50f, 0f), V(0.80f, 1.0f, 0.80f));
            var pending = Pilot(root.transform, "Pendiente", M.GlowRed, V(0.35f, 0.935f, -0.36f), 0.012f);
            var done = Pilot(root.transform, "Marcado", M.GlowGreen, V(0.35f, 0.935f, -0.36f), 0.012f);
            var point = Point(root, audio, ErrandPoint.Kind.Clock, index, "Marcar las tres columnas", arm, V(0f, 215f, 0f), new Object[] { pending }, new Object[] { done });
            SetBool(point, "needsRest", true);
            SetString(point, "missing", "Faltan columnas de humo que marcar");
            return point;
        }

        /// <summary>Al completarlo se encienden el farol de la caseta y una luz en lo alto del tejado, que ya se distingue desde cualquier sitio alto.</summary>
        private static GameObject BuildTowerLamp()
        {
            var root = new GameObject("Farol_Torre");
            root.transform.SetParent(labDynamic, false);
            root.transform.position = TowerAt + V(0f, TowerDeck, -0.33f);
            var m = new PropMesh();
            LanternBody(m, V(0f, 1.90f, 0f), lit: true);
            m.Fill(root, labMeshes);
            LanternFlame(root, V(0f, 1.90f, 0f), 2.6f, 6f);
            root.SetActive(false);
            return root;
        }

        private static void BuildTowerNotes()
        {
            Note("Bosque_Torre", TowerAt + V(AlcoveX - 0.04f, TowerDeck + 1.50f, 0.98f), Vector3.left, "Cuaderno de la vigía",
                "Turno de verano, noche 31. Desde aquí arriba no hay bosque: hay un mar blanco y las puntas de los pinos. Debajo se oyen pasos, pero la niebla no se mueve.\n\nNoche 32. Los pasos han subido hasta el segundo rellano y se han sentado.\n\nNoche 33. He bajado a mirar. En el rellano hay una silla. No la hemos subido ninguno.");
            var board = new PropMesh();
            Vector3 at = TowerAt + V(-FlightX - LandingWide + 0.10f, FlightRise * 2f + 1.42f, 2.55f);
            board.Box(M.BoardsDark, at - Vector3.right * 0.03f, V(0.04f, 0.56f, 0.52f), 0.01f);
            foreach (float s in new[] { -1f, 1f }) board.Box(M.WoodWorn, at + V(-0.05f, -0.5f, s * 0.20f), V(0.05f, 1.6f, 0.05f), 0.008f);
            board.Build("Torre_Tablilla", labStatic, labMeshes);
            Note("Bosque_Rellano", at + V(0.01f, 0f, 0f), Vector3.right, "Aviso a mitad de la escalera",
                "Son cincuenta y dos peldaños. Cuéntelos al subir.\n\nSi al bajar le salen cincuenta y tres, no pise el último: quédese donde esté hasta que amanezca.");
        }
    }
}
