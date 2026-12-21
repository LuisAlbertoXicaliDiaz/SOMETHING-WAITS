using SomethingWaits.World;
using UnityEngine;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Taller de mantenimiento (propuesta 001, zona L): se entra por el almacén y un conducto lo une con la sala de bombas.
    /// Las tres salas están abiertas desde el principio, así que el conducto no se salta ninguna cerradura.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const float CrawlHeight = 1.25f, CrawlWidth = 1.4f;

        private static void BuildWorkshopShell()
        {
            var con = M.WallConcrete;
            var m = new PropMesh();
            Wall(m, true, -22f, 12f, 22f, con, con, new Opening(WorkshopSouthDoorX, 1.2f)); // pasillo al muelle
            Wall(m, false, 22f, -22f, -14f, con, con, new Opening(-18.5f, CrawlWidth, CrawlHeight));
            Slab(m, 12f, 22f, -22f, -14f, M.FloorConcrete, M.WallConcrete);
            m.Build("Muros_Taller", labStatic, labMeshes);

            // Conducto en L: taller (x 22) → codo → bombas (z -14). Paredes por fuera del paso de 1,4 m.
            const float z0 = -18.5f, x1 = 25f, half = 0.76f, t = 0.12f;
            m = new PropMesh();
            CrawlPlate(22f, x1 + half + t * 0.5f, z0 - half - t * 0.5f, z0 - half + t * 0.5f);
            CrawlPlate(22f, x1 - half + t * 0.5f, z0 + half - t * 0.5f, z0 + half + t * 0.5f);
            CrawlPlate(x1 + half - t * 0.5f, x1 + half + t * 0.5f, z0 - half, -14f);
            CrawlPlate(x1 - half - t * 0.5f, x1 - half + t * 0.5f, z0 + half, -14f);
            Deck(22f, x1 + half + t * 0.5f, z0 - half - t * 0.5f, z0 + half + t * 0.5f);
            Deck(x1 - half - t * 0.5f, x1 + half + t * 0.5f, z0 + half + t * 0.5f, -14f);
            for (float x = 22.7f; x < x1 - 0.8f; x += 1.1f)
            {
                foreach (float s in new[] { -0.69f, 0.69f }) m.Box(M.MetalGrey, V(x, 0.62f, z0 + s), V(0.08f, 1.24f, 0.03f), 0.005f);
                m.Box(M.MetalGrey, V(x, 1.235f, z0), V(0.08f, 0.03f, 1.4f), 0.005f);
            }
            for (float z = z0 + 1.2f; z < -14.3f; z += 1.1f)
            {
                foreach (float s in new[] { -0.69f, 0.69f }) m.Box(M.MetalGrey, V(x1 + s, 0.62f, z), V(0.03f, 1.24f, 0.08f), 0.005f);
                m.Box(M.MetalGrey, V(x1, 1.235f, z), V(1.4f, 0.03f, 0.08f), 0.005f);
            }
            m.Pipe(M.Copper, 0.022f, V(22f, 1.06f, z0 - 0.64f), V(x1 + 0.64f, 1.06f, z0 - 0.64f), V(x1 + 0.64f, 1.06f, -14f));
            H.Wall(m, M.DecalHands, V(x1 + 0.695f, 0.62f, z0 + 0.15f), Vector3.left, 0.8f, 0.7f);
            H.Floor(m, M.DecalSmear, V(x1, 0f, -16.4f), 4f, 0.9f, 2.6f);
            m.At(Vector3.zero);
            m.Build("Conducto_Taller", labStatic, labMeshes);
            Crawlway("Eco_Conducto_Taller_1", V((22f + x1 + half) * 0.5f, 0.6f, z0), V(x1 + half - 22f, 1.3f, 1.5f));
            Crawlway("Eco_Conducto_Taller_2", V(x1, 0.6f, (z0 - 14f) * 0.5f), V(1.5f, 1.3f, -14f - z0));
            Crawlway("Eco_Conducto_A-C", V(-4f, 0.6f, -10f), V(1.5f, 1.3f, 8f));

            void CrawlPlate(float ax, float bx, float az, float bz) =>
                m.Solid(M.MetalBare, V((ax + bx) * 0.5f, 0.63f, (az + bz) * 0.5f), V(bx - ax, 1.26f, bz - az), 0f);

            void Deck(float ax, float bx, float az, float bz)
            {
                m.Solid(M.Grate, V((ax + bx) * 0.5f, -0.1f, (az + bz) * 0.5f), V(bx - ax, 0.2f, bz - az), 0f);
                m.Solid(M.MetalBare, V((ax + bx) * 0.5f, 1.31f, (az + bz) * 0.5f), V(bx - ax, 0.12f, bz - az), 0f);
            }
        }

        private static void Crawlway(string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(labStatic, false);
            go.transform.position = center;
            SetProperty(go.AddComponent<MetalCrawlway>(), "inside", p => p.boundsValue = new Bounds(Vector3.zero, size));
        }

        private static void BuildWorkshop(MonoBehaviour generator)
        {
            LabDoor("Puerta_D-Taller", V(13.1f, 0f, -14f), 0f, 1.2f, -100f);

            var m = new PropMesh();
            // Banco principal bajo el tablero de herramientas.
            P.Bench(m.At(V(16.2f, 0f, -21.45f), 180f), 4.2f);
            P.Papers(m.At(V(17.4f, 0f, -21.4f)), 0.925f, 701);
            P.Stool(m.At(V(15.6f, 0f, -20.5f)));
            m.At(Vector3.zero);
            ToolBoard(m, V(16.2f, 1.72f, -21.83f));
            // Tornillo de banco.
            m.Box(M.MetalTeal, V(14.7f, 1.0f, -21.25f), V(0.20f, 0.14f, 0.26f), 0.02f);
            m.Box(M.MetalBare, V(14.7f, 1.05f, -21.08f), V(0.22f, 0.10f, 0.05f), 0.01f);
            m.Cylinder(M.MetalBare, V(14.7f, 1.0f, -21.1f), V(14.7f, 1.0f, -20.86f), 0.014f, 10);
            m.Cylinder(M.MetalBare, V(14.6f, 1.0f, -20.87f), V(14.8f, 1.0f, -20.87f), 0.008f, 8);
            // Mesa central con un motor a medio desmontar.
            P.Bench(m.At(V(16.6f, 0f, -17.6f), 90f), 2.2f);
            m.At(V(16.6f, 0f, -17.7f), 24f);
            m.Cylinder(M.MetalTeal, V(-0.28f, 1.11f, 0f), V(0.22f, 1.11f, 0f), 0.17f, 22, 0.02f);
            m.Cylinder(M.Copper, V(0.22f, 1.11f, 0f), V(0.34f, 1.11f, 0f), 0.12f, 18, 0.01f);
            m.Cylinder(M.MetalBare, V(0.34f, 1.11f, 0f), V(0.52f, 1.11f, 0f), 0.022f, 12);
            for (int i = 0; i < 5; i++) m.Box(M.MetalDark, V(-0.22f + i * 0.1f, 1.11f, 0f), V(0.02f, 0.37f, 0.30f), 0.004f);
            foreach (float x in new[] { -0.2f, 0.14f }) m.Box(M.MetalDark, V(x, 0.94f, 0f), V(0.07f, 0.04f, 0.30f), 0.006f);
            // Pared norte, oeste y este.
            P.Bench(m.At(V(18.9f, 0f, -14.55f), 0f), 2.8f, sink: true);
            P.TubeRack(m.At(V(19.6f, 0f, -14.6f), 8f), 0.925f);
            P.Shelf(m.At(V(21.55f, 0f, -20.7f), 90f), 2.0f, 711);
            P.ElectricalPanel(m.At(V(12.15f, 0f, -18.4f), -90f), 1.45f);
            P.Crate(m.At(V(13.0f, 0f, -21.2f), 7f), 1.0f);
            P.Crate(m.At(V(13.1f, 0f, -21.2f), -18f), 0.6f, 1.0f);
            P.Barrel(m.At(V(21.4f, 0f, -14.8f)), M.MetalYellow);
            P.Barrel(m.At(V(21.3f, 0f, -15.5f), 40f), M.MetalRed);
            // La rejilla del conducto, arrancada y tirada en el suelo (apoyada en la pared se cruzaba con el cuadro eléctrico).
            m.At(Vector3.zero);
            var fallen = Quaternion.Euler(0f, 20f, 2f);
            m.Box(M.MetalDark, V(20.5f, 0.03f, -16.3f), V(1.25f, 0.03f, 1.1f), 0.006f, fallen);
            for (int i = 0; i < 9; i++) m.Box(M.MetalBare, V(20.5f, 0.05f, -16.3f) + Quaternion.Euler(0f, 20f, 0f) * V(0f, 0f, -0.44f + i * 0.11f), V(1.2f, 0.02f, 0.03f), 0.002f, fallen);
            H.Floor(m, M.DecalSmear, V(20.6f, 0f, -18.5f), 88f, 1.1f, 2.6f);
            H.Wall(m, M.DecalClaws, V(21.84f, 1.75f, -18.5f), Vector3.left, 1.5f, 0.8f);
            H.Floor(m, M.DecalSplat, V(14.6f, 0f, -19.2f), 35f, 1.3f, 1.3f);
            m.At(Vector3.zero);
            m.Pipe(M.MetalRed, 0.05f, V(12.3f, 2.95f, -15.2f), V(21.8f, 2.95f, -15.2f));
            m.Pipe(M.Copper, 0.035f, V(12.3f, 2.8f, -15.5f), V(21.8f, 2.8f, -15.5f));
            P.CableTray(m, V(14.2f, 2.95f, -21.8f), V(14.2f, 2.95f, -14.2f));
            FloorStripe(m, 21.3f, -18.5f, 0.16f, 1.6f);
            Sign(m, "taller", V(13.7f, 2.62f, -13.83f), Vector3.forward);
            Sign(m, "almacen", V(13.7f, 2.62f, -14.17f), Vector3.back);
            Sign(m, "bombas", V(21.83f, 2.45f, -18.5f), Vector3.left);
            Sign(m, "taller", V(25.0f, 1.75f, -13.83f), Vector3.forward);
            Poster(m, "poster_tension", V(12.16f, 1.7f, -19.6f), Vector3.right);
            m.Build("Zona_Taller", labStatic, labMeshes);

            var warm = new Color(1f, 0.86f, 0.66f);
            CeilingLamp("Luz_Taller_1", V(15.6f, WallHeight, -18.4f), 90f, generator, warm, 7f, shadows: true);
            CeilingLamp("Luz_Taller_2", V(19.4f, WallHeight, -19.0f), 0f, generator, warm, 6f, shadows: false, flicker: 0.5f);
            EmergencyLight("Emergencia_Taller", V(12.18f, 2.5f, -16.6f), Vector3.right, generator);
            PointGlow("Brillo_Conducto_Taller", V(25.2f, 0.9f, -18.5f), new Color(1f, 0.55f, 0.2f), 0.7f, 2.6f);
            Hide("Taquilla_Taller", HidingKind.Locker, V(12.5f, 0f, -15.4f), -90f);
        }

        /// <summary>Tablero con el contorno pintado de cada herramienta: se nota cuáles faltan.</summary>
        private static void ToolBoard(PropMesh m, Vector3 at)
        {
            var kept = m.Matrix;
            m.At(at);
            m.Box(M.MetalGrey, Vector3.zero, V(2.8f, 0.95f, 0.04f), 0.008f);
            foreach (float y in new[] { -0.49f, 0.49f }) m.Box(M.MetalDark, V(0f, y, 0.004f), V(2.86f, 0.04f, 0.06f), 0.006f);
            for (int i = 0; i < 7; i++)
            {
                float x = -1.2f + i * 0.4f;
                bool missing = i is 2 or 3 or 5;
                float z = missing ? 0.021f : 0.034f, deep = missing ? 0.003f : 0.024f;
                var body = missing ? M.Rubber : M.MetalBare;
                var grip = missing ? M.Rubber : i % 2 == 0 ? M.MetalRed : M.MetalYellow;
                m.Box(grip, V(x, -0.17f, z), V(0.045f, 0.30f, deep), 0.001f);
                switch (i % 4)
                {
                    case 0: // martillo
                        m.Box(grip, V(x, 0.04f, z), V(0.03f, 0.2f, deep), 0.001f);
                        m.Box(body, V(x, 0.17f, z), V(0.20f, 0.07f, deep * 1.4f), 0.001f);
                        break;
                    case 1: // llave inglesa
                        m.Box(body, V(x, 0.10f, z), V(0.04f, 0.28f, deep), 0.001f);
                        foreach (float s in new[] { -0.035f, 0.035f }) m.Box(body, V(x + s, 0.27f, z), V(0.03f, 0.09f, deep), 0.001f);
                        break;
                    case 2: // palanca
                        m.Box(body, V(x, 0.10f, z), V(0.03f, 0.42f, deep), 0.001f);
                        m.Box(body, V(x + 0.04f, 0.31f, z), V(0.10f, 0.03f, deep), 0.001f);
                        break;
                    default: // desarmador
                        m.Box(body, V(x, 0.10f, z), V(0.016f, 0.26f, deep), 0.001f);
                        break;
                }
            }
            m.Matrix = kept;
        }
    }
}
