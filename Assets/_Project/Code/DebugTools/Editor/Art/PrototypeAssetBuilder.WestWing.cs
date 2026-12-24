using SomethingWaits.World;
using UnityEngine;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;
using W = SomethingWaits.DebugTools.Editor.WardProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Ala oeste de la planta alta (plano aprobado por el usuario, 2026-12-23): celdas de pacientes, terapia y archivo médico
    /// alrededor de un pasillo. Se entra sin llave desde Depósito por el Enlace; la puerta de la Subestación pide la tarjeta
    /// roja, como Observación: sin eso el ala se saltaría esa cerradura.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const float WestX0 = -19f, WestHallX = -4f, WestHallX1 = -1f, WestZ0 = -24f, WestZ1 = 2f, WestSplitZ = -9f;
        private const float RecordsX1 = 3.1f, LinkZ0 = -8f, LinkZ1 = -5f, LinkDoorZ = -6.5f, RecordsDuctZ = -17f;
        private const float WestSubstationDoorX = -2.5f, WardDoorZ = -3f, TherapyDoorZ = -16f, RecordsDoorZ = -13f, WardTherapyDoorX = -11f;
        // Frentes de las celdas: cinco al norte y tres al sur.
        private const float CellNorthZ = -1.2f, CellSouthZ = -5.8f;

        private static void BuildWestWingShell()
        {
            var lab = M.WallLab;
            var con = M.WallConcrete;
            var m = new PropMesh();
            m.At(V(0f, Upper, 0f));
            Wall(m, true, WestZ1, WestX0, WestHallX, lab, con);
            Wall(m, false, WestX0, WestZ0, WestZ1, con, lab);
            Wall(m, true, WestZ0, WestX0, RecordsX1, con, lab);
            Wall(m, false, WestHallX, WestZ0, WestZ1, lab, lab, new Opening(TherapyDoorZ, 1.2f), new Opening(WardDoorZ, 1.2f));
            Wall(m, true, WestSplitZ, WestX0, WestHallX, lab, lab, new Opening(WardTherapyDoorX, 1.2f));
            Wall(m, false, WestHallX1, WestZ0, WestZ1, lab, lab, new Opening(RecordsDoorZ, 1.2f), new Opening(LinkDoorZ, 1.2f));
            Wall(m, true, WestSplitZ, WestHallX1, RecordsX1, lab, con);
            Wall(m, false, RecordsX1, WestZ0, WestSplitZ, lab, con, new Opening(RecordsDuctZ, CrawlWidth, CrawlHeight));
            Wall(m, true, LinkZ0, WestHallX1, 6f, con, lab);
            Wall(m, true, LinkZ1, WestHallX1, 6f, lab, con);
            m.Build("Muros_Alta_Oeste", labStatic, labMeshes);

            m = new PropMesh();
            m.At(V(0f, Upper, 0f));
            Slab(m, WestX0, WestHallX, WestSplitZ, WestZ1, M.FloorConcrete, M.WallConcrete);
            Slab(m, WestX0, -12.3f, WestZ0, -17f, M.TileWet, M.Ceiling);
            Slab(m, -12.3f, WestHallX, WestZ0, -17f, M.FloorTile, M.Ceiling);
            Slab(m, WestX0, WestHallX, -17f, WestSplitZ, M.FloorTile, M.Ceiling);
            Slab(m, WestHallX, WestHallX1, WestZ0, WestZ1, M.FloorTile, M.Ceiling);
            Slab(m, WestHallX1, RecordsX1, WestZ0, WestSplitZ, M.FloorTile, M.Ceiling);
            Slab(m, WestHallX1, 6f, LinkZ0, LinkZ1, M.FloorConcrete, M.WallConcrete);
            m.Build("Suelos_y_Techos_Alta_Oeste", labStatic, labMeshes);
        }

        private static void BuildWestWing(MonoBehaviour generator)
        {
            // Hacia dentro de cada sala: el pasillo, de 3 m, queda libre.
            WithKey(LabDoor("Puerta_Alta_Subestacion-Oeste", U(WestSubstationDoorX - 0.6f, WestZ1), 0f, 1.2f, 100f, locked: true));
            LabDoor("Puerta_Alta_Celdas", U(WestHallX, WardDoorZ - 0.6f), -90f, 1.2f, -100f);
            LabDoor("Puerta_Alta_Terapia", U(WestHallX, TherapyDoorZ - 0.6f), -90f, 1.2f, -100f);
            LabDoor("Puerta_Alta_Celdas-Terapia", U(WardTherapyDoorX - 0.6f, WestSplitZ), 0f, 1.2f, 100f);
            LabDoor("Puerta_Alta_Archivo_Medico", U(WestHallX1, RecordsDoorZ - 0.6f), -90f, 1.2f, 100f);
            LabDoor("Puerta_Alta_Enlace-Oeste", U(WestHallX1, LinkDoorZ - 0.6f), -90f, 1.2f, 100f);
            LabDoor("Puerta_Alta_Deposito-Enlace", U(6f, LinkDoorZ - 0.6f), -90f, 1.2f, -100f);

            BuildCells(generator);
            BuildTherapy(generator);
            BuildWestHall(generator);
            BuildRecords(generator);
            BuildWestLink(generator);

            ZoneGradeVolume("Ambiente_AlaOeste", U(-9f, 1.6f, -11f), V(20f, 3.2f, 25.6f), new Color(0.97f, 1.04f, 0.86f), -10f, 8f, new Vector4(0.94f, 1.05f, 0.90f, 0f));
        }

        // ---------------- Celdas ----------------

        /// <summary>Celdas cerradas: macizas por dentro (nadie entra ni aparece ahí) y sin objetos.</summary>
        private static readonly Rect[] SealedCells =
        {
            Rect.MinMaxRect(-16f, CellNorthZ, -13f, WestZ1), Rect.MinMaxRect(-10f, CellNorthZ, -7f, WestZ1), Rect.MinMaxRect(-16f, WestSplitZ, -13f, CellSouthZ),
        };

        private static void BuildCells(MonoBehaviour generator)
        {
            // Tabiques y dinteles.
            var m = new PropMesh();
            m.At(V(0f, Upper, 0f));
            const float north = 1.85f, south = -8.85f;
            foreach (float x in new[] { -16f, -13f, -10f, -7f }) m.Solid(M.WallConcrete, V(x, WallHeight * 0.5f, (CellNorthZ + north) * 0.5f), V(0.16f, WallHeight, north - CellNorthZ + 0.08f), 0f);
            foreach (float x in new[] { -16f, -13f, -9f, -6f }) m.Solid(M.WallConcrete, V(x, WallHeight * 0.5f, (CellSouthZ + south) * 0.5f), V(0.16f, WallHeight, CellSouthZ - south + 0.08f), 0f);
            void Beam(float x0, float x1, float z) => m.Solid(M.WallConcrete, V((x0 + x1) * 0.5f, (W.FrontHeight + WallHeight) * 0.5f, z), V(x1 - x0, WallHeight - W.FrontHeight, 0.20f), 0f);
            Beam(-18.85f, -4.15f, CellNorthZ);
            Beam(-18.85f, -12.92f, CellSouthZ);
            Beam(-9.08f, -5.92f, CellSouthZ);
            foreach (var r in SealedCells) m.Collider(V(r.center.x, 1.3f, r.center.y), V(2.8f, 2.6f, r.height - 0.5f));
            m.Build("Alta_Celdas_Tabiques", upperStatic, labMeshes);

            // Rejas.
            m = new PropMesh();
            foreach (var (x, gate) in new[] { (-17.5f, W.Gate.Open), (-14.5f, W.Gate.Closed), (-11.5f, W.Gate.Open), (-8.5f, W.Gate.Closed), (-5.5f, W.Gate.Torn) })
                W.CellFront(m.At(U(x, CellNorthZ)), x is -17.5f or -5.5f ? 2.72f : 2.84f, x is -5.5f ? -0.2f : 0.55f, gate);
            foreach (var (x, gate) in new[] { (-17.5f, W.Gate.Open), (-14.5f, W.Gate.Closed), (-7.5f, W.Gate.Open) })
                W.CellFront(m.At(U(x, CellSouthZ), 180f), x is -17.5f ? 2.72f : 2.84f, 0.55f, gate);
            // La hoja de la última celda, arrancada y doblada desde dentro.
            m.At(Vector3.zero);
            m.Matrix = Matrix4x4.TRS(U(-8.3f, 0.09f, -2.0f), Quaternion.Euler(0f, 14f, 0f) * Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
            W.Leaf(m, bent: true);
            m.At(Vector3.zero);
            m.Build("Alta_Celdas_Rejas", upperStatic, labMeshes);

            // Norte. 1: el que dibujaba. 2: acolchada, con él dentro todavía. 3: el que contaba los días. 4: una bata de pie tras la reja. 5: vacía; lo que hubo salió.
            m = new PropMesh();
            W.Toilet(m.At(U(-18.84f, -0.35f), -90f));
            P.Stool(m.At(U(-16.5f, 0.4f)));
            P.Papers(m.At(U(-17.4f, 0.2f)), 0f, 951, 0.8f);
            foreach (float s in new[] { -1f, 1f }) W.Padding(m.At(U(-14.5f + s * 1.42f, 0.33f), s * 90f), 2.9f, 2.4f, 952 + (int)s);
            W.Padding(m.At(U(-14.5f, 1.85f)), 2.66f, 2.4f, 955);
            W.Shackles(m.At(U(-14.2f, 1.75f)), 1.75f);
            H.Seated(m.At(U(-14.5f, 1.76f)), M.GuestGown);
            m.Build("Alta_Celdas_Norte_1", upperStatic, labMeshes); m = new PropMesh();
            W.Bunk(m.At(U(-11.7f, 1.85f)), 961);
            W.Toilet(m.At(U(-12.92f, -0.35f), -90f));
            H.Sprawled(m.At(U(-11.3f, 0.35f), 200f), M.GuestGown);
            W.Bunk(m.At(U(-8.6f, 1.85f)), 962);
            W.Toilet(m.At(U(-9.92f, 0.1f), -90f));
            H.HangingGown(m.At(U(-7.75f, -0.72f), 6f), 2.15f, 963); // pegada a los barrotes: con la linterna, alguien de pie
            m.Pipe(M.MetalBare, 0.004f, U(-7.75f, 2.45f, -0.72f), U(-7.75f, 3.2f, -0.72f));
            m.At(Vector3.zero);
            m.Build("Alta_Celdas_Norte_2", upperStatic, labMeshes); m = new PropMesh();
            W.Bunk(m.At(U(-5.7f, 1.85f)), 964);
            W.Shackles(m.At(U(-4.16f, 0.5f), 90f), 1.6f);
            W.Toilet(m.At(U(-6.92f, -0.3f), -90f));
            // Sur. 1: algo ha echado raíces. 2: un muerto con el monitor encendido. 3: vacía.
            H.Growth(m.At(U(-17.6f, -8.84f), 180f), 1.15f, 971, eggs: false);
            W.Toilet(m.At(U(-16.08f, -6.5f), 90f));
            m.Build("Alta_Celdas_Mezcla", upperStatic, labMeshes); m = new PropMesh();
            P.Gurney(m.At(U(-14.7f, -7.7f), 4f));
            H.Sheeted(m.At(U(-14.7f, -7.7f), 4f), 0.85f);
            H.IvStand(m.At(U(-13.5f, -8.3f), 200f));
            H.InstrumentTray(m.At(U(-13.5f, -7.1f), 215f), 973);
            P.Monitor(m.At(U(-13.5f, -7.1f), 215f), 0.90f, "screen_wave");
            W.Toilet(m.At(U(-8.92f, -6.6f), -90f));
            P.Stool(m.At(U(-6.6f, -7.2f)));
            // Puesto del celador y pasillo central.
            P.Desk(m.At(U(-4.63f, -7.98f), -90f), 1.7f);
            P.Monitor(m.At(U(-4.70f, -8.3f), 90f), 0.765f, "screen_log");
            P.Papers(m.At(U(-4.75f, -7.6f)), 0.765f, 974);
            P.Chair(m.At(U(-5.45f, -7.1f), 110f));
            m.Build("Alta_Celdas_Sur", upperStatic, labMeshes); m = new PropMesh();
            P.Gurney(m.At(U(-15.2f, -4.7f), 3f));
            H.Wheelchair(m.At(U(-10.0f, -4.9f), 205f));
            P.Extinguisher(m.At(U(-4.15f, -1.75f), 90f));
            P.Papers(m.At(U(-9.0f, -3.9f)), 0f, 975, 0.9f);
            P.Papers(m.At(U(-12.0f, -7.0f)), 0f, 976, 0.8f);
            m.At(Vector3.zero);
            foreach (float x in new[] { -15.5f, -7.5f }) FloorDrain(m, U(x, -3.4f));
            m.Pipe(M.MetalRust, 0.07f, U(-18.8f, 2.96f, -2.0f), U(-4.2f, 2.96f, -2.0f));
            m.Pipe(M.Copper, 0.03f, U(-18.8f, 2.98f, -2.24f), U(-4.2f, 2.98f, -2.24f));
            P.CableTray(m, U(-18.8f, 2.95f, -5.1f), U(-4.2f, 2.95f, -5.1f));
            Sign(m, "ala_oeste", U(-4.17f, 2.62f, WardDoorZ), Vector3.left);
            Sign(m, "terapia", U(WardTherapyDoorX, 2.62f, -8.83f), Vector3.forward);
            m.Build("Alta_Celdas_Centro", upperStatic, labMeshes);

            var d = new PropMesh();
            string[] ids = { "dibujo_amigo", "dibujo_puerta", "dibujo_muchos" };
            for (int i = 0; i < 9; i++) Drawing(d, ids[i % 3], U(-18.84f, 1.35f + i * 5 % 3 * 0.42f, -0.55f + i % 5 * 0.52f), Vector3.right, (i * 29 % 13) - 6f);
            for (int i = 0; i < 5; i++) Drawing(d, ids[(i + 1) % 3], U(-18.3f + i * 0.5f, 1.55f + i % 2 * 0.42f, 1.84f), Vector3.back, (i * 17 % 11) - 5f);
            for (int i = 0; i < 3; i++) Drawing(d, "dibujo_amigo", U(-9.4f + i * 0.62f, 1.75f, 1.84f), Vector3.back, i * 5f - 5f);
            Poster(d, "poster_aislamiento", U(-12.4f, 1.65f, -8.84f), Vector3.forward);
            H.Wall(d, M.DecalTally, U(-12.91f, 1.45f, 0.75f), Vector3.right, 1.9f, 1.5f);
            H.Wall(d, M.DecalTally, U(-10.09f, 1.5f, 0.35f), Vector3.left, 2.0f, 1.6f);
            H.Wall(d, M.DecalTally, U(-11.0f, 1.9f, 1.84f), Vector3.back, 1.5f, 1.2f);
            H.Wall(d, M.DecalTally, U(-6.09f, 1.6f, -7.6f), Vector3.left, 1.7f, 1.4f);
            H.Floor(d, M.DecalPool, U(-11.3f, 0.35f), 40f, 1.9f, 1.7f);
            H.Wall(d, M.DecalClaws, U(-6.91f, 1.5f, 0.9f), Vector3.right, 1.8f, 1.6f);
            H.Wall(d, M.DecalClaws, U(-4.16f, 1.4f, 1.0f), Vector3.left, 1.4f, 1.4f);
            H.Wall(d, M.DecalSplat, U(-5.2f, 1.7f, 1.84f), Vector3.back, 1.7f, 1.7f);
            H.Floor(d, M.DecalPool, U(-5.6f, 0.2f), 70f, 1.6f, 1.4f);
            H.Floor(d, M.DecalSmear, U(-5.7f, -1.9f), 4f, 1.3f, 3.4f);
            H.Floor(d, M.DecalSmear, U(-7.9f, -3.5f), 82f, 1.3f, 3.6f);
            H.Floor(d, M.DecalSmear, U(-11.0f, -5.6f), 24f, 1.3f, 3.4f);
            H.Floor(d, M.DecalSmear, U(-11.0f, -7.9f), 2f, 1.2f, 2.0f);
            H.Wall(d, M.DecalHands, U(-9.7f, 1.2f, -8.84f), Vector3.forward, 1.1f, 1.0f);
            H.Wall(d, M.DecalNoSleep, U(-18.84f, 1.75f, -3.5f), Vector3.right, 2.9f, 1.7f);
            H.Wall(d, M.DecalHands, U(-8.91f, 1.1f, -7.6f), Vector3.right, 1.1f, 1.0f);
            BuildNoShadow(d, "Alta_Celdas_Manchas", upperStatic);

            var sick = new Color(0.86f, 1f, 0.84f);
            CeilingLamp("Luz_Celdas_1", U(-15.0f, WallHeight, -3.5f), 0f, generator, sick, 8.4f, shadows: true, flicker: 0.4f);
            CeilingLamp("Luz_Celdas_2", U(-7.6f, WallHeight, -3.5f), 0f, generator, sick, 8.4f, shadows: true);
            EmergencyLight("Emergencia_Celdas_1", U(-18.82f, 2.78f, -3.5f), Vector3.right, generator);
            EmergencyLight("Emergencia_Celdas_2", U(-9.6f, 2.5f, -8.82f), Vector3.forward, generator);
            PointGlow("Brillo_Celda_Monitor", U(-13.9f, 1.35f, -6.9f), new Color(0.35f, 1f, 0.6f), 1.5f, 3.4f); // el monitor sigue marcando pulso
            PointGlow("Brillo_Celda_Acolchada", U(-14.5f, 2.3f, 0.9f), new Color(1f, 0.74f, 0.42f), 0.9f, 3.2f); // el piloto de vigilancia: se le ve desde el pasillo
            Hide("Catre_Celda_1", HidingKind.Bed, U(-17.7f, 1.35f), 0f);
            Hide("Catre_Celda_2", HidingKind.Bed, U(-7.6f, -8.35f), 180f);
            Hide("Taquilla_Celdas", HidingKind.Locker, U(-12.45f, -8.5f), 180f);
        }

        /// <summary>Sumidero con rejilla en el suelo, a ras.</summary>
        private static void FloorDrain(PropMesh m, Vector3 at)
        {
            m.Box(M.Rubber, at + Vector3.up * 0.002f, V(0.60f, 0.004f, 0.60f), 0f);
            for (int i = 0; i < 9; i++) m.Box(M.MetalRust, at + V(-0.26f + i * 0.065f, 0.006f, 0f), V(0.022f, 0.006f, 0.58f), 0f);
            foreach (float s in new[] { -0.31f, 0.31f })
            {
                m.Box(M.MetalRust, at + V(s, 0.005f, 0f), V(0.05f, 0.008f, 0.66f), 0f);
                m.Box(M.MetalRust, at + V(0f, 0.005f, s), V(0.66f, 0.008f, 0.05f), 0f);
            }
        }

        // ---------------- Terapia ----------------

        private static void BuildTherapy(MonoBehaviour generator)
        {
            // Hidroterapia, al suroeste: tres bañeras contra la pared.
            var m = new PropMesh();
            m.At(V(0f, Upper, 0f));
            m.Box(M.TileWet, V(-18.84f, 0.95f, -20.4f), V(0.03f, 1.9f, 6.8f), 0f);
            m.Box(M.TileWet, V(-15.6f, 0.95f, -23.84f), V(6.5f, 1.9f, 0.03f), 0f);
            m.Solid(M.TileWet, V(-12.3f, 0.70f, -21.0f), V(0.18f, 1.40f, 5.6f), 0f);
            m.Box(M.MetalBare, V(-12.3f, 1.42f, -21.0f), V(0.24f, 0.05f, 5.66f), 0.01f);
            m.Pipe(M.Copper, 0.035f, V(-18.76f, 2.15f, -23.8f), V(-18.76f, 2.15f, -17.1f), V(-18.76f, 3.15f, -17.1f));
            m.Pipe(M.MetalRust, 0.035f, V(-18.76f, 2.30f, -23.8f), V(-18.76f, 2.30f, -16.95f), V(-18.76f, 3.15f, -16.95f));
            foreach (float z in new[] { -22.7f, -20.5f, -18.3f })
                foreach (float s in new[] { -0.10f, 0.10f }) m.Cylinder(M.Copper, V(-18.76f, 0.80f, z + s), V(-18.76f, 2.15f, z + s), 0.016f, 10, 0f);
            FloorDrain(m, V(-14.6f, 0f, -20.5f));
            m.Build("Alta_Terapia_Azulejo", upperStatic, labMeshes); m = new PropMesh();
            W.Bathtub(m.At(U(-17.72f, -22.7f)), 0f);
            H.Sheeted(m.At(U(-17.72f, -22.7f)), 0.66f); // la lona no está plana
            W.Bathtub(m.At(U(-17.72f, -20.5f)), 0.52f);
            m.Build("Alta_Terapia_Baneras_1", upperStatic, labMeshes); m = new PropMesh();
            W.Bathtub(m.At(U(-17.72f, -18.3f)), 0f);
            W.TubCover(m.At(U(-15.4f, -18.0f), 38f), 0.03f); // la tercera se la quitó de encima
            H.IvStand(m.At(U(-16.3f, -23.3f), 160f));
            H.InstrumentTray(m.At(U(-16.2f, -19.4f), 95f), 981);
            H.HangingGown(m.At(U(-13.0f, -19.0f), 70f), 2.9f, 982);
            m.Build("Alta_Terapia_Baneras_2", upperStatic, labMeshes);

            // Electrochoque, al noroeste: el paciente sigue en el sillón.
            m = new PropMesh();
            W.RestraintChair(m.At(U(-15.8f, -12.7f), 20f));
            H.Seated(m.At(U(-15.8f, 0.42f, -12.7f), 20f), M.GuestGown);
            W.ShockMachine(m.At(U(-17.3f, -12.0f), -35f));
            H.InstrumentTray(m.At(U(-14.4f, -12.4f), 80f), 983);
            H.SurgicalLamp(m.At(U(-15.95f, -13.3f), 20f), WallHeight);
            m.Build("Alta_Terapia_Sillon", upperStatic, labMeshes); m = new PropMesh();
            m.Pipe(M.Rubber, 0.012f, U(-17.05f, 0.30f, -12.1f), U(-16.8f, 0.012f, -12.25f), U(-16.2f, 0.012f, -12.0f), U(-15.7f, 0.012f, -12.3f));
            P.Bench(m.At(U(-16.3f, -9.55f), 0f), 3.4f, sink: true);
            P.Glassware(m.At(U(-17.4f, -9.5f)), 0.925f, 984);
            P.TubeRack(m.At(U(-15.4f, -9.6f), 10f), 0.925f);
            P.Papers(m.At(U(-16.3f, -9.6f)), 0.925f, 985);
            H.Screen(m.At(U(-13.1f, -14.6f), 78f), 986);
            P.Rack(m.At(U(-13.3f, -9.65f), 0f), 987);
            m.Build("Alta_Terapia_Electro", upperStatic, labMeshes);

            // Terapia de grupo, al sureste: el corro de sillas alrededor de nadie.
            m = new PropMesh();
            Vector3 center = U(-8.1f, -20.2f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f + 0.35f;
                var spot = center + V(Mathf.Sin(a) * 2.05f, 0f, Mathf.Cos(a) * 2.05f);
                float yaw = a * Mathf.Rad2Deg;
                if (i == 2) { H.Wheelchair(m.At(spot, yaw)); continue; }
                if (i == 6)
                {
                    // Volcada de espaldas.
                    m.Matrix = Matrix4x4.TRS(spot + V(0f, 0.27f, 0f), Quaternion.Euler(0f, yaw + 24f, 0f) * Quaternion.Euler(96f, 0f, 0f), Vector3.one);
                    PlainChair(m, solid: false);
                    continue;
                }
                PlainChair(m.At(spot, yaw + (i * 37 % 9) - 4f), solid: true);
            }
            W.Framed(m.At(U(-8.1f, -23.85f), 180f), M.Image("pizarra_terapia"), M.WoodWorn, 2.8f, 1.4f, 1.65f);
            m.Box(M.WoodWorn, V(0f, 0.92f, -0.07f), V(2.8f, 0.03f, 0.10f), 0.006f);
            foreach (float x in new[] { -0.7f, -0.55f, 0.8f }) m.Cylinder(M.Paper, V(x, 0.945f, -0.08f), V(x + 0.08f, 0.945f, -0.075f), 0.008f, 8, 0f);
            P.Shelf(m.At(U(-4.5f, -22.4f), 90f), 2.4f, 988);
            m.Build("Alta_Terapia_Corro", upperStatic, labMeshes);
            SwayingGown("Bata_Corro", center + Vector3.up * WallHeight, 989, 0.55f);

            // Terapia con dibujo, al noreste.
            m = new PropMesh();
            m.Solid(M.WoodWorn, U(-7.4f, 0.74f, -11.7f), V(2.3f, 0.05f, 1.0f), 0.012f);
            foreach (float x in new[] { -1.06f, 1.06f })
                foreach (float z in new[] { -0.42f, 0.42f }) m.Solid(M.WoodWorn, U(-7.4f + x, 0.36f, -11.7f + z), V(0.07f, 0.72f, 0.07f), 0.008f);
            m.At(Vector3.zero);
            string[] ids = { "dibujo_amigo", "dibujo_puerta", "dibujo_muchos" };
            for (int i = 0; i < 6; i++)
            {
                m.At(U(-8.25f + i * 0.34f, 0.7665f + i % 2 * 0.0006f, -11.75f + (i * 5 % 3 - 1) * 0.20f), i * 47f);
                m.Panel(M.Image("poster_" + ids[i % 3]), Vector3.zero, Vector3.up, new Vector2(0.24f, 0.31f));
            }
            m.At(Vector3.zero);
            var wax = new[] { M.Rubber, M.ToyRed, M.Rubber, M.ToolBlue, M.Rubber, M.ToolYellow, M.Rubber };
            for (int i = 0; i < 21; i++) // casi todas negras: es la que se gasta
            {
                float x = -8.4f + i * 97 % 20 * 0.1f, z = -11.7f + (i * 53 % 17 - 8) * 0.05f, a = i * 1.9f;
                m.Cylinder(wax[i % 7], U(x, 0.772f, z), U(x + Mathf.Cos(a) * 0.06f, 0.772f, z + Mathf.Sin(a) * 0.06f), 0.006f, 8, 0f);
            }
            PlainChair(m.At(U(-8.0f, -10.85f), 8f), solid: true);
            PlainChair(m.At(U(-6.8f, -12.55f), 190f), solid: true);
            PlainChair(m.At(U(-5.7f, -11.2f), 70f), solid: true);
            W.Gramophone(m.At(U(-9.3f, -9.45f), 12f));
            P.Papers(m.At(U(-9.4f, -12.6f)), 0f, 990, 1.0f);
            m.At(Vector3.zero);
            P.Duct(m, U(-12.4f, 2.9f, -16.6f), U(-4.2f, 2.9f, -16.6f), 0.6f, 0.4f);
            Sign(m, "celdas", U(WardTherapyDoorX, 2.55f, -9.17f), Vector3.back);
            Sign(m, "ala_oeste", U(-4.17f, 2.55f, TherapyDoorZ), Vector3.left);
            m.Build("Alta_Terapia_Dibujo", upperStatic, labMeshes);
            SpinningVent(upperStatic, U(-12.2f, 2.98f, -15.0f), Vector3.down, 150f, stutter: true, seed: 31f);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(-15.7f, -13.5f), 15f, 2.0f, 1.8f);
            H.Floor(d, M.DecalSmear, U(-13.6f, -15.8f), 128f, 1.3f, 3.4f);
            H.Wall(d, M.DecalClaws, U(-18.84f, 1.5f, -11.0f), Vector3.right, 1.9f, 1.5f);
            H.Floor(d, M.DecalSmear, U(-15.9f, -19.6f), 150f, 1.2f, 3.2f);
            H.Floor(d, M.DecalSplat, U(-16.5f, -20.9f), 60f, 1.4f, 1.4f);
            H.Wall(d, M.DecalHands, U(-18.82f, 1.35f, -18.3f), Vector3.right, 1.2f, 1.1f);
            H.Wall(d, M.DecalSplat, U(-12.19f, 0.75f, -20.6f), Vector3.right, 1.2f, 1.2f);
            H.Floor(d, M.DecalPool, center, 0f, 1.7f, 1.6f);
            H.Floor(d, M.DecalSmear, center + V(2.2f, 0f, 2.6f), 42f, 1.2f, 3.4f);
            H.Wall(d, M.DecalInside, U(-4.16f, 1.85f, -19.4f), Vector3.left, 3.2f, 0.94f);
            d.At(Vector3.zero);
            for (int i = 0; i < 12; i++) Drawing(d, ids[i * 2 % 3], U(-8.4f + i % 6 * 0.62f, 1.35f + i / 6 * 0.55f + i % 2 * 0.06f, -9.16f), Vector3.back, (i * 31 % 13) - 6f);
            for (int i = 0; i < 5; i++) Drawing(d, "dibujo_amigo", U(-4.16f, 1.3f + i % 2 * 0.45f, -11.0f - i * 0.5f), Vector3.left, (i * 23 % 11) - 5f);
            Poster(d, "poster_ruido", U(-4.16f, 1.65f, -17.6f), Vector3.left);
            BuildNoShadow(d, "Alta_Terapia_Manchas", upperStatic);

            var cold = new Color(0.78f, 0.98f, 0.94f);
            var warm = new Color(1f, 0.88f, 0.66f);
            CeilingLamp("Luz_Terapia_1", U(-15.4f, WallHeight, -20.8f), 90f, generator, cold, 8.6f, shadows: true, flicker: 0.35f);
            CeilingLamp("Luz_Terapia_2", U(-7.0f, WallHeight, -19.2f), 0f, generator, warm, 8.6f, shadows: true);
            CeilingLamp("Luz_Terapia_3", U(-8.4f, WallHeight, -12.4f), 0f, generator, warm, 8f, shadows: false, flicker: 0.5f);
            CeilingLamp("Luz_Terapia_4", U(-16.4f, WallHeight, -10.8f), 0f, generator, cold, 7f, shadows: false);
            var lamp = PointLight(labStatic, U(-15.55f, 1.95f, -13.45f), new Color(0.90f, 1f, 0.92f), 8f, 4.6f); // con batería, como la del quirófano
            lamp.name = "Foco_Terapia";
            lamp.type = LightType.Spot;
            lamp.spotAngle = 70f;
            lamp.innerSpotAngle = 28f;
            lamp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            EmergencyLight("Emergencia_Terapia_1", U(-4.18f, 2.5f, -13.6f), Vector3.left, generator);
            EmergencyLight("Emergencia_Terapia_2", U(-18.82f, 2.6f, -15.6f), Vector3.right, generator);
            PointGlow("Brillo_Electro", U(-17.0f, 1.15f, -12.6f), new Color(1f, 0.62f, 0.22f), 1.0f, 2.6f);
            SteamLeak("Vapor_Terapia", U(-18.7f, 2.15f, -21.6f), new Vector3(1f, -0.5f, 0.1f));
            Hide("Taquilla_Terapia", HidingKind.Locker, U(-18.5f, -15.6f), -90f);
            Hide("Contenedor_Terapia", HidingKind.Bin, U(-13.2f, -23.4f), 180f);
        }

        /// <summary>Silla de tubo sin ruedas, la de cualquier sala de espera. Se sienta mirando a -Z.</summary>
        private static void PlainChair(PropMesh m, bool solid)
        {
            m.Box(M.WoodWorn, V(0f, 0.455f, 0f), V(0.42f, 0.030f, 0.40f), 0.010f);
            m.Box(M.WoodWorn, V(0f, 0.80f, 0.205f), V(0.42f, 0.24f, 0.022f), 0.008f, Quaternion.Euler(8f, 0f, 0f));
            foreach (float s in new[] { -0.19f, 0.19f })
            {
                m.Pipe(M.MetalDark, 0.012f, V(s, 0.01f, -0.18f), V(s, 0.44f, -0.17f), V(s, 0.44f, 0.18f), V(s, 0.92f, 0.23f));
                m.Pipe(M.MetalDark, 0.012f, V(s, 0.01f, 0.21f), V(s, 0.44f, 0.17f));
            }
            if (solid) m.Collider(V(0f, 0.47f, 0.02f), V(0.44f, 0.94f, 0.46f));
        }

        /// <summary>Bata colgada del techo que se mece cuando alguien (o algo) pasa a su lado.</summary>
        private static void SwayingGown(string name, Vector3 ceiling, int seed, float rope)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(upperStatic, false);
            pivot.position = ceiling;
            var m = new PropMesh();
            H.HangingGown(m.At(V(0f, -3.2f, 0f), 35f), 3.2f - rope, seed);
            m.At(Vector3.zero);
            m.Cylinder(M.MetalBare, V(0f, -rope, 0f), Vector3.zero, 0.004f, 6, 0f);
            m.Build("Malla_" + name, pivot, labMeshes, isStatic: false);
            pivot.gameObject.AddComponent<HangingSway>();
        }

        // ---------------- Pasillo oeste ----------------

        private static void BuildWestHall(MonoBehaviour generator)
        {
            var m = new PropMesh();
            // Líneas pintadas que llevan a cada sala: roja a celdas, verde a terapia, amarilla al archivo.
            void Stripe(Material mat, float x, float turnZ, float toX)
            {
                m.Box(mat, U(x, 0.002f, (1.6f + turnZ) * 0.5f), V(0.09f, 0.004f, 1.6f - turnZ + 0.09f), 0f);
                m.Box(mat, U((x + toX) * 0.5f, 0.002f, turnZ), V(Mathf.Abs(toX - x), 0.004f, 0.09f), 0f);
            }
            Stripe(M.MetalRed, -2.75f, WardDoorZ, -3.85f);
            Stripe(M.MetalTeal, -2.60f, TherapyDoorZ, -3.85f);
            Stripe(M.MetalYellow, -2.45f, RecordsDoorZ, -1.15f);
            // Pasamanos de hospital: donde agarrarse. Se cortan en las puertas y en los muebles.
            foreach (var (x, side, from, to) in new[]
            {
                (WestHallX + 0.15f, 1f, -2.2f, 1.7f), (WestHallX + 0.15f, 1f, -8.0f, -3.8f), (WestHallX + 0.15f, 1f, -15.2f, -10.2f), (WestHallX + 0.15f, 1f, -19.4f, -16.8f),
                (WestHallX1 - 0.15f, -1f, -5.7f, 1.7f), (WestHallX1 - 0.15f, -1f, -12.2f, -7.3f), (WestHallX1 - 0.15f, -1f, -18.0f, -13.8f), (WestHallX1 - 0.15f, -1f, -23.6f, -19.3f),
            })
            {
                m.Box(M.WoodWorn, U(x + side * 0.075f, 0.90f, (from + to) * 0.5f), V(0.045f, 0.13f, to - from), 0.018f);
                for (float z = from + 0.2f; z < to; z += 1.3f) m.Box(M.MetalBare, U(x + side * 0.03f, 0.90f, z), V(0.06f, 0.05f, 0.05f), 0.006f);
            }
            P.Duct(m, U(-3.35f, 2.92f, -23.8f), U(-3.35f, 2.92f, 1.7f));
            P.CableTray(m, U(-1.5f, 2.95f, -23.8f), U(-1.5f, 2.95f, 1.7f));
            m.Build("Alta_Oeste_Pasillo", upperStatic, labMeshes); m = new PropMesh();

            // Al fondo, la ventana tapiada y la silla de alguien que se pasaba el día mirándola.
            W.BoardedWindow(m.At(U(-2.5f, -23.85f), 180f), 1.7f, 1.35f, 0.95f);
            H.Wheelchair(m.At(U(-2.6f, -21.9f), 6f));
            P.Gurney(m.At(U(-1.62f, -9.7f), 90f));
            P.Papers(m.At(U(-2.0f, -12.4f)), 0f, 1001, 0.9f);
            P.Papers(m.At(U(-2.6f, -14.2f)), 0f, 1002, 1.0f);
            P.Papers(m.At(U(-2.9f, -4.6f)), 0f, 1003, 0.7f);
            H.IvStand(m.At(U(-3.5f, -11.2f), 30f));
            H.Seated(m.At(U(-3.83f, -9.1f), -90f), M.SuitDark);
            m.At(Vector3.zero);
            Sign(m, "celdas", U(-3.83f, 2.55f, WardDoorZ), Vector3.right);
            Sign(m, "terapia", U(-3.83f, 2.55f, TherapyDoorZ), Vector3.right);
            Sign(m, "archivo_medico", U(-1.17f, 2.55f, RecordsDoorZ), Vector3.left);
            Sign(m, "morgue", U(-1.17f, 2.55f, LinkDoorZ), Vector3.left);
            Sign(m, "subestacion", U(WestSubstationDoorX, 2.55f, 1.83f), Vector3.back);
            Sign(m, "ala_oeste", U(WestSubstationDoorX, 2.55f, 2.17f), Vector3.forward);
            m.Build("Alta_Oeste_Pasillo_Restos", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalPool, U(-3.2f, -9.1f), 80f, 1.6f, 1.4f);
            H.Wall(d, M.DecalSmear, U(-3.84f, 1.15f, -9.1f), Vector3.right, 0.9f, 1.5f);
            H.Floor(d, M.DecalSmear, U(-2.7f, -6.9f), 14f, 1.2f, 3.4f);
            H.Floor(d, M.DecalSmear, U(-2.4f, -18.6f), 3f, 1.2f, 3.6f);
            H.Floor(d, M.DecalSplat, U(-2.3f, -21.0f), 30f, 1.3f, 1.3f);
            H.Wall(d, M.DecalClaws, U(-1.16f, 1.6f, -16.2f), Vector3.left, 2.6f, 1.7f);
            H.Wall(d, M.DecalHands, U(-3.84f, 1.35f, -13.4f), Vector3.right, 1.2f, 1.1f);
            H.Wall(d, M.DecalHands, U(-3.84f, 1.30f, -12.1f), Vector3.right, 1.1f, 1.0f);
            H.Wall(d, M.DecalSplat, U(-1.16f, 1.7f, -21.4f), Vector3.left, 1.6f, 1.6f);
            d.At(Vector3.zero);
            Poster(d, "poster_aislamiento", U(-3.84f, 1.65f, -4.6f), Vector3.right);
            Poster(d, "poster_esconderse", U(-1.16f, 1.65f, -17.95f), Vector3.left);
            Drawing(d, "dibujo_puerta", U(-3.84f, 1.55f, -14.6f), Vector3.right, 5f);
            Drawing(d, "dibujo_muchos", U(-1.16f, 1.6f, -8.2f), Vector3.left, -4f);
            Drawing(d, "dibujo_amigo", U(-1.16f, 1.55f, -22.8f), Vector3.left, 3f);
            BuildNoShadow(d, "Alta_Oeste_Pasillo_Manchas", upperStatic);

            var cold = new Color(0.82f, 0.96f, 0.92f);
            CeilingLamp("Luz_Oeste_Pasillo_1", U(-2.5f, WallHeight, -1.2f), 90f, generator, cold, 8f, shadows: false, angle: 125f);
            CeilingLamp("Luz_Oeste_Pasillo_2", U(-2.5f, WallHeight, -8.0f), 90f, generator, cold, 8f, shadows: true, flicker: 0.6f, angle: 125f);
            CeilingLamp("Luz_Oeste_Pasillo_3", U(-2.5f, WallHeight, -14.6f), 90f, generator, cold, 8f, shadows: true, angle: 125f);
            CeilingLamp("Luz_Oeste_Pasillo_4", U(-2.5f, WallHeight, -20.2f), 90f, generator, cold, 5f, shadows: false, flicker: 0.75f, angle: 125f);
            EmergencyLight("Emergencia_Oeste_1", U(-1.18f, 2.4f, -3.6f), Vector3.left, generator);
            EmergencyLight("Emergencia_Oeste_2", U(-3.82f, 2.4f, -18.6f), Vector3.right, generator);
            PointGlow("Luna_Oeste", U(-2.5f, 1.8f, -23.1f), new Color(0.45f, 0.62f, 1f), 2.0f, 5f);
            Hide("Taquilla_Oeste_Pasillo", HidingKind.Locker, U(-1.5f, -18.65f), 90f);
            Hide("Contenedor_Oeste_Pasillo", HidingKind.Bin, U(-3.4f, -20.2f), -90f);
        }

        // ---------------- Archivo médico ----------------

        private static void BuildRecords(MonoBehaviour generator)
        {
            // Archivadores a lo largo del muro este, salvo delante del conducto.
            const float east = RecordsX1 - 0.15f - 0.32f, west = WestHallX1 + 0.15f + 0.32f;
            int n = 0;
            var m = new PropMesh();
            void Row(float x, float yaw, float from, int count)
            {
                for (int i = 0; i < count; i++) W.FilingCabinet(m.At(U(x, from + (i + 0.5f) * W.CabinetWidth), yaw), 20 + n++);
            }
            Row(east, 90f, -23.6f, 11);
            m.Build("Alta_Archivo_Medico_Sur", upperStatic, labMeshes); m = new PropMesh();
            Row(east, 90f, -15.4f, 12);
            Row(west, -90f, -11.7f, 4);
            m.Build("Alta_Archivo_Medico_Norte", upperStatic, labMeshes); m = new PropMesh();
            P.Shelf(m.At(U(-0.54f, -22.3f), -90f), 2.4f, 1011);
            P.Shelf(m.At(U(-0.54f, -19.7f), -90f), 2.4f, 1012);
            W.ToppledCabinet(m.At(U(0.35f, -15.1f), 12f), 1013);
            P.Desk(m.At(U(0.95f, -23.35f), 0f), 1.6f);
            P.Monitor(m.At(U(0.65f, -23.3f), 180f), 0.765f, "screen_log");
            P.Papers(m.At(U(1.35f, -23.2f)), 0.765f, 1014);
            P.Chair(m.At(U(1.2f, -22.1f), 28f));
            foreach (var (x, z, s, r) in new[] { (1.0f, -11.4f, 1015, 1.0f), (1.4f, -13.4f, 1016, 1.0f), (0.9f, -17.6f, 1017, 1.1f), (1.6f, -18.6f, 1018, 0.8f), (0.6f, -10.2f, 1019, 0.7f) }) P.Papers(m.At(U(x, z), z * 40f), 0f, s, r);
            m.At(Vector3.zero); // cajas de expedientes apiladas
            foreach (var (x, y, z, yaw) in new[] { (1.98f, 0.14f, -9.45f, 6f), (2.0f, 0.42f, -9.43f, -9f), (1.5f, 0.14f, -9.42f, 14f), (-0.55f, 0.14f, -18.1f, 8f), (-0.55f, 0.42f, -18.1f, -10f), (1.6f, 0.14f, -14.0f, 31f) })
                m.Box(M.Cardboard, U(x, y, z), V(0.40f, 0.27f, 0.33f), 0.008f, Quaternion.Euler(0f, yaw, 0f));
            W.Framed(m.At(U(0.55f, -9.15f)), M.Image("tablero_equipo"), M.WoodWorn, 1.95f, 1.30f, 1.62f);
            m.At(Vector3.zero);
            Sign(m, "ala_oeste", U(-0.83f, 2.55f, RecordsDoorZ), Vector3.right);
            // Marco amarillo de la boca del conducto.
            foreach (float s in new[] { -0.76f, 0.76f }) m.Box(M.MetalYellow, U(RecordsX1 - 0.17f, 0.66f, RecordsDuctZ + s), V(0.05f, 1.32f, 0.14f), 0.006f);
            m.Box(M.MetalYellow, U(RecordsX1 - 0.17f, 1.33f, RecordsDuctZ), V(0.05f, 0.14f, 1.66f), 0.006f);
            m.Build("Alta_Archivo_Medico_Restos", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalSmear, U(1.6f, -16.6f), 88f, 1.2f, 2.6f);
            H.Floor(d, M.DecalSplat, U(1.2f, -12.2f), 20f, 1.3f, 1.3f);
            H.Wall(d, M.DecalHands, U(2.94f, 1.75f, -17.0f), Vector3.left, 1.1f, 0.8f);
            H.Wall(d, M.DecalClaws, U(-0.84f, 1.5f, -15.8f), Vector3.right, 1.7f, 1.4f);
            H.Wall(d, M.DecalSplat, U(1.6f, 1.6f, -23.84f), Vector3.forward, 1.5f, 1.5f);
            BuildNoShadow(d, "Alta_Archivo_Medico_Manchas", upperStatic);

            var warm = new Color(1f, 0.86f, 0.62f);
            CeilingLamp("Luz_Archivo_Medico_1", U(0.9f, WallHeight, -12.2f), 90f, generator, warm, 7.6f, shadows: true, flicker: 0.4f);
            CeilingLamp("Luz_Archivo_Medico_2", U(0.9f, WallHeight, -20.0f), 90f, generator, warm, 7.6f, shadows: true);
            EmergencyLight("Emergencia_Archivo_Medico", U(-0.82f, 2.5f, -16.9f), Vector3.right, generator);
            PointGlow("Brillo_Archivo_Medico", U(0.7f, 1.3f, -22.9f), new Color(0.45f, 0.95f, 1f), 1.2f, 3.2f);
            // Alguien dejó encendida la lamparita del corcho.
            var pin = PointLight(labStatic, U(0.55f, 2.75f, -10.3f), new Color(1f, 0.80f, 0.52f), 7f, 3.4f);
            pin.name = "Foco_Corcho";
            pin.type = LightType.Spot;
            pin.spotAngle = 62f;
            pin.innerSpotAngle = 34f;
            pin.transform.rotation = Quaternion.LookRotation(U(0.55f, 1.55f, -9.15f) - U(0.55f, 2.75f, -10.3f));
        }

        // ---------------- Enlace ----------------

        private static void BuildWestLink(MonoBehaviour generator)
        {
            var m = new PropMesh();
            foreach (float x in new[] { 0.6f, 2.5f, 4.4f }) // costillas del paso: se nota que se añadió después
            {
                foreach (float z in new[] { LinkZ0 + 0.21f, LinkZ1 - 0.21f }) m.Box(M.MetalDark, U(x, WallHeight * 0.5f, z), V(0.14f, WallHeight, 0.12f), 0.008f);
                m.Box(M.MetalRust, U(x, WallHeight - 0.10f, LinkDoorZ), V(0.16f, 0.14f, 2.7f), 0.008f);
            }
            m.Pipe(M.MetalWhite, 0.07f, U(-0.8f, 2.6f, LinkZ1 - 0.35f), U(5.8f, 2.6f, LinkZ1 - 0.35f));
            m.Pipe(M.MetalRed, 0.04f, U(-0.8f, 2.42f, LinkZ1 - 0.26f), U(5.8f, 2.42f, LinkZ1 - 0.26f));
            P.Crate(m.At(U(1.5f, -5.65f), 7f), 0.7f);
            P.Barrel(m.At(U(2.2f, -5.55f)), M.MetalWhite);
            H.BodyBag(m.At(U(3.5f, -7.45f), 3f), 0f);
            P.Papers(m.At(U(2.4f, -6.6f)), 0f, 1021, 0.7f);
            Sign(m, "morgue", U(5.83f, 2.55f, LinkDoorZ), Vector3.left);
            Sign(m, "ala_oeste", U(6.17f, 2.55f, LinkDoorZ), Vector3.right);
            m.Build("Alta_Enlace_Oeste", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalSmear, U(2.6f, -6.4f), 92f, 1.3f, 3.6f);
            H.Floor(d, M.DecalSmear, U(4.6f, -6.7f), 86f, 1.2f, 2.8f);
            H.Wall(d, M.DecalHands, U(3.4f, 1.25f, LinkZ0 + 0.16f), Vector3.forward, 1.2f, 1.1f);
            BuildNoShadow(d, "Alta_Enlace_Oeste_Manchas", upperStatic);

            CeilingLamp("Luz_Enlace_Oeste", U(2.5f, WallHeight, LinkDoorZ), 0f, generator, new Color(0.78f, 0.92f, 1f), 7f, shadows: true, flicker: 0.5f);
            EmergencyLight("Emergencia_Enlace_Oeste", U(-0.82f, 2.5f, -5.6f), Vector3.right, generator);
            SteamLeak("Vapor_Enlace_Oeste", U(3.4f, 2.55f, LinkZ1 - 0.45f), new Vector3(0.1f, -0.6f, -1f));
        }
    }
}
