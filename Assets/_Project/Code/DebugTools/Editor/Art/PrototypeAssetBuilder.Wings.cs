using SomethingWaits.World;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Ampliación del laboratorio: H vestuarios y dormitorios (oeste), I bombas y archivo (este),
    /// J invernadero (noreste) y K criogenia (noroeste). Cada ala cierra un bucle con las zonas A–G,
    /// para que siempre haya dos salidas. También coloca los escondites de todo el mapa.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static void BuildWingShell()
        {
            var lab = M.WallLab;
            var con = M.WallConcrete;

            var m = new PropMesh();
            Wall(m, true, -24f, -20f, -6f, con, lab);
            Wall(m, false, -20f, -24f, -6f, con, lab);
            Wall(m, false, -6f, -14f, -6f, lab, con);
            Wall(m, true, -15f, -20f, -6f, lab, lab, new Opening(-9f, 1.2f));
            m.Build("Muros_Ala_Oeste", labStatic, labMeshes);

            m = new PropMesh();
            Wall(m, true, -14f, 16f, 30f, con, con, new Opening(25f, CrawlWidth, CrawlHeight)); // conducto del taller
            Wall(m, true, -1f, 16f, 30f, con, con, new Opening(26f, 1.2f));
            Wall(m, true, 10f, 16f, 30f, con, con, new Opening(22f, 1.4f));
            Wall(m, true, 24f, 16f, 30f, con, con, new Opening(VivGreenDoorX, 1.2f));
            wallTop = Upper;
            Wall(m, false, 30f, -14f, 24f, con, con, new Opening(DockPumpsDoorZ, 1.2f), new Opening(1.5f, 1.2f)); // muelle y escalera este
            wallTop = WallHeight;
            Wall(m, false, 16f, 10f, 14f, con, con);
            m.Build("Muros_Ala_Este", labStatic, labMeshes);

            m = new PropMesh();
            wallTop = Upper;
            Wall(m, false, -20f, 12f, 26f, con, con, new Opening(13f, 1.2f)); // escalera noroeste
            wallTop = WallHeight;
            Wall(m, true, 26f, -20f, -12f, con, con, new Opening(VivCryoDoorX, 1.2f));
            Wall(m, false, -12f, 12f, 14f, con, con);
            m.Build("Muros_Criogenia", labStatic, labMeshes);

            m = new PropMesh();
            Slab(m, -20f, -6f, -24f, -15f, M.FloorTile, M.Ceiling);
            // Dormitorios: hueco real en la losa de suelo para la escotilla y escalera al Sótano (-10,8…-8,8, z -13,8…-7,4).
            FloorWithHole(m, -20f, -6f, -15f, -6f, BaseDormStairX0, BaseDormStairX1, BaseDormStairZ0, BaseDormStairZ1, M.FloorTile, M.Ceiling);
            // Sala de bombas: hueco real en la losa de suelo para la escalera al Sótano (16,4…18,6, z -7,8…-1,4).
            FloorWithHole(m, 16f, 30f, -14f, -1f, BasePumpStairX0, BasePumpStairX1, BasePumpStairZ0, BasePumpStairZ1, M.FloorConcrete, M.WallConcrete);
            Slab(m, 16f, 30f, -1f, 10f, M.FloorTile, M.Ceiling);
            Slab(m, 16f, 30f, 10f, 24f, M.FloorConcrete, M.WallConcrete);
            Slab(m, -20f, -12f, 12f, 26f, M.FloorTile, M.WallConcrete);
            m.Build("Suelos_y_Techos_Alas", labStatic, labMeshes);
        }

        private static void FloorWithHole(PropMesh m, float x0, float x1, float z0, float z1, float hx0, float hx1, float hz0, float hz1, Material floor, Material ceiling)
        {
            void F(float a, float b, float c, float d)
            {
                if (b - a <= 0.05f || d - c <= 0.05f) return;
                m.Solid(floor, new Vector3((a + b) * 0.5f, -0.1f, (c + d) * 0.5f), new Vector3(b - a, 0.2f, d - c), 0f);
            }
            F(x0, x1, z0, hz0);
            F(x0, x1, hz1, z1);
            F(x0, hx0, hz0, hz1);
            F(hx1, x1, hz0, hz1);
            m.Solid(ceiling, new Vector3((x0 + x1) * 0.5f, WallHeight + 0.1f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.2f, z1 - z0), 0f);
        }

        /// <summary>Alas H–K. Devuelve las tres consolas de los sistemas que pide la misión.</summary>
        private static Object[] BuildWings(MonoBehaviour generator)
        {
            LabDoor("Puerta_A-H", V(-6f, 0f, -21.8f), 90f, 1.2f, 100f);
            LabDoor("Puerta_H1-H2", V(-9.6f, 0f, -15f), 0f, 1.2f, -100f);
            LabDoor("Puerta_H-C", V(-11.35f, 0f, -6f), 0f, 1.2f, 100f);
            LabDoor("Puerta_D-I", V(16f, 0f, -9.55f), -90f, 1.2f, 100f);
            LabDoor("Puerta_E-I", V(16f, 0f, 5.8f), -90f, 1.4f, 100f);
            LabDoor("Puerta_I1-I2", V(25.4f, 0f, -1f), 0f, 1.2f, -100f);
            WithLock(LabDoor("Puerta_I-J", V(21.3f, 0f, 10f), 0f, 1.4f, -100f, locked: true), screwdriverItem, consume: false);
            WithKey(LabDoor("Puerta_C-K", V(-17.5f, 0f, 12f), 0f, 1.2f, -100f, locked: true));
            SlidingDoor("Puerta_J-G", V(16f, 0f, 19f), -90f, 2.0f, 2.3f, generator, remote: false);
            SlidingDoor("Puerta_K-F", V(-12f, 0f, 19f), -90f, 2.0f, 2.3f, generator, remote: false);

            BuildZoneH(generator);
            BuildZoneI(generator);
            BuildZoneJ(generator);
            BuildZoneK(generator);
            return System.Array.Empty<Object>();
        }

        // ---------------- H: vestuarios y dormitorios ----------------

        private static void BuildZoneH(MonoBehaviour generator)
        {
            var m = new PropMesh();
            // Vestuarios: dos filas dobles de taquillas con bancos.
            foreach (float x in new[] { -10.4f, -15.2f })
            {
                P.Locker(m.At(V(x, 0f, -20.05f), 0f), 7);
                P.Locker(m.At(V(x, 0f, -19.53f), 180f), 7);
            }
            foreach (var (x, z) in new[] { (-10.4f, -22.0f), (-15.2f, -22.0f), (-10.4f, -17.6f) })
            {
                m.At(V(x, 0f, z));
                m.Solid(M.MetalBare, V(0f, 0.45f, 0f), V(1.9f, 0.05f, 0.42f), 0.01f);
                foreach (float s in new[] { -0.8f, 0.8f }) m.Box(M.MetalDark, V(s, 0.22f, 0f), V(0.05f, 0.44f, 0.36f), 0.006f);
            }
            P.Papers(m.At(V(-12.8f, 0f, -22.6f)), 0f, 201, 0.5f);
            // Duchas (esquina noroeste).
            m.At(Vector3.zero);
            foreach (float x in new[] { -19.2f, -17.6f, -16.0f })
            {
                m.Pipe(M.MetalBare, 0.018f, V(x, 0.9f, -15.22f), V(x, 2.25f, -15.22f), V(x, 2.25f, -15.6f));
                m.Cylinder(M.MetalBare, V(x, 2.25f, -15.6f), V(x, 2.18f, -15.6f), 0.07f, 16);
                m.Cylinder(M.MetalRed, V(x, 1.05f, -15.20f), V(x, 1.05f, -15.27f), 0.035f, 12);
            }
            m.Solid(M.MetalWhite, V(-15.1f, 1.0f, -16.0f), V(0.06f, 2.0f, 1.65f), 0.01f);
            m.Box(M.Grate, V(-17.4f, 0.004f, -16.3f), V(3.0f, 0.008f, 0.9f), 0f);
            // Dormitorios: los catres son escondites (los coloca BuildHidingSpots). Mesa común desplazada al oeste para despejar la escotilla al Sótano.
            P.Bench(m.At(V(-14.8f, 0f, -10.0f), 0f), 2.4f);
            P.Bench(m.At(V(-14.8f, 0f, -9.24f), 180f), 2.4f);
            P.Glassware(m.At(V(-14.4f, 0f, -9.3f), 180f), 0.925f, 6);
            P.Papers(m.At(V(-15.3f, 0f, -9.9f)), 0.925f, 207);
            foreach (var (x, z) in new[] { (-15.5f, -10.9f), (-14.2f, -11.0f), (-14.4f, -8.3f) }) P.Stool(m.At(V(x, 0f, z)));
            P.Locker(m.At(V(-19.55f, 0f, -10.6f), -90f), 4);
            P.Papers(m.At(V(-16.6f, 0f, -12.2f)), 0f, 208, 0.7f);
            // Filtración de aire: dos depósitos y conductos.
            m.At(Vector3.zero);
            foreach (float z in new[] { -13.6f, -8.2f })
            {
                m.Cylinder(M.MetalGrey, V(-6.75f, 0.1f, z), V(-6.75f, 2.2f, z), 0.46f, 30, 0.08f);
                m.Cylinder(M.MetalYellow, V(-6.75f, 1.1f, z), V(-6.75f, 1.2f, z), 0.475f, 30);
                m.Collider(V(-6.75f, 1.1f, z), V(0.92f, 2.2f, 0.92f));
                m.Pipe(M.MetalGrey, 0.12f, V(-6.75f, 2.2f, z), V(-6.75f, 3.2f, z));
            }
            P.Duct(m, V(-8.2f, 2.9f, -14.8f), V(-8.2f, 2.9f, -6.2f), 0.6f, 0.4f);
            P.Duct(m, V(-19.8f, 2.9f, -20.8f), V(-6.2f, 2.9f, -20.8f));
            P.CableTray(m, V(-12f, 2.95f, -23.8f), V(-12f, 2.95f, -15.2f));
            P.Vent(m, V(-16f, 3.185f, -10f), Vector3.down, 0.6f, 0.6f);
            Sign(m, "vestuarios", V(-5.83f, 2.55f, -22.4f), Vector3.right);
            Sign(m, "entrada", V(-6.17f, 2.55f, -22.4f), Vector3.left);
            Sign(m, "dormitorios", V(-9f, 2.62f, -15.17f), Vector3.back);
            Sign(m, "vestuarios", V(-9f, 2.62f, -14.83f), Vector3.forward);
            Sign(m, "laboratorio", V(-10.75f, 2.62f, -6.17f), Vector3.back);
            Sign(m, "dormitorios", V(-10.75f, 2.62f, -5.83f), Vector3.forward);
            Poster(m, "poster_esconderse", V(-6.16f, 1.65f, -19.4f), Vector3.left);
            Poster(m, "poster_ruido", V(-7.6f, 1.65f, -14.84f), Vector3.forward);
            Poster(m, "poster_rastro", V(-14.2f, 1.65f, -15.16f), Vector3.back);
            m.Build("Zona_H", labStatic, labMeshes);

            var warm = new Color(1f, 0.88f, 0.70f);
            var cold = new Color(0.80f, 0.94f, 1f);
            CeilingLamp("Luz_H_1", V(-9.6f, WallHeight, -22.2f), 0f, generator, cold, 6f, shadows: true);
            CeilingLamp("Luz_H_2", V(-16.4f, WallHeight, -22.2f), 0f, generator, cold, 6f, shadows: false, flicker: 0.45f);
            CeilingLamp("Luz_H_3", V(-12.4f, WallHeight, -17.2f), 0f, generator, cold, 6f, shadows: true);
            CeilingLamp("Luz_H_4", V(-13.4f, WallHeight, -9.8f), 0f, generator, warm, 6.5f, shadows: true);
            CeilingLamp("Luz_H_5", V(-17.2f, WallHeight, -12.2f), 90f, generator, warm, 5f, shadows: false, flicker: 0.3f);
            EmergencyLight("Emergencia_H_1", V(-6.18f, 2.5f, -17.2f), Vector3.left, generator);
            EmergencyLight("Emergencia_H_2", V(-19.82f, 2.5f, -8.2f), Vector3.right, generator);
            StatusLight("Estado_Filtracion", V(-6.9f, 1.6f, -14.82f), generator, 180f);
        }

        // ---------------- I: bombas y archivo ----------------

        private static void BuildZoneI(MonoBehaviour generator)
        {
            var m = new PropMesh();
            P.Pump(m.At(V(21.4f, 0f, -11.2f), 0f));
            P.Pump(m.At(V(25.6f, 0f, -11.2f), 0f));
            P.Pump(m.At(V(22.4f, 0f, -5.6f), 180f));
            m.At(Vector3.zero);
            m.Cylinder(M.MetalWhite, V(28.5f, 0.1f, -3.0f), V(28.5f, 2.7f, -3.0f), 1.05f, 44, 0.14f);
            m.Cylinder(M.MetalYellow, V(28.5f, 1.5f, -3.0f), V(28.5f, 1.62f, -3.0f), 1.07f, 44);
            m.Collider(V(28.5f, 1.4f, -3.0f), V(2.0f, 2.8f, 2.0f));
            m.Pipe(M.MetalGrey, 0.13f, V(22.0f, 2.85f, -11.2f), V(29.0f, 2.85f, -11.2f), V(29.0f, 2.85f, -3.0f));
            m.Pipe(M.Copper, 0.05f, V(16.3f, 2.7f, -12.8f), V(29.6f, 2.7f, -12.8f));
            m.Pipe(M.MetalRed, 0.07f, V(21.8f, 2.95f, -13.7f), V(21.8f, 2.95f, -1.3f));
            m.Box(M.Grate, V(20.6f, 0.004f, -5.4f), V(3.2f, 0.008f, 3.4f), 0f);
            P.ElectricalPanel(m.At(V(29.85f, 0f, -10.0f), 90f), 1.45f);
            P.Barrel(m.At(V(19.4f, 0f, -1.8f)), M.MetalTeal);
            P.Barrel(m.At(V(20.1f, 0f, -1.7f), 30f), M.MetalTeal);
            P.Crate(m.At(V(28.9f, 0f, -13.1f), 8f), 1.0f);
            m.At(Vector3.zero);
            FloorStripe(m, 27.9f, -8.0f, 0.16f, 2.6f);
            Sign(m, "bombas", V(15.83f, 2.55f, -8.95f), Vector3.left);
            Sign(m, "almacen", V(16.17f, 2.55f, -8.95f), Vector3.right);
            Sign(m, "archivo", V(26f, 2.62f, -1.17f), Vector3.back);
            Sign(m, "bombas", V(26f, 2.62f, -0.83f), Vector3.forward);
            Poster(m, "poster_tension", V(29.84f, 1.7f, -6.6f), Vector3.left);
            Poster(m, "poster_esconderse", V(19.4f, 1.65f, -1.16f), Vector3.back);

            // Archivo: pasillos estrechos entre estanterías y servidores.
            foreach (float x in new[] { 19.4f, 22.2f })
            {
                P.Shelf(m.At(V(x, 0f, 2.3f), 90f), 3.4f, 300 + (int)x);
                P.Shelf(m.At(V(x + 0.6f, 0f, 2.3f), -90f), 3.4f, 310 + (int)x);
            }
            for (int i = 0; i < 3; i++) P.Rack(m.At(V(19.0f + i * 0.74f, 0f, 9.4f - 0.02f), 0f), 320 + i);
            for (int i = 0; i < 4; i++) P.Rack(m.At(V(25.4f + i * 0.74f, 0f, 9.4f - 0.02f), 0f), 330 + i);
            P.Desk(m.At(V(27.2f, 0f, 2.0f), 90f), 2.4f);
            P.Monitor(m.At(V(27.1f, 0f, 1.4f), -90f), 0.765f, "screen_log");
            P.Chair(m.At(V(26.0f, 0f, 1.8f), 100f));
            P.Papers(m.At(V(24.6f, 0f, 4.8f)), 0f, 340, 0.9f);
            P.Papers(m.At(V(18.0f, 0f, 2.0f)), 0f, 341, 0.6f);
            m.At(Vector3.zero);
            P.CableTray(m, V(17.4f, 2.95f, 8.6f), V(29.8f, 2.95f, 8.6f));
            P.Duct(m, V(16.2f, 2.9f, 5.4f), V(29.8f, 2.9f, 5.4f), 0.6f, 0.4f);
            Sign(m, "archivo", V(15.83f, 2.55f, 6.5f), Vector3.left);
            Sign(m, "generador", V(16.17f, 2.55f, 6.5f), Vector3.right);
            Sign(m, "invernadero", V(22.0f, 2.62f, 9.83f), Vector3.back);
            m.Build("Zona_I", labStatic, labMeshes);

            var warm = new Color(1f, 0.84f, 0.62f);
            var cold = new Color(0.80f, 0.92f, 1f);
            CeilingLamp("Luz_I_1", V(19.0f, WallHeight, -8.6f), 90f, generator, warm, 7f, shadows: true);
            CeilingLamp("Luz_I_2", V(25.8f, WallHeight, -7.6f), 90f, generator, warm, 7f, shadows: true, flicker: 0.4f);
            CeilingLamp("Luz_I_3", V(21.2f, WallHeight, 0.4f), 0f, generator, cold, 5f, shadows: false);
            CeilingLamp("Luz_I_4", V(20.6f, WallHeight, 6.6f), 0f, generator, cold, 6.5f, shadows: true);
            CeilingLamp("Luz_I_5", V(26.4f, WallHeight, 6.4f), 0f, generator, cold, 6.5f, shadows: true);
            EmergencyLight("Emergencia_I_1", V(16.18f, 2.5f, -4.6f), Vector3.right, generator);
            EmergencyLight("Emergencia_I_2", V(29.82f, 2.5f, 7.4f), Vector3.left, generator);
            PointGlow("Brillo_Servidores_1", V(20.5f, 1.4f, 8.5f), new Color(0.3f, 1f, 0.5f), 0.9f, 3.2f);
            PointGlow("Brillo_Servidores_2", V(26.5f, 1.4f, 8.5f), new Color(0.3f, 1f, 0.5f), 0.9f, 3.2f);
            StatusLight("Estado_Bombas", V(29.82f, 1.6f, -8.9f), generator, 90f);
        }

        // ---------------- J: invernadero ----------------

        private static void BuildZoneJ(MonoBehaviour generator)
        {
            var m = new PropMesh();
            P.Planter(m.At(V(19.6f, 0f, 16.2f)), 4.4f, 401, dry: false);
            P.Planter(m.At(V(23.0f, 0f, 16.8f)), 5.0f, 402, dry: false);
            P.Planter(m.At(V(26.4f, 0f, 17.2f)), 5.0f, 403, dry: true);
            P.Planter(m.At(V(21.8f, 0f, 22.6f), 90f), 4.0f, 404, dry: false);
            P.Barrel(m.At(V(29.4f, 0f, 20.6f)), M.MetalTeal);
            P.Barrel(m.At(V(29.4f, 0f, 19.9f), 60f), M.MetalTeal);
            P.Shelf(m.At(V(29.6f, 0f, 16.2f), 90f), 3.0f, 410);
            P.Bench(m.At(V(18.2f, 0f, 10.55f), 180f), 2.6f, sink: true);
            P.Glassware(m.At(V(18.4f, 0f, 10.6f), 180f), 0.925f, 8);
            m.At(Vector3.zero);
            foreach (float x in new[] { 17.9f, 21.3f, 24.7f, 28.1f }) m.Pipe(M.Copper, 0.03f, V(x, 2.85f, 10.3f), V(x, 2.85f, 23.7f));
            m.Pipe(M.MetalGrey, 0.08f, V(16.3f, 3.0f, 13.2f), V(29.7f, 3.0f, 13.2f));
            FloorStripe(m, 16.5f, 20f, 0.4f, 2.0f);
            Sign(m, "extraccion", V(16.17f, 2.60f, 20f), Vector3.right);
            Sign(m, "invernadero", V(15.83f, 2.60f, 20f), Vector3.left);
            Sign(m, "archivo", V(22.0f, 2.62f, 10.17f), Vector3.forward);
            Poster(m, "poster_ruido", V(27.4f, 1.7f, 10.16f), Vector3.forward);
            m.Build("Zona_J", labStatic, labMeshes);

            // Las lámparas de cultivo tienen circuito propio: el invernadero nunca está del todo a oscuras.
            var violet = new Color(0.72f, 0.34f, 1f);
            PointGlow("Brillo_Cultivo_1", V(19.6f, 1.9f, 16.2f), violet, 3.2f, 5f);
            PointGlow("Brillo_Cultivo_2", V(23.0f, 1.9f, 16.8f), violet, 3.2f, 5f);
            PointGlow("Brillo_Cultivo_3", V(26.4f, 1.9f, 17.2f), violet, 1.6f, 4f);
            PointGlow("Brillo_Cultivo_4", V(21.8f, 1.9f, 22.6f), violet, 2.6f, 4.5f);
            var cold = new Color(0.84f, 0.93f, 1f);
            CeilingLamp("Luz_J_1", V(18.6f, WallHeight, 20.2f), 0f, generator, cold, 6f, shadows: true);
            CeilingLamp("Luz_J_2", V(26.6f, WallHeight, 12.4f), 90f, generator, cold, 5f, shadows: false, flicker: 0.5f);
            EmergencyLight("Emergencia_J", V(29.82f, 2.5f, 22.4f), Vector3.left, null);
            StatusLight("Estado_J-G", V(16.18f, 1.6f, 18.5f), generator, -90f);
            StatusLight("Estado_G-J", V(15.82f, 1.6f, 21.4f), generator, 90f);
        }

        // ---------------- K: criogenia ----------------

        private static void BuildZoneK(MonoBehaviour generator)
        {
            var m = new PropMesh();
            for (int i = 0; i < 4; i++) P.SpecimenTank(m.At(V(-18.95f, 0f, 14.4f + i * 2.3f), -22f), broken: i == 2, figure: false);
            P.Gurney(m.At(V(-15.4f, 0f, 17.4f), 92f));
            P.Gurney(m.At(V(-13.6f, 0f, 17.2f), 86f));
            P.Papers(m.At(V(-14.8f, 0f, 19.6f)), 0f, 501, 0.6f);
            P.Rack(m.At(V(-17.5f, 0f, 25.35f)), 510);
            P.Rack(m.At(V(-18.3f, 0f, 25.35f)), 511);
            P.Barrel(m.At(V(-19.3f, 0f, 24.0f)), M.MetalWhite);
            m.At(Vector3.zero);
            m.Pipe(M.MetalWhite, 0.07f, V(-19.5f, 2.8f, 12.3f), V(-19.5f, 2.8f, 25.7f));
            for (int i = 0; i < 4; i++) m.Pipe(M.MetalWhite, 0.04f, V(-18.95f, 2.3f, 14.4f + i * 2.3f), V(-18.95f, 2.8f, 14.4f + i * 2.3f), V(-19.5f, 2.8f, 14.4f + i * 2.3f));
            P.Duct(m, V(-13.2f, 2.9f, 12.2f), V(-13.2f, 2.9f, 25.8f), 0.6f, 0.4f);
            FloorStripe(m, -12.5f, 20f, 0.4f, 2.0f);
            Sign(m, "criogenia", V(-16.9f, 2.62f, 11.83f), Vector3.back);
            Sign(m, "laboratorio", V(-16.9f, 2.62f, 12.17f), Vector3.forward);
            Sign(m, "contencion", V(-12.17f, 2.60f, 20f), Vector3.left);
            Sign(m, "criogenia", V(-11.83f, 2.60f, 20f), Vector3.right);
            Poster(m, "poster_contencion", V(-14.6f, 1.7f, 12.16f), Vector3.forward);
            Poster(m, "poster_esconderse", V(-12.16f, 1.65f, 17.6f), Vector3.left);
            m.Build("Zona_K", labStatic, labMeshes);

            var ice = new Color(0.62f, 0.86f, 1f);
            CeilingLamp("Luz_K_1", V(-15.4f, WallHeight, 15.2f), 90f, generator, ice, 5.5f, shadows: true);
            CeilingLamp("Luz_K_2", V(-15.4f, WallHeight, 21.8f), 90f, generator, ice, 6f, shadows: true, flicker: 0.3f);
            BuildCapsules();
            EmergencyLight("Emergencia_K", V(-12.18f, 2.5f, 23.0f), Vector3.left, generator);
            StatusLight("Estado_Criogenia", V(-14.9f, 1.6f, 25.82f), generator);
            StatusLight("Estado_K-F", V(-12.18f, 1.6f, 21.5f), generator, 90f);
        }

        // ---------------- Escondites ----------------

        private static void BuildHidingSpots()
        {
            // A–G
            Hide("Taquilla_Seguridad", HidingKind.Locker, V(-5.5f, 0f, -18.0f), -90f);
            Hide("Taquilla_Pasillo", HidingKind.Locker, V(1.5f, 0f, 2.3f), 90f);
            Hide("Taquilla_Laboratorio", HidingKind.Locker, V(-5.05f, 0f, 11.5f), 0f);
            Hide("Contenedor_Almacen", HidingKind.Bin, V(6.5f, 0f, -13.4f), 180f);
            Hide("Taquilla_Generador", HidingKind.Locker, V(2.95f, 0f, -1.5f), 180f);
            Hide("Taquilla_Contencion", HidingKind.Locker, V(3.2f, 0f, 14.5f), 180f);
            Hide("Contenedor_Extraccion", HidingKind.Bin, V(11.9f, 0f, 14.6f), 180f);
            // H
            Hide("Taquilla_Vestuario_1", HidingKind.Locker, V(-7.6f, 0f, -15.5f), 0f);
            Hide("Taquilla_Vestuario_2", HidingKind.Locker, V(-19.5f, 0f, -21.6f), -90f);
            Hide("Catre_1", HidingKind.Bed, V(-18.4f, 0f, -14.35f), 180f);
            Hide("Catre_2", HidingKind.Bed, V(-15.7f, 0f, -14.35f), 180f);
            Hide("Catre_3", HidingKind.Bed, V(-13.0f, 0f, -14.35f), 180f);
            Hide("Catre_4", HidingKind.Bed, V(-18.4f, 0f, -6.65f), 0f);
            Hide("Catre_5", HidingKind.Bed, V(-15.7f, 0f, -6.65f), 0f);
            // I
            Hide("Contenedor_Bombas", HidingKind.Bin, V(18.2f, 0f, -13.4f), 180f);
            Hide("Taquilla_Bombas", HidingKind.Locker, V(24.2f, 0f, -1.5f), 0f);
            Hide("Taquilla_Archivo", HidingKind.Locker, V(29.5f, 0f, 5.6f), 90f);
            Hide("Contenedor_Archivo", HidingKind.Bin, V(17.2f, 0f, -0.35f), 180f);
            // J
            Hide("Taquilla_Invernadero", HidingKind.Locker, V(28.2f, 0f, 23.5f), 0f);
            Hide("Contenedor_Invernadero", HidingKind.Bin, V(29.4f, 0f, 12.6f), 90f);
            // K
            Hide("Taquilla_Criogenia", HidingKind.Locker, V(-12.5f, 0f, 14.6f), 90f);
            Hide("Catre_Criogenia", HidingKind.Bed, V(-15.6f, 0f, 25.35f), 0f);
        }

        /// <summary>Escondite interactivo. Con yaw 0 se apoya en una pared al norte y se abre hacia el sur.</summary>
        private static void Hide(string name, HidingKind kind, Vector3 position, float yaw)
        {
            var root = Interactive("Escondite_" + name, position, yaw, out var audio);
            var m = new PropMesh();
            bool wood = name.StartsWith("Bosque_Torre") || (name.StartsWith("Bosque_Cabana") && name[^1] >= '4'); // los de la torre y la colonia del oeste, de tablas
            if (kind == HidingKind.Locker) P.HideLocker(m, wood);
            else if (kind == HidingKind.Bin) P.HideBin(m, wood);
            else P.Cot(m, name[name.Length - 1] * 3);
            m.Fill(root, labMeshes);
            Transform lid = null;
            if (kind != HidingKind.Bed)
            {
                lid = new GameObject("Puerta").transform;
                lid.SetParent(root.transform, false);
                lid.localPosition = kind == HidingKind.Locker ? V(-0.40f, 0f, -0.338f) : V(0f, 0.97f, 0.42f);
                lid.localRotation = kind == HidingKind.Locker ? Quaternion.identity : Quaternion.Euler(12f, 0f, 0f);
                var leaf = new PropMesh();
                if (kind == HidingKind.Locker) P.HideLockerDoor(leaf, wood);
                else P.HideBinLid(leaf, wood);
                leaf.Fill(lid.gameObject, labMeshes);
            }
            var view = new GameObject("Vista").transform;
            view.SetParent(root.transform, false);
            view.localPosition = kind == HidingKind.Locker ? V(0f, 1.62f, -0.42f) : kind == HidingKind.Bin ? V(0f, 0.98f, -0.48f) : V(0f, 0.27f, -0.47f);
            view.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var exit = new GameObject("Salida").transform;
            exit.SetParent(root.transform, false);
            exit.localPosition = V(0f, 0.05f, kind == HidingKind.Locker ? -0.86f : -0.96f);
            var spot = root.AddComponent<HidingSpot>();
            SetRef(spot, "audioSource", audio);
            SetProperty(spot, "kind", p => p.enumValueIndex = (int)kind);
            if (wood && kind != HidingKind.Bed) SetString(spot, "place", kind == HidingKind.Locker ? "el ropero" : "la leñera");
            SetRef(spot, "view", view);
            SetRef(spot, "exit", exit);
            if (lid != null) SetRef(spot, "lid", lid);
            SetProperty(spot, "lidOpen", p => p.vector3Value = kind == HidingKind.Locker ? V(0f, 112f, 0f) : V(62f, 0f, 0f));
        }
    }
}
