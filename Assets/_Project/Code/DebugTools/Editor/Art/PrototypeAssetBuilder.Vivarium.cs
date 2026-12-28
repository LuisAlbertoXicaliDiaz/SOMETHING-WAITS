using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Ala N · Bioterio (D-19, ampliada 2026-12-21): planta baja al norte del laboratorio (~1.500 m²),
    /// siete salas con dos o más salidas (sin callejones sin salida) y tres entradas:
    /// 1) desde Criogenia (Tarjeta roja + Palanca, respetando su progresión),
    /// 2) desde el Invernadero (Desarmador),
    /// 3) desde el Muelle de carga (libre, siempre abierta).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const float VivX0 = -14f, VivX1 = 36f, VivZ0 = 32f, VivZ1 = 62f;
        private const float VivCryoDoorX = -13.0f;
        private const float VivGreenDoorX = 26.0f;
        private const float VivDockDoorX = 47.5f;
        private const float VivEastDoorZ = 37.0f;
        private const string FeedDispenserDataPath = "Assets/_Project/Data/World/FeedDispenserSettings.asset";

        private static Transform vivariumVisualRoot;

        private static void BuildVivariumShell()
        {
            vivariumVisualRoot = new GameObject("Ala_Bioterio").transform;
            vivariumVisualRoot.SetParent(labStatic, false);

            var con = M.WallConcrete;
            var lab = M.WallLab;
            var m = new PropMesh();

            // Muros exteriores del bloque principal (x -14…36, z 32…62).
            Wall(m, true, VivZ0, VivX0, VivX1, con, lab, new Opening(VivCryoDoorX, 1.2f), new Opening(VivGreenDoorX, 1.2f));
            Wall(m, true, VivZ1, VivX0, VivX1, lab, con);
            Wall(m, false, VivX0, VivZ0, VivZ1, con, lab);
            Wall(m, false, VivX1, VivZ0, VivZ1, lab, con, new Opening(VivEastDoorZ, 1.4f));

            // Muros interiores: 7 salas, todas con al menos 2 salidas.
            // Franja sur (z 32…46): Recepción (-14…-2), Galería de jaulas (-2…22), Sala de lavado (22…36).
            Wall(m, false, -2f, VivZ0, 46f, lab, con, new Opening(38f, 1.4f));
            Wall(m, false, 22f, VivZ0, 46f, con, lab, new Opening(34f, CrawlWidth, CrawlHeight), new Opening(38f, 1.4f));
            // Muro central E–O (z = 46): conecta franja sur con franja norte + conductos de ventilación agachados.
            Wall(m, true, 46f, VivX0, VivX1, con, con,
                new Opening(-10f, 1.2f),                     // Recepción ↔ Cuarto del cuidador
                new Opening(-4f, 1.2f),                      // Recepción ↔ Cámara frigorífica
                new Opening(6f, 1.4f),                       // Galería ↔ Corrales O
                new Opening(11.2f, CrawlWidth, CrawlHeight), // Conducto ventilación Galería ↔ Corrales
                new Opening(16f, 1.4f),                      // Galería ↔ Corrales E
                new Opening(29f, 1.4f),                      // Lavado ↔ Quirófano veterinario
                new Opening(33.8f, CrawlWidth, CrawlHeight)); // Conducto ventilación Lavado ↔ Quirófano
            // Franja norte (z 46…62): Cuidador (-14…-6), Frigorífica (-6…4), Corrales (4…24), Quirófano (24…36).
            Wall(m, false, -6f, 46f, VivZ1, lab, con, new Opening(54f, 1.2f));
            Wall(m, false, 4f, 46f, VivZ1, con, con, new Opening(54f, 1.4f));
            Wall(m, false, 24f, 46f, VivZ1, con, lab, new Opening(54f, 1.4f));

            // Suelos y techos por sala.
            Slab(m, VivX0, -2f, VivZ0, 46f, M.FloorTile, M.Ceiling);        // Recepción
            Slab(m, -2f, 22f, VivZ0, 46f, M.FloorConcrete, M.WallConcrete); // Galería de jaulas
            Slab(m, 22f, VivX1, VivZ0, 46f, M.TileWet, M.WallConcrete);     // Sala de lavado (baldosas húmedas)
            Slab(m, VivX0, -6f, 46f, VivZ1, M.FloorTile, M.Ceiling);        // Cuarto del cuidador
            Slab(m, -6f, 4f, 46f, VivZ1, M.TileWet, M.WallConcrete);        // Cámara frigorífica
            Slab(m, 4f, 24f, 46f, VivZ1, M.FloorConcrete, M.WallConcrete);  // Corrales
            Slab(m, 24f, VivX1, 46f, VivZ1, M.TileWet, M.Ceiling);          // Quirófano veterinario
            m.Build("Muros_Bioterio", vivariumVisualRoot, labMeshes);

            // Pasillos de conexión hacia las tres entradas (rodean la cabina del ascensor en x 9…13, z 26…29,16).
            m = new PropMesh();
            // 1) Pasillo desde Criogenia: x -14…-12, z 26…32.
            Wall(m, false, VivCryoDoorX - 1f, 26f, VivZ0, con, con);
            Wall(m, false, VivCryoDoorX + 1f, 26f, VivZ0, con, con);
            Slab(m, VivCryoDoorX - 1f, VivCryoDoorX + 1f, 26f, VivZ0, M.FloorConcrete, M.WallConcrete);

            // 2) Pasillo desde Invernadero: x 25…27, z 24…32.
            Wall(m, false, VivGreenDoorX - 1f, 24f, VivZ0, con, con);
            Wall(m, false, VivGreenDoorX + 1f, 24f, VivZ0, con, con);
            Slab(m, VivGreenDoorX - 1f, VivGreenDoorX + 1f, 24f, VivZ0, M.FloorConcrete, M.WallConcrete);

            // 3) Pasillo libre en L desde el Muelle: sube desde z=22 en x 46,5…48,5 y gira al oeste en z 36…38 hasta x=36.
            float dx0 = VivDockDoorX - 1f, dx1 = VivDockDoorX + 1f, ez0 = VivEastDoorZ - 1f, ez1 = VivEastDoorZ + 1f;
            Wall(m, false, dx0, DockZ1, ez0, con, con);
            Wall(m, false, dx1, DockZ1, ez1, con, con);
            Wall(m, true, ez0, VivX1, dx0, con, con);
            Wall(m, true, ez1, VivX1, dx1, con, con);
            Slab(m, dx0, dx1, DockZ1, ez0, M.FloorConcrete, M.WallConcrete);
            Slab(m, VivX1, dx1, ez0, ez1, M.FloorConcrete, M.WallConcrete);
            m.Build("Pasillos_Bioterio", vivariumVisualRoot, labMeshes);
        }

        private static void BuildVivarium(MonoBehaviour generator)
        {
            var root = vivariumVisualRoot != null ? vivariumVisualRoot : labStatic;

            // ---- Puertas de las 3 entradas ----
            // Entrada 1 (Criogenia): Tarjeta roja + Palanca (respeta RedKeycard | Crowbar de Criogenia).
            WithKey(LabDoor("Puerta_Criogenia-Bioterio", V(VivCryoDoorX - 0.6f, 0f, 26f), 0f, 1.2f, 100f, locked: true));
            WithLock(LabDoor("Puerta_Bioterio_Criogenia", V(VivCryoDoorX - 0.6f, 0f, VivZ0), 0f, 1.2f, -100f, locked: true), crowbarItem, consume: false);

            // Entrada 2 (Invernadero): Desarmador (misma cerradura que el Invernadero).
            WithLock(LabDoor("Puerta_Invernadero-Bioterio", V(VivGreenDoorX - 0.6f, 0f, 24f), 0f, 1.2f, 100f, locked: true), screwdriverItem, consume: false);
            LabDoor("Puerta_Bioterio_Invernadero", V(VivGreenDoorX - 0.6f, 0f, VivZ0), 0f, 1.2f, -100f);

            // Entrada 3 (Muelle): SIEMPRE abierta y sin cerradura (D-19, 2026-12-21).
            LabDoor("Puerta_Muelle-Bioterio", V(VivDockDoorX - 0.7f, 0f, DockZ1), 0f, 1.4f, 100f);
            LabDoor("Puerta_Bioterio_Muelle", V(VivX1, 0f, VivEastDoorZ - 0.7f), -90f, 1.4f, -100f);

            // ---- Puertas interiores entre las 7 salas ----
            LabDoor("Puerta_Viv_Recepcion-Galeria", V(-2f, 0f, 38f - 0.7f), -90f, 1.4f, 100f);
            LabDoor("Puerta_Viv_Galeria-Lavado", V(22f, 0f, 38f - 0.7f), -90f, 1.4f, 100f);
            LabDoor("Puerta_Viv_Recepcion-Cuidador", V(-10f - 0.6f, 0f, 46f), 0f, 1.2f, 100f);
            LabDoor("Puerta_Viv_Recepcion-Frigorifica", V(-4f - 0.6f, 0f, 46f), 0f, 1.2f, 100f);
            LabDoor("Puerta_Viv_Galeria-Corrales_O", V(6f - 0.7f, 0f, 46f), 0f, 1.4f, 100f);
            ChainedDoor(LabDoor("Puerta_Viv_Galeria-Corrales_E", V(16f - 0.7f, 0f, 46f), 0f, 1.4f, 100f, locked: true, paint: M.MetalGrey, light: M.GlowAmber));
            LabDoor("Puerta_Viv_Lavado-Quirofano", V(29f - 0.7f, 0f, 46f), 0f, 1.4f, 100f);
            ChainedDoor(LabDoor("Puerta_Viv_Cuidador-Frigorifica", V(-6f, 0f, 54f - 0.6f), -90f, 1.2f, 100f, locked: true, paint: M.MetalGrey, light: M.GlowAmber));
            LabDoor("Puerta_Viv_Frigorifica-Corrales", V(4f, 0f, 54f - 0.7f), -90f, 1.4f, 100f);
            ChainedDoor(LabDoor("Puerta_Viv_Corrales-Quirofano", V(24f, 0f, 54f - 0.7f), -90f, 1.4f, 100f, locked: true, paint: M.MetalGrey, light: M.GlowAmber));

            // Dos puertas de jaula reales de barrotes metálicos (abren hacia el pasillo, sin atravesar muros de la jaula).
            CageDoor("Puerta_Jaula_1", V(4.7f - 1.12f, 0f, 35.72f), 0f, 2.24f, 88f);
            CageDoor("Puerta_Jaula_2", V(14.5f + 1.12f, 0f, 42.28f), 180f, 2.24f, 88f);

            // ---- Decorado compartido en pocas mallas ----
            var m = new PropMesh();

            // 1. Recepción de animales (x -14…-2, z 32…46): básculas, mostrador, jaulas de transporte.
            P.Desk(m.At(V(-8.2f, 0f, 35.5f), 0f), 2.8f);
            P.Monitor(m.At(V(-8.6f, 0f, 35.65f), 180f), 0.765f, "screen_log");
            P.Papers(m.At(V(-7.4f, 0f, 35.55f)), 0.765f, 2101);
            P.Chair(m.At(V(-8.2f, 0f, 36.7f), 165f));
            P.Shelf(m.At(V(-13.55f, 0f, 40.5f), -90f), 3.4f, 2102);
            // Báscula industrial para animales grandes.
            m.At(Vector3.zero);
            m.Solid(M.Grate, V(-5.2f, 0.05f, 41.2f), V(2.0f, 0.10f, 1.8f), 0.01f);
            m.Solid(M.MetalDark, V(-4.0f, 0.75f, 41.2f), V(0.16f, 1.50f, 0.16f), 0.01f);
            m.Box(M.Paper, V(-4.09f, 1.38f, 41.2f), V(0.02f, 0.28f, 0.34f), 0f);
            // Jaulas de transporte apiladas junto al muro sur.
            foreach (var (x, z, yaw) in new[] { (-4.5f, 33.4f, 8f), (-6.2f, 33.5f, -6f), (-11.0f, 44.6f, 14f) })
                TransportCage(m, V(x, 0f, z), yaw);

            // 2. Galería de jaulas (x -2…22, z 32…46): dos filas formando tres calles paralelas.
            // Calle sur (z 32…35,5), calle central (z 37,5…40,5), calle norte (z 42,5…46).
            float[] cageXs = { 1.5f, 4.7f, 8.0f, 11.2f, 14.5f, 17.8f };
            for (int i = 0; i < cageXs.Length; i++)
            {
                bool burstS = i is 2 or 4;
                bool burstN = i is 1 or 5;
                bool hasHumanTag = i == cageXs.Length - 1;
                AnimalCage(m, V(cageXs[i], 0f, 36.5f), 0f, burst: burstS, humanTag: false, skipFrontDoor: i == 1);
                AnimalCage(m, V(cageXs[i], 0f, 41.5f), 180f, burst: burstN, humanTag: hasHumanTag, skipFrontDoor: i == 4);
            }
            // Marcas de cascos, cuernos, sangre, cuencos volcados, cadenas y ducto de ventilación en la Galería.
            H.Wall(m, M.DecalClaws, V(10.5f, 1.35f, VivZ0 + 0.17f), Vector3.forward, 1.7f, 1.1f);
            H.Floor(m, M.DecalSmear, V(17.8f, 0f, 39.0f), 18f, 1.1f, 3.2f);
            H.Floor(m, M.DecalSplat, V(8.0f, 0f, 34.4f), 40f, 1.2f, 1.1f);
            foreach (var (bx, bz) in new[] { (3.2f, 34.6f), (9.6f, 39.2f), (16.4f, 43.8f), (12.8f, 38.6f) })
                m.Cylinder(M.MetalBare, V(bx, 0f, bz), V(bx, 0.11f, bz), 0.18f, 14);
            foreach (float cx in new[] { 2.8f, 11.0f, 19.2f })
                m.Pipe(M.MetalRust, 0.022f, V(cx, WallHeight, 39.0f), V(cx, 2.25f, 39.0f));
            P.Duct(m, V(-1.6f, 2.90f, 39.0f), V(21.6f, 2.90f, 39.0f), 0.65f, 0.42f);
            P.Bench(m.At(V(20.8f, 0f, 35.0f), 90f), 1.8f); // carro veterinario en el pasillo este de la galería
            P.Papers(m.At(V(20.8f, 0f, 35.0f)), 0.925f, 2103);

            // 3. Sala de lavado (x 22…36, z 32…46): sala industrial llena de detalle (hidrolimpiadora, mesa de lavado, estantería química, cubos, conos, mangueras y ducto).
            m.At(Vector3.zero);
            foreach (var (x, z) in new[] { (26f, 39f), (31f, 39f), (29f, 35f), (26f, 43f) })
                m.Box(M.Grate, V(x, 0.008f, z), V(0.85f, 0.014f, 0.85f), 0.002f);
            // Mesa central de lavado con desagüe y puente superior de rociadores (sin bloquear paso a puertas).
            m.Solid(M.MetalBare, V(28.5f, 0.45f, 41.6f), V(2.6f, 0.90f, 1.15f), 0.02f);
            m.Box(M.Grate, V(28.5f, 0.91f, 41.6f), V(2.4f, 0.02f, 0.95f), 0f);
            m.Pipe(M.Chrome, 0.03f, V(27.3f, 0.90f, 41.6f), V(27.3f, 2.45f, 41.6f), V(29.7f, 2.45f, 41.6f), V(29.7f, 0.90f, 41.6f));
            foreach (float sx in new[] { 27.8f, 28.5f, 29.2f })
                m.Cylinder(M.MetalBare, V(sx, 2.45f, 41.6f), V(sx, 2.30f, 41.6f), 0.06f, 12);
            // Estación hidrolimpiadora amarilla/roja con carro y manguera enrollada.
            m.At(V(24.2f, 0f, 43.2f), 28f);
            m.Solid(M.MetalYellow, V(0f, 0.42f, 0f), V(0.75f, 0.68f, 0.95f), 0.03f);
            m.Cylinder(M.MetalRed, V(0f, 0.75f, 0.15f), V(0f, 1.15f, 0.15f), 0.22f, 14);
            m.Pipe(M.Rubber, 0.022f, V(0.35f, 0.65f, -0.2f), V(0.55f, 0.35f, -0.45f), V(0.45f, 0.05f, -0.85f));
            // Cubo de fregona amarillo y conos de suelo mojado.
            m.At(Vector3.zero);
            m.Solid(M.MetalYellow, V(32.8f, 0.24f, 42.6f), V(0.46f, 0.48f, 0.38f), 0.02f);
            m.Cylinder(M.WoodWorn, V(32.9f, 0.20f, 42.6f), V(33.2f, 1.55f, 42.9f), 0.018f, 8);
            foreach (var (kx, kz) in new[] { (24.5f, 36.2f), (32.6f, 36.4f) })
            {
                m.Box(M.Rubber, V(kx, 0.02f, kz), V(0.30f, 0.04f, 0.30f), 0.005f);
                m.Lathe(M.MetalYellow, V(kx, 0.04f, kz), Vector3.up, new[] { new Vector2(0.11f, 0f), new Vector2(0.03f, 0.50f), new Vector2(0f, 0.50f) }, 12);
            }
            P.Bench(m.At(V(35.3f, 0f, 41.8f), 90f), 2.8f, sink: true);
            P.Shelf(m.At(V(22.5f, 0f, 42.5f), -90f), 2.8f, 2104);
            P.Barrel(m.At(V(30.5f, 0f, 32.8f), 15f), M.MetalBlue);
            P.Barrel(m.At(V(31.3f, 0f, 32.8f), -25f), M.MetalWhite);
            P.Barrel(m.At(V(25.4f, 0f, 45.2f), 40f), M.MetalBlue);
            P.Barrel(m.At(V(26.2f, 0f, 45.2f), -10f), M.MetalRed);
            H.Floor(m, M.DecalPool, V(28.5f, 0f, 41.6f), 30f, 2.2f, 1.6f);
            H.Wall(m, M.DecalSplat, V(35.83f, 1.3f, 41.6f), Vector3.left, 1.3f, 1.0f);
            // Mangueras colgadas, tuberías y ducto superior en Lavado.
            m.At(Vector3.zero);
            m.Pipe(M.Rubber, 0.025f, V(VivX1 - 0.18f, 1.5f, 34.2f), V(VivX1 - 0.24f, 1.1f, 34.6f), V(VivX1 - 0.18f, 0.4f, 34.2f), V(VivX1 - 0.25f, 0.05f, 35.1f));
            m.Pipe(M.Copper, 0.045f, V(22.2f, 2.85f, 34.0f), V(VivX1 - 0.2f, 2.85f, 34.0f));
            m.Pipe(M.MetalGrey, 0.06f, V(22.2f, 2.95f, 42.5f), V(VivX1 - 0.2f, 2.95f, 42.5f));
            P.Duct(m, V(22.5f, 2.90f, 38.5f), V(35.5f, 2.90f, 38.5f), 0.60f, 0.40f);

            // 4. Cuarto del cuidador (x -14…-6, z 46…62): escritorio, camastro, taquillas.
            P.Desk(m.At(V(-12.2f, 0f, 59.5f), 180f), 2.2f);
            P.Monitor(m.At(V(-12.6f, 0f, 59.35f), 0f), 0.765f, "screen_access");
            P.Papers(m.At(V(-11.4f, 0f, 59.45f)), 0.765f, 2105);
            P.Chair(m.At(V(-12.2f, 0f, 58.3f), 12f));
            P.Locker(m.At(V(-13.55f, 0f, 51.0f), -90f), 3);
            P.Shelf(m.At(V(-6.5f, 0f, 59.2f), 90f), 2.6f, 2106);
            // Camastro del cuidador junto al muro norte.
            m.At(Vector3.zero);
            m.Solid(M.MetalDark, V(-8.4f, 0.25f, 60.8f), V(2.0f, 0.50f, 0.95f), 0.02f);
            m.Box(M.Sheet, V(-8.4f, 0.55f, 60.8f), V(1.92f, 0.12f, 0.88f), 0.02f);

            // 5. Cámara frigorífica (x -6…4, z 46…62): raíles en el techo, bancada metálica, hielo/escarcha.
            m.At(Vector3.zero);
            foreach (float x in new[] { -3.4f, -1.0f, 1.4f })
                m.Pipe(M.MetalBare, 0.032f, V(x, 2.85f, 47.5f), V(x, 2.85f, 60.5f));
            P.Bench(m.At(V(-1.0f, 0f, 61.2f), 180f), 3.4f);
            H.Floor(m, M.DecalPool, V(-1.2f, 0f, 55.2f), 25f, 1.8f, 1.5f);
            H.Floor(m, M.DecalSmear, V(1.6f, 0f, 51.0f), 82f, 1.0f, 2.6f);

            // 6. Corrales (x 4…24, z 46…62): vallas de barrotes, abrevaderos con agua, pacas de paja, cubos, cadenas, carro y ductos.
            CorralFence(m, V(8.5f, 0f, 51.5f), 5.0f, alongX: true);
            CorralFence(m, V(19.5f, 0f, 51.5f), 5.0f, alongX: true);
            CorralFence(m, V(8.5f, 0f, 57.5f), 5.0f, alongX: true);
            CorralFence(m, V(18.38f, 0f, 57.5f), 2.76f, alongX: true); // acaba en la celda de Dogdi
            // Comederos, abrevaderos con agua y pacas de paja apiladas.
            foreach (var (x, z) in new[] { (7.5f, 60.8f), (7.5f, 47.2f), (20.5f, 47.2f) })
            {
                m.At(Vector3.zero);
                m.Solid(M.MetalRust, V(x, 0.24f, z), V(2.2f, 0.48f, 0.65f), 0.02f);
                m.Box(M.Water, V(x, 0.44f, z), V(2.0f, 0.04f, 0.50f), 0f);
                float strawZ = z + (z > 54f ? -1.05f : 1.05f);
                m.Solid(M.Cardboard, V(x - 0.55f, 0.26f, strawZ), V(1.1f, 0.52f, 0.72f), 0.04f);
                m.Solid(M.Cardboard, V(x + 0.62f, 0.26f, strawZ), V(1.05f, 0.52f, 0.72f), 0.04f, Quaternion.Euler(0f, 9f, 0f));
                m.Box(M.Cardboard, V(x, 0.68f, strawZ), V(1.0f, 0.40f, 0.66f), 0.04f, Quaternion.Euler(0f, -12f, 0f));
            }
            // Cubos metálicos, bidones de pienso, carro veterinario, cadenas del techo y ducto de extracción.
            foreach (var (bx, bz) in new[] { (11.8f, 50.8f), (16.4f, 57.8f), (5.2f, 59.5f) })
                m.Cylinder(M.MetalGrey, V(bx, 0f, bz), V(bx, 0.36f, bz), 0.20f, 14);
            P.Barrel(m.At(V(5.0f, 0f, 47.4f), 20f), M.MetalYellow);
            P.Barrel(m.At(V(23.0f, 0f, 47.4f), -15f), M.MetalRust);
            m.At(Vector3.zero);
            foreach (float cx in new[] { 9.0f, 14.0f, 19.0f })
                m.Pipe(M.MetalRust, 0.024f, V(cx, WallHeight, 54.0f), V(cx, 2.30f, 54.0f));
            P.Duct(m, V(4.4f, 2.90f, 54.0f), V(23.6f, 2.90f, 54.0f), 0.72f, 0.44f);
            // Marcas de cascos y cornadas en el muro norte de los corrales.
            H.Wall(m, M.DecalClaws, V(14.0f, 1.45f, VivZ1 - 0.17f), Vector3.back, 2.1f, 1.2f);
            H.Wall(m, M.DecalHands, V(10.8f, 1.15f, VivZ1 - 0.17f), Vector3.back, 1.0f, 0.9f);
            H.Floor(m, M.DecalSplat, V(14.0f, 0f, 58.6f), 12f, 1.5f, 1.4f);

            // 7. Quirófano veterinario (x 24…36, z 46…62): mesa grande con correas, focos, instrumental.
            m.At(Vector3.zero);
            m.Solid(M.MetalBare, V(30.0f, 0.45f, 54.0f), V(1.3f, 0.90f, 2.6f), 0.03f);
            m.Box(M.MetalDark, V(30.0f, 0.91f, 54.0f), V(1.22f, 0.03f, 2.52f), 0.01f);
            // Correas de sujeción sobre la mesa.
            foreach (float dz in new[] { -0.75f, 0.0f, 0.75f })
                m.Box(M.Rubber, V(30.0f, 0.94f, 54.0f + dz), V(1.26f, 0.04f, 0.11f), 0.006f);
            // Brazo de foco quirúrgico colgado del techo.
            m.Cylinder(M.MetalWhite, V(30.0f, WallHeight, 54.0f), V(30.0f, 2.45f, 54.0f), 0.045f, 12);
            m.Cylinder(M.MetalWhite, V(30.0f, 2.38f, 54.0f), V(30.0f, 2.48f, 54.0f), 0.42f, 20);
            m.Box(M.TubeOn, V(30.0f, 2.36f, 54.0f), V(0.55f, 0.02f, 0.55f), 0f);
            P.Bench(m.At(V(35.3f, 0f, 54.0f), 90f), 3.4f, sink: true);
            P.Glassware(m.At(V(35.2f, 0f, 54.2f), 90f), 0.925f, 7);
            P.Shelf(m.At(V(24.6f, 0f, 59.0f), -90f), 2.8f, 2110);
            H.Floor(m, M.DecalPool, V(30.0f, 0f, 54.0f), 15f, 2.1f, 2.0f);
            H.Wall(m, M.DecalSplat, V(VivX1 - 0.17f, 1.5f, 57.5f), Vector3.left, 1.4f, 1.2f);

            // ---- Pasillos de conexión del Bioterio (arcos metálicos, rejillas, tuberías, rastros y carteles) ----
            m.At(Vector3.zero);
            // 1) Criogenia ↔ Bioterio (x -13, z 26…32)
            for (float z = 27.5f; z <= 30.5f; z += 1.5f) CorridorRib(m, V(VivCryoDoorX, 0f, z), alongX: false);
            m.Box(M.Grate, V(VivCryoDoorX, 0.008f, 29f), V(1.05f, 0.012f, 5.2f), 0f);
            m.Pipe(M.MetalWhite, 0.055f, V(VivCryoDoorX - 0.72f, 2.82f, 26.2f), V(VivCryoDoorX - 0.72f, 2.82f, 31.8f));
            H.Wall(m, M.DecalClaws, V(VivCryoDoorX + 0.83f, 1.4f, 29.0f), Vector3.left, 1.3f, 0.9f);
            // 2) Invernadero ↔ Bioterio (x 26, z 24…32)
            for (float z = 25.5f; z <= 30.5f; z += 2.2f) CorridorRib(m, V(VivGreenDoorX, 0f, z), alongX: false);
            m.Box(M.Grate, V(VivGreenDoorX, 0.008f, 28f), V(1.05f, 0.012f, 7.0f), 0f);
            m.Pipe(M.Copper, 0.045f, V(VivGreenDoorX + 0.72f, 2.82f, 24.2f), V(VivGreenDoorX + 0.72f, 2.82f, 31.8f));
            Poster(m, "poster_rastro", V(VivGreenDoorX - 0.83f, 1.65f, 28.0f), Vector3.right);
            // 3) Pasillo libre en L Muelle ↔ Bioterio (x 47,5 z 22…37 y z 37 x 36…47,5)
            for (float z = 24.0f; z <= 35.0f; z += 2.5f) CorridorRib(m, V(VivDockDoorX, 0f, z), alongX: false);
            for (float x = 38.0f; x <= 45.5f; x += 2.5f) CorridorRib(m, V(x, 0f, VivEastDoorZ), alongX: true);
            m.Box(M.Grate, V(VivDockDoorX, 0.008f, 29.5f), V(1.05f, 0.012f, 13.5f), 0f);
            m.Box(M.Grate, V(41.8f, 0.008f, VivEastDoorZ), V(10.8f, 0.012f, 1.05f), 0f);
            m.Box(M.Hazard, V(VivDockDoorX, 0.01f, DockZ1 + 0.35f), V(1.5f, 0.01f, 0.35f), 0f);
            m.Box(M.Hazard, V(VivX1 + 0.35f, 0.01f, VivEastDoorZ), V(0.35f, 0.01f, 1.5f), 0f);
            m.Pipe(M.MetalRust, 0.065f, V(VivDockDoorX + 0.72f, 2.82f, 22.3f), V(VivDockDoorX + 0.72f, 2.82f, VivEastDoorZ + 0.72f), V(VivX1 + 0.2f, 2.82f, VivEastDoorZ + 0.72f));
            m.Pipe(M.MetalYellow, 0.04f, V(VivDockDoorX - 0.72f, 2.65f, 22.3f), V(VivDockDoorX - 0.72f, 2.65f, VivEastDoorZ - 0.72f), V(VivX1 + 0.2f, 2.65f, VivEastDoorZ - 0.72f));
            H.Floor(m, M.DecalSmear, V(VivDockDoorX, 0f, 32.0f), 4f, 0.9f, 2.8f);
            H.Wall(m, M.DecalHands, V(42.5f, 1.35f, VivEastDoorZ + 0.83f), Vector3.back, 0.95f, 0.85f);
            Poster(m, "poster_esconderse", V(VivDockDoorX + 0.83f, 1.65f, 27.5f), Vector3.left);

            // Conductos de ventilación agachados practicables (jugadores y criaturas) entre Galería, Corrales, Lavado y Quirófano.
            WallCrawlDuct(m, V(11.2f, 0f, 46f), alongX: false);
            WallCrawlDuct(m, V(33.8f, 0f, 46f), alongX: false);
            WallCrawlDuct(m, V(22f, 0f, 34f), alongX: true);
            Crawlway("Eco_Conducto_Viv_Galeria-Corrales", V(11.2f, 0.6f, 46f), V(1.5f, 1.3f, 2.0f));
            Crawlway("Eco_Conducto_Viv_Lavado-Quirofano", V(33.8f, 0.6f, 46f), V(1.5f, 1.3f, 2.0f));
            Crawlway("Eco_Conducto_Viv_Galeria-Lavado", V(22f, 0.6f, 34f), V(2.0f, 1.3f, 1.5f));

            // Carteles hacia las tres entradas y desde el exterior.
            m.At(Vector3.zero);
            Sign(m, "bioterio", V(VivCryoDoorX, 2.62f, 25.83f), Vector3.back);
            Sign(m, "criogenia", V(VivCryoDoorX, 2.62f, VivZ0 + 0.17f), Vector3.forward);
            Sign(m, "bioterio", V(VivGreenDoorX, 2.62f, 23.83f), Vector3.back);
            Sign(m, "invernadero", V(VivGreenDoorX, 2.62f, VivZ0 + 0.17f), Vector3.forward);
            Sign(m, "bioterio", V(VivDockDoorX, 2.62f, DockZ1 - 0.17f), Vector3.back);
            Sign(m, "muelle", V(VivX1 - 0.17f, 2.62f, VivEastDoorZ), Vector3.left);
            Poster(m, "poster_ruido", V(11.0f, 1.65f, 45.84f), Vector3.back);
            Poster(m, "poster_esconderse", V(-1.83f, 1.65f, 42.5f), Vector3.right);
            m.Build("Bioterio_Decorado", root, labMeshes);

            // Canales colgadas en la Cámara frigorífica (se balancean solo si pasa jugador o criatura real).
            foreach (var (x, z) in new[] { (-3.4f, 50.5f), (-3.4f, 56.5f), (-1.0f, 52.5f), (-1.0f, 58.2f), (1.4f, 50.8f), (1.4f, 56.8f) })
                HangingCarcass(root, V(x, 2.82f, z));

            // Dispensador de pienso fijo en los Corrales (cebo autoritativo del host).
            BuildFeedDispenser(V(14.0f, 0f, 54.0f));

            // Extractores de ventilación dinámicos (aspas giratorias en ductos del Bioterio y sus pasillos).
            SpinningVent(root, V(6.0f, 2.88f, 39.0f), Vector3.down, 240f, stutter: false, seed: 1f);
            SpinningVent(root, V(15.0f, 2.88f, 39.0f), Vector3.down, 190f, stutter: true, seed: 2f);
            SpinningVent(root, V(29.0f, 2.88f, 38.5f), Vector3.down, 260f, stutter: false, seed: 3f);
            SpinningVent(root, V(14.0f, 2.88f, 54.0f), Vector3.down, 175f, stutter: true, seed: 4f);
            SpinningVent(root, V(-1.0f, 2.95f, 54.0f), Vector3.down, 290f, stutter: false, seed: 5f);
            SpinningVent(root, V(VivDockDoorX, 2.95f, 29.0f), Vector3.down, 200f, stutter: true, seed: 6f);
            SpinningVent(root, V(41.5f, 2.95f, VivEastDoorZ), Vector3.down, 230f, stutter: false, seed: 7f);
            SteamLeak("Vapor_Pasillo_Bioterio_1", V(VivDockDoorX + 0.70f, 2.60f, 34.0f), new Vector3(-0.85f, -0.50f, 0.1f), parent: root);
            SteamLeak("Vapor_Pasillo_Bioterio_2", V(VivGreenDoorX + 0.70f, 2.60f, 27.5f), new Vector3(-0.85f, -0.50f, 0.1f), parent: root);
            CeilingLamp("Luz_Pasillo_Viv_Muelle_1", V(VivDockDoorX, WallHeight, 29.5f), 90f, generator, new Color(1f, 0.85f, 0.65f), 5.5f, shadows: false, flicker: 0.55f);
            CeilingLamp("Luz_Pasillo_Viv_Muelle_2", V(41.5f, WallHeight, VivEastDoorZ), 0f, generator, new Color(1f, 0.85f, 0.65f), 5.5f, shadows: false, flicker: 0.40f);
            EmergencyLight("Emergencia_Pasillo_Viv_Codo", V(VivDockDoorX + 0.82f, 2.45f, VivEastDoorZ), Vector3.left, null, 2.8f, 8.5f, parent: root);

            // Charco en Sala de lavado y fugas de vapor.
            var waterRoot = GameObject.Find("Agua")?.transform ?? root;
            Puddle(waterRoot, "Charco_Bioterio_Lavado", V(28.5f, 0f, 38.5f), new Vector2(1.9f, 1.3f), 71);
            SteamLeak("Vapor_Bioterio_1", V(35.6f, 1.8f, 35.5f), new Vector3(-1f, -0.25f, 0.15f), parent: root);
            SteamLeak("Vapor_Bioterio_2", V(-5.6f, 2.4f, 50.0f), new Vector3(1f, -0.35f, 0.1f), parent: root);

            // Escondites (D-21): 4 repartidos para no volver el ala segura.
            Hide("Jaula_Escondite_Bioterio_1", HidingKind.Locker, V(1.5f, 0f, 32.55f), 180f);
            BuildHoundCell(root);

            Hide("Jaula_Escondite_Bioterio_2", HidingKind.Locker, V(17.8f, 0f, 45.45f), 0f);
            Hide("Taquilla_Cuidador", HidingKind.Locker, V(-6.5f, 0f, 50.0f), 90f);
            Hide("Contenedor_Lavado", HidingKind.Bin, V(35.4f, 0f, 33.4f), 90f);

            // Luces: más visibilidad en el Bioterio (focos más vivos + brillos ambientales tenues incluso sin generador).
            var cold = new Color(0.80f, 0.92f, 1f);
            var warm = new Color(1f, 0.87f, 0.68f);
            var frost = new Color(0.45f, 0.72f, 1f);
            CeilingLamp("Luz_Viv_Recepcion", V(-8.0f, WallHeight, 39.0f), 0f, generator, warm, 8.2f, shadows: true);
            CeilingLamp("Luz_Viv_Galeria_1", V(5.0f, WallHeight, 39.0f), 0f, generator, cold, 8.8f, shadows: true, flicker: 0.35f);
            CeilingLamp("Luz_Viv_Galeria_2", V(15.0f, WallHeight, 39.0f), 0f, generator, cold, 8.8f, shadows: false);
            CeilingLamp("Luz_Viv_Lavado", V(29.0f, WallHeight, 39.0f), 0f, generator, cold, 8.2f, shadows: false);
            CeilingLamp("Luz_Viv_Cuidador", V(-10.0f, WallHeight, 54.0f), 90f, generator, warm, 7.2f, shadows: false);
            CeilingLamp("Luz_Viv_Frigorifica", V(-1.0f, WallHeight, 54.0f), 90f, generator, frost, 7.8f, shadows: true);
            CeilingLamp("Luz_Viv_Corrales_1", V(10.0f, WallHeight, 54.0f), 0f, generator, warm, 9.0f, shadows: true);
            CeilingLamp("Luz_Viv_Corrales_2", V(18.5f, WallHeight, 54.0f), 0f, generator, warm, 8.5f, shadows: false);
            SetBool(GameObject.Find("Luz_Viv_Corrales_2").GetComponent<PoweredLights>(), "burntOut", true); // la celda sigue a oscuras aunque vuelva la luz
            CeilingLamp("Luz_Viv_Quirofano", V(30.0f, WallHeight, 54.0f), 0f, generator, new Color(0.92f, 0.98f, 1f), 9.5f, shadows: true);

            // Iluminación tenue permanente en puntos clave del Bioterio para que se distingan jaulas, corrales y pasillos.
            PointGlow("Brillo_Frigorifica_1", V(-1.0f, 2.5f, 51.0f), frost, 2.4f, 8.5f, parent: root);
            PointGlow("Brillo_Frigorifica_2", V(-1.0f, 2.5f, 58.0f), frost, 2.2f, 8.5f, parent: root);
            PointGlow("Brillo_Viv_Recepcion", V(-8.0f, 2.6f, 39.0f), warm, 1.8f, 10.5f, parent: root);
            PointGlow("Brillo_Viv_Galeria_1", V(3.5f, 2.6f, 39.0f), cold, 2.0f, 11.0f, parent: root);
            PointGlow("Brillo_Viv_Galeria_2", V(11.0f, 2.6f, 39.0f), cold, 2.0f, 11.0f, parent: root);
            PointGlow("Brillo_Viv_Galeria_3", V(18.0f, 2.6f, 39.0f), cold, 1.9f, 10.5f, parent: root);
            PointGlow("Brillo_Viv_Lavado", V(28.5f, 2.6f, 39.0f), cold, 2.0f, 11.0f, parent: root);
            PointGlow("Brillo_Viv_Corrales_1", V(9.5f, 2.6f, 54.0f), warm, 0.5f, 11.5f, parent: root);
            PointGlow("Brillo_Viv_Corrales_2", V(18.5f, 2.6f, 54.0f), warm, 0.5f, 11.5f, parent: root);
            PointGlow("Brillo_Viv_Quirofano", V(30.0f, 2.4f, 54.0f), new Color(0.90f, 0.96f, 1f), 2.2f, 10.5f, parent: root);
            EmergencyLight("Emergencia_Viv_1", V(-13.82f, 2.5f, 38.0f), Vector3.right, null, 3.2f, 10.0f, parent: root);
            EmergencyLight("Emergencia_Viv_2", V(10.0f, 2.5f, VivZ0 + 0.18f), Vector3.forward, null, 3.4f, 10.5f, parent: root);
            EmergencyLight("Emergencia_Viv_3", V(35.82f, 2.5f, 39.5f), Vector3.left, null, 3.4f, 10.5f, parent: root);
            EmergencyLight("Emergencia_Viv_4", V(14.0f, 2.5f, VivZ1 - 0.18f), Vector3.back, null, 1.2f, 6.0f, parent: root);

            ZoneGradeVolume("Ambiente_Bioterio", V(11f, 1.6f, 47f), V(50f, 3.4f, 30f), new Color(0.88f, 0.96f, 0.98f), -8f, 8f, new Vector4(0.88f, 0.95f, 1.0f, 0f));

            // Optimización local: apaga renderizado del ala si la cámara está lejos (colliders y red siguen activos).
            var vis = root.gameObject.AddComponent<WingVisibility>();
            var so = new SerializedObject(vis);
            SetBounds(so, "volumes", new Bounds(V(16f, 1.6f, 44f), V(92f, 28.5f, 68f)));
            // Las luces no tienen sombra y atraviesan paredes: solo lucen estando dentro del ala o en uno de sus tres pasillos.
            SetBounds(so, "lightVolumes",
                MinMax(VivX0 - 0.3f, -0.5f, VivZ0 - 0.3f, VivX1 + 0.3f, WallHeight + 0.5f, VivZ1 + 0.3f),
                MinMax(VivCryoDoorX - 1.2f, -0.5f, 25.8f, VivCryoDoorX + 1.2f, WallHeight + 0.5f, VivZ0),
                MinMax(VivGreenDoorX - 1.2f, -0.5f, 23.8f, VivGreenDoorX + 1.2f, WallHeight + 0.5f, VivZ0),
                MinMax(VivX1, -0.5f, DockZ1, VivDockDoorX + 1.2f, WallHeight + 0.5f, VivEastDoorZ + 1.2f));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void TransportCage(PropMesh m, Vector3 at, float yaw)
        {
            m.At(at, yaw);
            m.Solid(M.MetalGrey, V(0f, 0.45f, 0f), V(1.1f, 0.9f, 0.8f), 0.015f);
            for (int i = -2; i <= 2; i++)
                m.Cylinder(M.MetalDark, V(i * 0.18f, 0.12f, -0.41f), V(i * 0.18f, 0.80f, -0.41f), 0.012f, 8);
            m.At(Vector3.zero);
        }

        private static void AnimalCage(PropMesh m, Vector3 at, float yaw, bool burst, bool humanTag, bool skipFrontDoor)
        {
            const float w = 2.4f, h = 2.2f, d = 1.6f;
            m.At(at, yaw);
            // Suelo, techo y pared trasera/laterales con barrotes.
            m.Solid(M.MetalDark, V(0f, 0.04f, 0f), V(w, 0.08f, d), 0.008f);
            m.Solid(M.MetalDark, V(0f, h - 0.04f, 0f), V(w, 0.08f, d), 0.008f);
            m.Solid(M.MetalRust, V(0f, h * 0.5f, d * 0.5f - 0.04f), V(w, h, 0.08f), 0.01f);
            foreach (float s in new[] { -1f, 1f })
                m.Solid(M.MetalRust, V(s * (w * 0.5f - 0.04f), h * 0.5f, 0f), V(0.08f, h, d), 0.01f);
            // Barrotes frontales: si está reventada, doblados hacia fuera.
            if (!skipFrontDoor)
            {
                for (int i = -4; i <= 4; i++)
                {
                    if (burst && Mathf.Abs(i) <= 1) continue;
                    float x = i * 0.24f;
                    var bend = burst && Mathf.Abs(i) == 2 ? Quaternion.Euler(-22f, 0f, i * 8f) : Quaternion.identity;
                    m.Box(M.MetalBare, V(x, h * 0.5f, -d * 0.5f + 0.05f), V(0.028f, h - 0.16f, 0.028f), 0.004f, bend);
                }
                if (!burst) m.Collider(V(0f, h * 0.5f, -d * 0.5f + 0.05f), V(w - 0.1f, h, 0.10f));
            }
            // Placa con nombre: la última lleva nombre humano en rojo/blanco destacado.
            m.Box(humanTag ? M.MetalRed : M.MetalYellow, V(0f, h - 0.18f, -d * 0.5f - 0.01f), V(0.55f, 0.16f, 0.018f), 0.004f);
            m.Box(M.Paper, V(0f, h - 0.18f, -d * 0.5f - 0.022f), V(0.46f, 0.10f, 0.006f), 0f);
            m.At(Vector3.zero);
        }

        private static void CorralFence(PropMesh m, Vector3 at, float length, bool alongX)
        {
            const float h = 1.55f;
            m.At(at, alongX ? 0f : 90f);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.25f));
            for (int i = 0; i <= posts; i++)
            {
                float x = -length * 0.5f + i * (length / posts);
                m.Cylinder(M.MetalRust, V(x, 0f, 0f), V(x, h, 0f), 0.04f, 10);
            }
            foreach (float y in new[] { 0.35f, 0.85f, 1.38f })
                m.Box(M.MetalGrey, V(0f, y, 0f), V(length, 0.05f, 0.05f), 0.006f);
            // Colisión baja que impide atravesar la valla pero deja línea de visión abierta a través de los barrotes.
            m.Collider(V(0f, h * 0.5f, 0f), V(length, h, 0.14f));
            m.At(Vector3.zero);
        }

        private static void HangingCarcass(Transform parent, Vector3 hookPos)
        {
            var pivot = new GameObject("Canal_Colgada").transform;
            pivot.SetParent(parent, false);
            pivot.position = hookPos;
            var m = new PropMesh();
            m.Cylinder(M.MetalBare, V(0f, 0f, 0f), V(0f, -0.45f, 0f), 0.016f, 8);
            m.Box(M.Flesh, V(0f, -1.05f, 0f), V(0.44f, 1.15f, 0.34f), 0.10f);
            m.Box(M.Sheet, V(0f, -1.02f, 0f), V(0.46f, 0.72f, 0.36f), 0.06f);
            m.Build("Malla_Canal", pivot, labMeshes, isStatic: false);
            pivot.gameObject.AddComponent<HangingSway>();
        }

        private static void BuildFeedDispenser(Vector3 position)
        {
            var root = Interactive("Dispensador_Pienso", position, 0f, out var audio);
            audio.minDistance = 9f;
            audio.maxDistance = 95f; // se oye en toda la planta
            // Modelo y caída del pienso, hechos en Blender: ArtSource/Props/Comedor/comedor.py.
            var parts = BakedProps.Load("ArtSource/Props/Comedor/salida/Comedor.bin", labMeshes);
            var skin = BakedProps.Skin("Comedor");
            GameObject Part(string name, Material material, Vector3 at, bool shadows) =>
                BakedProps.Put(name, root.transform, parts[name], material, at, Quaternion.identity, isStatic: false, shadows);
            var body = Part("Cuerpo", skin, Vector3.zero, true);
            Part("Mirilla", M.Glass, Vector3.zero, false);
            Part("Luces", M.GlowAmber, Vector3.zero, false);
            var lever = Part("Palanca", skin, V(0.47f, 1.075f, -0.29f), true);
            var resting = Part("Pienso", skin, Vector3.zero, false);
            var fallingKibble = new GameObject("Pienso_cayendo");
            fallingKibble.transform.SetParent(root.transform, false);
            var pile = fallingKibble.AddComponent<MeshFilter>();
            var pileSkin = fallingKibble.AddComponent<MeshRenderer>();
            pileSkin.sharedMaterial = skin;
            pileSkin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // De lejos las croquetas no se distinguen: no se dibujan.
            var far = resting.AddComponent<LODGroup>();
            far.SetLODs(new[] { new LOD(0.06f, new Renderer[] { resting.GetComponent<MeshRenderer>(), pileSkin }) });
            far.localReferencePoint = V(0f, 1f, -0.4f);
            far.size = 2f;
            foreach (var (center, size) in new[] { (V(0f, 1.22f, 0.08f), V(0.92f, 2.43f, 0.72f)), (V(0f, 0.20f, -0.47f), V(1.00f, 0.40f, 0.64f)) })
            {
                var box = body.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;
            }
            var fall = root.AddComponent<KibbleFall>();
            const string recording = "Assets/_Project/Data/World/ComederoCaida.bytes";
            AssetDatabase.ImportAsset(recording);
            SetRef(fall, "recording", AssetDatabase.LoadAssetAtPath<TextAsset>(recording));
            SetRef(fall, "kibbles", pile);
            SetRef(fall, "lever", lever.transform);
            var beacon = new GameObject("Rotativo").AddComponent<Light>();
            beacon.transform.SetParent(root.transform, false);
            beacon.transform.localPosition = V(0f, 2.42f, -0.20f);
            beacon.transform.localRotation = Quaternion.Euler(12f, 180f, 0f);
            beacon.type = LightType.Spot;
            beacon.spotAngle = 88f;
            beacon.range = 13f;
            beacon.intensity = 9f;
            beacon.color = new Color(1f, 0.55f, 0.14f);
            beacon.shadows = LightShadows.None;
            beacon.enabled = false;

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = V(0f, 0.9f, -0.35f);
            trigger.size = V(1.2f, 1.8f, 1.2f);

            var dispenser = root.AddComponent<FeedDispenser>();
            var settings = GetOrCreate<FeedDispenserSettings>(FeedDispenserDataPath);
            SetRef(dispenser, "audioSource", audio);
            SetRef(dispenser, "settings", settings);
            SetRef(dispenser, "beacon", beacon);
            SetRef(dispenser, "kibble", fall);
        }

        /// <summary>Tras rehacer el comedor en Blender: vuelve a montar el laboratorio con él.</summary>
        [MenuItem("SOMETHING WAITS/Prototipo/Regenerar el comedor")]
        public static void BuildFeederOnly()
        {
            LabMaterials.Build();
            catalog = GetOrCreateCatalog();
            BuildLabOnly();
            WallResidentBuilder.Build();
        }

        /// <summary>Puerta de jaula real de barrotes metálicos (sin hoja maciza ni dintel luminoso).</summary>
        private static NetworkDoor CageDoor(string name, Vector3 hingePos, float yaw, float width, float openAngle)
        {
            var root = Interactive(name, hingePos, yaw, out var audio);
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(0.04f, 0f, 0f);
            float w = width - 0.08f, h = 2.02f;

            var m = new PropMesh();
            // Marco perimetral metálico oxidado + barra media + barrotes verticales + pestillo.
            m.Box(M.MetalRust, new Vector3(0.03f, h * 0.5f + 0.06f, 0f), new Vector3(0.06f, h, 0.05f), 0.005f);
            m.Box(M.MetalRust, new Vector3(w - 0.03f, h * 0.5f + 0.06f, 0f), new Vector3(0.06f, h, 0.05f), 0.005f);
            m.Box(M.MetalRust, new Vector3(w * 0.5f, 0.10f, 0f), new Vector3(w, 0.06f, 0.05f), 0.005f);
            m.Box(M.MetalRust, new Vector3(w * 0.5f, h + 0.02f, 0f), new Vector3(w, 0.06f, 0.05f), 0.005f);
            m.Box(M.MetalDark, new Vector3(w * 0.5f, h * 0.5f + 0.06f, 0f), new Vector3(w, 0.05f, 0.045f), 0.004f);
            int bars = Mathf.Max(4, Mathf.RoundToInt(w / 0.24f));
            for (int i = 1; i < bars; i++)
            {
                float bx = w * i / bars;
                m.Cylinder(M.MetalBare, new Vector3(bx, 0.10f, 0f), new Vector3(bx, h + 0.02f, 0f), 0.014f, 8);
            }
            m.Box(M.MetalYellow, new Vector3(w - 0.10f, 1.05f, -0.04f), new Vector3(0.14f, 0.06f, 0.04f), 0.005f); // pestillo
            m.Collider(new Vector3(w * 0.5f, h * 0.5f + 0.06f, 0f), new Vector3(w, h, 0.06f));

            var leaf = new GameObject("Leaf");
            leaf.transform.SetParent(hinge, false);
            m.Fill(leaf, labMeshes);

            var door = root.AddComponent<NetworkDoor>();
            SetRef(door, "hinge", hinge);
            SetRef(door, "audioSource", audio);
            SetBool(door, "startLocked", false);
            SetFloat(door, "openAngle", openAngle);
            SetVector2(door, "doorSize", new Vector2(width, h));
            return door;
        }

        /// <summary>Extractor de ventilación dinámico con aspas giratorias y rejilla metálica.</summary>
        private static void SpinningVent(Transform parent, Vector3 pos, Vector3 facing, float rpmDegPerSec, bool stutter, float seed)
        {
            var go = new GameObject("Extractor_Ventilacion");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(facing));

            var frame = new PropMesh();
            frame.Box(M.MetalDark, V(0f, 0.34f, 0f), V(0.72f, 0.06f, 0.10f), 0.006f);
            frame.Box(M.MetalDark, V(0f, -0.34f, 0f), V(0.72f, 0.06f, 0.10f), 0.006f);
            frame.Box(M.MetalDark, V(0.34f, 0f, 0f), V(0.06f, 0.64f, 0.10f), 0.006f);
            frame.Box(M.MetalDark, V(-0.34f, 0f, 0f), V(0.06f, 0.64f, 0.10f), 0.006f);
            frame.Build("Marco_Vent", go.transform, labMeshes);

            var rotor = new GameObject("Aspas").transform;
            rotor.SetParent(go.transform, false);
            var blades = new PropMesh();
            blades.Cylinder(M.MetalDark, V(0f, 0f, -0.04f), V(0f, 0f, 0.04f), 0.06f, 10);
            for (int i = 0; i < 4; i++)
            {
                var rot = Quaternion.Euler(0f, 0f, i * 90f) * Quaternion.Euler(22f, 0f, 0f);
                blades.Box(M.MetalGrey, rot * V(0.16f, 0f, 0f), V(0.28f, 0.08f, 0.015f), 0.003f, rot);
            }
            blades.Build("Malla_Aspas", rotor, labMeshes, isStatic: false);
            var fan = rotor.gameObject.AddComponent<VentFan>();
            var so = new SerializedObject(fan);
            so.FindProperty("axis").vector3Value = Vector3.forward;
            so.FindProperty("degreesPerSecond").floatValue = rpmDegPerSec;
            so.FindProperty("stutter").boolValue = stutter;
            so.FindProperty("seed").floatValue = seed;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Arco estructural metálico en pasillos de conexión (2 m de ancho) para romper túneles planos.</summary>
        private static void CorridorRib(PropMesh m, Vector3 centerFloor, bool alongX)
        {
            m.At(centerFloor, alongX ? 90f : 0f);
            foreach (float sx in new[] { -0.84f, 0.84f })
                m.Box(M.MetalDark, V(sx, WallHeight * 0.5f, 0f), V(0.10f, WallHeight, 0.14f), 0.008f);
            m.Box(M.MetalRust, V(0f, WallHeight - 0.10f, 0f), V(1.80f, 0.14f, 0.16f), 0.008f);
            m.At(Vector3.zero);
        }

        /// <summary>Túnel metálico de ventilación agachado a través de un muro (1,8 m de largo, altura CrawlHeight).</summary>
        private static void WallCrawlDuct(PropMesh m, Vector3 centerFloor, bool alongX)
        {
            const float len = 1.8f, halfW = CrawlWidth * 0.5f;
            m.At(centerFloor, alongX ? 90f : 0f);
            m.Box(M.Grate, V(0f, 0.008f, 0f), V(CrawlWidth - 0.08f, 0.012f, len), 0f);
            m.Solid(M.MetalBare, V(0f, CrawlHeight + 0.04f, 0f), V(CrawlWidth + 0.16f, 0.08f, len), 0.005f);
            foreach (float sx in new[] { -halfW - 0.04f, halfW + 0.04f })
                m.Solid(M.MetalBare, V(sx, CrawlHeight * 0.5f, 0f), V(0.08f, CrawlHeight, len), 0.005f);
            foreach (float sz in new[] { -len * 0.48f, 0f, len * 0.48f })
            {
                m.Box(M.MetalYellow, V(0f, CrawlHeight + 0.01f, sz), V(CrawlWidth + 0.18f, 0.06f, 0.06f), 0.004f);
                foreach (float sx in new[] { -halfW - 0.04f, halfW + 0.04f })
                    m.Box(M.MetalDark, V(sx, CrawlHeight * 0.5f, sz), V(0.10f, CrawlHeight, 0.06f), 0.004f);
            }
            m.At(Vector3.zero);
        }
    }
}
