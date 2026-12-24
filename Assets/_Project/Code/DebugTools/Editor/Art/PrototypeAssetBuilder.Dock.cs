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
    /// Ala E · Muelle de carga (D-19, usuario 2026-12-17): nave alta al este del laboratorio, siempre abierta.
    /// Cuatro filas de estanterías con un pasillo transversal, para poder rodear a una criatura; oficina de envíos acristalada
    /// en la esquina noroeste; andenes con persianas bajadas al sur; grúa puente y claraboyas con luz de luna.
    /// Dos entradas: un pasillo desde la sala de bombas y otro desde el taller, así nunca es un callejón sin salida.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const float DockX0 = 36f, DockX1 = 66f, DockZ0 = -32f, DockZ1 = 22f, DockHeight = 7f;
        /// <summary>Contenedor de carga abierto en la zona norte del Muelle.</summary>
        private const float CargoX0 = 53.5f, CargoX1 = 59.5f, CargoZ = 17.4f, CargoWidth = 2.4f, CargoHeight = 2.6f;
        /// <summary>Puertas de la nave en la pared oeste (z).</summary>
        private const float DockPumpsDoorZ = -7.75f, DockWorkshopDoorZ = -27f;
        /// <summary>Puerta del taller hacia su pasillo (x, en la pared sur del taller).</summary>
        private const float WorkshopSouthDoorX = 20f;
        /// <summary>Estanterías: filas en x, tramos en z (hueco en medio = pasillo transversal).</summary>
        private static readonly float[] DockRackRows = { 42f, 48f, 54f, 60f };
        private static readonly (float z0, float z1)[] DockRackRuns = { (-19f, -7f), (-3f, 9f) };

        private static void BuildDockShell()
        {
            var con = M.WallConcrete;
            var m = new PropMesh();
            wallTop = DockHeight;
            // El tramo z 0…10 lo cierran los muros de la escalera este (con la puerta a la entreplanta).
            Wall(m, false, DockX0, DockZ0, 0f, con, con, new Opening(DockWorkshopDoorZ, 1.4f),
                new Opening(DuctSurgeryZ, DuctOuter * 2f + 0.04f, Upper + 1.42f, frame: false, sill: Upper - 0.22f), new Opening(DockPumpsDoorZ, 1.2f)); // en medio, el conducto alto
            Wall(m, false, DockX0, 10f, DockZ1, con, con);
            Wall(m, false, DockX1, DockZ0, DockZ1, con, con);
            Wall(m, true, DockZ0, DockX0, DockX1, con, con);
            Wall(m, true, DockZ1, DockX0, DockX1, con, con, new Opening(VivDockDoorX, 1.4f));
            wallTop = WallHeight;
            float cx = (DockX0 + DockX1) * 0.5f, cz = (DockZ0 + DockZ1) * 0.5f;
            m.Solid(M.FloorConcrete, V(cx, -0.1f, cz), V(DockX1 - DockX0, 0.2f, DockZ1 - DockZ0), 0f);
            m.Solid(con, V(cx, DockHeight + 0.1f, cz), V(DockX1 - DockX0, 0.2f, DockZ1 - DockZ0), 0f);
            m.Build("Muros_Muelle", labStatic, labMeshes);

            // Pasillo desde la sala de bombas: x 30…36, 2 m de ancho.
            m = new PropMesh();
            Wall(m, true, DockPumpsDoorZ - 1f, 30f, DockX0, con, con);
            Wall(m, true, DockPumpsDoorZ + 1f, 30f, DockX0, con, con);
            Slab(m, 30f, DockX0, DockPumpsDoorZ - 1f, DockPumpsDoorZ + 1f, M.FloorConcrete, M.WallConcrete);
            // Pasillo desde el taller: baja hacia el sur y gira al este hasta la nave.
            float wx0 = WorkshopSouthDoorX - 1f, wx1 = WorkshopSouthDoorX + 1f, wz0 = DockWorkshopDoorZ - 1f, wz1 = DockWorkshopDoorZ + 1f;
            Wall(m, false, wx0, wz0, -22f, con, con);
            Wall(m, false, wx1, wz1, -22f, con, con);
            Wall(m, true, wz0, wx0, DockX0, con, con);
            Wall(m, true, wz1, wx1, DockX0, con, con);
            Slab(m, wx0, wx1, wz1, -22f, M.FloorConcrete, M.WallConcrete);
            Slab(m, wx0, DockX0, wz0, wz1, M.FloorConcrete, M.WallConcrete);
            m.Build("Pasillos_Muelle", labStatic, labMeshes);
        }

        private static void BuildDock(MonoBehaviour generator)
        {
            dockStatic = new GameObject("Muelle_Interior").transform;
            dockStatic.SetParent(labStatic, false);

            LabDoor("Puerta_Bombas-Muelle", V(30f, 0f, DockPumpsDoorZ - 0.6f), -90f, 1.2f, 100f);
            ChainedDoor(LabDoor("Puerta_Muelle_Bombas", V(DockX0, 0f, DockPumpsDoorZ - 0.6f), -90f, 1.2f, -100f, locked: true, paint: M.MetalGrey, light: M.GlowAmber)); // D-20: cadena (cizalla)
            LabDoor("Puerta_Taller-Muelle", V(WorkshopSouthDoorX - 0.6f, 0f, -22f), 0f, 1.2f, 100f);
            LabDoor("Puerta_Muelle_Taller", V(DockX0, 0f, DockWorkshopDoorZ - 0.7f), -90f, 1.4f, -90f); // a 100° chocaba con la pared del pasillo

            var m = new PropMesh();
            var random = new System.Random(1917);

            // ---- Estanterías: cuatro filas, dos tramos cada una ----
            foreach (float x in DockRackRows)
                foreach (var (z0, z1) in DockRackRuns)
                    PalletRack(m, x, z0, z1, random);
            m.Build("Muelle_Estanterias", dockStatic, labMeshes); // en piezas: una malla gigante se dibujaba rota (ver el depósito)
            m = new PropMesh();

            // ---- Andenes (sur-este): persianas bajadas, rampas niveladoras y topes ----
            m.At(Vector3.zero);
            foreach (float z in new[] { -27f, -20f, -13f })
            {
                m.Box(M.MetalGrey, V(DockX1 - 0.2f, 1.9f, z), V(0.1f, 3.8f, 3.4f), 0.01f);
                for (int i = 0; i < 18; i++) m.Box(M.MetalDark, V(DockX1 - 0.26f, 0.1f + i * 0.21f, z), V(0.02f, 0.03f, 3.36f), 0f);
                m.Box(M.MetalYellow, V(DockX1 - 0.3f, 3.9f, z), V(0.3f, 0.25f, 3.6f), 0.02f);
                m.Solid(M.MetalDark, V(DockX1 - 1.4f, 0.03f, z), V(2.4f, 0.06f, 2.6f), 0.004f);
                foreach (float s in new[] { -1.55f, 1.55f }) m.Solid(M.Rubber, V(DockX1 - 0.4f, 0.55f, z + s), V(0.5f, 0.6f, 0.3f), 0.03f);
                FloorStripe(m, DockX1 - 3f, z, 0.16f, 3.4f);
                FloorStripe(m, DockX1 - 1.5f, z - 1.75f, 3f, 0.16f);
                FloorStripe(m, DockX1 - 1.5f, z + 1.75f, 3f, 0.16f);
            }
            Forklift(m, V(56.5f, 0f, -25.5f), 205f);
            // Palés sueltos y cajas apiladas limpiamente (sin solaparse unas dentro de otras).
            foreach (var (x, z, yaw, stacked) in new[] { (44f, -27f, 6f, true), (46.2f, -29.5f, -12f, false), (51f, -29.8f, 3f, true), (59.5f, -22f, 81f, false), (40f, -24f, 40f, true) })
            {
                m.At(V(x, 0f, z), yaw);
                Pallet(m, Vector3.zero);
                float baseSize = 0.72f + (float)random.NextDouble() * 0.12f;
                P.Crate(m.At(V(x, 0f, z), yaw + random.Next(-6, 6)), baseSize, 0.14f);
                if (stacked)
                    P.Crate(m.At(V(x, 0f, z), yaw + random.Next(-18, 18)), baseSize * 0.66f, 0.14f + baseSize);
            }
            foreach (var (x, z) in new[] { (63.6f, -31.2f), (64.4f, -30.4f), (37.4f, 20.9f) }) P.Barrel(m.At(V(x, 0f, z), x * 7f), M.MetalYellow);
            P.Barrel(m.At(V(65.1f, 0f, -31.1f), 20f), M.MetalRed);

            // ---- Oficina de envíos (noroeste): tabique acristalado ----
            m.At(Vector3.zero);
            GlassWall(m, true, 14f, DockX0, 44f, new Opening(41.5f, 1.2f));
            GlassWall(m, false, 44f, 14f, DockZ1);
            m.Solid(M.Ceiling, V(40f, WallHeight + 0.1f, 18f), V(8f, 0.2f, 8f), 0f);
            P.Desk(m.At(V(38.6f, 0f, 15.2f), 0f), 2.4f);
            P.Monitor(m.At(V(38.2f, 0f, 15.35f), 180f), 0.765f, "screen_log");
            P.Papers(m.At(V(39.4f, 0f, 15.3f)), 0.765f, 1401);
            P.Chair(m.At(V(38.6f, 0f, 16.4f), 170f));
            P.Shelf(m.At(V(36.45f, 0f, 19.0f), -90f), 2.6f, 1411);
            P.Papers(m.At(V(41.2f, 0f, 19.4f)), 0f, 1402, 0.6f);
            P.Locker(m.At(V(43.6f, 0f, 20.0f), 90f), 2);

            // ---- Grúa puente sobre la zona norte ----
            m.At(Vector3.zero);
            m.Solid(M.MetalYellow, V(51f, DockHeight - 0.8f, 12.5f), V(DockX1 - DockX0 - 0.4f, 0.55f, 0.45f), 0.02f);
            foreach (float x in new[] { DockX0 + 0.35f, DockX1 - 0.35f }) m.Box(M.MetalDark, V(x, DockHeight - 0.45f, 3f), V(0.3f, 0.3f, 38f), 0.01f);
            m.Box(M.MetalDark, V(52.6f, DockHeight - 1.2f, 12.5f), V(0.9f, 0.5f, 0.7f), 0.02f);
            m.Cylinder(M.MetalBare, V(52.6f, DockHeight - 1.45f, 12.5f), V(52.6f, 3.0f, 12.5f), 0.025f, 8);
            m.Box(M.MetalYellow, V(52.6f, 2.85f, 12.5f), V(0.35f, 0.3f, 0.22f), 0.02f);
            m.Pipe(M.MetalDark, 0.04f, V(52.6f, 2.7f, 12.5f), V(52.6f, 2.45f, 12.5f), V(52.75f, 2.32f, 12.5f), V(52.9f, 2.45f, 12.5f));

            // ---- Cosas del uso diario ----
            P.ElectricalPanel(m.At(V(DockX0 + 0.15f, 0f, -12.5f), -90f), 1.45f);
            P.Bench(m.At(V(37.2f, 0f, 3.5f), -90f), 2.4f);
            P.Crate(m.At(V(64.9f, 0f, 19.6f), 3f), 1.1f);
            P.Crate(m.At(V(64.6f, 0f, 18.2f), -9f), 0.8f);
            P.Crate(m.At(V(64.8f, 0f, 19.5f), 12f), 0.6f, 1.1f);
            P.Papers(m.At(V(50.5f, 0f, -5.0f)), 0f, 1403, 0.8f);
            // Rastros: algo vive aquí dentro.
            H.Floor(m, M.DecalSmear, V(51f, 0f, -4.6f), 12f, 1.2f, 3.4f);
            H.Floor(m, M.DecalSplat, V(57.4f, 0f, 11.2f), 70f, 1.4f, 1.4f);
            H.Wall(m, M.DecalClaws, V(DockX1 - 0.17f, 1.6f, 4f), Vector3.left, 1.6f, 0.9f);
            H.Wall(m, M.DecalHands, V(DockX0 + 0.17f, 0.9f, -22f), Vector3.right, 0.8f, 0.7f);

            // ---- Pasillos dinámicos (Bombas↔Muelle y Taller↔Muelle): arcos metálicos, rejillas, tuberías, rastros y carteles ----
            m.At(Vector3.zero);
            P.CableTray(m, V(30.2f, 2.95f, DockPumpsDoorZ + 0.6f), V(35.8f, 2.95f, DockPumpsDoorZ + 0.6f));
            m.Pipe(M.Copper, 0.045f, V(30.2f, 2.75f, DockPumpsDoorZ - 0.65f), V(35.8f, 2.75f, DockPumpsDoorZ - 0.65f));
            for (float x = 31.2f; x <= 34.8f; x += 1.8f) CorridorRib(m, V(x, 0f, DockPumpsDoorZ), alongX: true);
            m.Box(M.Grate, V(33f, 0.008f, DockPumpsDoorZ), V(5.2f, 0.012f, 1.05f), 0f);
            m.Box(M.Hazard, V(30.35f, 0.01f, DockPumpsDoorZ), V(0.32f, 0.01f, 1.4f), 0f);
            m.Box(M.Hazard, V(35.65f, 0.01f, DockPumpsDoorZ), V(0.32f, 0.01f, 1.4f), 0f);
            H.Wall(m, M.DecalHands, V(32.2f, 1.35f, DockPumpsDoorZ - 0.84f), Vector3.forward, 0.9f, 0.8f);

            m.Pipe(M.MetalGrey, 0.06f, V(WorkshopSouthDoorX + 0.7f, 2.9f, -22.2f), V(WorkshopSouthDoorX + 0.7f, 2.9f, DockWorkshopDoorZ + 0.7f), V(35.8f, 2.9f, DockWorkshopDoorZ + 0.7f));
            m.Pipe(M.MetalRed, 0.045f, V(WorkshopSouthDoorX - 0.65f, 2.72f, -22.2f), V(WorkshopSouthDoorX - 0.65f, 2.72f, DockWorkshopDoorZ - 0.65f), V(35.8f, 2.72f, DockWorkshopDoorZ - 0.65f));
            for (float z = -23.5f; z >= -26.5f; z -= 2.2f) CorridorRib(m, V(WorkshopSouthDoorX, 0f, z), alongX: false);
            for (float x = 22.5f; x <= 34.5f; x += 2.4f) CorridorRib(m, V(x, 0f, DockWorkshopDoorZ), alongX: true);
            m.Box(M.Grate, V(28f, 0.008f, DockWorkshopDoorZ), V(13.5f, 0.012f, 1.05f), 0f);
            H.Floor(m, M.DecalSmear, V(24.5f, 0f, DockWorkshopDoorZ), 86f, 0.9f, 2.6f);
            P.Barrel(m.At(V(27f, 0f, DockWorkshopDoorZ + 0.45f), 12f), M.MetalRed);
            Poster(m, "poster_ruido", V(33f, 1.65f, DockPumpsDoorZ + 0.84f), Vector3.back);
            Poster(m, "poster_rastro", V(29f, 1.65f, DockWorkshopDoorZ - 0.84f), Vector3.forward);
            Sign(m, "muelle", V(33f, 2.62f, DockPumpsDoorZ - 0.84f), Vector3.forward);
            Sign(m, "muelle", V(WorkshopSouthDoorX, 2.62f, -21.83f), Vector3.forward);
            Sign(m, "taller", V(WorkshopSouthDoorX - 0.84f, 2.55f, -24.5f), Vector3.right);
            Sign(m, "bombas", V(DockX0 + 0.17f, 2.62f, DockPumpsDoorZ), Vector3.right);
            Sign(m, "taller", V(DockX0 + 0.17f, 2.62f, DockWorkshopDoorZ), Vector3.right);
            m.Build("Muelle", dockStatic, labMeshes);
            // Efectos dinámicos en los pasillos del Muelle: vapor y extractores giratorios.
            SteamLeak("Vapor_Pasillo_Muelle_1", V(32.5f, 2.65f, DockPumpsDoorZ - 0.72f), new Vector3(0.2f, -0.55f, 0.8f));
            SteamLeak("Vapor_Pasillo_Muelle_2", V(25.0f, 2.65f, DockWorkshopDoorZ + 0.72f), new Vector3(0.3f, -0.55f, -0.8f));
            SpinningVent(labStatic, V(33.5f, 2.95f, DockPumpsDoorZ), Vector3.down, 195f, stutter: true, seed: 21f);
            SpinningVent(labStatic, V(29.0f, 2.95f, DockWorkshopDoorZ), Vector3.down, 220f, stutter: true, seed: 22f);
            DockDressing(random);

            Hide("Taquilla_Oficina_Muelle", HidingKind.Locker, V(42.0f, 0f, 21.5f), 0f);
            Hide("Taquilla_Muelle", HidingKind.Locker, V(36.5f, 0f, -1f), -90f);
            Hide("Contenedor_Muelle_1", HidingKind.Bin, V(60f, 0f, -31.4f), 180f);
            Hide("Contenedor_Muelle_2", HidingKind.Bin, V(65.4f, 0f, 8f), 90f);

            // ---- Luces ----
            var warm = new Color(1f, 0.84f, 0.62f);
            int n2 = 0;
            // Doce lámparas colgadas sobre los pasillos (cuatro filas por tres calles) y una sobre la franja oeste (la otra mitad la cubre la entreplanta).
            foreach (var (x, z) in new[] { (45f, -25f), (51f, -25f), (57f, -25f), (45f, -13f), (51f, -13f), (57f, -13f),
                                           (45f, -1f), (51f, -1f), (57f, -1f), (45f, 11f), (51f, 11f), (57f, 11f), (39f, -18f) })
            {
                n2++;
                HangingCable(x, z);
                // Cuelgan a 5,4 m: con el alcance normal (8 m) apenas llegaría luz al suelo.
                CeilingLamp($"Luz_Muelle_{n2}", V(x, DockHeight - 1.6f, z), 0f, generator, warm, 22f, shadows: n2 is 2 or 5 or 8 or 11, flicker: n2 == 7 ? 0.5f : 0f, angle: 128f, range: 15f);
            }
            BuildMezzanine(generator);
            CeilingLamp("Luz_Oficina_Muelle", V(40f, WallHeight, 18f), 90f, generator, new Color(0.9f, 0.95f, 1f), 6f, shadows: true);
            CeilingLamp("Luz_Pasillo_Bombas-Muelle", V(33f, WallHeight, DockPumpsDoorZ), 0f, generator, warm, 5f, shadows: false);
            CeilingLamp("Luz_Pasillo_Taller-Muelle_1", V(WorkshopSouthDoorX, WallHeight, -25f), 90f, generator, warm, 5f, shadows: false, flicker: 0.4f);
            CeilingLamp("Luz_Pasillo_Taller-Muelle_2", V(29f, WallHeight, DockWorkshopDoorZ), 0f, generator, warm, 5f, shadows: false);
            EmergencyLight("Emergencia_Muelle_1", V(DockX0 + 0.18f, 2.6f, -3f), Vector3.right, generator, 4.4f, 11.5f);
            EmergencyLight("Emergencia_Muelle_2", V(DockX1 - 0.18f, 2.6f, -6f), Vector3.left, generator, 4.4f, 11.5f);
            EmergencyLight("Emergencia_Muelle_3", V(50f, 2.6f, DockZ0 + 0.18f), Vector3.forward, generator, 4.4f, 11.5f);
            EmergencyLight("Emergencia_Muelle_4", V(DockX0 + 0.18f, 2.6f, -24f), Vector3.right, generator, 4.4f, 11.5f);
            EmergencyLight("Emergencia_Muelle_5", V(DockX1 - 0.18f, 2.6f, 14f), Vector3.left, generator, 4.4f, 11.5f);
            EmergencyLight("Emergencia_Muelle_6", V(51f, 2.6f, DockZ1 - 0.18f), Vector3.back, generator, 4.4f, 11.5f);
            // Claraboyas: luz de luna siempre encendida, fría y controlada, para leer siluetas, paredes y salidas sin iluminar toda la nave.
            foreach (var (x, z) in new[] { (45f, -21f), (57f, -21f), (51f, -15f), (51f, -5f), (45f, 4f), (57f, 4f), (51f, 7f), (51f, 17f) }) Skylight(x, z);
            ZoneGradeVolume("Ambiente_Muelle", V(51f, 3.5f, -5f), V(30f, 7f, 54f), new Color(0.86f, 0.94f, 1.08f), -10f, 8f, new Vector4(0.86f, 0.94f, 1.10f, 0f));

            // Optimización local: oculta el interior del Muelle cuando la cámara está en Sótano o en el ala oeste del edificio
            // (siempre visible en Muelle, pasillos de acceso, Taller, Bombas, Escalera Este, Dirección, Muestras y Bioterio este).
            var dockVis = dockStatic.gameObject.AddComponent<WingVisibility>();
            var dvso = new SerializedObject(dockVis);
            SetBounds(dvso, "volumes",
                MinMax(26f, -0.5f, -34f, 68f, 10f, 44f),
                MinMax(12f, -0.5f, -30f, 38f, 4.0f, -13f));
            dvso.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Lo que hace que el muelle parezca un sitio de trabajo y no un hueco: contenedor, palés retractilados, transpaleta,
        /// bolardos, banco de herramientas, bobinas de cable, neumáticos, cadenas de la grúa, una estantería que se vino abajo
        /// y un operario que no llegó a salir. Solo en zonas libres: no estorba los pasillos ni las rondas.
        /// </summary>
        private static void DockDressing(System.Random random)
        {
            var m = new PropMesh();
            // ---- Contenedor de carga (norte), puertas abiertas al oeste, rampa, chapa ondulada con óxido y suelo de madera gastada ----
            const float cx0 = CargoX0, cx1 = CargoX1, cz = CargoZ, cw = CargoWidth, ch = CargoHeight;
            m.At(Vector3.zero);
            m.Solid(M.MetalCorrugatedTeal, V((cx0 + cx1) * 0.5f, ch * 0.5f, cz + cw * 0.5f - 0.04f), V(cx1 - cx0, ch, 0.08f), 0.01f);
            m.Solid(M.MetalCorrugatedTeal, V((cx0 + cx1) * 0.5f, ch * 0.5f, cz - cw * 0.5f + 0.04f), V(cx1 - cx0, ch, 0.08f), 0.01f);
            m.Solid(M.MetalCorrugatedTeal, V(cx1 - 0.04f, ch * 0.5f, cz), V(0.08f, ch, cw), 0.01f);
            m.Solid(M.MetalCorrugatedTeal, V((cx0 + cx1) * 0.5f, ch - 0.04f, cz), V(cx1 - cx0, 0.08f, cw), 0.01f);
            m.Solid(M.WoodWorn, V((cx0 + cx1) * 0.5f, 0.05f, cz), V(cx1 - cx0, 0.1f, cw), 0.008f);
            // Umbral metálico en la entrada y rampa corta para subir los 0,10 m sin tropiezo (jugadores y criaturas).
            m.Box(M.Grate, V(cx0 + 0.14f, 0.102f, cz), V(0.28f, 0.01f, cw - 0.18f), 0f);
            const float rampLen = 0.60f, rampH = 0.10f, rampT = 0.08f;
            var rampRot = Quaternion.Euler(0f, 0f, Mathf.Atan2(rampH, rampLen) * Mathf.Rad2Deg);
            float rampHyp = Mathf.Sqrt(rampLen * rampLen + rampH * rampH);
            m.Solid(M.Grate, V(cx0 - rampLen * 0.5f, rampH * 0.5f, cz) - rampRot * Vector3.up * (rampT * 0.5f), V(rampHyp, rampT, cw - 0.18f), 0.004f, rampRot);
            // Nervios exteriores e interiores de chapa ondulada, vigas del techo y postes oxidados en las esquinas.
            for (float x = cx0 + 0.3f; x < cx1; x += 0.3f)
                foreach (float side in new[] { -1f, 1f })
                {
                    m.Box(M.MetalCorrugatedTeal, V(x, ch * 0.5f, cz + side * (cw * 0.5f + 0.02f)), V(0.12f, ch - 0.2f, 0.05f), 0.01f);
                    m.Box(M.MetalCorrugatedTeal, V(x, ch * 0.5f, cz + side * (cw * 0.5f - 0.095f)), V(0.10f, ch - 0.26f, 0.03f), 0.005f);
                }
            for (float x = cx0 + 0.6f; x < cx1 - 0.2f; x += 1.2f)
                m.Box(M.MetalRust, V(x, ch - 0.10f, cz), V(0.08f, 0.06f, cw - 0.18f), 0.005f);
            foreach (float x in new[] { cx0 + 0.08f, cx1 - 0.10f })
                foreach (float side in new[] { -1f, 1f })
                    m.Box(M.MetalRust, V(x, ch * 0.5f, cz + side * (cw * 0.5f - 0.10f)), V(0.09f, ch - 0.14f, 0.09f), 0.006f);
            // Placas de carga, franja de aviso y óxido interior/exterior.
            foreach (float side in new[] { -1f, 1f })
            {
                m.Box(M.MetalYellow, V(cx0 + 1.4f, 2.05f, cz + side * (cw * 0.5f + 0.052f)), V(0.72f, 0.18f, 0.01f), 0f);
                m.Box(M.Paper, V(cx0 + 1.4f, 1.80f, cz + side * (cw * 0.5f - 0.084f)), V(0.42f, 0.26f, 0.008f), 0f);
                m.Box(M.Hazard, V(cx0 + 0.12f, 0.24f, cz + side * (cw * 0.5f - 0.084f)), V(0.24f, 0.16f, 0.006f), 0f);
            }
            foreach (float side in new[] { -1f, 1f }) // puertas abiertas, giradas hacia fuera, con colisión propia y fallebas oxidadas
            {
                var doorRot = Quaternion.Euler(0f, side * 18f, 0f);
                var doorPos = V(cx0 - 0.55f, ch * 0.5f, cz + side * (cw * 0.5f + 0.05f));
                m.Solid(M.MetalCorrugatedTeal, doorPos, V(1.15f, ch - 0.1f, 0.06f), 0.01f, doorRot);
                m.Box(M.MetalRust, doorPos + doorRot * V(0.25f, 0f, -side * 0.045f), V(0.035f, ch - 0.24f, 0.03f), 0.004f, doorRot);
            }
            // Cuatro cajas agrupadas al fondo: dejan > 4,0 m de largo y > 2,2 m de ancho libres (y 1,3 m junto a la caja delantera).
            P.Crate(m.At(V(cx1 - 0.62f, 0.1f, cz - 0.56f), 4f), 0.90f);
            P.Crate(m.At(V(cx1 - 0.66f, 0.1f, cz + 0.50f), -6f), 0.90f);
            P.Crate(m.At(V(cx1 - 1.55f, 0.1f, cz - 0.62f), -5f), 0.75f);
            P.Crate(m.At(V(cx1 - 0.64f, 1.0f, cz - 0.54f), 14f), 0.75f);
            // Detalles de terror dentro (sin colisión, no bloquean paso ni navegación): arañazos, manos, mancha y manta.
            H.Wall(m, M.DecalClaws, V(56.5f, 1.25f, cz + cw * 0.5f - 0.085f), Vector3.back, 1.4f, 0.85f);
            H.Wall(m, M.DecalHands, V(55.0f, 1.05f, cz - cw * 0.5f + 0.085f), Vector3.forward, 0.85f, 0.75f);
            H.Floor(m, M.DecalSplat, V(56.6f, 0.10f, cz + 0.30f), 35f, 0.9f, 0.8f);
            m.At(Vector3.zero);
            m.Box(M.SuitDark, V(56.35f, 0.125f, cz + 0.64f), V(1.35f, 0.045f, 0.78f), 0.015f, Quaternion.Euler(0f, 7f, 0f));
            m.Box(M.SuitDark, V(56.10f, 0.155f, cz + 0.57f), V(0.75f, 0.03f, 0.55f), 0.012f, Quaternion.Euler(0f, -14f, 0f));
            m.Box(M.Sheet, V(56.90f, 0.17f, cz + 0.71f), V(0.32f, 0.09f, 0.48f), 0.035f, Quaternion.Euler(0f, 12f, 0f));

            // ---- Palés retractilados esperando carga (zona sur) ----
            foreach (var (x, z, yaw, layers) in new[] { (47f, -21f, 4f, 3), (53f, -21.4f, -6f, 2), (40.6f, -29.6f, 12f, 3), (62.6f, -16.5f, 87f, 2), (43.2f, -29.8f, -3f, 1), (56.4f, -30.2f, 9f, 3) })
            {
                m.At(V(x, 0f, z), yaw);
                Pallet(m, Vector3.zero);
                float h = 0.38f * layers;
                m.Solid(M.Cardboard, V(0f, 0.16f + h * 0.5f, 0f), V(1.0f, h, 1.1f), 0.02f);
                m.Box(M.Glass, V(0f, 0.16f + h * 0.5f, 0f), V(1.04f, h + 0.02f, 1.14f), 0.03f); // film retráctil
                for (int k = 0; k < layers; k++) m.Box(M.Paper, V(0.51f, 0.3f + k * 0.38f, 0.2f), V(0.01f, 0.12f, 0.18f), 0f); // etiquetas
            }
            // Transpaleta abandonada con un palé a medio sacar.
            m.At(V(48.4f, 0f, -28.6f), 64f);
            m.Box(M.MetalRed, V(0f, 0.08f, 0f), V(0.55f, 0.08f, 1.15f), 0.01f);
            m.Box(M.MetalRed, V(0f, 0.35f, -0.62f), V(0.45f, 0.5f, 0.22f), 0.03f);
            m.Cylinder(M.MetalDark, V(0f, 0.6f, -0.7f), V(0f, 1.15f, -1.05f), 0.025f, 8);
            m.Box(M.Rubber, V(0f, 1.18f, -1.08f), V(0.32f, 0.05f, 0.05f), 0.02f);
            Pallet(m, V(0f, 0f, 0.35f));

            // ---- Bolardos amarillos protegiendo las cabeceras de las estanterías ----
            m.At(Vector3.zero);
            foreach (float x in DockRackRows)
                foreach (var (z0, z1) in DockRackRuns)
                    foreach (float z in new[] { z0 - 0.45f, z1 + 0.45f })
                        foreach (float dx in new[] { -0.45f, 0.45f })
                        {
                            m.Cylinder(M.MetalYellow, V(x + dx, 0f, z), V(x + dx, 0.95f, z), 0.07f, 12, 0.01f);
                            m.Cylinder(M.MetalDark, V(x + dx, 0.62f, z), V(x + dx, 0.7f, z), 0.072f, 12, 0f);
                        }
            // Borde de los andenes y franja peatonal pintada junto a la pared oeste.
            FloorStripe(m, DockX1 - 3.3f, -20f, 0.12f, 12f);
            FloorStripe(m, 41.6f, -5f, 0.12f, 30f);
            for (float z = -30f; z < 20f; z += 1.6f) FloorStripe(m, 40.6f, z, 0.9f, 0.12f);
            m.Build("Muelle_Carga", dockStatic, labMeshes);

            m = new PropMesh();
            // ---- Banco de herramientas, extintores y bobinas ----
            P.Bench(m.At(V(36.65f, 0f, -16.5f), 90f), 2.6f);
            P.Papers(m.At(V(36.7f, 0f, -16.0f)), 0.925f, 1404, 0.4f);
            P.Rack(m.At(V(36.45f, 0f, -20.4f), 90f), 1405);
            foreach (var (x, z, yaw) in new[] { (DockX0 + 0.25f, DockPumpsDoorZ + 1.2f, 90f), (DockX0 + 0.25f, DockWorkshopDoorZ + 1.3f, 90f), (DockX1 - 0.25f, -2f, -90f), (43.8f, 13.75f, 180f) })
                P.Extinguisher(m.At(V(x, 0f, z), yaw));
            foreach (var (x, z, r) in new[] { (63.6f, 11.6f, 0.75f), (64.6f, 13.4f, 0.6f), (62.8f, 13.6f, 0.5f) })
            {
                m.At(Vector3.zero);
                m.Cylinder(M.Cardboard, V(x - 0.32f, r, z), V(x + 0.32f, r, z), r, 24, 0.02f);
                m.Cylinder(M.Copper, V(x - 0.26f, r, z), V(x + 0.26f, r, z), r * 0.82f, 24, 0.01f);
            }
            // Neumáticos apilados junto a la carretilla.
            for (int i = 0; i < 4; i++)
            {
                float a = i * 0.7f;
                m.At(Vector3.zero);
                m.Cylinder(M.Rubber, V(63.2f + Mathf.Sin(a) * 0.05f, 0.13f + i * 0.27f, -28.6f), V(63.2f, 0.38f + i * 0.27f, -28.6f), 0.4f, 20, 0.05f);
            }
            // Cadenas colgando de la grúa.
            foreach (float x in new[] { 46.5f, 47.1f, 58.2f })
            {
                float bottom = 2.4f + (float)random.NextDouble() * 1.4f;
                for (float y = DockHeight - 1.05f; y > bottom; y -= 0.13f)
                    m.Box(M.MetalBare, V(x, y, 12.5f), V(0.05f, 0.12f, 0.02f), 0.01f, Quaternion.Euler(0f, (y * 100f) % 2 > 1 ? 0f : 90f, 0f));
                m.Pipe(M.MetalDark, 0.03f, V(x, bottom, 12.5f), V(x, bottom - 0.18f, 12.5f), V(x + 0.12f, bottom - 0.3f, 12.5f));
            }

            m.Build("Muelle_Detalles_Sur", dockStatic, labMeshes);
            m = new PropMesh();

            // ---- Una estantería se vino abajo: cajas separadas sin solaparse, papeles y alguien que no salió ----
            foreach (var (fx, fz, fyaw, fsize) in new[] { (55.2f, 0.4f, 14f, 0.68f), (56.1f, 1.3f, -22f, 0.56f), (55.3f, 2.3f, 38f, 0.64f), (56.2f, 3.1f, 8f, 0.52f), (55.2f, 0.4f, -18f, 0.44f) })
                P.Crate(m.At(V(fx, 0f, fz), fyaw), fsize, fsize < 0.48f ? 0.68f : 0f);
            m.At(V(56.1f, 0.06f, 4.4f), 30f);
            Pallet(m, Vector3.zero);
            P.Papers(m.At(V(55.8f, 0f, 2.0f)), 0f, 1406, 1.0f);
            H.Sprawled(m.At(V(57.6f, 0f, 10.6f), -70f), M.Suit);
            H.Sheeted(m.At(V(38.4f, 0f, -30.6f), 90f), 0f); // carga tapada con una lona

            // ---- Oficina: archivadores, segunda mesa, pizarra y reloj ----
            P.Desk(m.At(V(42.2f, 0f, 17.2f), -90f), 1.6f);
            P.Monitor(m.At(V(42.35f, 0f, 17.6f), -90f), 0.765f, "screen_access");
            P.Chair(m.At(V(41.2f, 0f, 17.0f), 80f));
            P.Locker(m.At(V(36.45f, 0f, 15.2f), -90f), 1);
            m.At(Vector3.zero);
            m.Panel(M.Paper, V(40.0f, 1.6f, DockZ1 - 0.17f), Vector3.back, new Vector2(1.8f, 1.0f));
            m.Box(M.MetalGrey, V(40.0f, 1.6f, DockZ1 - 0.19f), V(1.9f, 1.1f, 0.02f), 0.01f);
            m.Cylinder(M.MetalWhite, V(38.2f, 2.5f, DockZ1 - 0.16f), V(38.2f, 2.5f, DockZ1 - 0.2f), 0.16f, 20, 0.01f);
            Poster(m, "poster_ruido", V(37.2f, 1.6f, DockZ1 - 0.17f), Vector3.back);
            // ---- Detalles industriales extra para que la nave no se sienta vacía (sin bloquear pasillos ni rondas) ----
            // Conos de obra y pilas de palés vacíos junto a los muros y andenes.
            foreach (var (x, z) in new[] { (38.8f, -13.5f), (38.9f, -11.0f), (62.8f, -9.8f), (47.5f, 14.5f), (52.0f, 15.2f) })
            {
                m.At(Vector3.zero);
                m.Box(M.Rubber, V(x, 0.02f, z), V(0.32f, 0.04f, 0.32f), 0.006f);
                m.Lathe(M.MetalRed, V(x, 0.04f, z), Vector3.up, new[] { new Vector2(0.12f, 0f), new Vector2(0.03f, 0.52f), new Vector2(0f, 0.52f) }, 12);
                m.Cylinder(M.Reflective, V(x, 0.26f, z), V(x, 0.36f, z), 0.075f, 12);
            }
            for (int i = 0; i < 4; i++) Pallet(m.At(V(64.5f, i * 0.14f, 4.8f), i * 5f - 8f), Vector3.zero);
            for (int i = 0; i < 3; i++) Pallet(m.At(V(64.6f, i * 0.14f, -3.5f), i * -4f + 6f), Vector3.zero);
            foreach (var (x, z, mat) in new[] { (64.9f, 15.2f, M.MetalTeal), (64.2f, 15.9f, M.MetalRust), (37.2f, -29.2f, M.MetalRed), (37.9f, -29.8f, M.MetalYellow) })
                P.Barrel(m.At(V(x, 0f, z), x * 9f), mat);
            // Carro de herramientas metálico junto al banco oeste y tuberías industriales en los muros largos.
            m.At(V(37.1f, 0f, -13.6f), 12f);
            m.Solid(M.MetalRed, V(0f, 0.48f, 0f), V(0.55f, 0.72f, 0.85f), 0.015f);
            m.Box(M.MetalDark, V(0f, 0.86f, 0f), V(0.57f, 0.04f, 0.87f), 0.008f);
            m.Pipe(M.Chrome, 0.016f, V(-0.22f, 0.86f, 0.44f), V(-0.22f, 0.96f, 0.50f), V(0.22f, 0.96f, 0.50f), V(0.22f, 0.86f, 0.44f));
            m.At(Vector3.zero);
            m.Pipe(M.MetalRust, 0.07f, V(DockX1 - 0.18f, 4.6f, DockZ0 + 0.5f), V(DockX1 - 0.18f, 4.6f, DockZ1 - 0.5f));
            m.Pipe(M.MetalYellow, 0.05f, V(DockX1 - 0.18f, 4.35f, DockZ0 + 0.5f), V(DockX1 - 0.18f, 4.35f, DockZ1 - 0.5f));
            Poster(m, "poster_tension", V(DockX0 + 0.17f, 1.7f, -14.2f), Vector3.right);
            Poster(m, "poster_esconderse", V(DockX1 - 0.17f, 1.7f, 1.2f), Vector3.left);

            m.Build("Muelle_Detalles_Norte", dockStatic, labMeshes);

            var dm = new PropMesh();
            H.Floor(dm, M.DecalSmear, V(56.4f, 0f, 8.0f), 15f, 1.1f, 3.6f);
            BuildNoShadow(dm, "Muelle_Detalles_Manchas", dockStatic);
        }

        /// <summary>Estantería de palés: puntales amarillos, largueros naranjas, tres niveles con mercancía. Opaca: tapa la vista como una pared.</summary>
        private static void PalletRack(PropMesh m, float x, float z0, float z1, System.Random random)
        {
            const float depth = 1.1f, top = 4.4f;
            float[] levels = { 0.12f, 1.55f, 2.95f };
            m.At(Vector3.zero);
            int bays = Mathf.RoundToInt((z1 - z0) / 2.7f);
            float bay = (z1 - z0) / bays;
            for (int i = 0; i <= bays; i++)
                foreach (float s in new[] { -0.5f, 0.5f })
                    m.Box(M.MetalYellow, V(x + s * (depth - 0.08f), top * 0.5f, z0 + i * bay), V(0.08f, top, 0.08f), 0.008f);
            foreach (float y in levels)
                foreach (float s in new[] { -0.5f, 0.5f })
                    m.Box(M.MetalRed, V(x + s * (depth - 0.08f), y + 0.06f, (z0 + z1) * 0.5f), V(0.06f, 0.12f, z1 - z0), 0.006f);
            for (int i = 0; i < bays; i++)
            {
                float zc = z0 + (i + 0.5f) * bay;
                foreach (float y in levels)
                {
                    if (random.NextDouble() < 0.18) continue; // huecos: se ve a través, a veces
                    Pallet(m, V(x, y + 0.12f, zc));
                    int kind = random.Next(3);
                    float h = 0.7f + (float)random.NextDouble() * 0.45f;
                    if (kind == 0) m.Box(M.Cardboard, V(x, y + 0.27f + h * 0.5f, zc), V(depth - 0.2f, h, bay - 0.5f), 0.02f);
                    else if (kind == 1)
                        for (int k = 0; k < 2; k++) m.Box(M.Cardboard, V(x, y + 0.27f + h * 0.35f, zc + (k - 0.5f) * (bay - 0.7f) * 0.5f), V(depth - 0.25f, h * 0.7f, (bay - 0.8f) * 0.48f), 0.02f);
                    else
                        for (int k = 0; k < 3; k++) m.Cylinder(M.MetalGrey, V(x, y + 0.27f, zc + (k - 1f) * 0.62f), V(x, y + 0.27f + h, zc + (k - 1f) * 0.62f), 0.27f, 16, 0.02f);
                }
            }
            m.Collider(V(x, top * 0.5f, (z0 + z1) * 0.5f), V(depth, top, z1 - z0));
            FloorStripe(m, x - depth * 0.5f - 0.25f, (z0 + z1) * 0.5f, 0.1f, z1 - z0);
            FloorStripe(m, x + depth * 0.5f + 0.25f, (z0 + z1) * 0.5f, 0.1f, z1 - z0);
        }

        /// <summary>Palé de madera visto como tablas (cartón pintado de madera). Centro en el suelo del palé.</summary>
        private static void Pallet(PropMesh m, Vector3 at)
        {
            for (int i = 0; i < 5; i++) m.Box(M.Cardboard, at + V(-0.42f + i * 0.21f, 0.11f, 0f), V(0.14f, 0.025f, 1.15f), 0.004f);
            foreach (float z in new[] { -0.5f, 0f, 0.5f }) m.Box(M.MetalBare, at + V(0f, 0.05f, z), V(1.0f, 0.09f, 0.1f), 0.004f);
        }

        private static void Forklift(PropMesh m, Vector3 at, float yaw)
        {
            m.At(at, yaw);
            m.Solid(M.MetalYellow, V(0f, 0.55f, 0f), V(1.15f, 0.8f, 1.9f), 0.06f);
            m.Box(M.MetalDark, V(0f, 0.55f, -1.05f), V(1.1f, 0.75f, 0.3f), 0.05f); // contrapeso
            foreach (float x in new[] { -0.52f, 0.52f })
            {
                m.Box(M.MetalDark, V(x, 1.5f, 0.35f), V(0.06f, 1.9f, 0.06f), 0.01f);
                m.Box(M.MetalDark, V(x, 1.5f, -0.75f), V(0.06f, 1.9f, 0.06f), 0.01f);
                foreach (float z in new[] { -0.6f, 0.6f }) m.Cylinder(M.Rubber, V(x * 1.08f, 0.28f, z), V(x * 1.08f + Mathf.Sign(x) * 0.2f, 0.28f, z), 0.28f, 18, 0.02f);
            }
            m.Box(M.MetalDark, V(0f, 2.45f, -0.2f), V(1.14f, 0.05f, 1.2f), 0.01f);
            foreach (float x in new[] { -0.36f, 0.36f })
            {
                m.Box(M.MetalDark, V(x, 1.2f, 1.08f), V(0.1f, 2.3f, 0.08f), 0.01f);
                m.Box(M.MetalBare, V(x, 0.07f, 1.65f), V(0.12f, 0.05f, 1.1f), 0.006f);
            }
            m.Box(M.Rubber, V(0f, 1.0f, -0.25f), V(0.5f, 0.12f, 0.5f), 0.04f);
            m.Cylinder(M.MetalDark, V(0f, 1.35f, 0.25f), V(0f, 1.6f, 0.05f), 0.16f, 16);
        }

        /// <summary>Cable de la lámpara colgada hasta el techo de la nave.</summary>
        private static void HangingCable(float x, float z)
        {
            var m = new PropMesh();
            m.Cylinder(M.MetalDark, V(x, DockHeight, z), V(x, DockHeight - 1.55f, z), 0.012f, 6);
            m.Build("Cable_Lampara", dockStatic != null ? dockStatic : labStatic, labMeshes);
        }

        /// <summary>Claraboya: hueco luminoso en el techo y un foco frío que cae hasta el suelo.</summary>
        private static void Skylight(float x, float z)
        {
            var m = new PropMesh();
            m.Box(M.MetalDark, V(x, DockHeight - 0.02f, z), V(3.2f, 0.06f, 3.2f), 0.01f);
            var frame = m.Build("Claraboya", dockStatic != null ? dockStatic : labStatic, labMeshes);
            var glass = new PropMesh();
            glass.Box(M.GlowMoon, V(x, DockHeight - 0.06f, z), V(2.9f, 0.02f, 2.9f), 0f);
            var pane = glass.Build("Cristal", frame.transform, labMeshes, isStatic: false).GetComponent<Renderer>();
            pane.shadowCastingMode = ShadowCastingMode.Off;
            var light = new GameObject("Luna").AddComponent<Light>();
            light.transform.SetParent(frame.transform, false);
            light.transform.position = V(x, DockHeight - 0.2f, z);
            light.transform.rotation = Quaternion.LookRotation(Vector3.down + new Vector3(0.12f, 0f, 0.08f), Vector3.forward);
            light.type = LightType.Spot;
            light.spotAngle = 76f;
            light.innerSpotAngle = 28f;
            light.range = 18f;
            light.intensity = 68f; // a casi 7 m del suelo: luz de luna fría para distinguir siluetas, paredes y salidas sin iluminar toda la nave
            light.color = new Color(0.58f, 0.72f, 1f);
            light.shadows = LightShadows.None;
        }
    }
}
