using SomethingWaits.World;
using UnityEngine;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;
using W = SomethingWaits.DebugTools.Editor.WardProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Lo que hay dentro de cada edificio del bosque y en los claros: muebles, escondites, manchas y luces.</summary>
    public static partial class PrototypeAssetBuilder
    {
        private static readonly Color WarmLamp = new(1f, 0.80f, 0.54f), ColdLamp = new(0.82f, 0.93f, 1f);

        private static void BuildForestRooms(MonoBehaviour power)
        {
            BuildForestGate();
            BuildForestStation(power);
            BuildForestMess(power);
            BuildForestCabins(power);
            BuildWestCabins(power);
            BuildForestNorth(power);
            BuildForestEast(power);
            BuildForestBunker(power);
            BuildForestOutdoors();
        }

        private static void Shade(PropMesh d, string name) => BuildNoShadow(d, name, labStatic);

        // ---------------- Llegada ----------------

        private static void BuildForestGate()
        {
            var m = new PropMesh();
            P.Desk(m.At(V(4.5f, 0f, -35.05f), 180f), 1.7f);
            P.Papers(m.At(V(4.90f, 0f, -35.34f)), 0.765f, 31, 0.14f);
            P.Chair(m.At(V(4.6f, 0f, -35.9f), 170f));
            P.Shelf(m.At(V(4.3f, 0f, -37.2f), 180f), 1.6f, 33);
            P.Extinguisher(m.At(V(2.85f, 0f, -37.1f), -90f));
            m.At(Vector3.zero);
            exitTruckRoot = Truck(m.At(ExitTruckAt, ExitTruckYaw), "verde", includeHood: false); // el capó lo mueve la misión sorpresa
            m.At(Vector3.zero);
            m.Build("Llegada", labStatic, labMeshes);
            // La única luz de la garita, de pilas: se entra viendo algo.
            CeilingLamp("Luz_Garita", V(4.5f, WallHeight, -36f), 0f, null, WarmLamp, 3.4f, shadows: true, flicker: 0.2f, range: 6f);
        }

        // ---------------- Estación ----------------

        private static void BuildForestStation(MonoBehaviour power)
        {
            // Vestíbulo.
            var m = new PropMesh();
            P.Desk(m.At(V(-1.7f, 0f, -0.9f)), 2.4f);
            P.Monitor(m.At(V(-2.2f, 0f, -0.7f), 180f), 0.765f, "screen_log");
            P.Papers(m.At(V(-1.2f, 0f, -0.8f)), 0.765f, 41);
            P.Chair(m.At(V(-1.6f, 0f, 0.1f), 190f));
            P.Papers(m.At(V(1.0f, 0f, -3.4f)), 0f, 42, 0.9f);
            m.At(V(2.6f, 0f, -5.2f), 180f);
            m.Solid(M.WoodWorn, V(0f, 0.45f, 0f), V(1.8f, 0.06f, 0.42f), 0.01f);
            foreach (float x in new[] { -0.75f, 0.75f }) m.Solid(M.MetalDark, V(x, 0.21f, 0f), V(0.05f, 0.42f, 0.36f), 0.006f);
            P.Extinguisher(m.At(V(-3.85f, 0f, -4.8f), -90f));
            m.At(Vector3.zero);
            Sign(m, "laboratorio", V(-3.83f, 2.5f, -2.5f), Vector3.right);
            Sign(m, "control", V(3.83f, 2.5f, -2.5f), Vector3.left);
            Poster(m, "poster_sendero", V(1.7f, 1.65f, 0.84f), Vector3.back);
            m.Build("Estacion_Vestibulo", labStatic, labMeshes);

            // Laboratorio: muestras de resina y corteza.
            m = new PropMesh();
            P.Bench(m.At(V(-9.2f, 0f, -5.4f), 180f), 3.2f, sink: true);
            P.Microscope(m.At(V(-9.9f, 0f, -5.35f), 180f), 0.925f);
            P.Glassware(m.At(V(-8.6f, 0f, -5.35f), 180f), 0.925f, 43);
            P.Bench(m.At(V(-7.6f, 0f, -2.2f)), 2.6f);
            P.TubeRack(m.At(V(-8.3f, 0f, -2.2f)), 0.925f);
            P.Papers(m.At(V(-7.0f, 0f, -2.2f)), 0.925f, 44);
            P.Stool(m.At(V(-7.6f, 0f, -3.2f)));
            P.Stool(m.At(V(-9.0f, 0f, -4.3f)));
            P.FumeHood(m.At(V(-11.4f, 0f, 0.35f)));
            P.SpecimenTank(m.At(V(-12.1f, 0f, -5.1f)), broken: true);
            P.Shelf(m.At(V(-5.6f, 0f, -5.4f), 180f), 1.8f, 45);
            m.At(Vector3.zero);
            m.Build("Estacion_Laboratorio", labStatic, labMeshes);

            // Control: consolas y el panel de los fusibles (aparte, es interactivo).
            m = new PropMesh();
            P.Desk(m.At(V(7.4f, 0f, -5.35f)), 3.0f);
            P.Monitor(m.At(V(6.6f, 0f, -5.15f), 180f), 0.765f, "screen_wave");
            P.Monitor(m.At(V(7.6f, 0f, -5.15f), 180f), 0.765f, "screen_log");
            P.Chair(m.At(V(7.2f, 0f, -4.4f), 20f));
            P.Rack(m.At(V(12.4f, 0f, -5.0f), 90f), 46);
            P.Rack(m.At(V(12.4f, 0f, -4.2f), 90f), 47);
            m.At(Vector3.zero);
            m.Build("Estacion_Control", labStatic, labMeshes);

            // Enfermería, Archivo y Dirección.
            m = new PropMesh();
            P.Gurney(m.At(V(-11.9f, 0f, 5.0f), 0f));
            H.Sheeted(m.At(V(-11.9f, 0f, 5.0f), 0f), 0.85f);
            H.IvStand(m.At(V(-10.8f, 0f, 5.6f), 40f));
            H.Screen(m.At(V(-10.2f, 0f, 7.6f), 80f), 48);
            H.InstrumentTray(m.At(V(-6.4f, 0f, 9.2f), 180f), 49);
            P.Bench(m.At(V(-9.0f, 0f, 9.4f)), 2.2f, sink: true);
            P.Shelf(m.At(V(-3.2f, 0f, 9.4f)), 1.2f, 50);
            W.FilingCabinet(m.At(V(-3.5f, 0f, 5.4f), -90f), 51);
            W.FilingCabinet(m.At(V(-3.5f, 0f, 6.0f), -90f), 52);
            W.ToppledCabinet(m.At(V(1.6f, 0f, 5.4f), 25f), 53);
            P.Desk(m.At(V(2.4f, 0f, 8.2f), 90f), 1.8f);
            P.Papers(m.At(V(2.3f, 0f, 8.0f)), 0.765f, 54);
            P.Papers(m.At(V(0.0f, 0f, 6.8f)), 0f, 55, 1.1f);
            P.Desk(m.At(V(10.6f, 0f, 6.2f), 90f), 2.4f);
            P.Monitor(m.At(V(10.7f, 0f, 5.6f), -90f), 0.765f, "screen_log");
            P.Papers(m.At(V(10.5f, 0f, 6.8f)), 0.765f, 56);
            H.Seated(m.At(V(11.8f, 0f, 6.3f), 90f), M.SuitDark);
            W.FilingCabinet(m.At(V(4.5f, 0f, 8.4f), -90f), 57);
            m.At(Vector3.zero);
            m.Build("Estacion_Norte", labStatic, labMeshes);

            m = new PropMesh();
            P.Locker(m.At(V(-4.6f, 0f, 1.45f), 180f), 3);
            P.CableTray(m, V(-12.8f, 2.95f, 1.5f), V(12.8f, 2.95f, 1.5f));
            P.Duct(m, V(-12.8f, 2.92f, 2.9f), V(12.8f, 2.92f, 2.9f));
            Sign(m, "enfermeria", V(-8.5f, 2.42f, 3.23f), Vector3.back);
            Sign(m, "archivo", V(0f, 2.42f, 3.23f), Vector3.back);
            Sign(m, "direccion", V(8.5f, 2.42f, 3.23f), Vector3.back);
            m.At(Vector3.zero);
            m.Build("Estacion_Pasillo", labStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalSmear, V(4.6f, 0f, 2.2f), 88f, 1.2f, 4.2f);
            H.Wall(d, M.DecalHands, V(6.0f, 1.2f, 1.16f), Vector3.forward, 1.2f, 1.1f);
            H.Floor(d, M.DecalPool, V(11.6f, 0f, 6.4f), 30f, 1.8f, 1.6f);
            H.Wall(d, M.DecalSplat, V(12.84f, 1.6f, 5.2f), Vector3.left, 1.5f, 1.5f);
            H.Floor(d, M.DecalSplat, V(-11.4f, 0f, -4.4f), 10f, 1.6f, 1.5f);
            H.Wall(d, M.DecalClaws, V(-3.84f, 1.5f, -4.2f), Vector3.right, 1.6f, 1.4f);
            d.At(Vector3.zero);
            Poster(d, "poster_rastro", V(12.84f, 1.65f, 0.2f), Vector3.left);
            Drawing(d, "dibujo_amigo", V(-12.84f, 1.5f, 5.6f), Vector3.right, 5f);
            Shade(d, "Estacion_Manchas");

            Hide("Bosque_Laboratorio", HidingKind.Locker, V(-4.65f, 0f, 0.0f), 90f);
            Hide("Bosque_Control", HidingKind.Locker, V(12.35f, 0f, 0.1f), 90f);
            Hide("Bosque_Enfermeria", HidingKind.Bed, V(-5.4f, 0f, 4.4f), 180f);
            Hide("Bosque_Archivo", HidingKind.Locker, V(3.35f, 0f, 4.4f), 90f);

            CeilingLamp("Luz_Vestibulo", V(0f, WallHeight, -3f), 0f, power, ColdLamp, 6f, shadows: true);
            CeilingLamp("Luz_Laboratorio_1", V(-10.4f, WallHeight, -2.6f), 90f, power, ColdLamp, 6.4f, shadows: true);
            CeilingLamp("Luz_Laboratorio_2", V(-6.4f, WallHeight, -2.6f), 90f, power, ColdLamp, 5.4f, shadows: false, flicker: 0.45f);
            CeilingLamp("Luz_Control", V(8.4f, WallHeight, -2.4f), 90f, power, ColdLamp, 6.4f, shadows: true);
            for (int i = 0; i < 3; i++) CeilingLamp($"Luz_Pasillo_{i + 1}", V(-8.4f + i * 8.4f, WallHeight, 2.2f), 0f, power, ColdLamp, 5f, shadows: i == 1, flicker: i == 2 ? 0.4f : 0f);
            CeilingLamp("Luz_Enfermeria", V(-8.4f, WallHeight, 6.6f), 0f, power, ColdLamp, 6f, shadows: true);
            CeilingLamp("Luz_Archivo", V(0f, WallHeight, 6.6f), 0f, power, WarmLamp, 5.4f, shadows: false);
            CeilingLamp("Luz_Direccion", V(8.4f, WallHeight, 6.6f), 0f, power, WarmLamp, 6f, shadows: true);
            EmergencyLight("Emergencia_Vestibulo", V(3.82f, 2.4f, -4.9f), Vector3.left, power);
            EmergencyLight("Emergencia_Pasillo_O", V(-10.6f, 2.4f, 3.22f), Vector3.back, power);
            EmergencyLight("Emergencia_Pasillo_E", V(10.6f, 2.4f, 3.22f), Vector3.back, power);
            EmergencyLight("Emergencia_Control", V(4.18f, 2.4f, -0.4f), Vector3.right, power);
        }

        // ---------------- Comedor ----------------

        private static void BuildForestMess(MonoBehaviour power)
        {
            var m = new PropMesh();
            foreach (var (x, z, yaw, over) in new[] { (-28.6f, -13.6f, 4f, false), (-25.4f, -13.4f, -3f, false), (-28.4f, -8.0f, -2f, false), (-25.0f, -7.4f, 38f, true) })
            {
                m.At(V(x, over ? 0.42f : 0f, z), yaw);
                if (over) m.Matrix = Matrix4x4.TRS(V(x, 0.40f, z), Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(94f, 0f, 0f), Vector3.one);
                PicnicTable(m);
                m.At(V(x, 0f, z), yaw);
                if (!over) P.Papers(m, 0.775f, (int)(x * 3f), 0.3f);
            }
            // Vigas vistas y mural del fondo, como en los comedores de los campamentos de verdad.
            m.At(Vector3.zero);
            for (int i = 0; i < 4; i++) m.Box(M.Logs, V(-29.9f + i * 2.3f, 3.08f, -10.5f), V(0.22f, 0.22f, 10.6f), 0.02f);
            W.Framed(m.At(V(-26.4f, 0f, -5.16f)), M.Image("pizarra_terapia"), M.WoodWorn, 2.0f, 1.0f, 1.7f);
            W.Gramophone(m.At(V(-22.7f, 0f, -15.4f), 215f));
            // Cocina.
            P.Bench(m.At(V(-34.4f, 0f, -15.4f), 180f), 2.4f, sink: true);
            foreach (float x in new[] { -32.6f, -31.85f }) // dos fogones
            {
                m.At(V(x, 0f, -15.4f), 180f);
                m.Solid(M.MetalWhite, V(0f, 0.45f, 0f), V(0.7f, 0.9f, 0.6f), 0.03f);
                m.Box(M.MetalDark, V(0f, 0.91f, 0f), V(0.68f, 0.02f, 0.58f), 0.004f);
                m.Box(M.Visor, V(0f, 0.42f, -0.305f), V(0.5f, 0.36f, 0.01f), 0.004f);
                foreach (float a in new[] { -0.17f, 0.17f }) foreach (float b in new[] { -0.14f, 0.14f }) m.Cylinder(M.Rubber, V(a, 0.92f, b), V(a, 0.935f, b), 0.09f, 16);
            }
            m.At(Vector3.zero);
            m.Box(M.MetalBare, V(-33.4f, 2.35f, -15.3f), V(3.2f, 0.5f, 0.9f), 0.04f); // campana
            m.Solid(M.MetalBare, V(-33.6f, 0.45f, -12.1f), V(1.7f, 0.9f, 0.8f), 0.02f); // mesa de trabajo
            P.Glassware(m.At(V(-33.2f, 0f, -12.1f)), 0.905f, 61);
            H.InstrumentTray(m.At(V(-32.0f, 0f, -9.7f), 0f), 62);
            m.At(Vector3.zero);
            Sign(m, "camara", V(-33.4f, 2.45f, -9.17f), Vector3.back);
            // Cámara fría: algo cuelga envuelto.
            m.At(Vector3.zero);
            m.Cylinder(M.MetalBare, V(-35.8f, 2.7f, -6.9f), V(-31.2f, 2.7f, -6.9f), 0.03f, 10);
            H.BodyBag(m.At(V(-32.2f, 0f, -5.8f), 90f), 0f);
            H.Cocoon(m.At(V(-34.6f, 0f, -6.6f)), 2.7f, 1.0f, 63);
            H.Cocoon(m.At(V(-32.4f, 0f, -7.2f)), 2.7f, 0.8f, 64);
            m.At(Vector3.zero);
            m.Build("Comedor_Muebles", labStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalSmear, V(-33.4f, 0f, -10.1f), 2f, 1.2f, 3.6f);
            H.Floor(d, M.DecalPool, V(-34.4f, 0f, -6.8f), 0f, 1.8f, 1.5f);
            H.Wall(d, M.DecalHands, V(-30.84f, 1.2f, -8.0f), Vector3.right, 1.2f, 1.1f);
            H.Floor(d, M.DecalSplat, V(-26.6f, 0f, -10.4f), 50f, 1.7f, 1.7f);
            d.At(Vector3.zero);
            Drawing(d, "dibujo_muchos", V(-30.84f, 1.5f, -15.0f), Vector3.right, -4f);
            Poster(d, "poster_sendero", V(-22.16f, 1.65f, -8.9f), Vector3.left);
            Shade(d, "Comedor_Manchas");

            Hide("Bosque_Comedor", HidingKind.Bin, V(-30.2f, 0f, -5.75f), 0f);
            Hide("Bosque_Cocina", HidingKind.Locker, V(-35.35f, 0f, -11.4f), -90f);
            CeilingLamp("Luz_Comedor_1", V(-28.4f, WallHeight - 0.02f, -13.2f), 0f, power, WarmLamp, 6f, shadows: true);
            CeilingLamp("Luz_Comedor_2", V(-25.2f, WallHeight - 0.02f, -8.0f), 0f, power, WarmLamp, 6f, shadows: false, flicker: 0.35f);
            CeilingLamp("Luz_Cocina", V(-33.6f, WallHeight, -12.6f), 0f, power, ColdLamp, 6f, shadows: true);
            CeilingLamp("Luz_CamaraFria", V(-33.6f, WallHeight, -7.4f), 0f, power, new Color(0.6f, 0.85f, 1f), 5f, shadows: true, flicker: 0.3f);
            EmergencyLight("Emergencia_Comedor", V(-30.82f, 2.4f, -6.6f), Vector3.right, power);
            EmergencyLight("Emergencia_Cocina", V(-35.82f, 2.4f, -14.6f), Vector3.right, power);
        }

        // ---------------- Cabañas ----------------

        private static void BuildForestCabins(MonoBehaviour power)
        {
            // Cabaña 1: dormitorio de los de campo; alguien contó los días en la pared.
            var m = new PropMesh();
            W.Bunk(m.At(V(-39.7f, 0f, 9.3f)), 71);
            P.Desk(m.At(V(-38.4f, 0f, 4.65f)), 1.4f);
            P.Papers(m.At(V(-38.5f, 0f, 4.85f)), 0.765f, 72);
            P.Chair(m.At(V(-37.35f, 0f, 5.95f), -70f)); // apartada: delante de la mesa hay que poder coger la muestra
            P.Crate(m.At(V(-35.7f, 0f, 9.0f), 12f), 0.6f);
            // Cabaña 2: abandonada con prisa.
            W.Bunk(m.At(V(-37.7f, 0f, 21.8f)), 73);
            P.Papers(m.At(V(-36.0f, 0f, 19.2f)), 0f, 74, 1.0f);
            P.Shelf(m.At(V(-34.4f, 0f, 21.6f)), 1.4f, 75);
            m.At(V(-35.2f, 0.24f, 18.6f), 65f);
            m.Matrix = Matrix4x4.TRS(V(-35.0f, 0.26f, 18.8f), Quaternion.Euler(90f, 40f, 0f), Vector3.one);
            P.Chair(m);
            // Cabaña 3: la que aún tiene una vela.
            W.Bunk(m.At(V(-24.7f, 0f, 22.3f)), 76);
            P.Desk(m.At(V(-21.2f, 0f, 21.85f), 180f), 1.5f);
            P.Papers(m.At(V(-21.5f, 0f, 21.65f)), 0.765f, 77);
            P.Chair(m.At(V(-21.2f, 0f, 21.0f), 180f));
            m.At(Vector3.zero);
            m.Cylinder(M.Paper, V(-20.75f, 0.765f, 21.9f), V(-20.75f, 0.86f, 21.9f), 0.025f, 12);
            m.Sphere(M.WindowGlow, V(-20.75f, 0.885f, 21.9f), 0.014f, 8);
            // Cabaña del guarda: baúl olvidado y mapas.
            W.Bunk(m.At(V(-39.6f, 0f, 35.8f)), 78);
            P.Desk(m.At(V(-35.0f, 0f, 35.35f), 180f), 1.6f);
            P.Papers(m.At(V(-35.0f, 0f, 35.2f)), 0.765f, 79);
            m.At(V(-40.3f, 0f, 32.6f), -90f);
            m.Solid(M.WoodWorn, V(0f, 0.24f, 0f), V(1.0f, 0.48f, 0.52f), 0.03f);
            foreach (float x in new[] { -0.4f, 0f, 0.4f }) m.Box(M.MetalRust, V(x, 0.24f, 0f), V(0.05f, 0.49f, 0.535f), 0.006f);
            m.At(Vector3.zero);
            m.Build("Cabanas_Muebles", labStatic, labMeshes);

            var d = new PropMesh();
            H.Wall(d, M.DecalTally, V(-40.84f, 1.5f, 7.6f), Vector3.right, 1.6f, 1.3f);
            H.Wall(d, M.DecalNoSleep, V(-36.0f, 1.75f, 21.84f), Vector3.back, 1.9f, 1.1f);
            H.Wall(d, M.DecalClaws, V(-33.16f, 1.4f, 17.8f), Vector3.left, 1.3f, 1.3f);
            H.Floor(d, M.DecalSmear, V(-35.8f, 0f, 17.6f), 10f, 1.1f, 2.4f);
            d.At(Vector3.zero);
            Drawing(d, "dibujo_puerta", V(-25.84f, 1.5f, 21.2f), Vector3.right, 3f);
            Drawing(d, "dibujo_amigo", V(-38.0f, 1.5f, 9.34f), Vector3.back, -5f);
            Shade(d, "Cabanas_Manchas");

            Hide("Bosque_Cabana1", HidingKind.Bed, V(-39.8f, 0f, 4.8f), 180f);
            Hide("Bosque_Cabana2", HidingKind.Locker, V(-38.35f, 0f, 17.6f), -90f);
            Hide("Bosque_Cabana3", HidingKind.Bed, V(-25.3f, 0f, 18.6f), -90f);
            Hide("Bosque_Guarda", HidingKind.Bed, V(-35.6f, 0f, 30.75f), 180f);
            foreach (var (n, x, z) in new[] { ("1", -38f, 6.8f), ("2", -36f, 19.2f), ("3", -23f, 19.8f), ("Guarda", -37.6f, 33f) })
                CeilingLamp("Luz_Cabana_" + n, V(x, WallHeight, z), 0f, power, WarmLamp, 4.6f, shadows: n is "2" or "Guarda", flicker: n == "2" ? 0.5f : 0f);
            var candle = PointLight(labStatic, V(-20.75f, 1.0f, 21.75f), new Color(1f, 0.58f, 0.24f), 2.6f, 5.5f);
            candle.name = "Vela";
            candle.shadows = LightShadows.Soft;
        }

        // ---------------- Lago y teleférico ----------------

        private static void BuildForestNorth(MonoBehaviour power)
        {
            var m = new PropMesh();
            Boat(m.At(V(-3.2f, 0.08f, 22.4f), 4f), flipped: false);
            m.At(V(-3.2f, 0f, 22.4f), 4f);
            m.Collider(V(0f, 0.3f, 0f), V(1.4f, 0.6f, 3.5f));
            foreach (float z in new[] { -0.9f, 1.0f }) m.Box(M.WoodWorn, V(0f, 0.04f, z), V(1.3f, 0.10f, 0.12f), 0.01f);
            P.Shelf(m.At(V(-7.8f, 0f, 20.0f), 180f), 1.8f, 81);
            P.Barrel(m.At(V(-8.4f, 0f, 24.8f)), M.MetalBlue);
            P.Crate(m.At(V(-7.6f, 0f, 24.7f), 8f), 0.7f);
            m.At(Vector3.zero);
            for (int i = 0; i < 4; i++) // remos y salvavidas en la pared
            {
                m.Cylinder(M.WoodWorn, V(-8.80f, 0.3f, 23.4f + i * 0.16f), V(-8.80f, 2.1f, 23.4f + i * 0.16f), 0.018f, 8);
                m.Box(M.WoodWorn, V(-8.80f, 2.3f, 23.4f + i * 0.16f), V(0.02f, 0.5f, 0.13f), 0.006f);
            }
            m.Lathe(M.MetalRed, V(-3.2f, 1.75f, 19.68f), Vector3.forward, new[] { new Vector2(0.22f, 0f), new Vector2(0.36f, 0f), new Vector2(0.38f, 0.05f), new Vector2(0.36f, 0.10f), new Vector2(0.22f, 0.10f), new Vector2(0.20f, 0.05f), new Vector2(0.22f, 0f) }, 24, smooth: true);
            m.Build("Embarcadero_Muebles", labStatic, labMeshes);

            // Estación del teleférico.
            m = new PropMesh();
            P.Locker(m.At(V(-16.5f, 0f, 32.2f), 90f), 3);
            P.Desk(m.At(V(-25.3f, 0f, 33.0f), 90f), 1.6f);
            P.Papers(m.At(V(-25.1f, 0f, 33.0f)), 0.765f, 82);
            m.At(V(-23.2f, 0f, 31.6f), 180f);
            m.Solid(M.WoodWorn, V(0f, 0.45f, 0f), V(1.8f, 0.06f, 0.42f), 0.01f);
            foreach (float x in new[] { -0.75f, 0.75f }) m.Solid(M.MetalDark, V(x, 0.21f, 0f), V(0.05f, 0.42f, 0.36f), 0.006f);
            m.At(Vector3.zero);
            // La boca por la que salían las cabinas, tapiada con tablones: hace años que no sube nada por aquí.
            for (int i = 0; i < 8; i++)
                m.Box(i % 3 == 1 ? M.BoardsDark : M.WoodWorn, V(-21f + (i % 2 == 0 ? 0.03f : -0.04f), 0.15f + i * 0.292f, 37.80f), V(2.25f, 0.27f, 0.045f), 0.006f, Quaternion.Euler(0f, 0f, (i * 37 % 5 - 2) * 0.7f));
            foreach (float x in new[] { -0.72f, 0.70f }) m.Box(M.WoodWorn, V(-21f + x, 1.2f, 37.755f), V(0.16f, 2.4f, 0.05f), 0.006f, Quaternion.Euler(0f, 0f, x * 3f));
            m.Solid(M.WoodWorn, V(-21f, 1.2f, 37.92f), V(1.96f, 2.4f, 0.08f), 0f);
            Poster(m, "poster_ruido", V(-22.8f, 1.65f, 37.84f), Vector3.back);
            m.At(Vector3.zero);
            m.Build("Teleferico_Muebles", labStatic, labMeshes);
            var d = new PropMesh();
            H.Floor(d, M.DecalSmear, V(-20.6f, 0f, 36.0f), 6f, 1.2f, 3.4f);
            H.Wall(d, M.DecalHands, V(-19.7f, 1.2f, 37.84f), Vector3.back, 1.0f, 1.0f);
            Shade(d, "Norte_Manchas");

            Hide("Bosque_Botes", HidingKind.Bin, V(-8.3f, 0f, 21.5f), -90f);
            Hide("Bosque_Teleferico", HidingKind.Locker, V(-16.65f, 0f, 36.9f), 90f);
            CeilingLamp("Luz_Botes", V(-5.6f, WallHeight, 22.4f), 0f, power, WarmLamp, 5f, shadows: true, flicker: 0.4f);
            CeilingLamp("Luz_Teleferico_1", V(-23f, WallHeight, 34.4f), 90f, power, ColdLamp, 6.5f, shadows: true);
            CeilingLamp("Luz_Teleferico_2", V(-19f, WallHeight, 34.4f), 90f, power, ColdLamp, 6.5f, shadows: false);
            EmergencyLight("Emergencia_Teleferico", V(-25.82f, 2.4f, 33.0f), Vector3.right, power);
            StatusLight("Estado_Teleferico_S", V(-19.6f, 1.5f, 30.82f), power);
            StatusLight("Estado_Teleferico_E", V(-15.82f, 1.5f, 35.7f), power, -90f);
        }

        // ---------------- Antena, garaje y calderas ----------------

        private static void BuildForestEast(MonoBehaviour power)
        {
            var m = new PropMesh();
            P.Desk(m.At(V(28.4f, 0f, -2.35f)), 3.0f);
            P.Monitor(m.At(V(27.6f, 0f, -2.15f), 180f), 0.765f, "screen_wave");
            P.Papers(m.At(V(29.2f, 0f, -2.15f)), 0.765f, 91);
            P.Chair(m.At(V(28.2f, 0f, -1.4f), -20f));
            P.Rack(m.At(V(31.4f, 0f, 2.6f), 90f), 92);
            P.Rack(m.At(V(31.4f, 0f, 1.8f), 90f), 93);
            H.Seated(m.At(V(24.5f, 0f, 2.4f), -90f), M.SuitDark);
            m.At(Vector3.zero);
            P.CableTray(m, V(24.3f, 2.95f, 1.6f), V(31.7f, 2.95f, 1.6f));
            m.Build("Transmision_Muebles", labStatic, labMeshes);

            m = new PropMesh();
            Truck(m.At(V(26.2f, 0f, -25.2f), -86f), "amarilla", hood: true);
            P.Shelf(m.At(V(23.2f, 0f, -28.4f), 180f), 2.0f, 94);
            P.Barrel(m.At(V(19.7f, 0f, -22.0f)), M.MetalRed);
            P.Barrel(m.At(V(20.3f, 0f, -21.7f)), M.MetalYellow);
            P.Bench(m.At(V(27.6f, 0f, -28.4f), 180f), 2.6f);
            P.Crate(m.At(V(29.2f, 0f, -18.2f), 20f), 0.8f);
            // Almacén del garaje.
            P.Shelf(m.At(V(19.6f, 0f, -18.6f), -90f), 1.8f, 95);
            P.Crate(m.At(V(23.0f, 0f, -17.7f), 5f), 0.7f);
            // Calderas.
            foreach (float z in new[] { -26.9f, -23.4f })
            {
                m.At(V(37.2f, 0f, z));
                m.Cylinder(M.MetalRust, V(-1.4f, 1.15f, 0f), V(1.35f, 1.15f, 0f), 0.95f, 28, 0.05f);
                m.Cylinder(M.MetalDark, V(-1.46f, 1.0f, 0f), V(-1.38f, 1.0f, 0f), 0.42f, 22);
                m.Box(M.GlowAmber, V(-1.47f, 0.95f, 0f), V(0.01f, 0.10f, 0.30f), 0f);
                foreach (float x in new[] { -0.9f, 0.9f }) m.Solid(M.MetalDark, V(x, 0.14f, 0f), V(0.25f, 0.28f, 1.3f), 0.02f);
                m.Pipe(M.MetalRust, 0.14f, V(0.8f, 2.05f, 0f), V(0.8f, 2.85f, 0f), V(-3.5f, 2.85f, 0f));
                m.Pipe(M.Copper, 0.035f, V(-1.1f, 1.9f, 0.4f), V(-1.1f, 2.6f, 0.4f), V(-4.5f, 2.6f, 0.4f));
                m.Collider(V(0f, 1.05f, 0f), V(2.9f, 2.1f, 1.8f));
            }
            P.Pump(m.At(V(32.0f, 0f, -28.0f), 180f));
            m.At(Vector3.zero);
            m.Box(M.Soil, V(37.6f, 0.30f, -18.7f), V(2.2f, 0.9f, 2.0f), 0.4f, Quaternion.Euler(0f, 12f, 0f)); // carbón
            m.Collider(V(37.6f, 0.35f, -18.7f), V(2.0f, 0.8f, 1.8f));
            Poster(m, "poster_tension", V(30.16f, 1.65f, -18.6f), Vector3.right);
            m.At(Vector3.zero);
            m.Build("Garaje_Muebles", labStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalSplat, V(26.0f, 0f, -22.8f), 70f, 2.0f, 1.8f);
            H.Floor(d, M.DecalSmear, V(33.0f, 0f, -20.0f), 60f, 1.3f, 4.0f);
            H.Wall(d, M.DecalHands, V(33.0f, 1.2f, -17.16f), Vector3.back, 1.1f, 1.0f);
            H.Wall(d, M.DecalInside, V(27.0f, 1.9f, 3.34f) + Vector3.left * 1.6f, Vector3.back, 1.9f, 0.6f);
            Shade(d, "Este_Manchas");

            Hide("Bosque_Garaje", HidingKind.Bin, V(29.3f, 0f, -24.6f), 90f);
            Hide("Bosque_Calderas", HidingKind.Locker, V(30.65f, 0f, -25.0f), -90f);
            Hide("Bosque_Transmision", HidingKind.Locker, V(24.65f, 0f, -2.3f), -90f);
            CeilingLamp("Luz_Transmision", V(28f, WallHeight, 0.2f), 0f, power, ColdLamp, 6f, shadows: true);
            CeilingLamp("Luz_Garaje_1", V(22.4f, WallHeight, -25f), 0f, power, ColdLamp, 6.4f, shadows: true);
            CeilingLamp("Luz_Garaje_2", V(27f, WallHeight, -21f), 0f, power, ColdLamp, 6.4f, shadows: false, flicker: 0.4f);
            CeilingLamp("Luz_AlmacenGaraje", V(21.3f, WallHeight, -19f), 0f, power, WarmLamp, 4.6f, shadows: false);
            CeilingLamp("Luz_Calderas", V(33.4f, WallHeight, -22.4f), 90f, power, WarmLamp, 6.4f, shadows: true);
            EmergencyLight("Emergencia_Garaje", V(26f, 2.5f, -28.82f), Vector3.forward, power);
            EmergencyLight("Emergencia_Calderas", V(32.6f, 2.5f, -17.18f), Vector3.back, power);
            EmergencyLight("Emergencia_Transmision", V(31.82f, 2.4f, -1.4f), Vector3.left, power);
        }

        // ---------------- Búnker ----------------

        private static void BuildForestBunker(MonoBehaviour power)
        {
            var m = new PropMesh();
            // Entrada con taquillas; almacén; dormitorio; y la sala del fondo, con las jaulas de observación.
            P.Locker(m.At(V(33.5f, 0f, 25.6f), -90f), 4);
            P.Gurney(m.At(V(39.2f, 0f, 26.4f), 4f));
            P.Shelf(m.At(V(27.4f, 0f, 24.6f), 180f), 1.8f, 101);
            P.Crate(m.At(V(31.9f, 0f, 25.0f), 14f), 0.9f);
            P.Crate(m.At(V(31.8f, 0f, 26.4f), 4f), 0.7f);
            W.Bunk(m.At(V(28.0f, 0f, 35.8f)), 102);
            W.Toilet(m.At(V(26.18f, 0f, 32.2f), -90f));
            P.Desk(m.At(V(31.4f, 0f, 35.35f), 180f), 1.5f);
            P.SpecimenTank(m.At(V(39.1f, 0f, 35.0f)), broken: false, hair: true);
            P.SpecimenTank(m.At(V(37.4f, 0f, 35.0f)), broken: true);
            W.RestraintChair(m.At(V(35.0f, 0f, 34.2f), 160f));
            H.InstrumentTray(m.At(V(36.0f, 0f, 33.2f), 40f), 103);
            H.Growth(m.At(V(39.84f, 0f, 32.6f), 90f), 1.0f, 104, eggs: false);
            m.At(Vector3.zero);
            P.CableTray(m, V(26.3f, 2.95f, 28.4f), V(39.7f, 2.95f, 28.4f));
            P.Duct(m, V(26.3f, 2.9f, 30.5f), V(39.7f, 2.9f, 30.5f));
            Poster(m, "poster_contencion", V(33.2f, 1.65f, 30.84f), Vector3.back);
            m.At(Vector3.zero);
            m.Build("Bunker_Muebles", labStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalSmear, V(34.0f, 0f, 29.4f), 86f, 1.4f, 4.6f);
            H.Wall(d, M.DecalClaws, V(39.84f, 1.5f, 29.4f), Vector3.left, 1.7f, 1.5f);
            H.Floor(d, M.DecalPool, V(35.0f, 0f, 33.6f), 20f, 2.0f, 1.8f);
            H.Wall(d, M.DecalTally, V(32.84f, 1.5f, 33.6f), Vector3.left, 1.8f, 1.5f);
            H.Wall(d, M.DecalInside, V(30.6f, 1.85f, 28.16f) + Vector3.right * 1.6f, Vector3.forward, 2.2f, 0.66f);
            Shade(d, "Bunker_Manchas");

            Hide("Bosque_Bunker_Pasillo", HidingKind.Locker, V(39.35f, 0f, 30.3f), 90f);
            Hide("Bosque_Bunker_Almacen", HidingKind.Bin, V(26.8f, 0f, 27.0f), -90f);
            CeilingLamp("Luz_Bunker_Pasillo_1", V(29f, WallHeight, 29.5f), 0f, power, ColdLamp, 5.4f, shadows: true);
            CeilingLamp("Luz_Bunker_Pasillo_2", V(36.4f, WallHeight, 29.5f), 0f, power, ColdLamp, 5.4f, shadows: false, flicker: 0.5f);
            CeilingLamp("Luz_Bunker_Entrada", V(36.4f, WallHeight, 26f), 0f, power, ColdLamp, 5f, shadows: false);
            CeilingLamp("Luz_Bunker_Almacen", V(29.5f, WallHeight, 26f), 0f, power, ColdLamp, 5f, shadows: false);
            CeilingLamp("Luz_Bunker_Dormitorio", V(29.5f, WallHeight, 33.5f), 0f, power, ColdLamp, 5f, shadows: true);
            CeilingLamp("Luz_Bunker_Sala", V(36.4f, WallHeight, 33.5f), 0f, power, new Color(0.7f, 1f, 0.82f), 5.4f, shadows: true, flicker: 0.3f);
            EmergencyLight("Emergencia_Bunker_1", V(26.18f, 2.4f, 28.7f), Vector3.right, power);
            EmergencyLight("Emergencia_Bunker_2", V(39.82f, 2.4f, 28.6f), Vector3.left, power);
        }

        // ---------------- Aire libre ----------------

        private static void BuildForestOutdoors()
        {
            var m = new PropMesh();
            // Los postes, en los cruces: el nombre de la tabla es el mismo que el del edificio y el del plano.
            SignPost(m, 3.6f, -21.4f, ("estacion", 0f), ("torre", 64f), ("garaje", 95f), ("salida", 180f));
            SignPost(m, -2.6f, -10.9f, ("comedor", -90f), ("cabanas", -70f), ("estacion", 25f));
            SignPost(m, -26.6f, 11.6f, ("cabanas", -40f), ("teleferico", 5f), ("comedor", 165f), ("estacion", 110f));
            SignPost(m, -1.2f, 14.4f, ("lago", -10f), ("teleferico", -80f), ("bunker", 80f));
            SignPost(m, 16.0f, 2.8f, ("antena", 65f), ("bunker", 40f), ("calderas", 160f), ("estacion", -90f));
            SignPost(m, 28.8f, 11.4f, ("antena", 170f), ("bunker", 30f), ("lago", -60f));
            SignPost(m, 32.6f, -14.4f, ("calderas", 160f), ("antena", 25f), ("estacion", -50f));
            SignPost(m, -28.0f, 27.0f, ("teleferico", 60f), ("cabanas", 180f));
            BuildWestOutdoors(m);

            // Acampada: tres tiendas alrededor de un fuego que sigue encendido sin nadie.
            var c = plan.camp;
            Campfire(m.At(V(c.cx, 0f, c.cz)), 111);
            Tent(m.At(V(c.cx - 3.2f, 0f, c.cz + 0.4f), 80f), torn: false);
            Tent(m.At(V(c.cx + 2.6f, 0f, c.cz - 2.4f), -50f), torn: true);
            Tent(m.At(V(c.cx + 1.6f, 0f, c.cz + 3.0f), 205f), torn: false);
            foreach (float a in new[] { 20f, 150f })
            {
                Vector3 p = V(c.cx, 0f, c.cz) + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 1.7f, s = Quaternion.Euler(0f, a + 90f, 0f) * Vector3.forward;
                m.At(Vector3.zero);
                m.Cylinder(M.Bark, p - s * 0.8f + Vector3.up * 0.18f, p + s * 0.8f + Vector3.up * 0.18f, 0.2f, 12);
                m.Collider(p + Vector3.up * 0.2f, V(0.9f, 0.4f, 0.9f));
            }
            // Corro del fuego entre las cabañas.
            Campfire(m.At(V(-30.8f, 0f, 14.6f)), 112);
            PicnicTable(m.At(V(-24.6f, 0f, 9.4f), 25f));
            PicnicTable(m.At(V(5.8f, 0f, 12.6f), -8f));
            WoodPile(m.At(V(-33.2f, 0f, 3.2f), 0f), 2.4f, 113);
            WoodPile(m.At(V(-28.4f, 0f, -4.35f)), 3.0f, 114);
            WoodPile(m.At(V(-31.6f, 0f, 33.4f), 90f), 2.0f, 115);
            Truck(m.At(V(12.4f, 0f, -22.6f), 118f), "blanca");
            // Depósitos de gas junto a la estación.
            foreach (float z in new[] { 5.2f, 7.0f })
            {
                m.At(V(15.2f, 0f, z));
                m.Cylinder(M.MetalWhite, V(-0.9f, 0.75f, 0f), V(0.9f, 0.75f, 0f), 0.5f, 22, 0.12f);
                foreach (float x in new[] { -0.6f, 0.6f }) m.Box(M.FloorConcrete, V(x, 0.15f, 0f), V(0.2f, 0.4f, 0.8f), 0.02f);
                m.Collider(V(0f, 0.7f, 0f), V(1.8f, 1.3f, 1.0f));
            }
            m.At(Vector3.zero);
            m.Build("Exterior", labStatic, labMeshes);

            BuildCampfire("Hoguera_Acampada", V(c.cx, 0f, c.cz), 1f);
            BuildCampfire("Hoguera_Cabanas", V(-30.8f, 0f, 14.6f), 0.72f);
            Hide("Bosque_Exterior_Garaje", HidingKind.Bin, V(17.7f, 0f, -20.2f), 90f);
            Hide("Bosque_Exterior_Comedor", HidingKind.Bin, V(-29.8f, 0f, -17.0f), 0f);
            Hide("Bosque_Exterior_Calderas", HidingKind.Bin, V(31.4f, 0f, -16.0f), 180f);

            LampPost("Farol_Puerta", -2.9f, -31.8f, 90f, on: true, flicker: 0.12f);
            LampPost("Farol_Carretera", 4.6f, -17.6f, -90f, on: false);
            LampPost("Farol_Estacion", -3.0f, -9.3f, 60f, on: true, flicker: 0.3f);
            LampPost("Farol_Comedor", -18.3f, -13.4f, -50f, on: true, flicker: 0.45f);
            LampPost("Farol_Cabanas", -30.4f, 9.2f, 45f, on: true, flicker: 0.2f);
            LampPost("Farol_Lago", -8.3f, 15.0f, 40f, on: false);
            LampPost("Farol_Antena", 24.4f, 10.4f, 110f, on: false);
            LampPost("Farol_Garaje", 17.6f, -27.6f, 20f, on: true, flicker: 0.35f);
            BuildWestLamps();
            LampPost("Farol_Norte", -27.6f, 29.6f, 90f, on: false);
        }
    }
}
